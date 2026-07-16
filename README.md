# RequestHub

A minimal, compilable starter for a modern .NET + React stack so you can begin a new
project without wiring it from scratch. Two independent halves:

```
RequestHub/
├─ backend/    .NET 10 · FastEndpoints 8 · EF Core 10 · xUnit v3 (Clean + Vertical Slice)
└─ frontend/   Vite 6 · React 19 · TypeScript 5.8 · Tailwind v4 · RHF + Zod · TanStack Query · i18next
```

It ships one working feature end-to-end — **Products** (create + list) — so every layer has
a real example to copy: entity → EF config → validator → endpoint → test on the backend, and
schema → form → mutation → query on the frontend.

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

- API: <http://localhost:5100/api/products>
- API docs (Scalar): <http://localhost:5100/scalar/v1>

On first boot in Development it calls `EnsureCreated()` to build the schema — no migration step
needed to try it. Edit the connection string in
`backend/src/RequestHub.Api/appsettings.Development.json` to point at your SQL Server.

### Run the backend tests

```bash
cd backend
dotnet test                # requires Docker Desktop running
```

---

## Run the frontend

```bash
cd frontend
pnpm install               # or: npm install
pnpm dev                   # or: npm run dev
```

- App: <http://localhost:5173>

Vite proxies `/api` → `http://localhost:5100`, so **start the backend first** and the form will
create products against the real API. The top-right button toggles EN/ES.

---

## Renaming the project

Everything is prefixed `RequestHub` (backend) / `requesthub-web` (frontend). To rename:

1. Find-and-replace `RequestHub` → `YourName` across `backend/` (folder names, `.csproj`, `.slnx`, namespaces).
2. Change `"name"` in `frontend/package.json`.

---

## Why it's built this way (in short)

- **Clean Architecture split** (`Domain` → `Infrastructure` → `Api`): dependencies point inward.
  The `Domain` project references nothing, so business rules never depend on EF or the web.
- **Vertical Slice per feature**: request + validator + response + endpoint live in one folder
  (`Features/Products/CreateProduct/`) because they change together.
- **FluentValidation is bundled in FastEndpoints** — there is no separate package. If you drop
  FastEndpoints, add `FluentValidation` explicitly.
- **`EntityBase`** carries the identity/audit/soft-delete columns. `PublicId` (not the internal
  `Id`) is the only id that ever crosses the API boundary.
- **No mapper library**: endpoints project straight into response records with LINQ.
- **Zod is the single source of truth** on the frontend — one schema gives you both runtime
  validation and the TypeScript type.
- **Plain `tsc`, not `tsc -b`**: a single app doesn't need project references, so it sidesteps the
  `TS6305` composite-build flake that a monorepo has to live with.

## What was intentionally left out (add when you need it)

Multi-tenancy (`MerchantId` + RLS), authentication/JWT, OpenTelemetry, Redis/HybridCache, Polly
resilience, Sentry, Aspire orchestration, and a shared UI component library. These
would bury a starter — the folder structure is ready for them when you need them.
