# RequestHub — Demo Checklist

A step-by-step script for showing RequestHub end to end (portfolio walkthrough). Every step
lists the **expected result** so you can tell at a glance whether it worked. Follow it top to
bottom; the whole demo takes about five minutes.

> The domain: you submit a support **Request**, let AI triage it (summary · category · priority ·
> suggested response), then edit and save the final reply. Each request moves
> `New → Analyzed → Responded`.

---

## 1. Prerequisites

- **.NET 10 SDK** — `dotnet --version` should print `10.x`.
- **SQL Server** reachable locally — either a local instance, or one in Docker, e.g.:
  ```bash
  docker run -d --name requesthub-sql -e "ACCEPT_EULA=Y" -e "MSSQL_SA_PASSWORD=Your_Strong_Pass1" -p 1433:1433 mcr.microsoft.com/mssql/server:2022-latest
  ```
- **Node 20+** and **pnpm** (`npm i -g pnpm` if you don't have it).
- **Docker Desktop** — only needed to run the backend test suite (Testcontainers). Not needed
  for the app itself unless you run SQL Server in Docker.

The database connection string lives in `backend/src/RequestHub.Api/appsettings.Development.json`
under `ConnectionStrings:AppDb`. It defaults to a local instance with Windows auth
(`Server=tcp:localhost;Database=RequestHubDev;Trusted_Connection=True;TrustServerCertificate=True;`).
If you use the Docker SQL container above, switch it to SQL auth, e.g.
`Server=tcp:localhost,1433;Database=RequestHubDev;User Id=sa;Password=Your_Strong_Pass1;TrustServerCertificate=True;`.

---

## 2. Start it up

**Backend first** — the frontend proxies `/api` to it, so it must be listening before the UI loads.

```bash
# from backend/
dotnet run --project src/RequestHub.Api
```

- **Expected:** console shows `Now listening on: http://localhost:5100` and
  `Hosting environment: Development`.
- Interactive API docs (Scalar): open **http://localhost:5100/scalar/v1**.

Then the frontend, in a second terminal:

```bash
# from frontend/
pnpm install      # first run only
pnpm dev
```

- **Expected:** Vite serves the app at **http://localhost:5173**. Open it in the browser.
- In development the browser only ever talks to `:5173`; Vite forwards `/api` to `:5100`, so there
  is no CORS setup to worry about.

---

## 3. The seed data (what you start with)

On boot in Development the API creates the schema and inserts **3 sample Requests** (idempotent —
it only seeds when the table is empty, so restarting never duplicates them). The list shows them
newest-first. Each one demonstrates a different state:

| Title | Status | What it shows |
|---|---|---|
| Password reset email never arrives | **New** | Just submitted — only title/content, no AI fields yet. |
| Charged twice for my monthly subscription | **Analyzed** | AI triage filled in (Category *Billing*, Priority *High*, summary, suggested response) — no human reply yet. |
| App crashes when exporting a report to PDF | **Responded** | Fully closed — analyzed **and** a saved final response. |

> Open the **Analyzed** and **Responded** seeds to show the AI fields and a saved reply *without
> needing an API key* — the data is already there.

---

## 4. The live flow

### a. Create a Request
- In the form, enter a **Title** and **Content**, then submit.
- **Expected:** the new request appears **at the top of the list without a page reload**
  (TanStack Query refetches on success), with status **New**.
- Bonus to point out: try submitting an empty title or one over 200 characters — the Zod
  validation (mirrored from the backend rules) blocks it inline.

### b. Analyze with AI
- Click the new request to open its **detail**, then click **Analyze with AI**.
- **With an Anthropic key configured** (see below): summary, category, priority, and a suggested
  response fill in, and the status flips to **Analyzed**.
- **Without a key:** the endpoint degrades in a controlled way — it returns a `502` and the UI
  shows a friendly *"AI analysis is temporarily unavailable"* message. **Show this on purpose** —
  it demonstrates that a failing dependency never crashes the app.

To enable real analysis, set the key once (from `backend/src/RequestHub.Api/`) and restart the backend:
```bash
dotnet user-secrets set "Anthropic:ApiKey" "sk-ant-..."
```
The key is read from user-secrets and is never committed to the repo.

### c. Save the final response
- In the detail view, the response textarea is pre-filled with the suggested response (or the
  existing final response). Edit it, then click **Save response**.
- **Expected:** the status flips to **Responded** and the saved reply persists — visible on
  refetch (no reload). The empty-response case is blocked (the backend requires a non-empty
  response and returns RFC 7807 `application/problem+json`; the Save button is disabled while empty).

### d. Show the polish
- **Language toggle:** click **EN/ES** in the header — all UI strings switch (i18next, EN + ES).
- **Error + retry:** stop the backend (Ctrl+C) and interact with the list or a detail view. Both
  show a clear error state with a **Retry** button. Start the backend again and click **Retry** —
  the data loads without reloading the page.

---

## 5. Extras worth showing

- **Scalar API docs** at http://localhost:5100/scalar/v1 — browse and try the real endpoints:

  | Method | Route | Purpose |
  |---|---|---|
  | GET | `/api/requests` | List requests (newest first) |
  | POST | `/api/requests` | Create a request |
  | GET | `/api/requests/{publicId}` | View one request |
  | POST | `/api/requests/{publicId}/analyze` | Run AI analysis |
  | PUT | `/api/requests/{publicId}/response` | Save the final response |

- **Integration tests** — from `backend/`:
  ```bash
  dotnet test
  ```
  **Expected:** 16/16 pass. Requires **Docker Desktop** — the tests boot the real API in-process
  against a throwaway SQL Server via Testcontainers, over real HTTP. They use a stub analyzer (no
  real AI calls) and turn seeding off for deterministic row counts.

---

## 6. Why it's built this way (talking points)

- **Clean Architecture** — Domain → Infrastructure → API, dependencies pointing inward. Business
  entities never depend on EF or the web.
- **No error leaks** — every failure is RFC 7807 ProblemDetails. Unhandled exceptions become a
  generic `500` with a `traceId`; the full exception is logged server-side only, never returned to
  the client (even in Development).
- **AI decoupled behind `IRequestAnalyzer`** — a typed `HttpClient` implementation that's easy to
  swap or stub, and a failure degrades to a controlled `502` instead of crashing.
- **Public identity model** — the internal numeric `Id` never crosses the API boundary; every
  route and response uses the opaque `publicId` (`req_...`).
- **Bilingual UI** — EN/ES via i18next, no hardcoded strings.
- **Real integration tests** — routing, validation, EF, and the database exercised together over
  real HTTP, not mocks.
