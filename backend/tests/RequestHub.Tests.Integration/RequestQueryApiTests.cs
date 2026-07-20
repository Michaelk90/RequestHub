using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace RequestHub.Tests.Integration;

/// <summary>
/// Covers the query surface added to GET /api/requests (search / filter / sort / pagination
/// + X-Total-Count). The "Api" collection shares ONE database across every test class and it
/// is never reset between tests, so each test tags its own rows with a unique marker and
/// filters by <c>q=&lt;marker&gt;</c> to stay isolated from everything else in the table.
/// </summary>
[Collection("Api")]
public sealed class RequestQueryApiTests(ApiFactory factory)
{
    private readonly HttpClient _client = factory.CreateClient();

    // A short, unique token per test so `q` scopes results to just this test's rows.
    private static string NewMarker() => "qm" + Guid.NewGuid().ToString("N")[..10];

    private async Task<RequestDto> CreateAsync(string title, string content)
    {
        var res = await _client.PostAsJsonAsync("/api/requests", new { Title = title, Content = content });
        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        var body = await res.Content.ReadFromJsonAsync<RequestDto>();
        Assert.NotNull(body);
        return body!;
    }

    // Runs analysis so the row gets Category="Billing" / Priority="High" from the stub analyzer.
    private async Task AnalyzeAsync(string publicId)
    {
        var res = await _client.PostAsync($"/api/requests/{publicId}/analyze", null);
        res.EnsureSuccessStatusCode();
    }

    private static int TotalCount(HttpResponseMessage res)
    {
        Assert.True(res.Headers.TryGetValues("X-Total-Count", out var values), "X-Total-Count header missing");
        return int.Parse(Assert.Single(values!));
    }

    [Fact]
    public async Task GetRequests_NoQueryParams_StillReturnsArrayNewestFirst_WithCreatedAtAndTotalHeader()
    {
        var marker = NewMarker();
        var first = await CreateAsync($"First {marker}", "content one");
        var second = await CreateAsync($"Second {marker}", "content two");

        // No params at all — must behave exactly like before: a plain JSON array, newest first.
        var res = await _client.GetAsync("/api/requests");
        res.EnsureSuccessStatusCode();

        // Header is always present, even without pagination.
        Assert.True(TotalCount(res) >= 2);

        var items = await res.Content.ReadFromJsonAsync<List<RequestDto>>();
        Assert.NotNull(items);

        var mine = items!.Where(r => r.Title.Contains(marker)).ToList();
        Assert.Equal(2, mine.Count);
        // Newest first: the second-created appears before the first-created.
        Assert.Equal(second.PublicId, mine[0].PublicId);
        Assert.Equal(first.PublicId, mine[1].PublicId);
        // CreatedAtUtc is now exposed and populated.
        Assert.NotEqual(default, mine[0].CreatedAtUtc);
    }

    [Fact]
    public async Task GetRequests_FilterByStatus_ReturnsOnlyMatchingStatus()
    {
        var marker = NewMarker();
        var stayNew = await CreateAsync($"Keep new {marker}", $"body {marker}");
        var willRespond = await CreateAsync($"Will respond {marker}", $"body {marker}");

        // Move the second one to Responded so it must drop out of a status=New filter.
        var put = await _client.PutAsJsonAsync(
            $"/api/requests/{willRespond.PublicId}/response", new { FinalResponse = "done" });
        put.EnsureSuccessStatusCode();

        var res = await _client.GetAsync($"/api/requests?q={marker}&status=New");
        res.EnsureSuccessStatusCode();

        Assert.Equal(1, TotalCount(res));
        var items = await res.Content.ReadFromJsonAsync<List<RequestDto>>();
        var only = Assert.Single(items!);
        Assert.Equal(stayNew.PublicId, only.PublicId);
        Assert.Equal("New", only.Status);
    }

    [Fact]
    public async Task GetRequests_SearchQ_MatchesTitleOrContent()
    {
        var marker = NewMarker();
        var inTitle = await CreateAsync($"Has {marker} in title", "unrelated content");
        var inContent = await CreateAsync("Unrelated title", $"has {marker} in content");
        // A third row that must NOT match the marker.
        await CreateAsync("Totally unrelated", "nothing to see here");

        var res = await _client.GetAsync($"/api/requests?q={marker}");
        res.EnsureSuccessStatusCode();

        Assert.Equal(2, TotalCount(res));
        var items = await res.Content.ReadFromJsonAsync<List<RequestDto>>();
        var ids = items!.Select(r => r.PublicId).ToHashSet();
        Assert.Contains(inTitle.PublicId, ids);
        Assert.Contains(inContent.PublicId, ids);
        Assert.Equal(2, items!.Count);
    }

    [Fact]
    public async Task GetRequests_Pagination_SlicesResults_AndTotalCountReflectsFullMatch()
    {
        var marker = NewMarker();
        var a = await CreateAsync($"Page A {marker}", $"body {marker}");
        var b = await CreateAsync($"Page B {marker}", $"body {marker}");
        var c = await CreateAsync($"Page C {marker}", $"body {marker}");
        var all = new[] { a.PublicId, b.PublicId, c.PublicId };

        var page1 = await _client.GetAsync($"/api/requests?q={marker}&pageSize=2&page=1");
        page1.EnsureSuccessStatusCode();
        Assert.Equal(3, TotalCount(page1)); // total is the FULL match count, not the page size
        var items1 = await page1.Content.ReadFromJsonAsync<List<RequestDto>>();
        Assert.Equal(2, items1!.Count);

        var page2 = await _client.GetAsync($"/api/requests?q={marker}&pageSize=2&page=2");
        page2.EnsureSuccessStatusCode();
        Assert.Equal(3, TotalCount(page2));
        var items2 = await page2.Content.ReadFromJsonAsync<List<RequestDto>>();
        Assert.Single(items2!);

        // The two pages together cover all three rows with no overlap.
        var seen = items1!.Select(r => r.PublicId).Concat(items2!.Select(r => r.PublicId)).ToList();
        Assert.Equal(3, seen.Count);
        Assert.Equal(3, seen.Distinct().Count());
        Assert.All(all, id => Assert.Contains(id, seen));
    }

    [Fact]
    public async Task GetRequests_SortByTitleAsc_OrdersAlphabetically()
    {
        var marker = NewMarker();
        // Prefix a fixed letter so titles sort predictably regardless of the random marker.
        await CreateAsync($"Zeta {marker}", $"body {marker}");
        await CreateAsync($"Alpha {marker}", $"body {marker}");
        await CreateAsync($"Mike {marker}", $"body {marker}");

        var res = await _client.GetAsync($"/api/requests?q={marker}&sort=title:asc");
        res.EnsureSuccessStatusCode();

        var items = await res.Content.ReadFromJsonAsync<List<RequestDto>>();
        var titles = items!.Select(r => r.Title).ToList();
        Assert.Equal(new[] { $"Alpha {marker}", $"Mike {marker}", $"Zeta {marker}" }, titles);
    }

    [Fact]
    public async Task GetRequests_InvalidStatus_Returns400()
    {
        var res = await _client.GetAsync("/api/requests?status=Bogus");
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
    }

    [Fact]
    public async Task GetRequests_InvalidPageSize_Returns400()
    {
        var res = await _client.GetAsync("/api/requests?pageSize=0");
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
    }

    [Fact]
    public async Task GetRequests_InvalidSort_Returns400()
    {
        var res = await _client.GetAsync("/api/requests?sort=title:sideways");
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
    }

    [Fact]
    public async Task GetRequests_FilterByCategory_ReturnsOnlyMatching()
    {
        var marker = NewMarker();
        // Analyzed row gets Category="Billing" (from the stub); the other stays New with a null category.
        var billing = await CreateAsync($"Billing case {marker}", $"body {marker}");
        await AnalyzeAsync(billing.PublicId);
        await CreateAsync($"Uncategorised {marker}", $"body {marker}");

        var res = await _client.GetAsync($"/api/requests?q={marker}&category=Billing");
        res.EnsureSuccessStatusCode();

        Assert.Equal(1, TotalCount(res)); // the null-category row must be excluded
        var items = await res.Content.ReadFromJsonAsync<List<RequestDto>>();
        var only = Assert.Single(items!);
        Assert.Equal(billing.PublicId, only.PublicId);
        Assert.Equal("Billing", only.Category);
    }

    [Fact]
    public async Task GetRequests_FilterByPriority_ReturnsOnlyMatching()
    {
        var marker = NewMarker();
        // Analyzed row gets Priority="High" (from the stub); the other stays New with a null priority.
        var high = await CreateAsync($"Urgent {marker}", $"body {marker}");
        await AnalyzeAsync(high.PublicId);
        await CreateAsync($"Not analyzed {marker}", $"body {marker}");

        var res = await _client.GetAsync($"/api/requests?q={marker}&priority=High");
        res.EnsureSuccessStatusCode();

        Assert.Equal(1, TotalCount(res));
        var items = await res.Content.ReadFromJsonAsync<List<RequestDto>>();
        var only = Assert.Single(items!);
        Assert.Equal(high.PublicId, only.PublicId);
        Assert.Equal("High", only.Priority);
    }

    [Fact]
    public async Task GetRequests_SortByCreatedAtAsc_OrdersOldestFirst()
    {
        var marker = NewMarker();
        var first = await CreateAsync($"Oldest {marker}", $"body {marker}");
        var second = await CreateAsync($"Middle {marker}", $"body {marker}");
        var third = await CreateAsync($"Newest {marker}", $"body {marker}");

        var res = await _client.GetAsync($"/api/requests?q={marker}&sort=createdAt:asc");
        res.EnsureSuccessStatusCode();

        var items = await res.Content.ReadFromJsonAsync<List<RequestDto>>();
        var ids = items!.Select(r => r.PublicId).ToList();
        // Ascending = oldest first (the reverse of the default newest-first ordering).
        Assert.Equal(new[] { first.PublicId, second.PublicId, third.PublicId }, ids);
    }

    // List item shape including the newly exposed CreatedAtUtc.
    private sealed record RequestDto(
        string PublicId,
        string Title,
        string Content,
        string? Category,
        string? Priority,
        string? Summary,
        string? SuggestedResponse,
        string? FinalResponse,
        string Status,
        DateTime CreatedAtUtc);
}
