using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Nivora.PhoneAdvisor.Application.Abstractions;
using Nivora.PhoneAdvisor.Application.Dtos;
using Nivora.PhoneAdvisor.Application.Services;

namespace Nivora.PhoneAdvisor.Infrastructure.Providers;

/// <summary>
/// Retrieves review videos and their public comments through the official YouTube Data API.
/// Quota use per call: search 100 units, videos.list 1, commentThreads.list 1 per video.
/// </summary>
public sealed class YouTubeReviewProvider(
    IHttpClientFactory httpClientFactory,
    IConfiguration configuration,
    ILogger<YouTubeReviewProvider> logger) : IReviewProvider
{
    private const string ApiRoot = "https://www.googleapis.com/youtube/v3";
    private const string Source = "YouTube";
    private const int MaxVideos = 5;
    private const int CommentsPerVideo = 25;
    private const int MaxAttempts = 3;
    private const int MinCommentLength = 25;

    public async Task<ReviewSearchOutcome> SearchAsync(string smartphoneModel, CancellationToken cancellationToken)
    {
        var apiKey = configuration["YouTube:ApiKey"];
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            logger.LogInformation("YouTube review provider is not configured (YouTube:ApiKey is empty).");
            return new ReviewSearchOutcome([], ReviewProviderStatus.NotConfigured,
                "YouTube is not configured. Set YouTube:ApiKey to retrieve reviews.");
        }

        var reviews = new List<ReviewDto>();
        try
        {
            var client = httpClientFactory.CreateClient("YouTube");
            var retrievedAt = DateTimeOffset.UtcNow;

            var videos = await FindVideosAsync(client, apiKey, smartphoneModel, cancellationToken);
            if (videos.Failure is { } searchFailure) return searchFailure;
            if (videos.Items.Count == 0)
                return new ReviewSearchOutcome([], ReviewProviderStatus.Available, "No matching review videos were found.");

            var videoList = videos.Items.ToList();
            await EnrichWithFullMetadataAsync(client, apiKey, videoList, cancellationToken);

            foreach (var video in videoList)
            {
                var videoUrl = $"https://www.youtube.com/watch?v={Uri.EscapeDataString(video.Id)}";
                var description = ReviewTextSanitizer.Clean(video.Description, 1500);
                reviews.Add(new ReviewDto(Source, video.Id, videoUrl, video.Title, description, null, video.PublishedAt, retrievedAt));

                var comments = await FetchCommentsAsync(client, apiKey, video, retrievedAt, cancellationToken);
                if (comments.Failure is { } commentFailure)
                    return commentFailure with { Reviews = reviews.Concat(comments.Items).ToList() };
                reviews.AddRange(comments.Items);
            }

            return new ReviewSearchOutcome(reviews, ReviewProviderStatus.Available);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException)
        {
            logger.LogWarning(exception, "YouTube review provider could not retrieve reviews.");
            return new ReviewSearchOutcome(reviews, ReviewProviderStatus.Unavailable,
                "YouTube could not be reached; try again later.");
        }
    }

    private sealed record Video(string Id, string Title, string Description, DateTimeOffset? PublishedAt);

    private sealed record Step<T>(IReadOnlyList<T> Items, ReviewSearchOutcome? Failure);

    private async Task<Step<Video>> FindVideosAsync(
        HttpClient client, string apiKey, string model, CancellationToken cancellationToken)
    {
        var query = Uri.EscapeDataString($"{model} review");
        using var response = await SendWithRetryAsync(client,
            $"{ApiRoot}/search?part=snippet&type=video&safeSearch=strict&maxResults=10&q={query}", apiKey, cancellationToken);
        if (await FailureAsync(response, cancellationToken) is { } failure)
            return new Step<Video>([], failure);

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
        var videos = new List<Video>();
        if (document.RootElement.TryGetProperty("items", out var items))
        {
            foreach (var item in items.EnumerateArray())
            {
                var id = item.TryGetProperty("id", out var idElement) && idElement.TryGetProperty("videoId", out var v)
                    ? v.GetString() : null;
                if (string.IsNullOrWhiteSpace(id) || !item.TryGetProperty("snippet", out var snippet)) continue;

                var title = ReviewTextSanitizer.Clean(Str(snippet, "title"), 300);
                // Associate the video with the requested model; skip unrelated videos.
                if (!ModelNameMatcher.TitleMatches(model, title)) continue;

                videos.Add(new Video(id, title, Str(snippet, "description") ?? string.Empty, Date(snippet, "publishedAt")));
                if (videos.Count == MaxVideos) break;
            }
        }
        return new Step<Video>(videos, null);
    }

    /// <summary>videos.list returns the full description (search results truncate it). Best effort.</summary>
    private async Task EnrichWithFullMetadataAsync(
        HttpClient client, string apiKey, List<Video> videos, CancellationToken cancellationToken)
    {
        try
        {
            var ids = string.Join(',', videos.Select(v => Uri.EscapeDataString(v.Id)));
            using var response = await SendWithRetryAsync(client, $"{ApiRoot}/videos?part=snippet&id={ids}", apiKey, cancellationToken);
            if (!response.IsSuccessStatusCode) return;

            using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
            if (!document.RootElement.TryGetProperty("items", out var items)) return;
            foreach (var item in items.EnumerateArray())
            {
                var id = Str(item, "id");
                var index = videos.FindIndex(v => v.Id == id);
                if (index < 0 || !item.TryGetProperty("snippet", out var snippet)) continue;
                videos[index] = videos[index] with
                {
                    Description = Str(snippet, "description") ?? videos[index].Description,
                    PublishedAt = Date(snippet, "publishedAt") ?? videos[index].PublishedAt
                };
            }
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException
                                          && !cancellationToken.IsCancellationRequested)
        {
            logger.LogInformation(exception, "Could not retrieve full YouTube video metadata; using search snippets.");
        }
    }

    private async Task<Step<ReviewDto>> FetchCommentsAsync(
        HttpClient client, string apiKey, Video video, DateTimeOffset retrievedAt, CancellationToken cancellationToken)
    {
        using var response = await SendWithRetryAsync(client,
            $"{ApiRoot}/commentThreads?part=snippet&videoId={Uri.EscapeDataString(video.Id)}&maxResults={CommentsPerVideo}&order=relevance&textFormat=plainText",
            apiKey, cancellationToken);

        if (response.StatusCode == HttpStatusCode.Forbidden)
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            if (IsQuotaError(body))
                return new Step<ReviewDto>([], QuotaOutcome());
            // Comments disabled for this video: skip it, keep the others.
            return new Step<ReviewDto>([], null);
        }
        if (await FailureAsync(response, cancellationToken) is { } failure)
            return new Step<ReviewDto>([], failure);

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
        var comments = new List<ReviewDto>();
        if (!document.RootElement.TryGetProperty("items", out var items)) return new Step<ReviewDto>(comments, null);

        foreach (var thread in items.EnumerateArray())
        {
            var commentId = Str(thread, "id");
            if (string.IsNullOrWhiteSpace(commentId) ||
                !thread.TryGetProperty("snippet", out var threadSnippet) ||
                !threadSnippet.TryGetProperty("topLevelComment", out var top) ||
                !top.TryGetProperty("snippet", out var commentSnippet))
                continue;

            var text = ReviewTextSanitizer.Clean(Str(commentSnippet, "textOriginal") ?? Str(commentSnippet, "textDisplay"), 1500);
            // Keep only comments that actually discuss a phone aspect.
            if (text.Length < MinCommentLength || !ReviewAspectLexicon.MentionsAnyAspect(text)) continue;

            comments.Add(new ReviewDto(
                Source,
                commentId,
                $"https://www.youtube.com/watch?v={Uri.EscapeDataString(video.Id)}&lc={Uri.EscapeDataString(commentId)}",
                video.Title,
                text,
                null,
                Date(commentSnippet, "publishedAt"),
                retrievedAt));
        }
        return new Step<ReviewDto>(comments, null);
    }

    /// <summary>Maps a non-success response to an explicit outcome; null when the response succeeded.</summary>
    private async Task<ReviewSearchOutcome?> FailureAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode) return null;
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        if (IsQuotaError(body) || response.StatusCode == HttpStatusCode.TooManyRequests)
            return QuotaOutcome();

        logger.LogWarning("YouTube API request failed with status {StatusCode}.", (int)response.StatusCode);
        return new ReviewSearchOutcome([], ReviewProviderStatus.Unavailable,
            $"YouTube returned an error (HTTP {(int)response.StatusCode}).");
    }

    private ReviewSearchOutcome QuotaOutcome()
    {
        logger.LogWarning("YouTube API quota exhausted.");
        return new ReviewSearchOutcome([], ReviewProviderStatus.QuotaExceeded,
            "YouTube API quota is exhausted; stored reviews (if any) are shown instead.");
    }

    private static bool IsQuotaError(string body) =>
        body.Contains("quotaExceeded", StringComparison.OrdinalIgnoreCase) ||
        body.Contains("rateLimitExceeded", StringComparison.OrdinalIgnoreCase) ||
        body.Contains("dailyLimitExceeded", StringComparison.OrdinalIgnoreCase);

    /// <summary>GET with exponential backoff on transient failures (429, 5xx, timeouts, network errors).</summary>
    private async Task<HttpResponseMessage> SendWithRetryAsync(
        HttpClient client, string url, string apiKey, CancellationToken cancellationToken)
    {
        var baseDelayMs = configuration.GetValue("YouTube:RetryBaseDelayMs", 500);
        for (var attempt = 1; ; attempt++)
        {
            TimeSpan? retryAfter = null;
            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Get, url);
                request.Headers.Add("x-goog-api-key", apiKey); // header, not query string, so the key stays out of URLs/logs
                var response = await client.SendAsync(request, cancellationToken);

                var transient = response.StatusCode is HttpStatusCode.TooManyRequests or HttpStatusCode.RequestTimeout
                    or HttpStatusCode.InternalServerError or HttpStatusCode.BadGateway
                    or HttpStatusCode.ServiceUnavailable or HttpStatusCode.GatewayTimeout;
                if (!transient || attempt >= MaxAttempts) return response;

                // A 429 that is really quota exhaustion will not recover by retrying.
                if (response.StatusCode == HttpStatusCode.TooManyRequests &&
                    IsQuotaError(await response.Content.ReadAsStringAsync(cancellationToken)))
                    return response;

                retryAfter = response.Headers.RetryAfter?.Delta;
                response.Dispose();
            }
            catch (HttpRequestException) when (attempt < MaxAttempts) { }
            catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested && attempt < MaxAttempts) { }

            var delay = TimeSpan.FromMilliseconds(baseDelayMs * Math.Pow(2, attempt - 1) + Random.Shared.Next(0, 100));
            if (retryAfter is { } serverDelay && serverDelay > delay) delay = serverDelay;
            if (delay > TimeSpan.FromSeconds(10)) delay = TimeSpan.FromSeconds(10);
            logger.LogInformation("Transient YouTube failure; retrying in {Delay} (attempt {Attempt}/{Max}).", delay, attempt, MaxAttempts);
            await Task.Delay(delay, cancellationToken);
        }
    }

    private static string? Str(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    private static DateTimeOffset? Date(JsonElement element, string name) =>
        DateTimeOffset.TryParse(Str(element, name), out var parsed) ? parsed : null;
}
