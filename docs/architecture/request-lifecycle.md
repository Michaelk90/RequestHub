# Request Lifecycle

> How a support Request flows through the system, endpoint by endpoint, with the real
> contracts and status transitions. Evidence in `backend/src/RequestHub.Api/Features/Requests/`.

## Status machine

```
New ──POST /analyze──▶ Analyzed ──PUT /response──▶ Responded
```

- **New** — only `Title` + `Content` set; AI fields null.
- **Analyzed** — `Summary`, `Category`, `Priority`, `SuggestedResponse` filled by AI.
- **Responded** — a human saved `FinalResponse`. AI fields kept as-is.

`Status` is persisted as its NAME (not ordinal) via `HasConversion<string>()` in
`RequestConfiguration`.

## Endpoints

All under `/api`, all currently `AllowAnonymous()` (see `security-review.md`).

| Method | Route | Slice | Purpose |
|--------|-------|-------|---------|
| POST | `/api/requests` | `CreateRequest/` | Create from `title`+`content` → **New**, 201 + `Location` |
| GET | `/api/requests` | `GetRequests/` | List (array); optional `q`,`status`,`category`,`priority`,`sort`,`page`,`pageSize`; total in `X-Total-Count` |
| GET | `/api/requests/{publicId}` | `GetRequest/` | Detail; 404 if unknown/soft-deleted |
| POST | `/api/requests/{publicId}/analyze` | `AnalyzeRequest/` | Run AI → **Analyzed**; controlled 502 on failure |
| PUT | `/api/requests/{publicId}/response` | `SaveResponse/` | Save `finalResponse` → **Responded** |

## Flow (happy path)

```mermaid
sequenceDiagram
    participant UI as Frontend
    participant API as FastEndpoints (/api)
    participant DB as SQL Server (EF Core)
    participant AI as IRequestAnalyzer

    UI->>API: POST /api/requests {title, content}
    API->>DB: INSERT Request (Status=New, PublicId=req_…)
    API-->>UI: 201 Created {publicId, status:"New"}

    UI->>API: POST /api/requests/{publicId}/analyze
    API->>DB: load Request by PublicId (404 if missing)
    API->>AI: AnalyzeAsync(title, content)
    alt analyzer returns result
        API->>DB: save Summary/Category/Priority/SuggestedResponse, Status=Analyzed
        API-->>UI: 200 {status:"Analyzed", …}
    else analyzer returns null (down)
        API-->>UI: 502 "AI analysis is temporarily unavailable" (Request untouched)
    end

    UI->>API: PUT /api/requests/{publicId}/response {finalResponse}
    API->>DB: save FinalResponse, Status=Responded
    API-->>UI: 200 {status:"Responded", …}
```

## Contracts & validation

- **Create** (`CreateRequestEndpoint.cs`): `title` NotEmpty + MaximumLength(200) (matches
  `HasMaxLength(200)`), `content` NotEmpty. AI fields are NOT accepted from the client.
  Response: `{ publicId, title, content, status }`.
- **List** (`GetRequestsEndpoint.cs`): every query param optional — a bare `GET /api/requests`
  behaves exactly as before (all non-deleted rows, newest-first, plain JSON array). `page`≥1,
  `pageSize`∈[1,200], `status`∈{New,Analyzed,Responded}, `sort`∈{createdAt:desc|asc,
  title:asc|desc} validated; invalid values → RFC 7807 400. Filters are parameterised LINQ
  (no string SQL). Total (post-filter, pre-page) is always set in `X-Total-Count`. Response
  shape is an **array** of `RequestListItem` (now includes `createdAtUtc`).
- **Save response** (`SaveResponseEndpoint.cs`): `finalResponse` NotEmpty; 404 if id unknown.

## Response identity

Every response uses `PublicId`; the internal numeric `Id` never appears in any DTO. Deleted
rows are hidden by the soft-delete global query filter, so unknown-or-deleted both yield 404.

## Frontend consumption

`frontend/src/features/requests/api.ts` wires: `useRequests` (list), `useCreateRequest`
(+`invalidateQueries(['requests'])`), `useRequest(publicId)`, `useAnalyze`, `useSaveResponse`.
The 502 is surfaced as `AnalyzeUnavailableError` for a friendly message.

> GAP: the frontend list call does not yet pass the new query params or read `X-Total-Count`
> (tracked as issue #23). See `improvement-backlog.md`.
