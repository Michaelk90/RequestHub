using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace RequestHub.Tests.Integration;

/// <summary>
/// Exercises POST /api/requests/{publicId}/analyze against the stubbed analyzer
/// (see <see cref="StubRequestAnalyzer"/> registered in <see cref="ApiFactory"/>).
/// </summary>
[Collection("Api")]
public sealed class RequestAnalyzeApiTests(ApiFactory factory)
{
    private readonly HttpClient _client = factory.CreateClient();

    private async Task<string> CreateRequestAsync(string title, string content)
    {
        var res = await _client.PostAsJsonAsync("/api/requests", new { Title = title, Content = content });
        var body = await res.Content.ReadFromJsonAsync<AnalyzeResponseDto>();
        return body!.PublicId;
    }

    [Fact]
    public async Task Analyze_WithValidRequest_FillsAiFieldsAndSetsStatusAnalyzed()
    {
        var publicId = await CreateRequestAsync("Double charge", "You billed my card twice.");

        var res = await _client.PostAsync($"/api/requests/{publicId}/analyze", null);

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var body = await res.Content.ReadFromJsonAsync<AnalyzeResponseDto>();
        Assert.NotNull(body);
        Assert.Equal("Analyzed", body!.Status);
        Assert.False(string.IsNullOrWhiteSpace(body.Summary));
        Assert.Equal("Billing", body.Category);
        Assert.Equal("High", body.Priority);

        // Persisted: a fresh GET reflects the analysis.
        var fetched = await _client.GetFromJsonAsync<AnalyzeResponseDto>($"/api/requests/{publicId}");
        Assert.Equal("Analyzed", fetched!.Status);
        Assert.False(string.IsNullOrWhiteSpace(fetched.SuggestedResponse));
    }

    [Fact]
    public async Task Analyze_WhenAnalyzerFails_Returns502AndLeavesRequestUnchanged()
    {
        // Title starting with "FAIL" makes the stub return null (simulated provider failure).
        var publicId = await CreateRequestAsync("FAIL please", "This one should not be analyzed.");

        var res = await _client.PostAsync($"/api/requests/{publicId}/analyze", null);
        Assert.Equal(HttpStatusCode.BadGateway, res.StatusCode); // 502

        // The request is untouched: still New, AI fields still null.
        var fetched = await _client.GetFromJsonAsync<AnalyzeResponseDto>($"/api/requests/{publicId}");
        Assert.Equal("New", fetched!.Status);
        Assert.Null(fetched.Summary);
        Assert.Null(fetched.Category);
    }

    [Fact]
    public async Task Analyze_UnknownPublicId_Returns404()
    {
        var res = await _client.PostAsync("/api/requests/req_doesnotexist/analyze", null);

        Assert.Equal(HttpStatusCode.NotFound, res.StatusCode);
    }

    private sealed record AnalyzeResponseDto(
        string PublicId,
        string Title,
        string Content,
        string? Category,
        string? Priority,
        string? Summary,
        string? SuggestedResponse,
        string? FinalResponse,
        string Status);
}
