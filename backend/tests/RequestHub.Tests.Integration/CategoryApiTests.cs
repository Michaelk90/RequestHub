using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace RequestHub.Tests.Integration;

/// <summary>
/// Exercises the Categories CRUD endpoints (#16). One shared container via [Collection("Api")].
/// </summary>
[Collection("Api")]
public sealed class CategoryApiTests(ApiFactory factory)
{
    private readonly HttpClient _client = factory.CreateClient();

    private sealed record CategoryDto(string PublicId, string Name);

    [Fact]
    public async Task CreateCategory_WithValidName_Returns201AndPublicId()
    {
        var res = await _client.PostAsJsonAsync("/api/categories", new { Name = "Billing" });

        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        var body = await res.Content.ReadFromJsonAsync<CategoryDto>();
        Assert.NotNull(body);
        Assert.StartsWith("cat_", body!.PublicId);
        Assert.Equal("Billing", body.Name);
    }

    [Fact]
    public async Task CreateCategory_WithEmptyName_Returns400()
    {
        var res = await _client.PostAsJsonAsync("/api/categories", new { Name = "" });

        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
    }

    [Fact]
    public async Task GetCategories_AfterCreate_IncludesIt()
    {
        await _client.PostAsJsonAsync("/api/categories", new { Name = "Listable-Cat" });

        var items = await _client.GetFromJsonAsync<IReadOnlyList<CategoryDto>>("/api/categories");

        Assert.NotNull(items);
        Assert.Contains(items!, c => c.Name == "Listable-Cat");
    }

    [Fact]
    public async Task UpdateCategory_ChangesName()
    {
        var create = await _client.PostAsJsonAsync("/api/categories", new { Name = "OldName" });
        var created = await create.Content.ReadFromJsonAsync<CategoryDto>();

        var res = await _client.PutAsJsonAsync(
            $"/api/categories/{created!.PublicId}", new { Name = "NewName" });

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var updated = await res.Content.ReadFromJsonAsync<CategoryDto>();
        Assert.Equal("NewName", updated!.Name);
    }

    [Fact]
    public async Task UpdateCategory_Unknown_Returns404()
    {
        var res = await _client.PutAsJsonAsync("/api/categories/cat_missing", new { Name = "X" });

        Assert.Equal(HttpStatusCode.NotFound, res.StatusCode);
    }

    [Fact]
    public async Task DeleteCategory_RemovesFromList()
    {
        var create = await _client.PostAsJsonAsync("/api/categories", new { Name = "ToDelete" });
        var created = await create.Content.ReadFromJsonAsync<CategoryDto>();

        var del = await _client.DeleteAsync($"/api/categories/{created!.PublicId}");
        Assert.Equal(HttpStatusCode.NoContent, del.StatusCode);

        var items = await _client.GetFromJsonAsync<IReadOnlyList<CategoryDto>>("/api/categories");
        Assert.DoesNotContain(items!, c => c.PublicId == created.PublicId);
    }

    [Fact]
    public async Task DeleteCategory_Unknown_Returns404()
    {
        var res = await _client.DeleteAsync("/api/categories/cat_missing");

        Assert.Equal(HttpStatusCode.NotFound, res.StatusCode);
    }
}
