# Security Review

> Evidence-based posture of RequestHub today. Severities reflect the current state of a
> **portfolio app** (not yet a multi-user production system).

## Good (keep — do not weaken)

| Area | Evidence | Why it's good |
|------|----------|---------------|
| No error leakage | `backend/src/RequestHub.Api/Errors/GlobalExceptionHandler.cs:43-58` | Unhandled exceptions → generic RFC 7807 500 + `traceId`; the full exception is logged server-side only, **even in Development**. No stack/message/connection string ever reaches the client. |
| Controlled dependency failure | `AnalyzeRequestEndpoint.cs` + `AnthropicRequestAnalyzer.cs` | AI outage → logged + controlled 502; app stays up, data untouched. |
| Secrets never in repo | `appsettings.json:11` | Anthropic key read from user-secrets/`IConfiguration`, never committed (not even a placeholder). |
| Parameterised data access | `GetRequestsEndpoint.cs:88-124` | All filters/search are LINQ (`Contains`/`==`) → EF parameterises. **No string-concatenated SQL** anywhere → no SQL injection surface. |
| Internal id never exposed | DTOs in every slice | `EntityBase.Id` never appears in a response; only `PublicId` (opaque) crosses the boundary. |
| Soft delete | `EntityBaseConfiguration.cs:39` | Deleted rows vanish from every query via global filter; no accidental hard-delete. |
| Input validation (2 layers) | FastEndpoints `Validator<T>` + EF `HasMaxLength` | e.g. Title 200 enforced in both places; query params validated → RFC 7807 400. |

## Gaps

| # | Severity | Finding | Evidence | Recommendation |
|---|----------|---------|----------|----------------|
| S1 | 🔴 High (for any real deployment) | **No authentication/authorization** — every endpoint is `AllowAnonymous()` | e.g. `CreateRequestEndpoint.cs:38`, `GetRequestsEndpoint.cs:83`, all Categories endpoints | Intentional for the starter/demo. Wire auth before any real use — tracked as issue #17 (`Roles(...)` replacing `AllowAnonymous()`). Do NOT build features that depend on staying anonymous. |
| S2 | 🟡 Medium | **Unbounded `Content`** — only `NotEmpty`, column is `nvarchar(max)` | `CreateRequestValidator` / `RequestConfiguration` | Add a sane `MaximumLength` (and matching `HasMaxLength`) to cap payload size. |
| S3 | 🟢 Low (future) | `X-Total-Count` not in `Access-Control-Expose-Headers` | no CORS configured; dev uses same-origin Vite proxy | Harmless today. When hosting cross-origin (with auth), expose the header and configure CORS explicitly. |
| S4 | 🟢 Low | No rate limiting / request-size limits on the AI endpoint | `AnalyzeRequestEndpoint.cs` | Once auth + real hosting exist, add rate limiting so `/analyze` can't be abused to burn tokens. |

## Notes

- The `AllowAnonymous()` decision is **explicitly a placeholder**; it is not a "security-off
  forever" stance. The folder structure and endpoint shape are ready for `Roles(...)`.
- There is no auth token handling, session, or PII storage today, so the classic auth
  vulnerabilities (broken auth, JWT misconfig) are simply **out of scope until #17** — at which
  point this document should be revisited with the auth design.
