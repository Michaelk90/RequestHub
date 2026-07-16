using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using RequestHub.Domain.Abstractions;
using RequestHub.Infrastructure.Persistence;
using Testcontainers.MsSql;
using Xunit; // xUnit v3: IAsyncLifetime lives in the Xunit namespace

namespace RequestHub.Tests.Integration;

/// <summary>
/// Boots the REAL API in-process against a throwaway SQL Server running in Docker.
/// This is an integration test, not a unit test: it exercises routing, validation,
/// EF Core and the database together, exercising the real HTTP surface.
///
/// Requires Docker Desktop to be running.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly MsSqlContainer _sql = new MsSqlBuilder().Build();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Never seed sample data in tests — it would make row-count asserts non-deterministic.
        // The app only seeds when Seed:Enabled is true (default), so force it off here.
        builder.UseSetting("Seed:Enabled", "false");

        builder.ConfigureServices(services =>
        {
            // Replace the app's DbContext registration with one pointing at the container.
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.AddDbContext<AppDbContext>(o => o.UseSqlServer(_sql.GetConnectionString()));

            // Replace the real Anthropic analyzer with a stub so analyze-endpoint logic
            // is testable without a live API key or network call.
            services.RemoveAll<IRequestAnalyzer>();
            services.AddSingleton<IRequestAnalyzer, StubRequestAnalyzer>();
        });
    }

    public async ValueTask InitializeAsync()
    {
        await _sql.StartAsync(); // pull image (first run) + start container

        // Create the schema. Program.cs also calls EnsureCreated in Development, but the
        // test host swaps the connection string, so we build the schema here explicitly.
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.EnsureCreatedAsync();
    }

    public override async ValueTask DisposeAsync()
    {
        await _sql.DisposeAsync();
        await base.DisposeAsync();
    }
}
