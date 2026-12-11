# Development setup

## Prerequisites

- .NET SDK 10.0.301 or a later .NET 10 feature band (see `global.json`).
- Node.js and npm, for the Tailwind build.
- Docker with Compose, for PostgreSQL + pgvector and Mailpit.
- A trusted dev certificate: `dotnet dev-certs https --trust`.

The four applications run natively. Docker hosts only PostgreSQL and Mailpit.
The Mock CRM keeps its own SQLite file.

## 1. Install and verify

```powershell
npm ci --prefix frontend/Crab.Web
dotnet restore CRAB.sln
dotnet build CRAB.sln
dotnet test CRAB.sln
```

`dotnet build` also runs the Tailwind build. If `node_modules` is missing it
fails with a clear message.

## 2. Infrastructure

```powershell
Copy-Item .env.example .env   # then set CRAB_POSTGRES_PASSWORD
docker compose up -d          # wait for "healthy" in: docker compose ps
```

| Service | Default host port | Override in `.env` |
| --- | --- | --- |
| PostgreSQL 18 + pgvector (`crab_ai` database, `crab_app` role) | 5433 | `CRAB_POSTGRES_PORT` |
| Mailpit SMTP | 1025 | `CRAB_SMTP_PORT` |
| Mailpit inbox UI | 8025 | `CRAB_MAILPIT_UI_PORT` |

All ports bind to `127.0.0.1` only. `docker compose down -v` deletes the CRAB
AI database volume.

## 3. Secrets

Keep secrets out of source control. Use .NET user-secrets, or the matching
environment variables (`AI__ApiKey`, `AI__Postgres__ConnectionString`, …).
Environment variables win over user-secrets.

```powershell
# Gemini (Google AI Studio)
dotnet user-secrets --project backend/Crab.Api set "AI:ApiKey" "<key>"

# PostgreSQL: same password as .env, same port as CRAB_POSTGRES_PORT
dotnet user-secrets --project backend/Crab.Api set "AI:Postgres:Enabled" "true"
dotnet user-secrets --project backend/Crab.Api set "AI:Postgres:ConnectionString" "Host=127.0.0.1;Port=5433;Database=crab_ai;Username=crab_app;Password=<password>"

# Shared demo JWT signing key for the API and MCP server
powershell -ExecutionPolicy Bypass -File scripts/setup-demo-auth.ps1
```

Apply migrations once. Either set `AI:Postgres:AutoMigrate=true` for one API
run, or use `dotnet ef`. The design-time factory reads the connection string
from the environment only:

```powershell
$env:AI__Postgres__ConnectionString = "Host=127.0.0.1;Port=5433;Database=crab_ai;Username=crab_app;Password=<password>"
dotnet ef database update --project backend/Crab.Api
Remove-Item Env:AI__Postgres__ConnectionString
```

Then load the knowledge base. This uses Gemini embeddings; see
[architecture.md](architecture.md#knowledge-retrieval-rag).

```powershell
dotnet run --project backend/Crab.Api -- --ingest-knowledge
```

## 4. Run

Start each service in its own terminal:

```powershell
dotnet watch --project backend/Crab.MockCrm --launch-profile https
dotnet watch --project backend/Crab.McpServer --launch-profile http
dotnet watch --project backend/Crab.Api --launch-profile https
dotnet watch --project frontend/Crab.Web --launch-profile https
```

| Service | URL |
| --- | --- |
| Web | <https://localhost:7201> (status page: `/system-status`) |
| API | <https://localhost:7101> (`/health`) |
| MCP server | <http://localhost:7401/mcp> (`/health`) |
| Mock CRM | <https://localhost:7301> |
| Mailpit inbox | <http://127.0.0.1:8025> |

Sign in with a demo account:

| Username | Password |
| --- | --- |
| `rm-demo` | `crab-rm-2026` |
| `intern-demo` | `crab-intern-2026` |

The sign-in page also has one-click role buttons.

## Gemini models

Chat profiles are allowlisted in `appsettings.json`:

- Economy: `gemini-3.5-flash-lite` (the default).
- Demo: `gemini-4-hydrogen`.

Other models in use:

- Embeddings: `gemini-embedding-2` at 768 dimensions.
- Uploaded-audio transcription: `gemini-3.5-transcribe`.

Tests use fake chat and embedding clients and never use Gemini quota.

## Optional: speech

Live dictation defaults to the browser's SpeechRecognition. You can switch in
Settings:

- **Gemini Live.** The API mints a short-lived constrained token, and the
  browser streams PCM straight to Gemini. Neither the key nor the audio passes
  through CRAB.
- **Local Whisper.** Install the model first, because builds never download
  it:

  ```powershell
  pwsh scripts/setup-whisper.ps1
  ```

Uploaded-audio attachments use Gemini Transcribe or Local Whisper. Local
Whisper accepts PCM WAV only. To smoke-test Gemini transcription, use a
synthetic clip only:

```powershell
./scripts/gemini-transcribe-smoke.ps1 .\synthetic.m4a
```

## Diagnostics and demo operations

```powershell
dotnet run --project backend/Crab.Api -- --verify-crm-mcp          # MCP tool surface, no Gemini call
dotnet run --project backend/Crab.Api -- --verify-knowledge-storage
dotnet run --project backend/Crab.Api -- --search-knowledge "quyền lợi sản phẩm bảo hiểm"
./scripts/demo-check.ps1                                           # read-only readiness check
./scripts/reset-demo.ps1 -ConfirmDemoReset -EnvironmentName Development
```

`reset-demo.ps1` clears the demo RM's reminders and the email ledger only. To
reset the CRM data, stop Mock CRM and delete
`backend/Crab.MockCrm/Data/crab-mock-crm.db`. It is re-seeded on the next
start, with dates relative to today.

Live evaluation runs are explicit and use Gemini quota. See
[evaluation.md](evaluation.md).

## Troubleshooting

| Symptom | Check |
| --- | --- |
| Status page says API unavailable | <https://localhost:7101/health> returns 200 |
| Workspace search returns a gateway error | Mock CRM is running on 7301 |
| The Assistant cannot read CRM data, but the Workspace can | MCP server is running on 7401 and `McpCrm:Endpoint` points to it |
| Unstyled pages | `npm ci` then `npm run css:build`, both with `--prefix frontend/Crab.Web` |
| Postgres authentication fails | Port and password in user-secrets match `.env` (another local Postgres may own 5433) |
