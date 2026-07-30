# Improvement Backlog (TO-BE)

> Minimal, evidence-justified improvements. **No stack migrations, microservices, CQRS or
> event sourcing** — none are justified by a real problem in this codebase. The priority is to
> validate, document and simplify RequestHub, not rebuild it.

## Prioritized

| Prio | Item | GAP evidence | Change (minimal) | Tracking |
|------|------|--------------|------------------|----------|
| 🔴 1 | **Migrations instead of `EnsureCreated()`** | `Program.cs:64-76`, no `Migrations/`; #16 added `Category` + `Request.CategoryId` that don't apply to an existing DB | `dotnet ef migrations add Initial` + `Database.Migrate()` on boot; delete the `EnsureCreated` block | issue **#32** (T1) |
| 🟡 2 | **Centralize audit timestamps** | `CreatedAtUtc/UpdatedAtUtc` set by hand in CreateRequest, SaveResponse, Analyze, CreateCategory, UpdateCategory, AppDbSeeder | Override `SaveChangesAsync` in `AppDbContext`: stamp `CreatedAtUtc` on Added, `UpdatedAtUtc` on Added/Modified for `EntityBase` (~15 lines) | issue **#33** (T2) |
| 🟡 3 | **Consume the list query on the frontend** | `api.ts:24-28` sends no params, ignores `X-Total-Count`; `RequestItem` lacks `createdAt` | Wire search/filter/pagination + `createdAt`; the backend (#15) is already done | issue **#23** |
| 🟡 4 | **Resolve dual "category"** | `Request.Category` (AI string) + `Request.CategoryId` (FK) coexist (`Request.cs:17,27`) | Decide the model when the Categories UI lands: FK = curated truth, string = AI suggestion | issue **#24** |
| 🟢 5 | **Bound `Content` length** | only `NotEmpty`; column `nvarchar(max)` | Add `MaximumLength` + matching `HasMaxLength` | see `security-review.md` S2 |
| 🟢 6 | **KPIs from an endpoint, not the full list** | `StatCards` counts by loading every row via `useRequests` | Small `GET /api/analytics/summary` returning counts (won't scale loading all rows) | issue **#18** |
| 🟢 7 | **Prune Products (simplify)** | `ProductForm.tsx` not rendered; Product endpoints unused by the app | If the reference pattern is no longer needed, remove entity/config/endpoints/form/tests to shrink surface | new (optional) |
| 🟢 8 | **CORS: expose `X-Total-Count`** | no CORS configured; dev uses same-origin proxy | When hosting cross-origin, add `Access-Control-Expose-Headers` | see `security-review.md` S3 |

## Sequencing recommendation

Do **#32 (migrations) first** — before the remaining v2 modules (Analytics/Reports/
Notifications/Attachments/Settings) each add tables. Migrating now means every later module is
born with a clean migration; deferring accumulates schema drift. Bundle **#33** in the same
refactor block. **#17 (auth)** stays last to avoid a login wall during the demo.

## Explicitly NOT recommended (and why)

- **Microservices / CQRS / event sourcing / message bus** — the domain is a single small
  aggregate (Request) with CRUD + one external call. These patterns would add accretion with
  no problem to solve.
- **Swapping the stack, ORM, or web framework** — no evidence of a limitation in .NET 10 / EF
  Core / FastEndpoints for this workload.
- **A shared UI component library / design system** — the handful of components in
  `frontend/src/app` and `features/requests` is the right size; a design system would be
  over-engineering at this scale.
- **AutoMapper or a mapper library** — inline `.Select` projections are clear and sufficient.

## Related docs

`current-system.md` · `request-lifecycle.md` · `ai-analysis-flow.md` · `data-model.md` ·
`security-review.md` · `testing-gaps.md`
