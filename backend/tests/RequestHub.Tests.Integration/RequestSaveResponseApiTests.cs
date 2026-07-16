using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace RequestHub.Tests.Integration;

/// <summary>
/// Exercises PUT /api/requests/{publicId}/response — saving the final human response
/// and moving Status to Responded.
/// </summary>
[Collection("Api")]
public sealed class RequestSaveResponseApiTests(ApiFactory factory)
{
    private readonly HttpClient _client = factory.CreateClient();

    private async Task<string> CreateRequestAsync(string title, string content)
    {
        var res = await _client.PostAsJsonAsync("/api/requests", new { Title = title, Content = content });
        var body = await res.Content.ReadFromJsonAsync<SaveResponseDto>();
        return body!.PublicId;
    }

    [Fact]
    public async Task SaveResponse_WithValidBody_Returns200AndSetsStatusResponded()
    {
        var publicId = await CreateRequestAsync("Refund request", "I want a refund.");

        var res = await _client.PutAsJsonAsync(
            $"/api/requests/{publicId}/response",
            new { FinalResponse = "We have issued your refund. It arrives in 3-5 days." });

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var body = await res.Content.ReadFromJsonAsync<SaveResponseDto>();
        Assert.NotNull(body);
        Assert.Equal("Responded", body!.Status);

        // Persisted: a fresh GET reflects the saved response and status.
        var fetched = await _client.GetFromJsonAsync<SaveResponseDto>($"/api/requests/{publicId}");
        Assert.Equal("Responded", fetched!.Status);
        Assert.Equal("We have issued your refund. It arrives in 3-5 days.", fetched.FinalResponse);
    }

    [Fact]
    public async Task SaveResponse_WithEmptyBody_Returns400()
    {
        var publicId = await CreateRequestAsync("Empty response", "Body to be left blank.");

        var res = await _client.PutAsJsonAsync(
            $"/api/requests/{publicId}/response",
            new { FinalResponse = "" });

        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);

        // The request is untouched: still New, FinalResponse still null.
        var fetched = await _client.GetFromJsonAsync<SaveResponseDto>($"/api/requests/{publicId}");
        Assert.Equal("New", fetched!.Status);
        Assert.Null(fetched.FinalResponse);
    }

    [Fact]
    public async Task SaveResponse_UnknownPublicId_Returns404()
    {
        var res = await _client.PutAsJsonAsync(
            "/api/requests/req_doesnotexist/response",
            new { FinalResponse = "Nobody home." });

        Assert.Equal(HttpStatusCode.NotFound, res.StatusCode);
    }

    private sealed record SaveResponseDto(
        string PublicId,
        string? Title,
        string? Content,
        string? Category,
        string? Priority,
        string? Summary,
        string? SuggestedResponse,
        string? FinalResponse,
        string Status);
}
