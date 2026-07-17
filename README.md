# RequestHub

A small support-request triage app. You submit a support **Request**, let Claude analyze it
(summary · category · priority · suggested response), then edit and save the final reply that
goes back to the user. Built as a portfolio piece on a modern .NET + React stack.

```
RequestHub/
├─ backend/    .NET 10 · FastEndpoints 8 · EF Core 10 · xUnit v3 (Clean + Vertical Slice)
└─ frontend/   Vite 6 · React 19 · TypeScript 5.8 · Tailwind v4 · RHF + Zod · TanStack Query · i18next
```

The two halves are independent and talk only over HTTP.

---

## The flow

Every request moves through three states:

```
New ──(POST /analyze)──▶ Analyzed ──(PUT /response)──▶ Responded
```

- **New** — just submitted. Only `Title` and `Content` are set; the AI fields are still empty.
- **Analyzed** — AI analysis has filled in `Summary`, `Category`, `Priority`, and a
  `SuggestedResponse`. No human reply yet.
- **Responded** — an agent has edited and saved the `FinalResponse`. The AI fields are kept as-is.

The internal numeric `Id` never leaves the backend — every route and response uses the public
id (`req_…`) instead.

---

## API

All routes are served under the global `/api` prefix.

| Method | Route | What it does |
|--------|-------|--------------|
| `POST` | `/api/requests` | Create a request from `title` + `content` (starts as **New**). |
| `GET`  | `/api/requests` | List all requests, newest first. |
| `GET`  | `/api/requests/{publicId}` | Get one request by its public id (404 if unknown). |
| `POST` | `/api/requests/{publicId}/analyze` | Run AI analysis and move it to **Analyzed**. |
| `PUT`  | `/api/requests/{publicId}/response` | Save the final reply and move it to **Responded**. |

Errors come back as RFC 7807 `application/problem+json`: validation failures are `400`, unknown
ids are `404`, and any unhandled exception becomes a generic `500` without leaking internals.

---

## AI analysis

Analysis calls Anthropic's Messages API through a typed `HttpClient` (no SDK). The API key is
read from configuration and is **never** stored in the repo — set it with user-secrets:

```bash
cd backend/src/RequestHub.Api
dotnet user-secrets set "Anthropic:ApiKey" "sk-ant-..."
```

Optional overrides via the same mechanism: `Anthropic:Model` (defaults to `claude-opus-4-8`)
and `Anthropic:BaseUrl`.

**No key configured?** The app still runs. `POST /analyze` degrades gracefully: the analyzer
returns nothing, the request is left untouched in its current state, and the endpoint responds
with a controlled `502` ("AI analysis is temporarily unavailable") instead of crashing.

---

## Prerequisites

| For | You need |
|-----|----------|
| Backend | .NET 10 SDK · a local SQL Server (any edition/Express) |
| Backend tests | Docker Desktop running (Testcontainers spins up a throwaway SQL Server) |
| Frontend | Node 20+ and `pnpm` (or npm) |

---

## Run the backend

```bash
cd backend
dotnet restore
dotnet run --project src/RequestHub.Api
```

- API base: <http://localhost:5100/api/requests>
- API docs (Scalar): <http://localhost:5100/scalar/v1>

On first boot in Development it calls `EnsureCreated()` to build the schema — no migration step
needed to try it. Edit the connection string in
`backend/src/RequestHub.Api/appsettings.Development.json` to point at your SQL Server.

### Sample data

In Development the app seeds three example requests on boot — one in each state (**New**,
**Analyzed**, **Responded**) — so the UI and a demo have realistic data immediately. The seed is
idempotent: it only runs when the table is empty, so restarting never duplicates rows.

### Run the backend tests

```bash
cd backend
dotnet test                # requires Docker Desktop running
```

Integration tests boot the real API in-process against a throwaway SQL Server started by
Testcontainers, so **Docker Desktop must be running**. The AI analyzer is swapped for a stub in
tests, so no network call or API key is needed.

---

## Run the frontend

```bash
cd frontend
pnpm install               # or: npm install
pnpm dev                   # or: npm run dev
```

- App: <http://localhost:5173>

Vite proxies `/api` → `http://localhost:5100`, so **start the backend first**. From the UI you can
create a request, open it, trigger AI analysis, then edit and save the final response. The
top-right button toggles EN/ES.

---

## Why it's built this way (in short)

- **Clean Architecture split** (`Domain` → `Infrastructure` → `Api`): dependencies point inward.
  The `Domain` project references nothing, so business rules never depend on EF or the web.
  The AI provider sits behind the `IRequestAnalyzer` abstraction in `Domain`, with the Anthropic
  implementation in `Infrastructure`.
- **Vertical Slice per feature**: request + validator + response + endpoint live in one folder
  (e.g. `Features/Requests/CreateRequest/`) because they change together.
- **FluentValidation is bundled in FastEndpoints** — there is no separate package. If you drop
  FastEndpoints, add `FluentValidation` explicitly.
- **`EntityBase`** carries the identity/audit/soft-delete columns. `PublicId` (not the internal
  `Id`) is the only id that ever crosses the API boundary. Deletes are soft (a query filter hides
  soft-deleted rows automatically).
- **No mapper library**: endpoints project straight into response records with LINQ.
- **Zod is the single source of truth** on the frontend — one schema gives you both runtime
  validation and the TypeScript type. Server state lives in TanStack Query, never `useState`.
- **Plain `tsc`, not `tsc -b`**: a single app doesn't need project references, so it sidesteps the
  `TS6305` composite-build flake that a monorepo has to live with.

A second feature — **Products** (create + list) — is kept as a bare end-to-end example of the same
layering, in case you want the minimal pattern without the AI pieces.

## Renaming the project

Everything is prefixed `RequestHub` (backend) / `requesthub-web` (frontend). To rename:

1. Find-and-replace `RequestHub` → `YourName` across `backend/` (folder names, `.csproj`, `.slnx`, namespaces).
2. Change `"name"` in `frontend/package.json`.

## What was intentionally left out (add when you need it)

Multi-tenancy (`MerchantId` + RLS), authentication/JWT (endpoints are `AllowAnonymous()` for now),
OpenTelemetry, Redis/HybridCache, Polly resilience, Sentry, Aspire orchestration, and a shared UI
component library. The folder structure is ready for them when you need them.
