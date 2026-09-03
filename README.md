# CRAB

**Customer Relationship Assistant for Banking** is a .NET 10 prototype for a
relationship manager working with a small, synthetic CRM workspace. It shows
how an Assistant can combine current CRM facts, approved guidance, and
temporary supporting material without blurring their trust boundaries.

> This is a synthetic development demo, not a Bank A system or a production
> banking product.

![CRAB Assistant with CRM evidence and temporary PDF/audio context](docs/images/crab-assistant-workspace.png)

*The final Assistant workspace: CRM-grounded response, active temporary
attachments, and the Work / Follow-ups / Evidence rail.*

## What CRAB keeps distinct

| Source | Role in a response | Storage/lifecycle |
| --- | --- | --- |
| CRM | Current synthetic operational facts | Mock CRM owns the source data |
| Knowledge | Approved synthetic guidance | PostgreSQL + pgvector retrieval only |
| Attachments | User-provided supporting material | Process-local, conversation-owned, never RAG |
| Conversation | Current references and work products | Process-local; cleared on sign-out, New Conversation, or restart |

Attachments never become CRM facts or Knowledge. Their text is untrusted user
content, and they do not change roles, MCP capabilities, or approval rules.

## Delivered prototype

- Multi-role synthetic demo sign-in for Relationship Manager, Intern, and
  Branch Manager. The API issues signed short-lived tokens; the MCP server
  independently enforces a default-deny role-to-tool policy.
- CRM-backed Assistant with safe evidence, approved-Knowledge retrieval, Next
  Best Action, editable email/call-script drafts, and explicit email/reminder
  confirmation boundaries.
- Live dictation that always produces editable text: Browser
  SpeechRecognition (fast default), Gemini Live (selected-device multilingual
  streaming), or Local Whisper (local/private alternative).
- Temporary PDF, TXT, Markdown, and audio attachments. Uploaded audio uses the
  independently selected Gemini Transcribe or Local Whisper provider; raw audio
  is discarded after transcription.
- F5/route resume for the current process-local conversation, responsive
  Assistant layouts, and an Evaluation page with reviewable demo evidence.

## Local run

Prerequisites: .NET SDK 10.0.301 (or compatible .NET 10 feature band), Node,
Docker Desktop, Git, and a trusted ASP.NET Core development certificate.

```powershell
npm ci --prefix frontend/Crab.Web
dotnet restore CRAB.sln

Copy-Item .env.example .env
# Set CRAB_POSTGRES_PASSWORD in the ignored .env file.
docker compose up -d

powershell -ExecutionPolicy Bypass -File scripts/setup-demo-auth.ps1
```

Run the local services in separate terminals:

```powershell
dotnet watch --project backend/Crab.MockCrm --launch-profile https
dotnet watch --project backend/Crab.McpServer --launch-profile http
dotnet watch --project backend/Crab.Api --launch-profile https
dotnet watch --project frontend/Crab.Web --launch-profile https
```

Open <https://localhost:7201>. The documented synthetic demo account is
`rm-demo` / `crab-rm-2026`. See [development setup](docs/development-setup.md)
for Gemini, Whisper, Docker, smoke-test, and troubleshooting details.

## Verification

The final deterministic checkpoint is **205 tests**:

- 162 API tests
- 18 Mock CRM tests
- 25 Web tests

```powershell
npm run css:build --prefix frontend/Crab.Web
dotnet format CRAB.sln --verify-no-changes
dotnet build CRAB.sln --no-restore
dotnet test CRAB.sln --no-build
docker compose config --quiet
powershell -ExecutionPolicy Bypass -File scripts/demo-check.ps1
```

`CRAB-EVAL-v1` is an explicit, quota-consuming observation rather than a normal
test. The latest full observation was 25/26; its DemoCritical subset was 8/8.
`CRAB-DRAFT-v1`'s 82.8% drafting-time reduction is an historical internal
single-user result, not formal RM validation and not evidence for later speech
or attachment work.

## Architecture and boundaries

```text
Crab.Web -> Crab.Api -> ICrmClient/HTTP -> Crab.MockCrm -> SQLite
                         |
                         +-> Agent -> MCP CRM capabilities
                         +-> approved Knowledge retrieval
                         +-> process-local conversation attachments
```

CRM access remains behind `ICrmClient`; the Web app never accesses Mock CRM or
SQLite directly. Gemini Live sends selected-microphone PCM directly to Gemini
using a short-lived constrained token from the API—never the API key. Uploaded
audio follows a separate attachment path.

## Documentation by purpose

- [Project status](docs/PROJECT_STATUS.md) — verified final state and historical checkpoints
- [Architecture](docs/architecture.md) — component ownership and data flow
- [Scope](docs/scope.md) — current product boundary and deliberate exclusions
- [Development setup](docs/development-setup.md) — configuration and operations
- [Demo script](docs/demo-script.md) — presenter flow
- [Evaluation](docs/evaluation.md) — evaluation and drafting methodology
- [Post-freeze outlook](docs/roadmap.md) — deferred work only

## Intentional limits

CRAB has no real-bank adapter, production IAM/compliance controls, durable chat
or file retention, production Knowledge publishing workflow, images/vision/OCR,
or attachment RAG. It stores no raw microphone audio, uploaded raw audio, or
attachment content in browser storage.

**FINAL FEATURE FREEZE ACTIVE.**
