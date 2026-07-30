# Testing — Coverage & Gaps

> What is tested today and where the holes are. Evidence in
> `backend/tests/RequestHub.Tests.Integration/`.

## What exists (AS-IS)

- **Integration tests only**, xUnit v3, in `RequestHub.Tests.Integration` (34 tests, green).
- They boot the real API in-process via `WebApplicationFactory<Program>` against a throwaway
  SQL Server started by **Testcontainers** — so routing + validation + EF + DB are exercised
  together over real HTTP. Requires Docker Desktop.
- One shared container for the whole assembly via `[Collection("Api")]` (`ApiCollection.cs`) —
  avoids the resource contention that per-class containers caused.
- `ApiFactory.cs` swaps `IRequestAnalyzer` → `StubRequestAnalyzer` and forces `Seed:Enabled=false`
  so tests are deterministic and make no network calls.
- Coverage by area: Products (create/list), Requests (create/list/get/404/validation),
  Analyze (200 happy via stub, 502 on stub failure, 404), SaveResponse (200/400/404),
  Query (search/filter/sort/pagination + `X-Total-Count`), Categories (CRUD + 404s),
  ProblemDetails shape on a 400.

## Gaps

| # | Severity | Gap | Note / recommendation |
|---|----------|-----|-----------------------|
| Q1 | 🟡 | **AI real-network path never exercised** | `StubRequestAnalyzer` replaces the provider; the happy path against the real Anthropic API is a manual step (needs a key). Acceptable, but document it as a manual pre-release check. Consider a contract test for `AnthropicRequestAnalyzer`'s JSON parsing/fence-stripping using a fake `HttpMessageHandler` (no network). |
| Q2 | 🟡 | **`GlobalExceptionHandler` 500 path not covered** | No test forces an unhandled exception, so the "no-leak generic 500" guarantee is verified by reasoning only. Add a test-only endpoint that throws, registered ONLY in the test host, and assert the 500 body carries no exception detail. |
| Q3 | 🟢 | **No frontend tests** | No unit/component/e2e tests in `frontend/`. For a portfolio this is acceptable; if added, prefer a couple of component tests for the Zod form + a smoke e2e (Playwright) rather than heavy coverage. Adding Playwright is a dependency decision — get sign-off first. |
| Q4 | 🟢 | **No auth tests (no auth yet)** | Deferred with issue #17. When auth lands, add authorized/unauthorized cases per endpoint. |
| Q5 | 🟢 | **Concurrency / RowVersion not tested** | `RowVersion` is mapped but there is no optimistic-concurrency conflict test. Low priority until concurrent editing is a real scenario. |

## Principle

The project deliberately favors **integration-first** testing (real HTTP + real DB) over unit
mocks — this catches routing/validation/EF wiring bugs that unit tests miss. Keep that bias;
add unit/contract tests only for pure logic that is awkward to reach over HTTP (e.g. the
analyzer's JSON parsing, Q1).
