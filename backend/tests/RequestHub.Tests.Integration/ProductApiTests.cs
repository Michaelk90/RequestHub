using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace RequestHub.Tests.Integration;

/// <summary>
/// IClassFixture shares one ApiFactory (one container) across the tests in this class.
/// xUnit awaits the fixture's IAsyncLifetime before the first test runs.
/// </summary>
public sealed class ProductApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task CreateProduct_WithValidPayload_Returns201AndPublicId()
    {
        var res = await _client.PostAsJsonAsync(
            "/api/products",
            new { Name = "Test Widget", Sku = "WID-001", Price = 9.99m });

        Assert.Equal(HttpStatusCode.Created, res.StatusCode);

        var body = await res.Content.ReadFromJsonAsync<CreateProductResponseDto>();
        Assert.NotNull(body);
        Assert.StartsWith("prod_", body!.PublicId);
        Assert.Equal("Test Widget", body.Name);
    }

    [Fact]
    public async Task CreateProduct_WithEmptyName_Returns400()
    {
        // The FluentValidation rule (NotEmpty) rejects this before HandleAsync runs.
        var res = await _client.PostAsJsonAsync(
            "/api/products",
            new { Name = "", Sku = "WID-002", Price = 1m });

        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
    }

    [Fact]
    public async Task GetProducts_AfterCreate_IncludesTheNewProduct()
    {
        await _client.PostAsJsonAsync(
            "/api/products",
            new { Name = "Listable", Sku = "LIST-001", Price = 5m });

        var items = await _client.GetFromJsonAsync<IReadOnlyList<CreateProductResponseDto>>("/api/products");

        Assert.NotNull(items);
        Assert.Contains(items!, p => p.Sku == "LIST-001");
    }

    // Local DTO for deserialization. camelCase JSON (ASP.NET default) maps to these
    // PascalCase properties automatically because System.Text.Json is case-insensitive on read.
    private sealed record CreateProductResponseDto(string PublicId, string Name, string Sku, decimal Price);
}
