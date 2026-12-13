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

## Prerequisites

- .NET SDK 10
- Node.js 24+
- Docker Desktop

## Local setup

1. Start PostgreSQL:

   ```powershell
   docker compose up -d postgres
   ```

2. Start the API:

   ```powershell
   dotnet run --project src/backend/Nivora.PhoneAdvisor.Api
   ```

   The API applies EF Core migrations and seed data automatically in Development.

3. Start the web application:

   ```powershell
   cd src/frontend/nivora-phone-advisor-web
   npm install
   npm run dev
   ```

4. Open:
   - Website: http://localhost:5173
   - API: http://localhost:5080
   - OpenAPI: https://localhost:7247/openapi/v1.json

The API HTTPS port is assigned by ASP.NET Core launch settings. The frontend defaults to HTTP port 5080.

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

For production, replace development credentials and configure YouTube/Gemini keys through environment variables or secret injection rather than source control.

## Seed data

The development database contains example records labeled by the retailer value `Development seed data`. Seed prices and specifications are for local testing only and must not be treated as live or verified market data.
