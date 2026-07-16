using FastEndpoints;
using Microsoft.EntityFrameworkCore;
using RequestHub.Domain.Abstractions;
using RequestHub.Infrastructure.Ai;
using RequestHub.Infrastructure.Persistence;
using Scalar.AspNetCore;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// --- Logging -------------------------------------------------------------
// Serilog reads its sinks from configuration. You can also wire OpenTelemetry here;
// omitted in the starter to keep the moving parts down.
builder.Host.UseSerilog((ctx, cfg) =>
    cfg.ReadFrom.Configuration(ctx.Configuration).WriteTo.Console());

// --- Data ----------------------------------------------------------------
builder.Services.AddDbContext<AppDbContext>(o =>
    o.UseSqlServer(builder.Configuration.GetConnectionString("AppDb")));

// --- AI analysis ---------------------------------------------------------
// Typed HttpClient for Anthropic's Messages API. The API key is read from
// configuration (set it with: dotnet user-secrets set "Anthropic:ApiKey" "sk-ant-...")
// and is NEVER committed to the repo.
builder.Services.AddHttpClient<IRequestAnalyzer, AnthropicRequestAnalyzer>((sp, http) =>
{
    var cfg = sp.GetRequiredService<IConfiguration>();
    http.BaseAddress = new Uri(cfg["Anthropic:BaseUrl"] ?? "https://api.anthropic.com");
    http.DefaultRequestHeaders.Add("x-api-key", cfg["Anthropic:ApiKey"] ?? string.Empty);
    http.DefaultRequestHeaders.Add("anthropic-version", "2023-06-01");
    http.Timeout = TimeSpan.FromSeconds(100);
});

// --- API -----------------------------------------------------------------
builder.Services
    .AddFastEndpoints()   // scans this assembly for Endpoint<> classes
    .AddOpenApi();        // the OpenAPI doc Scalar will render

var app = builder.Build();

app.UseSerilogRequestLogging();

// Every route is served under /api (a single global prefix for the whole API).
app.UseFastEndpoints(c => c.Endpoints.RoutePrefix = "api");

if (app.Environment.IsDevelopment())
{
    // Starter convenience: create the schema on boot so the app runs without a
    // migration step. For real schema evolution use `dotnet ef migrations add`
    // + `dotnet ef database update` and delete these three lines.
    using (var scope = app.Services.CreateScope())
    {
        scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.EnsureCreated();
    }

    app.MapOpenApi();               // raw doc at /openapi/v1.json
    app.MapScalarApiReference();    // UI at /scalar/v1
}

app.Run();

// Exposed so the integration test's WebApplicationFactory<Program> can boot the app.
public partial class Program;
