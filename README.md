# CRAB

**Customer Relationship Assistant for Banking.** CRAB is a .NET 10 prototype
of a workstation for bank relationship managers (RMs): a CRM workspace with a
Gemini-powered assistant. The assistant looks up customers through an MCP
server, answers product questions from approved knowledge only, and drafts
emails and next steps that the RM approves before anything is sent.

> Every customer, account and document here is synthetic. This is a learning
> project, not a production banking system.

![CRAB Assistant answering in English with CRM context, a Next Best Action and an email draft waiting for approval](docs/images/assistant.png)

*The Assistant after two questions about a synthetic customer. The context
strip shows who is in focus. The Work Rail on the right holds the generated
Next Best Action and an email draft awaiting approval.*

## What it does

- **CRM workspace.** Search customers; view holdings, interactions,
  opportunities and campaigns. Home flags overdue follow-ups and products
  maturing in the next 30 days.
- **Grounded assistant.** It reads CRM data only through five read-only MCP
  tools. Product and policy answers come from a pgvector knowledge base, and
  when nothing matches it says so. Each reply lists the tools and sources it
  used.
- **Human-approved actions.** The model has no tool that sends or saves
  anything. Next Best Action, email, call-script and reminder drafts each need
  an RM click.
- **Roles that hold.** Relationship Manager, Branch Manager and Intern demo
  sign-ins. The MCP server re-checks every call against a role/tool policy, so
  an Intern can't read opportunities even if the model asks.
- **Speech and attachments.** Dictation through the browser, Gemini Live or
  local Whisper. PDF, text and audio attachments are kept per conversation as
  untrusted context, never as CRM facts.
- **Measured.** A 26-case live evaluation set (latest: 25/26), plus a timed
  drafting study: 82.8% less drafting time in one internal run.

| | |
| --- | --- |
| ![Home with follow-up counters and the maturing-soon list](docs/images/home.png) | ![Customer workspace with a record open and the docked Assistant](docs/images/workspace.png) |
| *Home: follow-ups and products maturing soon* | *Workspace: customer record with the Assistant docked* |
| ![Relationship Insights with pipeline, product mix and recent activity](docs/images/insights.png) | ![Knowledge Center listing the synthetic guidance documents](docs/images/knowledge.png) |
| *Insights: computed in code, no LLM involved* | *Knowledge Center: the documents the Assistant can cite* |

## Stack

| Layer | Choice |
| --- | --- |
| UI | Blazor Web App (Interactive Server), Tailwind CSS v4 |
| API | ASP.NET Core 10, demo JWT auth, EF Core 10 |
| AI | Microsoft Agent Framework, `Microsoft.Extensions.AI`, Google Gemini (`gemini-3.5-flash-lite` / `gemini-4-hydrogen`) |
| Tools | Model Context Protocol server (stateless HTTP) |
| Data | Mock CRM on SQLite; PostgreSQL 18 + pgvector for knowledge, audit and reminders |
| Other | Whisper.net, MailKit + Mailpit, PdfPig, xUnit |

```text
Crab.Web ─► Crab.Api ─► ICrmClient ─► Crab.MockCrm (SQLite)
               │
               ├─► Agent ─► Crab.McpServer (role check) ─► ICrmClient
               ├─► Knowledge search (pgvector)
               └─► Email / reminders, only after RM approval
```

## Run it

You need the .NET 10 SDK, Node.js, Docker and a trusted dev certificate.

```powershell
npm ci --prefix frontend/Crab.Web
Copy-Item .env.example .env      # set CRAB_POSTGRES_PASSWORD
docker compose up -d
powershell -ExecutionPolicy Bypass -File scripts/setup-demo-auth.ps1
dotnet user-secrets --project backend/Crab.Api set "AI:ApiKey" "<gemini-key>"
```

See [development setup](docs/development-setup.md) for the database secret,
migrations and knowledge ingestion. Then start each service in its own
terminal:

```powershell
dotnet watch --project backend/Crab.MockCrm --launch-profile https
dotnet watch --project backend/Crab.McpServer --launch-profile http
dotnet watch --project backend/Crab.Api --launch-profile https
dotnet watch --project frontend/Crab.Web --launch-profile https
```

Open <https://localhost:7201> and sign in as `rm-demo` / `crab-rm-2026`.

**A five-minute tour:**

1. Open a customer from Home's "Maturing in the next 30 days" list.
2. Ask the Assistant *"Show me Nguyễn Văn An's open opportunities"*. It
   answers in the language you write in.
3. Ask for the best next step and a follow-up email, then edit and
   **Approve & Send**. The email arrives in Mailpit at <http://127.0.0.1:8025>.
4. Sign in as `intern-demo` / `crab-intern-2026` and ask for the same
   opportunities. CRAB explains that the role has no access, and the MCP
   server would reject the call anyway.

## Tests

The suite has 224 deterministic tests (API 176, Web 30, Mock CRM 18). They
use fakes and never call Gemini:

```powershell
dotnet test CRAB.sln
dotnet format CRAB.sln --verify-no-changes
```

Live-model evaluation is a separate, explicit step; see
[evaluation](docs/evaluation.md).

## Docs

- [Architecture](docs/architecture.md): components, an Assistant turn, MCP,
  RAG, auth, and what is stored where.
- [Development setup](docs/development-setup.md): configuration, ports,
  diagnostics and troubleshooting.
- [Evaluation](docs/evaluation.md): CRAB-EVAL-v1 and the drafting study.
- [Decisions](docs/decisions.md): why it is built this way.

## Limits

These are deliberately out of scope:

- a real bank CRM adapter;
- production identity and compliance;
- durable chat or file history;
- OCR and vision;
- RAG over attachments;
- CRM write operations.

Conversations live in server memory. They end with sign-out, a restart, or
after two idle hours.
