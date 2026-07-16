using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace RequestHub.Tests.Integration;

/// <summary>
/// Mirrors ProductApiTests: one shared ApiFactory (one container) per class.
/// </summary>
[Collection("Api")]
public sealed class RequestApiTests(ApiFactory factory)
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
    public async Task CreateRequest_WithEmptyTitle_Returns400AsRfc7807ProblemDetails()
    {
        var res = await _client.PostAsJsonAsync(
            "/api/requests",
            new { Title = "", Content = "some content" });

        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);

        // FastEndpoints' Errors.UseProblemDetails() must emit RFC 7807, not its custom shape.
        Assert.Equal("application/problem+json", res.Content.Headers.ContentType?.MediaType);

        using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
        var root = doc.RootElement;

        Assert.Equal(JsonValueKind.String, root.GetProperty("title").ValueKind);
        Assert.Equal(400, root.GetProperty("status").GetInt32());

        // ProblemDetails carries the per-field validation failures under "errors".
        var errors = root.GetProperty("errors");
        Assert.Equal(JsonValueKind.Array, errors.ValueKind);
        Assert.NotEmpty(errors.EnumerateArray());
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

    [Fact]
    public async Task GetRequestByPublicId_AfterCreate_Returns200WithDetail()
    {
        var create = await _client.PostAsJsonAsync(
            "/api/requests",
            new { Title = "View me", Content = "Detail body." });
        var created = await create.Content.ReadFromJsonAsync<RequestResponseDto>();

        var res = await _client.GetAsync($"/api/requests/{created!.PublicId}");

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var detail = await res.Content.ReadFromJsonAsync<RequestResponseDto>();
        Assert.NotNull(detail);
        Assert.Equal(created.PublicId, detail!.PublicId);
        Assert.Equal("View me", detail.Title);
        Assert.Equal("New", detail.Status);
        Assert.Null(detail.Summary);
    }

    [Fact]
    public async Task GetRequestByPublicId_WhenUnknown_Returns404()
    {
        var res = await _client.GetAsync("/api/requests/req_doesnotexist");

        Assert.Equal(HttpStatusCode.NotFound, res.StatusCode);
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
