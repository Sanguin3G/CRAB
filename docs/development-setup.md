# Development setup

## Required software

- .NET SDK 10.0.301 or a compatible .NET 10 feature band
- Node.js and npm
- Git

Check Docker availability when setting up the repository:

```bash
docker --version
docker compose version
```

Docker is verified during Phase 0, but no container is required to build or run Phase 0. PostgreSQL/pgvector setup begins in Week 2.

## HTTPS certificate

```bash
dotnet dev-certs https --trust
```

On Windows, approve the certificate prompt if one appears.

## Install and verify

```bash
npm ci --prefix frontend/Crab.Web
npm run css:build --prefix frontend/Crab.Web
dotnet restore CRAB.sln
dotnet build CRAB.sln
dotnet test CRAB.sln
dotnet format CRAB.sln --verify-no-changes
```

## Run locally

Terminal 1:

```bash
dotnet watch --project backend/Crab.Api --launch-profile https
```

Terminal 2:

```bash
dotnet watch --project frontend/Crab.Web --launch-profile https
```

Terminal 3:

```bash
npm run css:watch --prefix frontend/Crab.Web
```

The API is at `https://localhost:7101`, the web application is at `https://localhost:7201`, and the status page is at `https://localhost:7201/system-status`.

## Troubleshooting

### API unavailable on System Status

Confirm that the API terminal is running with the `https` launch profile and that `https://localhost:7101/health` returns HTTP 200. If the API uses another URL, update `CrabApi:BaseUrl` in `frontend/Crab.Web/appsettings.json` and restart the web application.

### Missing Tailwind output

Run `npm ci --prefix frontend/Crab.Web`, then `npm run css:build --prefix frontend/Crab.Web`. The expected output is `frontend/Crab.Web/wwwroot/css/app.css`. The normal .NET build also runs the CSS build and reports a clear error when `node_modules` is missing.
