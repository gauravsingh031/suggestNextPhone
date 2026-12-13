using Nivora.PhoneAdvisor.Application.Services;
using static Nivora.PhoneAdvisor.UnitTests.TestSupport;

namespace Nivora.PhoneAdvisor.UnitTests;

public sealed class ReviewHelpersTests
{
    [Theory]
    [InlineData("Samsung Galaxy A35 5G", "Samsung Galaxy A35 5G Review after 30 days", true)]
    [InlineData("Samsung Galaxy A35 5G", "Galaxy A35 camera test", true)]
    [InlineData("Samsung Galaxy A35 5G", "Samsung Galaxy A55 review", false)]
    [InlineData("Samsung Galaxy A35 5G", "Best phones under 30000", false)]
    [InlineData("Google Pixel 8a", "Pixel 8a long term review", true)]
    [InlineData("Google Pixel 8a", "Pixel 8 Pro review", false)]
    public void TitleMatchesRequiresModelIdentifiers(string model, string title, bool expected) =>
        Assert.Equal(expected, ModelNameMatcher.TitleMatches(model, title));

    [Fact]
    public void SanitizerRemovesMarkupControlCharactersAndLimitsLength()
    {
        var cleaned = ReviewTextSanitizer.Clean("<script>alert(1)</script>Great &lt;b&gt;phone&lt;/b&gt;\u0000\n\ttext", 1000);
        Assert.DoesNotContain("<", cleaned);
        Assert.DoesNotContain(cleaned, ch => char.IsControl(ch));
        Assert.Contains("Great", cleaned);
        Assert.Equal(10, ReviewTextSanitizer.Clean(new string('a', 50), 10).Length);
        Assert.Equal(string.Empty, ReviewTextSanitizer.Clean(null, 10));
    }

    [Fact]
    public void ParserKeepsOnlyVerifiableObservations()
    {
        var reviews = new[] { Review("1", "The battery is excellent and lasts two days."), Review("2", "Camera is poor at night.") };
        const string json = """
        {"observations":[
          {"reviewId":"R1","category":"Battery","sentiment":"positive","confidence":0.9,"quote":"battery is EXCELLENT"},
          {"reviewId":"R1","category":"Camera","sentiment":"positive","confidence":0.9,"quote":"stunning photos"},
          {"reviewId":"R9","category":"Battery","sentiment":"positive","confidence":0.9,"quote":"battery"},
          {"reviewId":"R2","category":"Weather","sentiment":"negative","confidence":0.9,"quote":"poor"},
          {"reviewId":"R2","category":"Camera","sentiment":"awesome","confidence":0.9,"quote":"poor at night"},
          {"reviewId":"R2","category":"Camera","sentiment":"negative","quote":"poor at night"},
          {"reviewId":"R2","category":"camera","sentiment":"negative","confidence":7,"quote":"poor at night"}
        ]}
        """;

        var parsed = GeminiResponseParser.Parse(json, reviews)!;

        Assert.Equal(2, parsed.Observations.Count);
        Assert.Equal(5, parsed.DroppedCount); // invented quote, unknown review, unknown category, bad sentiment, missing confidence
        Assert.Equal("Camera", parsed.Observations[1].Category); // case-insensitive category accepted
        Assert.Equal(1m, parsed.Observations[1].Confidence);     // confidence clamped to 0..1
    }

    [Theory]
    [InlineData("")]
    [InlineData("not json")]
    [InlineData("[]")]
    [InlineData("{\"other\":1}")]
    public void ParserRejectsPayloadsWithoutTheExpectedShape(string payload) =>
        Assert.Null(GeminiResponseParser.Parse(payload, [Review("1", "text")]));

    [Fact]
    public void ParserAcceptsMarkdownFencedJson() =>
        Assert.NotNull(GeminiResponseParser.Parse("```json\n{\"observations\":[]}\n```", [Review("1", "x")]));
}
