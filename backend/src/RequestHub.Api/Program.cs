using FastEndpoints;
using Microsoft.EntityFrameworkCore;
using RequestHub.Api.Errors;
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

// --- Errors --------------------------------------------------------------
// RFC 7807 ProblemDetails everywhere. AddProblemDetails() wires up the
// IProblemDetailsService used by the global handler below; the handler turns any
// UNHANDLED exception into a generic 500 without leaking internals (see #6).
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

// --- API -----------------------------------------------------------------
builder.Services
    .AddFastEndpoints()   // scans this assembly for Endpoint<> classes
    .AddOpenApi();        // the OpenAPI doc Scalar will render

var app = builder.Build();

// Must be early so it wraps everything downstream (FastEndpoints included) and no
// default developer error page can run in its place.
app.UseExceptionHandler();

app.UseSerilogRequestLogging();

// Every route is served under /api (a single global prefix for the whole API).
// Errors.UseProblemDetails() makes FastEndpoints emit validation (400) failures as
// RFC 7807 application/problem+json instead of its custom ErrorResponse shape.
app.UseFastEndpoints(c =>
{
    c.Endpoints.RoutePrefix = "api";
    c.Errors.UseProblemDetails();
});

if (app.Environment.IsDevelopment())
{
    // Starter convenience: create the schema on boot so the app runs without a
    // migration step. For real schema evolution use `dotnet ef migrations add`
    // + `dotnet ef database update` and delete these three lines.
    using (var scope = app.Services.CreateScope())
    {
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Database.EnsureCreated();

        // Dev-only sample data (idempotent) so the UI/demo has realistic Requests to show.
        // Gated by Seed:Enabled (default true) so the integration tests can turn it off and
        // keep their row counts deterministic — see ApiFactory.
        if (app.Configuration.GetValue("Seed:Enabled", true))
        {
            await db.SeedAsync();
        }
    }

    app.MapOpenApi();               // raw doc at /openapi/v1.json
    app.MapScalarApiReference();    // UI at /scalar/v1
}

app.Run();

// Exposed so the integration test's WebApplicationFactory<Program> can boot the app.
public partial class Program;
