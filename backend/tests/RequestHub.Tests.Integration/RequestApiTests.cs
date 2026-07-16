using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace RequestHub.Tests.Integration;

/// <summary>
/// Mirrors ProductApiTests: one shared ApiFactory (one container) per class.
/// </summary>
public sealed class RequestApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task CreateRequest_WithValidPayload_Returns201AndPublicIdAndNewStatus()
    {
        var res = await _client.PostAsJsonAsync(
            "/api/requests",
            new { Title = "Cannot log in", Content = "I get a 500 error after entering my password." });

        Assert.Equal(HttpStatusCode.Created, res.StatusCode);

        var body = await res.Content.ReadFromJsonAsync<RequestResponseDto>();
        Assert.NotNull(body);
        Assert.StartsWith("req_", body!.PublicId);
        Assert.Equal("Cannot log in", body.Title);
        Assert.Equal("New", body.Status); // AI not run yet
    }

    [Fact]
    public async Task CreateRequest_WithEmptyTitle_Returns400()
    {
        var res = await _client.PostAsJsonAsync(
            "/api/requests",
            new { Title = "", Content = "some content" });

        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
    }

    [Fact]
    public async Task CreateRequest_WithEmptyContent_Returns400()
    {
        var res = await _client.PostAsJsonAsync(
            "/api/requests",
            new { Title = "Has title", Content = "" });

        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
    }

    [Fact]
    public async Task GetRequests_AfterCreate_IncludesTheNewRequestWithNullAiFields()
    {
        await _client.PostAsJsonAsync(
            "/api/requests",
            new { Title = "Listable request", Content = "Please list me." });

        var items = await _client.GetFromJsonAsync<IReadOnlyList<RequestResponseDto>>("/api/requests");

        Assert.NotNull(items);
        var created = Assert.Single(items!, r => r.Title == "Listable request");
        Assert.Null(created.Category);
        Assert.Null(created.Summary);
        Assert.Null(created.FinalResponse);
        Assert.Equal("New", created.Status);
    }

    // Superset DTO covering both the create response and the list item shape.
    private sealed record RequestResponseDto(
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
