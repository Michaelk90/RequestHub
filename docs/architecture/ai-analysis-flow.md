# AI Analysis Flow

> How AI triage is wired. The design goal: keep the provider behind an abstraction and make a
> provider failure degrade gracefully, never crash the app.

## Pieces

| Piece | File | Role |
|-------|------|------|
| Abstraction | `backend/src/RequestHub.Domain/Abstractions/IRequestAnalyzer.cs` | `Task<RequestAnalysis?> AnalyzeAsync(title, content, ct)` — returns null on failure, never throws |
| DTO | `backend/src/RequestHub.Domain/Abstractions/RequestAnalysis.cs` | `record (Summary, Category, Priority, SuggestedResponse)` |
| Implementation | `backend/src/RequestHub.Infrastructure/Ai/AnthropicRequestAnalyzer.cs` | Typed `HttpClient` → Anthropic Messages API (**no SDK**) |
| Registration | `backend/src/RequestHub.Api/Program.cs:26-33` | `AddHttpClient<IRequestAnalyzer, AnthropicRequestAnalyzer>` |
| Endpoint | `backend/src/RequestHub.Api/Features/Requests/AnalyzeRequest/AnalyzeRequestEndpoint.cs` | Orchestrates load → analyze → save |
| Test double | `backend/tests/RequestHub.Tests.Integration/StubRequestAnalyzer.cs` | Deterministic stub (no network in tests) |

The abstraction lives in **Domain**; the Anthropic HTTP details live in **Infrastructure** —
so the provider can be swapped or stubbed without touching business code.

## Configuration

- `POST /v1/messages` with headers `x-api-key` + `anthropic-version: 2023-06-01`.
- `Anthropic:BaseUrl` and `Anthropic:Model` (default `claude-opus-4-8`) in
  `backend/src/RequestHub.Api/appsettings.json`.
- **API key**: `Anthropic:ApiKey`, read from `IConfiguration`, set via
  `dotnet user-secrets set "Anthropic:ApiKey" "sk-ant-..."`. **Never** stored in the repo
  (`appsettings.json:11` documents this).

## Flow

```mermaid
flowchart TD
    A[POST /api/requests/{id}/analyze] --> B{Request exists?}
    B -- no --> N[404]
    B -- yes --> C[IRequestAnalyzer.AnalyzeAsync]
    C --> D[AnthropicRequestAnalyzer: POST /v1/messages]
    D --> E{HTTP ok & JSON parses?}
    E -- yes --> F[return RequestAnalysis]
    E -- no / exception --> G[log via Serilog, return null]
    F --> H[save Summary/Category/Priority/SuggestedResponse, Status=Analyzed] --> I[200]
    G --> J[endpoint returns controlled 502, Request left unchanged]
```

## Error handling (the key design property)

`AnthropicRequestAnalyzer` catches every failure (HTTP error, invalid/empty JSON, parse
error), logs it with `ILogger`/Serilog **server-side only**, and returns `null`. The endpoint
translates `null` into a controlled **502** ("AI analysis is temporarily unavailable") and
leaves the Request in its previous state. The app never crashes on a provider outage.

Prompt asks Claude for JSON only; the analyzer strips code fences and deserializes with
`PropertyNameCaseInsensitive`. Priority is constrained to Low/Medium/High by the prompt.

## Testing

The real network path is not exercised in CI: `ApiFactory` swaps `IRequestAnalyzer` for
`StubRequestAnalyzer` (title starting with `FAIL` → null to exercise the 502 branch; otherwise
a canned Billing/High result). The happy path against the real API requires a key and is a
manual step. See `testing-gaps.md`.
