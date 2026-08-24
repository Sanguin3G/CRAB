# CRAB Project Status

## Last inspected

2026-08-24. This status reflects the verified Day 9 implementation pass. The
repository uses Docker Desktop for local PostgreSQL + pgvector and Mailpit, a
small synthetic end-to-end RAG path, a real local MCP boundary for assistant
CRM capabilities, and human-approved RM productivity actions.

## Current milestone

Day 9 implementation complete for the demo scope: grounded CRM/RAG reasoning
can return typed Next Best Action, email draft, call script, and reminder
proposal artifacts; the RM explicitly approves email delivery or reminder
creation; and deterministic API paths then use SMTP/Mailpit or PostgreSQL.

## Implemented

### Repository, CRM, and infrastructure

- .NET 10, ASP.NET Core controllers, OpenAPI, health checks, ProblemDetails,
  and Tailwind CSS v4;
- Blazor Interactive Server customer workspace with Overview, Interactions,
  Opportunities, and Campaigns tabs;
- separate `Crab.MockCrm` EF Core/SQLite application with deterministic
  synthetic customers, holdings, interactions, opportunities, campaigns, and
  campaign-customer targeting links;
- stable `Crab.Web -> Crab.Api -> ICrmClient/HTTP -> Crab.MockCrm -> SQLite`
  boundary;
- `Crab.McpServer`, using stateless Streamable HTTP at local `/mcp`, exposes
  the five allowlisted CRM read tools: customer search/details, interactions,
  opportunities, and campaigns;
- the assistant consumes those CRM capabilities through an MCP client, not the
  old direct CRM function path; `Crab.McpServer` reuses `ICrmClient` and never
  accesses Mock CRM SQLite directly;
- Agent Framework/Gemini CRM tools and session-scoped customer/opportunity/
  campaign references;
- optional Day 6 `ai_audit_events` persistence with metadata-only audit rows;
- repository-root `compose.yaml` using
  `pgvector/pgvector:0.8.6-pg18-trixie`, localhost-only port `5433`, healthcheck,
  and named volume `crab-postgres-data`;
- Docker PostgreSQL is the CRAB AI runtime target. FlyEnv remains installed but
  is not a CRAB dependency; WSL PostgreSQL, WSL IP discovery, and portproxy are
  not used;
- existing `InitialAiAudit` migration applied unchanged to Docker PostgreSQL;
- `vector` extension enabled through the shared Npgsql data source; knowledge
  persistence uses `knowledge_documents` and `knowledge_chunks` with
  `vector(768)` embeddings.

### Day 7 RAG implementation

- `docs/rag-prep.md` records the implementation decisions and verification
  results;
- `vectorstore/knowledge-base/` contains four explicitly synthetic Markdown
  sources plus a JSON manifest;
- ingestion is idempotent by source key, SHA-256 content hash, model, and
  dimension;
- `search_knowledge` retrieves accepted source evidence on demand. CRM remains
  the source of current customer/opportunity facts, and retrieved chunks are
  not stored in conversation context;
- the insurance suitability demo cites its synthetic sources and reports the
  missing CRM suitability attributes instead of asserting a final decision;
- unsupported yacht-financing knowledge returns an explicit no-evidence
  response.

### Day 7 hardening pass

- the assistant composer has one derived send lifecycle. Its input, Send
  button, busy indicator, disabled state, cursor, and ARIA labels change
  together; no delayed visual reset is used;
- `ChatResponse` returns structured source metadata for the current
  `search_knowledge` run only. The Web UI renders concise source cards with
  product/guidance metadata, a synthetic-demo label, and a secondary source
  reference disclosure;
- a live API and browser trace found no doubled spaces in provider/API text,
  and the Markdown renderer does not transform whitespace or justify prose.
  No unsafe global whitespace normalizer was added.
- when optional PostgreSQL storage is disabled, the API now starts with a
  no-evidence knowledge search rather than constructing pgvector services
  without their required DbContext factory; a dedicated host-startup test pins
  that CI configuration.

### Day 9 RM productivity loop

- turn-scoped typed artifacts: Next Best Action, editable Email Draft, Call
  Script, and Reminder Proposal; they are presentation tools only and do not
  mutate CRM, send email, or persist reminders;
- the agent has no `send_email` capability. The Web renders email fields as an
  accessible editable form; **Approve & Send** submits the exact RM-edited
  recipient, subject, and body to a deterministic API endpoint;
- confirmed email and reminder artifacts retain their completed state when the
  Assistant is remounted between Customer Workspace and CRAB Intelligence.
  PostgreSQL also correlates actions by conversation/artifact ID so repeated
  approval cannot send the email again or create a duplicate reminder row;
- `IEmailSender` isolates SMTP delivery. `MailKitEmailSender` opens a bounded
  SMTP connection per low-volume delivery; Development uses Docker Mailpit at
  `127.0.0.1:1025` with its inbox at `127.0.0.1:8025`;
- the masked CRM email is not converted into a sendable address. Email drafts
  start with an empty recipient and require an RM-provided valid address;
- `rm_reminders` is CRAB PostgreSQL productivity state, with explicit
  create/list-active/complete operations and metadata-only audit events;
- each chat response includes a fresh `CrmContextSnapshot`. The assistant
  Context Rail displays only its server-owned customer/opportunity/campaign
  references and clears with New Conversation;
- email/reminder audit excludes recipient, subject, body, credentials, raw
  SMTP responses, and raw chat/CRM payloads.

### Workflow

- `AGENTS.md` defines purpose-based local commits, explicit staging, review
  gates, and the permanent no-automatic-push rule.
- `docs/codex-workflow.md` defines the cost-aware parent-agent and read-only
  specialist-subagent workflow.

## Known limitations

- real Gemini requires `AI:ApiKey` through user-secrets or an environment
  variable;
- agent sessions remain process-local and disappear on API restart;
- the Docker password remains local-only in ignored `.env`/user-secrets;
- synthetic demo knowledge is not authoritative Bank A policy;
- CRM data remains synthetic development data only.
- Mailpit is local/demo SMTP only. No real corporate SMTP integration,
  authentication, durable agent session, or background reminder scheduler is
  implemented.

## Deferred

- broader retrieval evaluation and threshold calibration beyond the Day 7
  manual probe set;
- production approval/review workflows for knowledge sources;
- durable/encrypted chat history, Redis, context compaction, long-term memory,
  attachments, multimodal input, corporate email providers, a reminder
  scheduler/action center, and multi-agent/workflow/harness architectures;
- real Bank A CRM integration and production security.

## Verification status

- Docker Desktop: pass — 4.87.0, engine 29.7.2, Compose 5.4.0;
- `docker run --rm hello-world`: pass using an isolated client config because
  the normal local Docker credential helper has a profile-directory permission
  issue;
- `docker compose config`: pass;
- Docker image/container: pass — `pgvector/pgvector:0.8.6-pg18-trixie`,
  PostgreSQL 18.6, healthy on `127.0.0.1:5433`;
- Windows connectivity: pass before/after container restart and after one
  Docker Desktop restart;
- pgvector: pass — extension 0.8.6 enabled; temporary `vector(3)` nearest-
  neighbor smoke test returned expected ID `1`; no permanent smoke table;
- persistence: pass — vector extension, EF history, `ai_audit_events`, and
  audit count survived `docker compose down` followed by `up` without `-v`;
- EF: pass — existing `InitialAiAudit` plus
  `20260820040838_Day7KnowledgePersistence` applied;
- Day 6 native regression: pass — real Economy Gemini calls resolved synthetic
  Nguyễn Văn An/CUS-001 from the exact punctuated prompt and retrieved two
  opportunities in the same session;
- Docker audit write: pass — 21 rows inspected with LLM/tool metadata only;
  prompts, CRM payloads, keys, and passwords were absent;
- Knowledge ingestion: pass — four documents and 18 chunks persisted with
  `gemini-embedding-2` / 768-dimensional vectors; unchanged re-ingestion
  skipped all four documents;
- Retrieval: pass — exact pgvector cosine search with `TopK=5` and an initial
  `MaxCosineDistance=0.40`; relevant probes stayed at or below 0.3857 while
  the unsupported yacht probe was rejected at 0.4127;
- Native Day 7 demo: pass — CRM customer and opportunity facts were combined
  with insurance evidence, source references were included, and the
  unsupported yacht question returned no-evidence behavior;
- Day 7 hardening: pass — fast, multi-tool, and API-unavailable browser flows
  kept the Send button's actual and visual states synchronized; source cards
  rendered structured, synthetic source metadata;
- Docker persistence after real ingestion: pass — knowledge counts, vector
  extension, EF schema, and audit rows survived `down`/`up` without `-v`;
- `npm run css:build --prefix frontend/Crab.Web`: pass;
- `dotnet restore CRAB.sln`: pass;
- `dotnet build CRAB.sln`: pass, 0 warnings and 0 errors;
- `dotnet test CRAB.sln`: pass — 85 tests (62 API, 18 Mock CRM, 5 Web);
- `dotnet format CRAB.sln --verify-no-changes`: pass;
- GitHub Actions CI: pass — run #13 verified Tailwind, Release build, 85 tests,
  and formatting with PostgreSQL disabled;
- no alternate vector store or Dockerized CRAB application was added; no
  HNSW/IVFFlat index, hybrid search, reranker, or long-term retrieved-context
  memory was added.
- MCP tool-discovery/invocation integration test: pass — a test-hosted server
  exposed exactly the five CRM tools and a client invoked `search_customer`
  through the protocol boundary;
- MCP agent/context regression: pass — agent CRM tools call the MCP client;
  customer, unambiguous insurance opportunity, and unambiguous campaign
  references are set safely, ambiguous results do not select a reference, and
  MCP failures preserve existing context;
- Day 8 build/test/format: pass — `dotnet build CRAB.sln` (0 warnings/errors),
  `dotnet test CRAB.sln` (91 tests: 68 API, 18 Mock CRM, 5 Web), and
  `dotnet format CRAB.sln --verify-no-changes`.
- Native Day 8 MCP/Gemini smoke: pass — live `Crab.Api` connected to
  `Crab.McpServer` over Streamable HTTP for customer, opportunity, and campaign
  calls; the insurance-suitability turn combined CRM and RAG evidence with
  source metadata and limitations; the yacht and nonsense controls remained
  grounded. MCP server and API telemetry recorded MCP tool invocation without
  logging secrets or raw CRM payloads.
- System Status dependency check: pass — the page live-probes the direct Local
  CRM adapter and the MCP server's required CRM tool surface on initial load or
  Refresh. It renders separate workspace and assistant CRM paths, so a stopped
  Mock CRM is shown in both Local CRM steps while a stopped MCP server affects
  only the assistant MCP step.
- Day 9 migrations: pass — `20260824085925_Day9Productivity` and
  `20260824100639_Day9ArtifactActionIdempotency` applied to the Docker
  PostgreSQL database; `rm_reminders` and metadata-only
  `approved_email_actions` exist alongside the existing audit and knowledge
  tables.
- Mailpit: pass — `axllent/mailpit:v1.30.7` healthy with localhost-only SMTP
  `127.0.0.1:1025` and inbox `127.0.0.1:8025`.
- Day 9 deterministic email smoke: pass — a browser-edited synthetic recipient,
  subject, and body were sent only after **Approve & Send**; Mailpit displayed
  those exact values.
- Day 9 reminder smoke: pass — a reminder proposal displayed a concrete local
  date/time, did not persist until **Create reminder**, then persisted with
  `CUS-001` and appeared in the active list.
- Day 9 browser smoke: pass — Playwright verified typed next-action, email,
  call-script, and reminder artifacts; the Context Rail displayed CUS-001 and
  New Conversation cleared it. A sent email and created reminder remained
  visibly completed and disabled after Assistant → Customer Workspace →
  Assistant navigation.
- Conversational customer lookup regression: pass — the exact Vietnamese demo
  prompt resolves Nguyễn Văn An/CUS-001 through MCP even when the model passes
  the surrounding conversational phrase to CRM search.
- Day 9 code verification: pass — CSS build, restore, and solution build
  completed with 0 warnings/errors; the final deterministic test suites pass
  104 tests (78 API, 18 Mock CRM, 8 Web); format verification passed.

## Next milestone

Day 10 should begin with evaluation/reporting and the explicitly deferred
action surface only. Keep the MCP CRM capability boundary, CRM/RAG
source-of-truth split, human-approval boundary, and small-corpus retrieval
threshold intact unless new evidence justifies change.
