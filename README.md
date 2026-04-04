# Synonyms Search Tool

A full-stack **synonyms search** application: users define synonym relationships and query them with **direct** or **transitive** lookup. The backend is **ASP.NET Core** (.NET 10); the SPA is **React**, **TypeScript**, and **Tailwind CSS**. Data lives in an **in-memory** graph—no database—so the stack stays simple to run and deploy.

## Project overview

| Area | Stack |
|------|--------|
| API & static hosting | ASP.NET Core, Kestrel |
| Client | React 19, TypeScript, Vite, Tailwind |

**Capabilities**

- **Add synonyms** — Link a word to one or more synonyms in one request.
- **Bidirectional lookup** — If *A* is a synonym of *B*, then *B* is a synonym of *A* automatically.
- **Transitive search** — Optional breadth-first expansion over the whole connected component (not only immediate neighbors).
- **In-memory storage** — Fast, single-process graph with clear lifecycle trade-offs (see [Design decisions](#design-decisions--trade-offs)).

---

## Architecture

The solution is a **modular monolith**: one deployable API that hosts the SPA, with clear internal boundaries instead of separate microservices.

| Layer | Responsibility |
|--------|-----------------|
| **Controllers** (`Controllers/`) | HTTP surface: routing, DTO binding, status codes. |
| **Services** (`Services/`) | Application orchestration; delegates to the store after basic null checks. |
| **Core** (`Core/`) | `ISynonymStore` and shared contracts—no infrastructure details. |
| **Infrastructure** (`Infrastructure/`) | `InMemorySynonymStore`: graph mutations, validation, locking, BFS. |

**Separation of concerns:** controllers stay thin; domain rules and graph behavior live in the store; services sit between them so the API can swap storage later without changing controllers.

---

## Data structure and algorithm

Synonyms are modeled as an **undirected graph**:

- **Adjacency map:** `Dictionary<string, HashSet<string>>` — each normalized word maps to its neighbor set.
- **`HashSet<string>`** deduplicates edges and gives predictable membership for neighbors.
- **Bidirectional edges:** On add, both endpoints receive an edge to the other so traversal works in either direction.

**Transitive lookup** uses **BFS** from the requested word:

- A queue expands one hop at a time; a `visited` set prevents cycles from causing infinite loops.
- The start word is excluded from the returned synonym list.
- **Sorting:** Both direct and transitive results are sorted with **ordinal case-insensitive** comparison before return, so clients get stable, readable lists.

---

## Thread safety

`InMemorySynonymStore` uses **`ReaderWriterLockSlim`** (`LockRecursionPolicy.NoRecursion`):

- **Read locks** — Used for lookups and `ContainsWord`. Many concurrent readers can share the lock, which matches a read-heavy API.
- **Write locks** — Used for `AddSynonyms`. Writes are serialized so adjacency updates remain atomic and the graph never sees torn updates.

Without this, concurrent POST/GET traffic could corrupt the dictionary or return inconsistent snapshots. The lock scope is kept to the minimum work on the graph.

---

## Validation strategy

- **Normalization:** Trim and lowercase (`ToLowerInvariant`) before storage and lookup.
- **Character rule:** A single regex enforces allowed tokens: **`^[a-zA-Z\s\-']+$`** (letters, spaces, hyphens, apostrophes).
- **Rejection:** Invalid input throws `ArgumentException` with a clear message (no parameter name suffix in the message, so JSON stays clean).

This keeps stored tokens safe for URLs, JSON, and UI, and reduces odd punctuation or symbol injection at the boundary. Model validation on DTOs (`[Required]`, `[MinLength]`) complements the store’s rules for the POST body.

---

## API design

Base path: **`/api/synonyms`** (controller route `api/[controller]`).

### `POST /api/synonyms`

Adds synonym relationships for a word. Each synonym pair is stored bidirectionally.

**Response:** `201 Created` with a short confirmation body.

```http
POST /api/synonyms HTTP/1.1
Content-Type: application/json

{
  "word": "clean",
  "synonyms": ["wash", "scrub"]
}
```

```json
{
  "message": "Synonyms added successfully."
}
```

### `GET /api/synonyms/{word}`

Query synonyms for `word`.

| Query | Behavior |
|--------|-----------|
| *(default)* | **Direct** — immediate neighbors only. |
| `?transitive=true` | **Transitive** — all words in the same connected component (BFS), excluding the word itself. |

**Status codes**

| Code | Meaning |
|------|---------|
| `200` | Word exists in the graph. Body includes `word`, `lookupMode` (`"direct"` or `"transitive"`), and `synonyms` (may be empty if the word has no synonyms). |
| `201` | Synonyms added successfully (POST). |
| `400` | Bad request (validation / invalid characters / business rules such as “at least one valid synonym”). |
| `404` | Word has **never** been introduced into the graph (`KeyNotFoundException`). |
| `500` | Unexpected server error; generic message to the client; details logged server-side. |

```http
GET /api/synonyms/clean?transitive=false HTTP/1.1
```

```json
{
  "word": "clean",
  "lookupMode": "direct",
  "synonyms": ["scrub", "wash"]
}
```

```http
GET /api/synonyms/clean?transitive=true HTTP/1.1
```

```json
{
  "word": "clean",
  "lookupMode": "transitive",
  "synonyms": ["rinse", "scrub", "wash"]
}
```

*(Example lists are illustrative; actual transitive sets depend on your graph.)*

---

## Error handling

Unhandled exceptions are converted to JSON by **`ExceptionHandlingMiddleware`**:

| Exception | HTTP | `code` |
|-----------|------|--------|
| `ArgumentException` | 400 | `bad_request` |
| `KeyNotFoundException` | 404 | `not_found` |
| Other | 500 | `internal_error` |

**Envelope:**

```json
{
  "code": "not_found",
  "message": "Word 'unknown' was not found."
}
```

The SPA reads `code` and `message` to show consistent error UI.

---

## Logging

- **`ILogger<ExceptionHandlingMiddleware>`** — Client errors (400/404) are logged at **Warning** with the exception; unexpected failures at **Error** with full exception details.
- This follows ASP.NET Core’s **structured logging**: log levels and messages integrate with providers (console, cloud, etc.) without leaking stack traces to API clients on 500.

Operational logging in the hot path (every successful GET) is intentionally light; extend with `ILogger` in services or middleware if you need audit or metrics.

---

## Frontend

- **Stack:** React, TypeScript, Vite, Tailwind.
- **UX:** Separate **add** and **search** flows, **loading** spinners per action, and **error** display that surfaces API `code` + `message`.
- **Production:** The built SPA is served as static files from the API (`wwwroot`), so the browser uses same-origin **`/api`**.
- **Development:** Vite defaults to port **5173** (or **5174** if busy); the app calls **`http://localhost:8080/api`** when `import.meta.env.DEV` is true—align the API port with that or adjust `API_BASE_URL` in `frontend/src/App.tsx`.

CORS in development allows those Vite origins; see [Environment notes](#environment-notes).

---

## Testing

| Project | Focus |
|---------|--------|
| **`backend.tests.core`** | Unit tests against `InMemorySynonymStore` and synonym **service** behavior: graph logic, **transitive** BFS, **validation**, edge cases. |
| **`backend.tests.api`** | Integration tests over the HTTP pipeline: **status codes**, JSON contract, **middleware** mapping, and end-to-end API flows. |

Together they cover graph semantics, validation, and API-level behavior. For **concurrency**, the design is lock-based; add stress tests if you need quantitative guarantees under load.

**Deployment pipeline:** Pushing to **`main`** runs the [Build, test, and deploy](.github/workflows/ci.yml) workflow in order: **.NET tests** (core then API), **frontend production build**, and a **Docker image** build to verify the Dockerfile. If that job succeeds, a second job **triggers a [Render](https://render.com) deploy** by `POST`ing to the URL in the **`RENDER_DEPLOY_HOOK`** repository secret (create the hook in the Render dashboard: your service → **Settings** → **Deploy Hook**). If the secret is missing, the deploy step is skipped so CI still passes—useful for forks or before you wire production.

---

## Running locally

**Requirements**

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Node.js](https://nodejs.org/) (LTS or current; CI uses 22)

### Backend

```bash
cd backend
dotnet run
```

Default HTTP profile (see `Properties/launchSettings.json`): **`http://localhost:5046`**.

If you run the Vite dev server as-is, configure the API to listen on **8080** so it matches the frontend’s dev base URL:

```powershell
# PowerShell (from repository root)
$env:ASPNETCORE_URLS = "http://localhost:8080"
dotnet run --project backend/SynonymsSearchTool.Api.csproj
```

```bash
# bash (from repository root)
ASPNETCORE_URLS=http://localhost:8080 dotnet run --project backend/SynonymsSearchTool.Api.csproj
```

### Frontend

```bash
cd frontend
npm install
npm run dev
```

Open the URL Vite prints (typically `http://localhost:5173`).

---

## Running with Docker

The **multi-stage** [Dockerfile](./Dockerfile) builds the frontend (`npm run build`), publishes the API, and copies **`dist`** into **`wwwroot`**. A single container serves **UI + API** on port **8080**.

```bash
docker build -t synonyms-search-tool .
docker run --rm -p 8080:8080 synonyms-search-tool
```

Browse **`http://localhost:8080`**. The API is available at **`http://localhost:8080/api/...`**.

---

## Deployment

A typical production setup:

1. **Render Web Service** — Create a service from this **GitHub** repo using **Docker**, expose **port 8080** (matches `ASPNETCORE_URLS` in the [Dockerfile](./Dockerfile)).
2. **Deploy hook** — In Render: **Settings** → **Deploy Hook** → create a hook and copy its URL.
3. **GitHub secret** — In the repo: **Settings** → **Secrets and variables** → **Actions** → add **`RENDER_DEPLOY_HOOK`** with that URL. Each successful push to **`main`** runs CI; after tests and the Docker build pass, the workflow calls the hook so Render starts a new deploy.

You can still use Render’s built-in “auto-deploy on push” alongside or instead of the hook; the hook gives you a single gate so **deploys only run when GitHub Actions is green**.

**Note:** Free tiers often **spin down** idle instances; the first request after idle may see a **cold start** (slower response until the container is warm).

---

## Environment notes

| Concern | Development | Production |
|---------|-------------|------------|
| **CORS** | Enabled for local Vite origins (`localhost` / `127.0.0.1` on **5173** and **5174**). | Disabled; same-origin SPA + API. |
| **OpenAPI** | Registered (`AddOpenApi` / `MapOpenApi`) for local contract exploration. | Not registered—no public schema surface. |
| **Static files** | API can still serve `wwwroot` if present. | SPA built into `wwwroot` alongside the API. |

This keeps production attack surface smaller while preserving a smooth local DX.

---

## Design decisions and trade-offs

| Choice | Rationale |
|--------|-----------|
| **In-memory graph** | Fast, no migrations, trivial local and Docker runs. |
| **No database** | Lower operational cost and complexity; entire state is the process heap. |
| **Trade-off** | **Data loss on restart**; no multi-instance shared state without external storage. |
| **Simplicity vs scale** | Optimized for simplicity, clarity, and correctness in a single-node environment. 
Supporting large-scale datasets or horizontal scaling would require introducing shared storage (e.g., a database or distributed cache). |

---

## Future improvements

- **Persistence** — PostgreSQL/SQLite with a repository implementing `ISynonymStore`.
- **Caching** — Hot-word caching for read-heavy workloads (with invalidation on write).
- **Authentication** — Protect mutating endpoints; per-user graphs if needed.
- **Rate limiting** — Throttle abuse on public deployments.
