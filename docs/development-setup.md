# Development setup

## Required software

- .NET SDK 10.0.301 or a compatible .NET 10 feature band
- Node.js and npm
- Git
- A trusted local ASP.NET Core HTTPS development certificate

Docker is not required to build or run Day 6. FlyEnv is preferred for the
optional PostgreSQL AI audit store; PostgreSQL, pgvector, Redis, and other
infrastructure remain optional and are not required for normal build/test
development.

## Gemini configuration

The assistant uses Google AI Studio credentials through ASP.NET Core
configuration. Keep the key out of source control. Either use user-secrets:

```bash
dotnet user-secrets --project backend/Crab.Api set "AI:ApiKey" "your-google-ai-studio-key"
```

or set `AI__ApiKey` in the process environment. The committed configuration
contains only the allowlisted profiles:

- Economy · Gemini 3.5 Flash-Lite
- Demo · Gemini 3.6 Flash

The default is Economy. Tests use a fake `IChatClient` and do not consume
Gemini quota.

The Web application stores only local UI preferences in browser localStorage
under `crab.user-preferences.v1`: theme, default model profile, and reasoning
preference. CRM records, conversations, agent sessions, and secrets are not
stored there. Change appearance through the user/avatar menu; change AI
defaults through `/settings`.

## Optional PostgreSQL AI audit store

Day 6 uses PostgreSQL only for CRAB-side AI audit metadata. The Mock CRM keeps
owning its SQLite database. Normal builds, tests, and API startup work with
this store disabled (the committed default).

FlyEnv PostgreSQL 18.4 was rechecked locally on 2026-08-19 at
`127.0.0.1:5432` with the default local role `root` and no password. The
`crab_ai` database, EF migration table, and `ai_audit_events` table are
present. The last check found 60 audit events; this count increases when the
real agent runs with audit persistence enabled. If FlyEnv PostgreSQL is
stopped, start its PostgreSQL module before running these commands. Create the
database and apply the EF migration once:

```powershell
$psql = 'D:\Hackerman\FlyEnv\PhpWebStudy-Data\env\postgresql\bin\psql.exe'
& $psql -h 127.0.0.1 -p 5432 -U root -d postgres -c 'CREATE DATABASE crab_ai;'
dotnet ef database update --project backend/Crab.Api/Crab.Api.csproj --startup-project backend/Crab.Api/Crab.Api.csproj
```

Enable it through user-secrets or environment variables; do not put a real
connection password in committed configuration:

```powershell
dotnet user-secrets --project backend/Crab.Api set 'AI:Postgres:Enabled' 'true'
dotnet user-secrets --project backend/Crab.Api set 'AI:Postgres:ConnectionString' 'Host=127.0.0.1;Port=5432;Database=crab_ai;Username=root'
dotnet user-secrets --project backend/Crab.Api set 'AI:Postgres:AutoMigrate' 'false'
```

The API writes the `ai_audit_events` table only when enabled. Audit failure is
logged and does not replace a successful customer-facing answer. The audit
record contains provider/model/tool metadata, success, error type, and
duration; it does not store prompts, CRM payloads, or secrets.

The FlyEnv PostgreSQL installation does not currently expose the `vector`
extension in `pg_available_extensions`. Do not start Docker or create the RAG
schema as a workaround; resolve native pgvector availability before Day 7.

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

Use four terminals from the repository root.

Terminal 1:

```bash
dotnet watch --project backend/Crab.MockCrm --launch-profile https
```

Terminal 2:

```bash
dotnet watch --project backend/Crab.Api --launch-profile https
```

Terminal 3:

```bash
dotnet watch --project frontend/Crab.Web --launch-profile https
```

Terminal 4:

```bash
npm run css:watch --prefix frontend/Crab.Web
```

The mock CRM is at https://localhost:7301, the API is at https://localhost:7101, the web application is at https://localhost:7201, and the status page is at https://localhost:7201/system-status.

The request path is:

```text
Crab.Web -> HTTP -> Crab.Api -> HTTP -> Crab.MockCrm -> SQLite
```

The assistant path remains in `Crab.Api` and reaches CRM facts only through
`ICrmClient`. Agent sessions are in-memory and are lost when the API process
restarts.

All mock records are synthetic. To reset them:

1. Stop Crab.MockCrm.
2. Delete backend/Crab.MockCrm/Data/crab-mock-crm.db.
3. Restart Crab.MockCrm.

Development migrations and relative-date seed data recreate the database.

## Troubleshooting

### API unavailable on System Status

Confirm that Crab.Api is running with the https launch profile and that https://localhost:7101/health returns HTTP 200.

### CRM unavailable

Confirm that Crab.MockCrm is running at https://localhost:7301. If the mock CRM is stopped, Crab.Api remains available but customer requests return a controlled gateway error. Restart the mock CRM and retry the workspace search.

### Missing Tailwind output

Run npm ci --prefix frontend/Crab.Web, then npm run css:build --prefix frontend/Crab.Web. The expected output is frontend/Crab.Web/wwwroot/css/app.css. The normal .NET build also runs the CSS build and reports a clear error when node_modules is missing.
