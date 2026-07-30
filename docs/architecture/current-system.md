# Current System (AS-IS)

> Evidence-based snapshot of RequestHub as it exists on `main`. Reconstructed from the
> source, not from intent. Paths are repo-relative.

## What it is

A support-request triage app: submit a **Request**, let Claude analyze it (summary ·
category · priority · suggested response), then edit and save the final reply. Each request
moves `New → Analyzed → Responded`. Built as a portfolio piece.

## Stack

| Half | Tech | Evidence |
|------|------|----------|
| Backend | .NET 10 · FastEndpoints 8 · EF Core 10 · SQL Server · Serilog | `backend/Directory.Build.props`, `backend/src/RequestHub.Api/Program.cs` |
| Frontend | Vite 6 · React 19 · TS 5.8 · Tailwind v4 · RHF + Zod · TanStack Query · i18next | `frontend/package.json` |
| Tests | xUnit v3 · Testcontainers (SQL Server) · WebApplicationFactory | `backend/tests/RequestHub.Tests.Integration/` |

The two halves are independent and talk only over HTTP (the Vite dev server proxies
`/api` → `:5100`).

## Architecture — Clean Architecture, dependencies point inward

```
RequestHub.Domain  ──referenced by──▶  RequestHub.Infrastructure  ──referenced by──▶  RequestHub.Api
   (no deps)                              (EF Core, AppDbContext)                        (FastEndpoints host)
```

- **`RequestHub.Domain`** references nothing. Entities + `EntityBase` + the `IRequestAnalyzer`
  abstraction. Business rules never depend on EF or the web.
- **`RequestHub.Infrastructure`** references Domain. `AppDbContext`, EF configurations, the
  Anthropic analyzer, the DB seeder.
- **`RequestHub.Api`** references Infrastructure. `Program.cs`, feature slices, the global
  exception handler.

The framework version is set once in `backend/Directory.Build.props` (`net10.0`, nullable,
implicit usings) so the projects can't drift.

## Entry points

- Backend host: `backend/src/RequestHub.Api/Program.cs` (API on `http://localhost:5100`,
  Scalar docs at `/scalar/v1` in Development). Exposes `public partial class Program` so the
  integration-test factory can boot it.
- Frontend root: `frontend/src/main.tsx` (one `QueryClient`, i18n side-effect import, mounts
  `App`).

## Folder conventions

- **Vertical slices**: each feature folder holds request + validator + response + endpoint in
  one file, e.g. `backend/src/RequestHub.Api/Features/Requests/CreateRequest/`. Copy an
  existing slice when adding endpoints.
- **New entity checklist**: entity in Domain → `IEntityTypeConfiguration` in Infrastructure
  (auto-discovered via `ApplyConfigurationsFromAssembly` in `AppDbContext`) → `DbSet` on
  `AppDbContext` → feature slice(s) in Api.

## Cross-cutting conventions (enforced, keep them)

- **Identity model**: `EntityBase.Id` (long) is internal and NEVER crosses the API; `PublicId`
  (`req_…` / `cat_…` / `prod_…`) is the only id in routes and bodies; `GlobalId` is the sync
  UUIDv7. See `backend/src/RequestHub.Domain/Common/EntityBase.cs`.
- **Soft delete**: global query filter in
  `backend/src/RequestHub.Infrastructure/Persistence/Configurations/EntityBaseConfiguration.cs:39`
  hides `IsDeleted` rows from every query. Never hard-delete.
- **Two-layer validation in sync**: FastEndpoints `MaximumLength` must match EF `HasMaxLength`
  (e.g. Title 200 in `CreateRequest` ↔ `RequestConfiguration`).
- **No mapper library**: endpoints project straight into response records with LINQ `.Select`.
- **All routes under `/api`** (global prefix in `Program.cs`).

## Configuration

- `backend/src/RequestHub.Api/appsettings.json`: Serilog levels + `Anthropic:BaseUrl`/`Model`.
  The Anthropic **API key is never here** — it is read from user-secrets (`appsettings.json:11`).
- `appsettings.Development.json`: connection string + `Seed:Enabled` flag.

## Schema management (⚠️ see security-review / improvement-backlog)

In Development `Program.cs:64-76` calls `EnsureCreated()` on boot — **no migrations**, and
there is **no `Migrations/` folder**. This was fine as a starter but is now a risk because v2
is evolving the schema (see `improvement-backlog.md` T1).

## Feature inventory (current)

- **Requests**: create, list (with search/filter/sort/pagination), get by id, analyze (AI),
  save final response.
- **Categories**: full CRUD (entity + optional FK on Request).
- **Products**: create + list — retained only as a reference example; not rendered in the UI.
