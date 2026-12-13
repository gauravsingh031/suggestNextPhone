# Nivora Phone Advisor

A smartphone discovery, comparison and recommendation platform: ASP.NET Core API + PostgreSQL,
a React web app, a review-analysis engine (YouTube reviews, optional Gemini) and a Chrome/Edge extension.

> **Status: work in progress.** Phase 1 (foundation) is complete. Parts of Phases 2, 3 and 5 are
> implemented early and are listed below with their limits. This is a local-development setup, not a
> production deployment.

## What works today

- **Catalogue & search** – filter by price, brand, RAM, storage, processor, OS, release year, partial
  model name; pagination; sorting. Missing data is shown as "Not available", never invented.
- **Recommendations** – weighted scoring from your priorities. Only **Battery, Gaming (processor) and
  Display** are scored, from advertised specifications. **Camera and Software are not scored** (no data
  yet) and the explanation says so. Explanations state whether the price is in budget and when it was
  last checked.
- **Compare** up to three phones; **detail** pages with price information.
- **Reviews** – YouTube Data API provider (videos + public comments), stored and de-duplicated in
  PostgreSQL, cached for 24 h, with retry/backoff and explicit status (`Available`, `NotConfigured`,
  `QuotaExceeded`, `Unavailable`).
- **Review analysis** – deterministic keyword analysis by default (labelled "not AI"); optional Gemini
  analysis whose output is schema-validated and whose quotes are verified against the review text.
- **Browser extension** – identifies a phone from a listing title and shows analysis; manual search
  fallback.
- **Security basics** – parameterized queries (EF Core), rate limiting, restricted CORS, request size
  limit, API keys sent in headers (never in URLs), sanitised review text.

### Known limitations

- Seed data (4 phones, labelled `Development seed data`) is for testing only – **not live prices**.
- No Camera/Software scoring until review ingestion supplies evidence.
- The extension shows low confidence for phones outside the top-3 recommendation list.
- No authentication/authorization, FluentValidation, Serilog, or integration/Playwright coverage beyond
  the single smoke test yet. `database/` and `docs/` are empty.
- Amazon/Flipkart scraping is intentionally not implemented.

## Quick start (Docker only)

Requires [Git](https://git-scm.com/downloads) and
[Docker Desktop](https://www.docker.com/products/docker-desktop/) (running). No .NET or Node needed.

```powershell
git clone -b nivora/123456-first-version https://github.com/gauravsingh031/suggestNextPhone.git
cd suggestNextPhone
docker compose up -d --build
```

| Service  | URL                           |
| -------- | ----------------------------- |
| Website  | http://localhost:8081         |
| API      | http://localhost:5080         |
| Health   | http://localhost:5080/health  |
| Postgres | localhost:5432 (`nivora` / `nivora_dev_password`) |

The API applies EF Core migrations and loads the development seed data on first start
(`Database__MigrateOnStartup=true` in `docker-compose.yml`). Try a ₹20,000–₹30,000 budget.

```powershell
docker compose stop        # stop, keep data
docker compose down -v     # stop and delete the database
docker compose logs -f api # follow API logs
```

Ports 5432, 5080 and 8081 must be free (stop a local PostgreSQL if you have one).

## Run from source (development)

Requires Git, Docker Desktop, the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) and
[Node.js 24](https://nodejs.org/).

```powershell
docker compose up -d postgres
dotnet run --project src\backend\Nivora.PhoneAdvisor.Api --urls http://localhost:5080
```

In a second terminal:

```powershell
cd src\frontend\nivora-phone-advisor-web
npm ci
npm run dev
```

Website: http://localhost:5173. The Development environment migrates and seeds the database on startup.

## API keys (optional)

The app runs without keys; reviews then report `NotConfigured` and analysis is the basic keyword kind.

| Key | Purpose | Where to get it |
| --- | --- | --- |
| `YOUTUBE_API_KEY` | Live review videos and comments | [Google Cloud Console](https://console.cloud.google.com/) → enable **YouTube Data API v3** → Credentials → API key (restrict it to that API). Default quota is 10,000 units/day; one uncached lookup costs ~106. |
| `GEMINI_API_KEY` | AI review analysis | [Google AI Studio](https://aistudio.google.com/) → Get API key. Check the free-tier model list; set `Gemini__Model` if the default (`gemini-2.0-flash`) is unavailable. |

**Docker:** copy `.env.example` to `.env` (git-ignored), fill in the keys, then
`docker compose up -d api`.

**From source:**

```powershell
cd src\backend\Nivora.PhoneAdvisor.Api
dotnet user-secrets init
dotnet user-secrets set "YouTube:ApiKey" "<key>"
dotnet user-secrets set "Gemini:ApiKey" "<key>"
```

Never commit keys. Verify: POST `/api/reviews/search` with `{"smartphoneModel":"Pixel 8a"}` should return
`providerStatus: "Available"`.

## Browser extension (Chrome / Edge)

With the API running on port 5080:

```powershell
cd src\extension\nivora-phone-advisor-extension
npm ci
npm run build
Copy-Item manifest.json dist\manifest.json
```

Open `chrome://extensions` (or `edge://extensions`), enable **Developer mode**, **Load unpacked**, and
choose the `dist` folder. Do not overwrite the generated `dist\popup.html`. If listing detection fails,
type the phone name in the popup. Permissions are limited to `activeTab` and `scripting`.

## API overview

| Method | Route | Purpose |
| --- | --- | --- |
| GET | `/api/smartphones`, `/api/smartphones/search` | Search/filter, paged |
| GET | `/api/smartphones/{id}`, `/{id}/detail`, `/{id}/prices` | Phone, detail, prices |
| GET | `/api/smartphones/{id}/reviews` | Stored reviews |
| GET | `/api/smartphones/{id}/insights` | Review analysis by category (fetches reviews if stale) |
| POST | `/api/smartphones/compare` | Compare 1–3 phones |
| POST | `/api/recommendations/search` | Top-3 weighted recommendations |
| POST | `/api/reviews/search` | Review evidence by phone id or model name |
| POST | `/api/extension/identify-phone` | Match a listing title to a phone |
| GET | `/api/extension/recommendations/{id}` | Extension recommendations |

OpenAPI is exposed at `/openapi/v1.json` in the Development environment.

## Tests

```powershell
dotnet test NivoraPhoneAdvisor.slnx                               # 75 backend unit tests
npm --prefix src/frontend/nivora-phone-advisor-web test           # 3 component tests
npm --prefix src/frontend/nivora-phone-advisor-web run build
npm --prefix src/frontend/nivora-phone-advisor-web run test:e2e   # Playwright smoke test (needs browsers installed)
npm --prefix src/extension/nivora-phone-advisor-extension test    # 3 detector tests
```

Repository tests use EF Core's in-memory provider; external APIs are exercised with stubbed HTTP
responses. Nothing has been verified against live YouTube or Gemini.

## Project layout

```
src/backend/    Api · Application · Domain · Infrastructure (Clean Architecture, .NET 10)
src/frontend/   nivora-phone-advisor-web (React, TypeScript, Vite)
src/extension/  nivora-phone-advisor-extension (Manifest V3)
tests/          Nivora.PhoneAdvisor.UnitTests
docker-compose.yml  .env.example
```

Adding a migration (EF tools live in the Api project):

```powershell
$env:ASPNETCORE_ENVIRONMENT="Production"   # avoids the dev auto-migrate at design time
dotnet ef migrations add <Name> -p src/backend/Nivora.PhoneAdvisor.Infrastructure -s src/backend/Nivora.PhoneAdvisor.Api -o Persistence/Migrations
```

## Production notes

Replace the development database credentials, supply secrets through a secret store, restrict CORS to
your real origin, and add authentication before exposing this beyond localhost.
