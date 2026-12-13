# Nivora Phone Advisor

Nivora is a smartphone discovery and comparison platform. This repository currently contains the completed Phase 1 and Phase 2 foundations:

- Clean Architecture .NET 10 solution
- ASP.NET Core REST API with EF Core and PostgreSQL
- React 19 + TypeScript + Vite + Tailwind CSS web application
- EF Core migration and clearly labeled development seed data
- Basic smartphone search and detail APIs
- Initial unit tests
- Weighted smartphone recommendations
- Explainable category scores and confidence
- Side-by-side smartphone comparison API
- YouTube review provider abstraction
- Deterministic review categorization fallback
- Gemini provider abstraction with safe fallback
- Review search and insight APIs
- Review evidence explorer in the web app
- Routed React pages for discovery, details, comparison, and review exploration
- Smartphone detail and price REST endpoints
- Manifest V3 browser extension with product detection and manual search

## Install on another Windows computer

1. Install the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0),
   [Node.js 24](https://nodejs.org/), and
   [Docker Desktop](https://www.docker.com/products/docker-desktop/). Start Docker Desktop.
2. Copy the project folder to the other computer, for example to
   `C:\Projects\SuggestNextPhone`. Exclude personal configuration and API keys;
   `node_modules`, `bin`, and `obj` can also be excluded.
3. Open PowerShell and start PostgreSQL and the API:

   ```powershell
   cd C:\Projects\SuggestNextPhone
   docker compose up -d postgres
   dotnet run --project src\backend\Nivora.PhoneAdvisor.Api --urls http://localhost:5080
   ```

   Leave this window open. The API's default launch profile uses the Development
   environment, which applies migrations and development seed data on startup.
4. Open a second PowerShell window and start the website:

   ```powershell
   cd C:\Projects\SuggestNextPhone\src\frontend\nivora-phone-advisor-web
   npm ci
   npm run dev
   ```

   Leave this window open and visit http://localhost:5173. Try a budget of
   ₹20,000–₹30,000. The API health endpoint is http://localhost:5080/health.

The sample paths assume the project was copied to `C:\Projects\SuggestNextPhone`;
adjust them if it is elsewhere. The seed data is for testing, not live pricing.

### Optional: install the browser extension

With the API and website running, open another PowerShell window:

```powershell
cd C:\Projects\SuggestNextPhone\src\extension\nivora-phone-advisor-extension
npm ci
npm run build
Copy-Item manifest.json dist\manifest.json
```

In Chrome or Edge, open `chrome://extensions` or `edge://extensions`, enable
Developer mode, select **Load unpacked**, and choose the extension's `dist`
folder. Do not copy the source `popup.html` over the generated one. Listing
detection may fail; enter a phone name in the popup for manual search.

To stop the API and website, press Ctrl+C in their PowerShell windows. To stop
the database, run `docker compose stop postgres` from the project folder; its
data remains in the Docker volume.

## Validation

```powershell
dotnet test NivoraPhoneAdvisor.slnx
npm --prefix src/frontend/nivora-phone-advisor-web run build
npm --prefix src/frontend/nivora-phone-advisor-web test
npm --prefix src/frontend/nivora-phone-advisor-web run test:e2e
```

## Docker deployment

```powershell
docker compose up -d --build
```

- Web: http://localhost:8081
- API: http://localhost:5080
- Health: http://localhost:5080/health

This Compose configuration runs the API in Production mode, which does not
automatically apply database migrations. On a fresh database, use the development
setup above to initialize it before using the full stack. This is a local
development configuration, not a production-ready deployment. Replace the
development credentials and configure secrets securely before any deployment.

## Seed data

The development database contains example records labeled by the retailer value `Development seed data`. Seed prices and specifications are for local testing only and must not be treated as live or verified market data.
