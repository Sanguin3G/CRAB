# CRAB

CRAB means **Customer Relationship Assistant for Banking**. It is a .NET 10 mock project for exploring a small, understandable foundation for banking relationship assistance.

## Current phase

Day 13 final prototype implementation is complete and the final feature freeze
is active. The current live `CRAB-EVAL-v1` observation passed 25 of 26 scored
cases (96.2%); the targeted DemoCritical profile passed 8 of 8. Context
continuity was 10/10 and Vietnamese robustness was 8/9 in the full run. The
previous 24/26 Day 11.5 observation and Day 10's 26/26 observation remain
immutable historical snapshots. One four-scenario
internal `CRAB-DRAFT-v1` observation measured an 82.8% weighted human
drafting-time reduction. This is an internal single-user demonstration result;
formal three-RM validation remains pilot work.

The current implementation includes:

- synthetic multi-role demo authentication with Relationship Manager, Intern,
  and Branch Manager accounts; roles come from API-owned configuration and a
  signed short-lived token;
- MCP CRM tool authorization enforced by the MCP server with a default-deny
  role matrix;
- local multilingual Whisper small speech-to-text foundation from browser
  microphone capture into the editable Assistant composer; speech never sends
  automatically;
- temporary conversation-owned PDF, TXT, Markdown, and uploaded-audio attachments;
- Gemini Transcribe and Local Whisper uploaded-audio routing; raw audio is discarded after transcription;
- attachment content is process-local supplemental context only: it is not CRM, approved Knowledge, or RAG ingestion;

- ASP.NET Core controller-based API;
- Blazor Web App with global Interactive Server rendering;
- shared customer contracts;
- Tailwind CSS v4;
- health checks and built-in OpenAPI;
- API and mock CRM integration tests;
- System/Dark/Light appearance preferences through the bottom user menu;
- compact or expanded navigation rail;
- Docked, Focus, and Hidden CRAB Assistant layouts;
- assistant-first CRAB Intelligence workspace at `/assistant`, reusing the
  same conversation presentation state as `/workspace`;
- a compact, collapsible Assistant workspace-context surface that preserves
  the chat canvas while keeping the actual conversation references, current
  CRM orientation, and contextual actions inspectable;
- Copy actions for assistant answers and structured Next Best Action, email,
  call-script, and reminder work products; copying remains separate from
  consequential Approve & Send and Create reminder actions;
- a Focus Assistant right work rail for current artifacts, prioritized
  follow-ups, and safe evidence; collapsing it gives the conversation the
  reclaimed width, while Docked Assistant stays compact and rail-free;
- contextual Assistant quick actions that follow the RM's Vietnamese or
  English working language without bypassing the normal agent path; when only
  Workspace selection is known, their prompt includes the selected name and
  CRM ID rather than assuming conversation context;
- deterministic customer-record handoffs through `/workspace?customerId=...`,
  plus route-free Work Rail/Evidence links that return to the existing
  conversation item;
- a Today / Follow-ups workspace at `/today`, projected from persisted
  reminders with global workload counts, filtering, safe edit/reschedule,
  confirmation-required **Mark done**, history, and explicit **Ask CRAB**
  handoff;
- a richer `/today` management workspace with real workload counts, filters,
  search, edit/reschedule, confirmation-required completion, history, and
  reopen;
- an operational RM Workspace Home, deterministic `/relationship-insights`
  portfolio projection, read-only `/knowledge` catalog, and RM-facing `/about`
  product explanation;
- process-local ephemeral conversation resume across route changes and F5 via
  one opaque `sessionStorage` handle; New Conversation and sign-out clear it,
  and no durable chat history is stored;
- AI defaults under Settings, with Economy and Demo model profiles plus typed
  reasoning preferences;
- safe Markdown assistant responses and independently scrolling chat;
- synthetic SQLite-backed Crab.MockCrm;
- HTTP path Crab.Web -> Crab.Api -> Crab.MockCrm;
- customer search, selection, masked profile details, and product maturity states;
- read-only customer interactions and opportunities across the workspace tabs;
- controlled CRM unavailable and timeout responses;
- safe LocalMock provider status and source metadata for customer details;
- Agent Framework CRM tools for customer, interaction, opportunity, and
  campaign reads;
- a standalone local `Crab.McpServer` exposing the assistant's CRM read tools
  over stateless Streamable HTTP; the agent consumes those MCP capabilities;
- session-scoped CRM entity references for Vietnamese multi-turn follow-ups;
- optional PostgreSQL `ai_audit_events` persistence for LLM and tool metadata;
- deterministic ingestion of explicitly synthetic demo knowledge into Docker
  PostgreSQL + pgvector;
- on-demand `search_knowledge` retrieval with source metadata, no-evidence
  behaviour, and CRM-plus-knowledge suitability grounding;
- grounded-source cards and a synchronized assistant composer lifecycle;
- structured Next Best Action, editable email draft, call script, and reminder
  proposal artifacts;
- explicit RM approval before deterministic SMTP email delivery; local/demo
  delivery uses Mailpit and every email address remains synthetic;
- persisted active/complete RM reminders in the CRAB PostgreSQL application
  store, plus an Assistant Work Rail backed by server-owned references;
- GitHub Actions CI.

Production knowledge approval, Redis, authentication, durable chat history,
and broader retrieval evaluation remain deferred. Docker PostgreSQL with
pgvector is the local AI audit and knowledge store; its schema includes the
Day 6 audit table, Day 7 knowledge tables, and Day 9 reminder table.

## Repository structure

```text
backend/Crab.Api/           ASP.NET Core controller-based API
backend/Crab.Contracts/     Dependency-free shared contracts
backend/Crab.Api.Tests/     API integration and adapter tests
backend/Crab.MockCrm/       Synthetic ASP.NET Core CRM with SQLite
backend/Crab.MockCrm.Tests/ Mock CRM endpoint and SQLite tests
backend/Crab.McpServer/      Local MCP server for CRM capability access
frontend/Crab.Web/          Blazor Web App with global Interactive Server
tools/Crab.Evaluation/       Explicit live-Gemini evaluation runner
vectorstore/knowledge-base/ Synthetic RM knowledge sources and manifest
data/                       Reserved synthetic/sample data location
docs/                       Architecture, setup, scope, and future proposals
```

See TRAINING_PLAN.md, DAILY_SCHEDULE.md, references.md, and docs/repo-structure.md.

## Documentation

- [Current project status](docs/PROJECT_STATUS.md)
- [Architecture](docs/architecture.md)
- [Scope](docs/scope.md)
- [Development setup](docs/development-setup.md)
- [Day 7 RAG record](docs/rag-prep.md)
- [MCP integration](docs/mcp.md)
- [Evaluation and demo operations](docs/evaluation.md)
- [Human-approved communication decision](docs/decisions/0006-human-approved-outbound-communication.md)
- [Demo script](docs/demo-script.md)
- [Post-freeze outlook](docs/roadmap.md)
- [Repository structure](docs/repo-structure.md)
- [CRM API notes](docs/crm-api-notes.md)
- [Architecture decisions](docs/decisions/)
- [Codex orchestration workflow](docs/codex-workflow.md)

## Prerequisites

- .NET SDK 10.0.301 or a compatible .NET 10 feature band
- Node.js and npm
- Git
- A trusted local ASP.NET Core HTTPS development certificate

Docker Desktop is required for the local AI audit and knowledge store. CRAB
applications stay native Windows processes; PostgreSQL + pgvector and Mailpit
run in Docker.

## Initial setup

```bash
npm ci --prefix frontend/Crab.Web
npm run css:build --prefix frontend/Crab.Web

dotnet restore CRAB.sln
dotnet build CRAB.sln
dotnet test CRAB.sln
```

Start local infrastructure before running the native applications:

```powershell
Copy-Item .env.example .env
# Set CRAB_POSTGRES_PASSWORD in the ignored .env file.
docker compose up -d
docker compose ps
```

The database is available to native Windows processes at
`127.0.0.1:5433`. Configure `AI:Postgres:Enabled` and
`AI:Postgres:ConnectionString` through user-secrets or environment variables;
never commit the password. See [development setup](docs/development-setup.md)
for the exact commands.

Mailpit receives local/demo SMTP mail at `127.0.0.1:1025`; its inbox is
available at http://127.0.0.1:8025. It is not a production mail system.

## Development

Use five terminals from the repository root.

Terminal 1:

```bash
dotnet watch --project backend/Crab.MockCrm --launch-profile https
```

Terminal 2:

```bash
dotnet watch --project backend/Crab.McpServer --launch-profile http
```

Terminal 3:

```bash
dotnet watch --project backend/Crab.Api --launch-profile https
```

Terminal 4:

```bash
dotnet watch --project frontend/Crab.Web --launch-profile https
```

Terminal 5:

```bash
npm run css:watch --prefix frontend/Crab.Web
```

Expected URLs:

- Mock CRM: https://localhost:7301
- Mock CRM health: https://localhost:7301/health
- Mock CRM customers: https://localhost:7301/api/customers
- Mock CRM interactions: https://localhost:7301/api/customers/CUS-001/interactions
- Mock CRM opportunities: https://localhost:7301/api/customers/CUS-001/opportunities
- MCP server health: http://localhost:7401/health
- MCP endpoint: http://localhost:7401/mcp
- API: https://localhost:7101
- API health: https://localhost:7101/health
- System information: https://localhost:7101/api/system/info
- OpenAPI JSON: https://localhost:7101/openapi/v1.json
- Web: https://localhost:7201
- Workspace: https://localhost:7201/workspace
- CRAB Intelligence: https://localhost:7201/assistant
- Evaluation: https://localhost:7201/evaluation
- Drafting measurement: https://localhost:7201/evaluation/drafting
- System Status: https://localhost:7201/system-status
- Mailpit inbox: http://127.0.0.1:8025

The request path is:

```text
Crab.Web -> HTTP -> Crab.Api -> HTTP -> Crab.MockCrm -> SQLite
```

Assistant CRM capability calls instead follow:

```text
Crab.Api agent -> MCP client -> Crab.McpServer -> ICrmClient -> Crab.MockCrm -> SQLite
```

Crab.Api and Crab.Web never access the SQLite database directly.

The current CRM provider is `LocalMock`, displayed as **Local CRM Simulation**. All records are synthetic development data and contain no real customer, account, contact, or banking information. Customer details include safe logical source metadata so future grounded responses can identify the originating system and endpoint without exposing internal hosts or database paths.

The provider status endpoint is `https://localhost:7101/api/crm/status`. A future `BankACrmClient` can replace `MockCrmClient` behind `ICrmClient` after the real sandbox contract and authentication are verified.

## Tests and formatting

```bash
dotnet test CRAB.sln
dotnet format CRAB.sln --verify-no-changes
```

The mock CRM creates backend/Crab.MockCrm/Data/crab-mock-crm.db during Development. All records are synthetic. To reset it:

1. Stop Crab.MockCrm.
2. Delete backend/Crab.MockCrm/Data/crab-mock-crm.db.
3. Restart Crab.MockCrm.

Development migrations and relative-date seed data will recreate the database.

## Configuration and secrets

.env.example contains the Docker Compose password placeholder plus optional
future configuration names. Do not commit .env, API keys, CRM tokens, LLM
credentials, database passwords, customer information, or API exports.

Local API secrets use .NET Secret Manager or process environment variables;
deployment-specific secret storage remains future work. The current mock CRM
has no authentication.

For the synthetic demo, run
`powershell -ExecutionPolicy Bypass -File scripts/setup-demo-auth.ps1` once.
It stores one generated `DemoAuth:SigningKey` in the API and MCP projects'
local user-secrets; the key is never committed. The login screen offers these
server-configured demo accounts: `rm-demo` / `crab-rm-2026`, `intern-demo` /
`crab-intern-2026`, and `branch-manager-demo` / `crab-manager-2026`. These
credentials are synthetic development conveniences, not production
authentication.

Live dictation defaults to Browser SpeechRecognition when the current browser
supports it; it provides near-real-time interim text and may use an online
browser-provided service. Settings can switch to Local Whisper.net 1.9.1 for
the local/private alternative. Run `pwsh scripts/setup-whisper.ps1` before a
Local Whisper demo; the multilingual GGML Whisper small model is stored under
`artifacts/models/whisper/` and ignored by Git. Speech only updates the
editable composer—it never sends a message automatically.

Settings selects the uploaded-audio attachment provider: Gemini Transcribe
(`gemini-3.5-transcribe`) or Local Whisper. Gemini accepts the bounded WAV,
MP3, M4A, OGG, and FLAC attachment types; Local Whisper intentionally accepts
PCM WAV only. CRAB uploads audio to Gemini Files only for transcription through
the Gemini Interactions API, deletes that temporary provider file immediately,
and retains only the conversation-owned transcript. With a configured
`AI:ApiKey`, use `./scripts/gemini-transcribe-smoke.ps1 .\synthetic.m4a` for an
explicit, quota-consuming synthetic-audio smoke test; normal builds and tests
never call Gemini transcription.

## Git workflow

Follow the purpose-based local-commit workflow in `AGENTS.md`: stage explicit
reviewed paths, commit one verified coherent change at a time, and never push
automatically. Use Conventional Commit messages such as:

```text
feat(mock-crm): add SQLite customer data service
feat(customers): connect CRAB customer lookup flow
test(customers): cover CRM search and maturity filtering
docs: update CRM API notes
```

## Deferred beyond the prototype

1. Real CRM API connectivity and provider replacement.
2. Production authentication, security controls, retention, and approved
   knowledge governance.
3. Durable conversation history and broader multi-RM validation/retrieval
   evaluation.

See docs/architecture.md, docs/development-setup.md, docs/scope.md, docs/crm-api-notes.md, docs/integration-proposal.md, and docs/demo-script.md.
