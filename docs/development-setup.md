# Development setup

## Required software

- .NET SDK 10.0.301 or a compatible .NET 10 feature band
- Node.js and npm
- Git
- Docker Desktop with Docker Compose
- A trusted local ASP.NET Core HTTPS development certificate

CRAB applications run natively on Windows. Docker Desktop runs the
PostgreSQL + pgvector AI store and Mailpit. The Mock CRM continues to own its SQLite
database, and the Web/API/Mock CRM applications are not Dockerized.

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

## Docker PostgreSQL + pgvector AI store

The canonical local infrastructure is repository-root `compose.yaml` using
`pgvector/pgvector:0.8.6-pg18-trixie`. It binds only to `127.0.0.1:5433`, uses
the named `crab-postgres-data` volume, and exposes the `crab_ai` database as
the `crab_app` role. The Mock CRM remains on SQLite.

```powershell
docker compose up -d
docker compose ps
docker compose logs postgres
```

Wait for `healthy` before continuing. Common lifecycle commands are:

```powershell
docker compose stop
docker compose start
docker compose down
```

Do not use `docker compose down -v` unless intentionally deleting local CRAB
AI database data.

### Local SMTP / Mailpit

The same Compose file starts Mailpit for local/demo email delivery. It binds
SMTP only on `127.0.0.1:1025` and exposes its browser inbox at
http://127.0.0.1:8025. Mailpit is deliberately ephemeral demo infrastructure,
not a production sender.

Development defaults configure the native API with `Email:Enabled=true`, host
`127.0.0.1`, port `1025`, and no TLS. Production-like deployments should
configure the same `Email` options for an approved SMTP relay through
user-secrets/environment variables; never commit SMTP credentials.

The model cannot send email. It can produce an editable draft; **Approve &
Send** calls the deterministic API, which sends exactly the RM-reviewed values.

Configure the native API with local user-secrets. Use the same password as the
ignored `.env` file, but do not commit it:

```powershell
dotnet user-secrets --project backend/Crab.Api set 'AI:Postgres:Enabled' 'true'
dotnet user-secrets --project backend/Crab.Api set 'AI:Postgres:ConnectionString' 'Host=127.0.0.1;Port=5433;Database=crab_ai;Username=crab_app;Password=your-local-password'
dotnet user-secrets --project backend/Crab.Api set 'AI:Postgres:AutoMigrate' 'false'
```

Apply all current AI-store migrations, including audit, Day 7 knowledge, and
Day 9 productivity/action-identity migrations, with the connection string
supplied to the EF design-time factory:

```powershell
$env:AI__Postgres__ConnectionString = 'Host=127.0.0.1;Port=5433;Database=crab_ai;Username=crab_app;Password=your-local-password'
dotnet ef database update --project backend/Crab.Api/Crab.Api.csproj --startup-project backend/Crab.Api/Crab.Api.csproj
Remove-Item Env:AI__Postgres__ConnectionString
```

Verify the Docker database from Windows with any available `psql` client:

```sql
SELECT version();
CREATE EXTENSION IF NOT EXISTS vector;
SELECT extname, extversion FROM pg_extension WHERE extname = 'vector';
```

The API writes the `ai_audit_events` table only when enabled. Audit failure is
logged and does not replace a successful customer-facing answer. The audit
record contains provider/model/tool metadata, success, error type, and
duration; it does not store prompts, CRM payloads, retrieved chunks, or
secrets. The Day 7 knowledge schema is applied by the existing EF migration,
and the same PostgreSQL database stores the synthetic knowledge pack.

For development ingestion and retrieval probes, run from the repository root:

```powershell
dotnet run --project backend/Crab.Api -- --ingest-knowledge
dotnet run --project backend/Crab.Api -- --search-knowledge "quyền lợi sản phẩm bảo hiểm"
```

Ingestion uses `gemini-embedding-2` with 768 dimensions and requires the local
`AI:ApiKey` user-secret. Automated tests use deterministic fake embeddings and
do not call Gemini. The knowledge sources are synthetic demo content, not real
Bank A policy.

FlyEnv may remain installed for unrelated Windows tooling, but it is not a
CRAB runtime dependency. Do not start Debian/WSL PostgreSQL, discover a WSL IP,
or configure `netsh portproxy` for CRAB.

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

Start Docker first, then run the four CRAB applications natively. The MCP
server is a separate local process because the assistant's CRM tools consume
it over Streamable HTTP.

Terminal 1:

```powershell
docker compose up -d
```

Terminal 2:

```bash
dotnet watch --project backend/Crab.MockCrm --launch-profile https
```

Terminal 3:

```bash
dotnet watch --project backend/Crab.McpServer --launch-profile http
```

Terminal 4:

```bash
dotnet watch --project backend/Crab.Api --launch-profile https
```

Terminal 5:

```bash
dotnet watch --project frontend/Crab.Web --launch-profile https
```

The mock CRM is at https://localhost:7301. The local MCP endpoint is
http://localhost:7401/mcp and its health endpoint is
http://localhost:7401/health. The API is at https://localhost:7101, the web
application is at https://localhost:7201, and the status page is at
https://localhost:7201/system-status.
Mailpit's local inbox is http://127.0.0.1:8025.

The CRM request path is:

```text
Crab.Web -> HTTP -> Crab.Api -> HTTP -> Crab.MockCrm -> SQLite
```

For assistant CRM capability calls, the path is instead:

```text
Crab.Api agent -> MCP client -> http://localhost:7401/mcp -> Crab.McpServer -> ICrmClient -> Crab.MockCrm -> SQLite
```

`Crab.McpServer` is stateless. `AgentSession` owns conversation history and
`CrmConversationContext` owns only active customer, opportunity, and campaign
references. Do not put CRM payloads in either service's session state.

Verify the configured MCP server without sending a Gemini request:

```powershell
dotnet run --project backend/Crab.Api --launch-profile https -- --verify-crm-mcp
```

## Evaluation and demo readiness

Run the read-only readiness checks before a rehearsal or presentation:

```powershell
./scripts/demo-check.ps1
```

It validates local Docker services, pgvector/knowledge readiness, Mailpit,
Mock CRM, MCP tool discovery, the API, CUS-001, and the latest DemoCritical
evaluation result without printing credentials or calling Gemini. Use
`-LiveAi` only for an explicit quota-consuming DemoCritical evaluation.

Run a deliberate live evaluation only after normal build/test/format checks:

```powershell
dotnet run --project tools/Crab.Evaluation -- --profile demo-critical
dotnet run --project tools/Crab.Evaluation -- --profile full
```

See [evaluation and demo operations](evaluation.md) for scoring, report
storage, pace controls, and the internal drafting-time methodology.

To remove mutable local demo productivity state only, require both explicit
guards:

```powershell
./scripts/reset-demo.ps1 -ConfirmDemoReset -EnvironmentName Development
```

This reset does not recreate PostgreSQL, re-ingest knowledge, remove audit
rows, alter Mock CRM seed data, or clear Mailpit.

The AI audit path is:

```text
Crab.Api -> Npgsql -> 127.0.0.1:5433 -> Docker PostgreSQL + pgvector
```

The assistant reaches CRM facts through the MCP server, which then uses
`ICrmClient`. Agent sessions are in-memory and are lost when the API process
restarts.

The productivity path is intentionally separate from MCP:

```text
Agent -> typed draft/proposal artifact -> RM review/confirmation -> Crab.Api -> SMTP or PostgreSQL
```

Reminders are stored in PostgreSQL `rm_reminders` for the demo RM. They are not
Mock CRM records and are not created until the RM confirms the proposal.

All mock records are synthetic. To reset them:

1. Stop Crab.MockCrm.
2. Delete `backend/Crab.MockCrm/Data/crab-mock-crm.db`.
3. Restart Crab.MockCrm.

Development migrations and relative-date seed data recreate the database.

## Troubleshooting

### API unavailable on System Status

Confirm that Crab.Api is running with the https launch profile and that
https://localhost:7101/health returns HTTP 200.

System Status checks dependencies when the page opens and when **Refresh** is
selected. It shows the direct workspace CRM path separately from the assistant
MCP path: a Local CRM outage affects both paths, while an MCP-server outage
affects only the assistant path.

### CRM unavailable

Confirm that Crab.MockCrm is running at https://localhost:7301. If the mock CRM
is stopped, Crab.Api remains available but customer requests return a controlled
gateway error. Restart the mock CRM and retry the workspace search.

### MCP CRM unavailable

Confirm that `Crab.McpServer` is running at http://localhost:7401/health and
that its `McpCrm:Endpoint` configuration is `http://localhost:7401/mcp` for
Development. Assistant CRM requests fail safely when the MCP server or the
downstream mock CRM is unavailable; they must not invent customer facts.

### Missing Tailwind output

Run `npm ci --prefix frontend/Crab.Web`, then
`npm run css:build --prefix frontend/Crab.Web`. The expected output is
`frontend/Crab.Web/wwwroot/css/app.css`. The normal .NET build also runs the CSS
build and reports a clear error when node_modules is missing.
## Day 12–13 demo auth, speech, and attachments

Configure one shared development-only signing secret for the API and MCP server
without committing it:

```powershell
powershell -ExecutionPolicy Bypass -File scripts/setup-demo-auth.ps1
```

The helper generates a local key (or accepts `-SigningKey`), then stores the
same value in each project's .NET user-secrets. Both applications load their
own user-secrets even when launched directly from Rider. The API and MCP server
must use the same `DemoAuth:SigningKey`, issuer, and audience. The browser
keeps the signed token in tab-scoped `sessionStorage`.

Install the local multilingual Whisper small model before a live speech demo:

```powershell
pwsh scripts/setup-whisper.ps1
```

The model is intentionally not downloaded by normal build/test commands.

The assistant's live speech default is Browser SpeechRecognition when the
browser supports it. Browser recognition may use an online service provided by
the browser. Settings can select Gemini Live, which streams 16 kHz PCM directly
from the selected microphone to Gemini using a short-lived constrained session
token minted by `Crab.Api`; the API key and microphone audio do not pass through
CRAB. Settings can also select Local Whisper, which uses the installed
multilingual `ggml-small.bin` model and discards captured audio after
transcription. The microphone quick controls select the physical input,
language, and hold-to-record behavior; opening the controls starts the local
input-level preview.

The uploaded-audio transcription preference is separate from live dictation.
It selects the provider for temporary conversation audio attachments: Gemini
Transcribe (`gemini-3.5-transcribe`) or Local Whisper. Gemini accepts CRAB's
bounded WAV, MP3, M4A, OGG, and FLAC types; Local Whisper intentionally accepts
PCM WAV only. If `AI:ApiKey` is configured, an explicit smoke test can be run
with a small synthetic supported audio file; it is never part of normal tests:

```powershell
./scripts/gemini-transcribe-smoke.ps1 .\path\to\synthetic.m4a
```

The Gemini smoke path uploads bytes transiently through Gemini Files, invokes
the Gemini Interactions API, and deletes the temporary provider file before it
returns. CRAB retains only the process-local transcript. Do not use customer
recordings. Gemini Developer API availability and content handling depend on
current provider terms and limits; this is not a production banking privacy
claim.
