# Data Model

> Entities, base columns, relationships and mapping. Evidence in
> `backend/src/RequestHub.Domain/Entities/` and
> `backend/src/RequestHub.Infrastructure/Persistence/`.

## EntityBase (every aggregate root)

`backend/src/RequestHub.Domain/Common/EntityBase.cs`

| Column | Type | Purpose |
|--------|------|---------|
| `Id` | long | Internal surrogate key. **Never exposed over the API.** |
| `GlobalId` | Guid (v7) | Sync identity (time-ordered UUID). Unique index. |
| `PublicId` | string(40) | The ONLY id in routes/bodies. Prefixed (`req_`,`cat_`,`prod_`) + Guid `:N`. Unique index. |
| `CreatedAtUtc` / `UpdatedAtUtc` | datetime2(3) | Audit timestamps. |
| `IsDeleted` | bool | Soft delete (global query filter hides these rows). |
| `RowVersion` | rowversion | Optimistic concurrency token. |

Shared mapping is centralized in
`backend/src/RequestHub.Infrastructure/Persistence/Configurations/EntityBaseConfiguration.cs`
(PublicId length + uniqueness, datetime precision, rowversion, soft-delete filter). Per-entity
configs derive from it and call `base.Configure(builder)` first — so the rules can't drift.

## Entities

### Request — `Entities/Request.cs`, table `Request`
| Field | Type | Notes |
|-------|------|-------|
| `Title` | string(200) | submitter; NotEmpty (validator ↔ HasMaxLength) |
| `Content` | nvarchar(max) | submitter; NotEmpty; **no max length** (see improvement-backlog) |
| `Category`,`Priority` | string(64)? | AI free-text labels (null until analyzed) |
| `Summary`,`SuggestedResponse` | nvarchar(max)? | AI output |
| `FinalResponse` | nvarchar(max)? | human reply (null until responded) |
| `CategoryId` | long? | **optional FK to Category** (added in #16) |
| `Status` | enum→string(20) | New / Analyzed / Responded |

### Category — `Entities/Category.cs`, table `Category`
| Field | Type | Notes |
|-------|------|-------|
| `Name` | string(64) | NotEmpty (validator ↔ HasMaxLength) |

Curated, CRUD-managed list. **Distinct from `Request.Category`** (the AI free-text string).

### Product — `Entities/Product.cs`, table `Product`
`Name`, `Sku`, `Price`. Retained only as a reference example; not used by the app.

### RequestStatus — `Entities/RequestStatus.cs`
`New | Analyzed | Responded`. Persisted by NAME (`HasConversion<string>()`).

## Relationships

`Request.CategoryId → Category.Id`, configured in `RequestConfiguration` as:
`HasOne<Category>().WithMany().HasForeignKey(r => r.CategoryId).OnDelete(SetNull)`.
Optional, **no navigation property** (keeps the free-text `Category` string unambiguous).
Deleting a Category nulls the FK on referencing requests rather than deleting them.

```mermaid
erDiagram
    REQUEST {
        long Id PK
        string PublicId UK
        string Title
        string Category "AI free-text"
        long CategoryId FK "optional"
        string Status
    }
    CATEGORY {
        long Id PK
        string PublicId UK
        string Name
    }
    REQUEST }o--o| CATEGORY : "CategoryId (SetNull)"
```

## DbContext

`backend/src/RequestHub.Infrastructure/Persistence/AppDbContext.cs`: `DbSet`s for `Products`,
`Requests`, `Categories`; `ApplyConfigurationsFromAssembly` auto-discovers all configurations.

## ⚠️ Dual "category" — known tension

A Request has both a free-text `Category` (AI suggestion) and a structured `CategoryId` (FK).
Intentional and transitional, documented in `Request.cs`. Reconcile when the Categories UI
(#24) lands — see `improvement-backlog.md`.

## ⚠️ Schema creation

No migrations exist; `Program.cs` uses `EnsureCreated()` in Development only. New tables/columns
(e.g. `Category`, `Request.CategoryId`) will NOT apply to an already-created database. See
`improvement-backlog.md` T1.

## Seed data

`backend/src/RequestHub.Infrastructure/Persistence/AppDbSeeder.cs`: idempotent (seeds only when
`Requests` is empty), 3 sample requests covering the three states. Development-only, gated by
`Seed:Enabled`; tests force it off.
