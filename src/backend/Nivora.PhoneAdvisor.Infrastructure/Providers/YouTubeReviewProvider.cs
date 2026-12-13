using System.Net.Http.Json;
using System.Net.Http;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Nivora.PhoneAdvisor.Application.Abstractions;
using Nivora.PhoneAdvisor.Application.Dtos;

namespace Nivora.PhoneAdvisor.Infrastructure.Providers;

public sealed class YouTubeReviewProvider(
    IHttpClientFactory httpClientFactory,
    IConfiguration configuration,
    ILogger<YouTubeReviewProvider> logger) : IReviewProvider
{
    private const string ApiRoot = "https://www.googleapis.com/youtube/v3";

    public async Task<IReadOnlyList<ReviewDto>> SearchReviewsAsync(
        string smartphoneModel,
        CancellationToken cancellationToken)
    {
        var apiKey = configuration["YouTube:ApiKey"];
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            logger.LogInformation("YouTube review provider is unavailable because YouTube:ApiKey is not configured.");
            return [];
        }

        try
        {
            var client = httpClientFactory.CreateClient("YouTube");
            using var searchRequest = new HttpRequestMessage(
                HttpMethod.Get,
                $"{ApiRoot}/search?part=snippet&type=video&safeSearch=strict&maxResults=5&q={Uri.EscapeDataString($"{smartphoneModel} smartphone review")}");
            searchRequest.Headers.Add("x-goog-api-key", apiKey);
            using var searchResponse = await client.SendAsync(searchRequest, cancellationToken);
            if (!searchResponse.IsSuccessStatusCode)
            {
                logger.LogWarning("YouTube search failed with status {StatusCode}.", (int)searchResponse.StatusCode);
                return [];
            }

            using var document = JsonDocument.Parse(
                await searchResponse.Content.ReadAsStringAsync(cancellationToken));
            if (!document.RootElement.TryGetProperty("items", out var items))
                return [];

            var retrievedAt = DateTimeOffset.UtcNow;
            var reviews = new List<ReviewDto>();
            foreach (var item in items.EnumerateArray())
            {
                var id = item.GetProperty("id").GetProperty("videoId").GetString();
                var snippet = item.GetProperty("snippet");
                var title = snippet.GetProperty("title").GetString() ?? smartphoneModel;
                var description = snippet.TryGetProperty("description", out var descriptionElement)
                    ? descriptionElement.GetString() ?? string.Empty
                    : string.Empty;
                var published = snippet.TryGetProperty("publishedAt", out var publishedElement)
                    && DateTimeOffset.TryParse(publishedElement.GetString(), out var publishedAt)
                    ? publishedAt
                    : (DateTimeOffset?)null;

                if (string.IsNullOrWhiteSpace(id)) continue;
                reviews.Add(new ReviewDto(
                    "YouTube",
                    id,
                    $"https://www.youtube.com/watch?v={id}",
                    title,
                    description,
                    null,
                    published,
                    retrievedAt));
            }

            return reviews;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "YouTube review provider could not retrieve reviews.");
            return [];
        }
    }
}
