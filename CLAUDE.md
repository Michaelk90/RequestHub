# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## What this is

A compilable starter for a .NET 10 + React 19 stack. Two independent halves under `backend/` and `frontend/`, connected only over HTTP. One feature — **Products** (create + list) — is implemented end-to-end through every layer as the pattern to copy when adding features.

## Commands

### Backend (from `backend/`)

```bash
dotnet run --project src/RequestHub.Api   # API on http://localhost:5100, Scalar docs at /scalar/v1
dotnet test                               # all integration tests — REQUIRES Docker Desktop running
dotnet test --filter "FullyQualifiedName~ProductApiTests.CreateProduct_WithEmptyName_Returns400"  # single test
dotnet build                              # build the whole solution (RequestHub.slnx)
```

### Frontend (from `frontend/`)

```bash
pnpm install        # or npm install
pnpm dev            # Vite dev server on http://localhost:5173 (proxies /api → :5100)
pnpm build          # tsc typecheck THEN vite build
pnpm typecheck      # tsc --noEmit only
pnpm lint           # eslint src
```

Start the backend before the frontend — the form POSTs against the real API through Vite's `/api` proxy.

## Backend architecture

Clean Architecture in three projects; dependencies point **inward** and this must be preserved:

- **`RequestHub.Domain`** — references nothing. Entities and `EntityBase`. Business rules never depend on EF or the web.
- **`RequestHub.Infrastructure`** — references Domain. `AppDbContext`, EF entity configurations. Owns all data access.
- **`RequestHub.Api`** — references Infrastructure. FastEndpoints host, `Program.cs`, feature slices.

**Vertical slices**: each feature folder (`Features/Products/CreateProduct/`) holds the request, validator, response record, and endpoint together in one file, because they change together. Copy `CreateProduct` / `GetProducts` when adding endpoints.

Key conventions to follow when extending:

- **Two-layer validation must stay in sync**: `MaximumLength` in the FastEndpoints `Validator<T>` must match `HasMaxLength` in the EF `IEntityTypeConfiguration`. When you change a column length, change both.
- **`EntityBase` identity model**: `Id` (long) is the internal surrogate key and **never crosses the API boundary**. `PublicId` (e.g. `prod_...`, generated with `Guid.CreateVersion7()`) is the only id in routes and response bodies. `GlobalId` is the sync/UUIDv7 identity. Don't leak `Id`.
- **Soft delete**: `ProductConfiguration` sets `HasQueryFilter(p => !p.IsDeleted)`, so deleted rows vanish from every query automatically. Never hard-delete; set `IsDeleted`.
- **No mapper library**: endpoints project straight into response records with inline LINQ `.Select(...)`. Don't add AutoMapper.
- **FluentValidation is bundled inside FastEndpoints** — there is no separate `FluentValidation` package reference. If FastEndpoints is ever removed, add it explicitly.
- **All routes are under `/api`** (global prefix set in `Program.cs`). Endpoints declare paths like `Post("/products")`.
- New entity checklist: add entity in Domain → add `IEntityTypeConfiguration` in Infrastructure (auto-discovered via `ApplyConfigurationsFromAssembly`) → add `DbSet` to `AppDbContext` → add feature slice(s) in Api.

**Schema management**: in Development, `Program.cs` calls `EnsureCreated()` on boot — no migration step. For real schema evolution, switch to `dotnet ef migrations add` / `dotnet ef database update` and remove the `EnsureCreated` block. Edit the connection string in `appsettings.Development.json`.

**Framework-wide settings** live in `backend/Directory.Build.props` (net10.0, nullable, implicit usings) — shared by every project so versions can't drift. Don't set `TargetFramework` per-csproj.

## Backend tests

Integration tests only, in `RequestHub.Tests.Integration` (xUnit v3). `ApiFactory` boots the real API in-process via `WebApplicationFactory<Program>` against a throwaway SQL Server started by Testcontainers — so **Docker Desktop must be running** for `dotnet test`. Tests exercise routing + validation + EF + DB together over real HTTP. `Program.cs` exposes `public partial class Program` specifically so the factory can reference it.

## Frontend architecture

Vite 6 · React 19 · TS 5.8 · Tailwind v4 · React Hook Form + Zod · TanStack Query · i18next.

- **Zod is the single source of truth**: one `z.object(...)` schema drives both runtime validation and the TS type via `z.infer`. See `features/products/ProductForm.tsx`.
- **Server state lives in TanStack Query, never `useState`**: `useQuery` for reads, `useMutation` + `invalidateQueries` for writes. There is one `QueryClient` in `main.tsx`.
- **Bilingual EN/ES via i18next**: never hardcode UI strings — use `t('...')`. Translations are static JSON in `public/locales/{en,es}/common.json`, loaded on demand by http-backend. `lib/i18n.ts` configures it.
- **Tailwind v4 is a Vite plugin** — there is no `tailwind.config` or `postcss.config` file unless you add customization.
- **`tsc` not `tsc -b`**: deliberately a single flat `tsconfig.json` with no project references, to avoid the TS6305 composite-build flake. Don't convert it to composite.
- CORS is sidestepped in dev by the Vite `/api` proxy; the browser only ever talks to `:5173`.

## Renaming

Everything is prefixed `RequestHub` (backend) / `requesthub-web` (frontend). To rename: find-and-replace `RequestHub` → `YourName` across `backend/` (folders, `.csproj`, `.slnx`, namespaces), then change `"name"` in `frontend/package.json`.

## Intentionally omitted (add when needed)

Multi-tenancy + RLS, auth/JWT (endpoints currently `AllowAnonymous()` — replace with `Roles(...)` when auth is wired), OpenTelemetry, Redis/HybridCache, Polly, Sentry, Aspire, and a shared UI component library. The folder structure is ready for them.

## Estado del proyecto — v1 entregada, v2 en curso (freeze levantado 2026-07-17)
- **v1 (entregada):** crear/listar/ver Requests, análisis IA, editar/guardar respuesta
  final, manejo de errores, seed, README, demo. Issues #1–#12, todos cerrados.
- **v2 (en curso, por decisión del dueño):** llevar RequestHub al dashboard SaaS completo
  con features REALES — restyle profesional (ver `RequestHub_Professional_UI_Package`),
  KPIs, tabla con búsqueda/filtros/paginación, Categories, Auth/usuarios/roles, Analytics
  con tendencias, Reports, Notifications, Attachments, Settings. El congelamiento de v1 fue
  **levantado explícitamente**.
- **Flujo (torre de control):** Central crea y prioriza issues; dos carriles paralelos que
  NO colisionan — **trabajador 1 = frontend** (`frontend/`), **trabajador 2 = backend**
  (`backend/`); Central coordina, revisa e integra, y también implementa. Cada tarea: un
  issue, `git pull --rebase` antes de push, commit convencional (feat:/fix:/chore:/test:)
  SIN atribución IA, cerrar issue + mover tarjeta a Done.
- **Disciplina que se mantiene:** una tarea a la vez por carril; cambio mínimo que funcione
  > refactor bonito; **nada de UI falsa** (el nav crece cuando el módulo existe de verdad);
  GitHub personal Michaelk90.
- Renames y cambios de stack siguen requiriendo acuerdo explícito.
