using System.Net;
using Microsoft.Extensions.Logging.Abstractions;
using Nivora.PhoneAdvisor.Application.Dtos;
using Nivora.PhoneAdvisor.Infrastructure.Providers;
using static Nivora.PhoneAdvisor.UnitTests.TestSupport;

namespace Nivora.PhoneAdvisor.UnitTests;

public sealed class YouTubeReviewProviderTests
{
    private const string Model = "Samsung Galaxy A35 5G";

    private static YouTubeReviewProvider Provider(StubHandler handler, bool withKey = true) =>
        new(Factory(handler),
            withKey ? Config(("YouTube:ApiKey", "test-key"), ("YouTube:RetryBaseDelayMs", "1")) : Config(),
            NullLogger<YouTubeReviewProvider>.Instance);

    private const string SearchJson = """
        {"items":[
          {"id":{"videoId":"vid1"},"snippet":{"title":"Samsung Galaxy A35 5G review","description":"short","publishedAt":"2026-01-02T00:00:00Z"}},
          {"id":{"videoId":"vid2"},"snippet":{"title":"Samsung Galaxy A55 review","description":"other phone","publishedAt":"2026-01-02T00:00:00Z"}}
        ]}
        """;
    private const string VideosJson = """{"items":[{"id":"vid1","snippet":{"title":"x","description":"Full description with <b>tags</b>","publishedAt":"2026-01-02T00:00:00Z"}}]}""";
    private const string CommentsJson = """
        {"items":[
          {"id":"cm1","snippet":{"topLevelComment":{"snippet":{"textOriginal":"Battery backup is excellent but it heats while gaming.","publishedAt":"2026-02-01T00:00:00Z"}}}},
          {"id":"cm2","snippet":{"topLevelComment":{"snippet":{"textOriginal":"First! Subscribe to my channel please.","publishedAt":"2026-02-01T00:00:00Z"}}}},
          {"id":"cm3","snippet":{"topLevelComment":{"snippet":{"textOriginal":"camera","publishedAt":"2026-02-01T00:00:00Z"}}}}
        ]}
        """;

    private static HttpResponseMessage Route(HttpRequestMessage request) =>
        request.RequestUri!.AbsolutePath switch
        {
            "/youtube/v3/search" => Json(SearchJson),
            "/youtube/v3/videos" => Json(VideosJson),
            "/youtube/v3/commentThreads" => Json(CommentsJson),
            _ => new HttpResponseMessage(HttpStatusCode.NotFound)
        };

    [Fact]
    public async Task WithoutApiKeyReportsNotConfiguredAndMakesNoRequests()
    {
        var handler = new StubHandler(Route);
        var outcome = await Provider(handler, withKey: false).SearchAsync(Model, CancellationToken.None);

        Assert.Equal(ReviewProviderStatus.NotConfigured, outcome.Status);
        Assert.Empty(outcome.Reviews);
        Assert.Empty(handler.Requests);
    }

    [Fact]
    public async Task ReturnsVideoMetadataAndRelevantCommentsForMatchingVideosOnly()
    {
        var handler = new StubHandler(Route);
        var outcome = await Provider(handler).SearchAsync(Model, CancellationToken.None);

        Assert.Equal(ReviewProviderStatus.Available, outcome.Status);
        Assert.Equal(["vid1", "cm1"], outcome.Reviews.Select(r => r.ExternalReviewId));
        Assert.Equal("https://www.youtube.com/watch?v=vid1", outcome.Reviews[0].SourceUrl);
        Assert.Equal("https://www.youtube.com/watch?v=vid1&lc=cm1", outcome.Reviews[1].SourceUrl);
        Assert.DoesNotContain("<", outcome.Reviews[0].Content);   // markup stripped
        Assert.Contains("Full description", outcome.Reviews[0].Content); // full metadata used
        // the A55 video was not requested for comments
        Assert.DoesNotContain(handler.Requests, r => r.RequestUri!.Query.Contains("vid2"));
    }

    [Fact]
    public async Task ApiKeyIsSentInAHeaderNotInTheUrl()
    {
        var handler = new StubHandler(Route);
        await Provider(handler).SearchAsync(Model, CancellationToken.None);

        Assert.All(handler.Requests, r =>
        {
            Assert.DoesNotContain("test-key", r.RequestUri!.ToString());
            Assert.Equal("test-key", r.Headers.GetValues("x-goog-api-key").Single());
        });
    }

    [Fact]
    public async Task RetriesTransientFailuresWithBackoffThenSucceeds()
    {
        var searchCalls = 0;
        var handler = new StubHandler(request =>
        {
            if (request.RequestUri!.AbsolutePath == "/youtube/v3/search" && ++searchCalls < 3)
                return new HttpResponseMessage(HttpStatusCode.ServiceUnavailable);
            return Route(request);
        });

        var outcome = await Provider(handler).SearchAsync(Model, CancellationToken.None);

        Assert.Equal(3, searchCalls);
        Assert.Equal(ReviewProviderStatus.Available, outcome.Status);
        Assert.NotEmpty(outcome.Reviews);
    }

    [Fact]
    public async Task GivesUpAfterMaxAttemptsAndReportsUnavailable()
    {
        var calls = 0;
        var handler = new StubHandler(_ => { calls++; return new HttpResponseMessage(HttpStatusCode.ServiceUnavailable); });

        var outcome = await Provider(handler).SearchAsync(Model, CancellationToken.None);

        Assert.Equal(3, calls);
        Assert.Equal(ReviewProviderStatus.Unavailable, outcome.Status);
        Assert.Empty(outcome.Reviews);
    }

    [Fact]
    public async Task QuotaExhaustionIsNotRetriedAndIsReportedClearly()
    {
        var calls = 0;
        var handler = new StubHandler(_ =>
        {
            calls++;
            return Json("""{"error":{"errors":[{"reason":"quotaExceeded"}]}}""", HttpStatusCode.Forbidden);
        });

        var outcome = await Provider(handler).SearchAsync(Model, CancellationToken.None);

        Assert.Equal(1, calls);
        Assert.Equal(ReviewProviderStatus.QuotaExceeded, outcome.Status);
    }

    [Fact]
    public async Task VideosWithCommentsDisabledAreSkippedButMetadataIsKept()
    {
        var handler = new StubHandler(request => request.RequestUri!.AbsolutePath == "/youtube/v3/commentThreads"
            ? Json("""{"error":{"errors":[{"reason":"commentsDisabled"}]}}""", HttpStatusCode.Forbidden)
            : Route(request));

        var outcome = await Provider(handler).SearchAsync(Model, CancellationToken.None);

        Assert.Equal(ReviewProviderStatus.Available, outcome.Status);
        Assert.Equal(["vid1"], outcome.Reviews.Select(r => r.ExternalReviewId));
    }

    [Fact]
    public async Task NetworkErrorsAreReportedNotThrown()
    {
        var handler = new StubHandler(_ => throw new HttpRequestException("boom"));
        var outcome = await Provider(handler).SearchAsync(Model, CancellationToken.None);
        Assert.Equal(ReviewProviderStatus.Unavailable, outcome.Status);
    }
}
