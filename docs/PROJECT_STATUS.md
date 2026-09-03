# CRAB Project Status

## Day 13 final prototype implementation

Temporary conversation attachments are implemented: PDF, TXT, Markdown, and selected uploaded audio are processed in `Crab.Api`, then retained only as bounded process-local extracted text or transcripts tied to an authenticated user and conversation. Browser snapshots retain safe attachment references, not content. Attachments are untrusted supplemental material, not CRM, approved Knowledge, or RAG ingestion. New Conversation and sign-out delete the server conversation and its attachment bucket. Gemini Transcribe and Local Whisper reuse the Day 12 uploaded-audio provider preference; raw upload bytes are discarded after transcription. FINAL FEATURE FREEZE ACTIVE.

## Last inspected

2026-08-28. This status reflects the verified Day 12 authentication,
authorization, local speech remediation, multi-provider speech foundation, and
composer refinement. The
repository uses Docker Desktop for local PostgreSQL + pgvector and Mailpit, a
small synthetic end-to-end RAG path, a real local MCP boundary for assistant
CRM capabilities, and human-approved RM productivity actions.

## Current milestone

Day 12 implementation adds synthetic multi-role demo authentication, signed
bearer propagation, MCP-server default-deny CRM tool authorization, user-owned
ephemeral Assistant session deletion/isolation, and a local multilingual
Whisper.net speech endpoint plus a browser SpeechRecognition provider. Browser
dictation is the interactive default when the browser exposes the API; local
Whisper remains the private/offline fallback. Normal automated speech tests use
fake services and do not call Whisper or Gemini. The multilingual Whisper small
artifact is installed locally; a silent in-memory smoke request validated the
model path and endpoint, while spoken Vietnamese/English quality remains an
explicit manual check. A separate Gemini Transcribe seam is prepared for Day
13 audio attachments; attachments are not implemented in Day 12.

Current final-pass verification is green: Tailwind, format verification, a
zero-warning solution build, 187 deterministic tests (145 API, 18 Mock CRM,
24 Web), Docker configuration, and `scripts/demo-check.ps1`. An Edge manual
pass confirmed provider settings, login, browser capability detection,
microphone permission/device preview/input meter, click-to-toggle listening,
compact desktop/mobile composer controls, Escape-to-close, and no 360px
horizontal overflow. Real spoken Vietnamese/English/mixed Whisper and Gemini
transcription remain explicit developer checks rather than fabricated claims.

The final Day 12 web refinement makes About CRAB a concise, responsive product
overview with styled Assistant, Evaluation, and Knowledge Center actions. In
Browser dictation mode, interim speech text now paints directly in the browser
rather than taking a Blazor Server round trip for every update; only the final
result is committed to the editable draft. The active microphone has an
unambiguous pink recording state. Speech still never sends an Assistant request
automatically.

Day 10 proof work is complete for the demo scope. `CRAB-EVAL-v1` provides an
explicit real-Gemini evaluator, safe result snapshots, an Evaluation page,
provenance, readiness checks, and a guarded reset. `CRAB-DRAFT-v1` has an
interactive, repeatable runner and one published four-scenario internal
measurement: 82.8% human drafting-time reduction. This is an internal
single-user demonstration measurement, not formal validation with three
Relationship Managers.

Day 11 final product refinement is complete. The RM workspace now includes a
Today / Follow-ups projection, compact customer orientation, safe evidence
disclosure, language-adaptive convenience actions, and a coherent New
Conversation reset. Focus Assistant now uses a real adaptive Work / Follow-ups
/ Evidence rail; collapsing it removes its grid column so the conversation
reclaims the space. Docked Assistant remains rail-free, and narrow navigation
uses one coherent top-bar presentation regardless of the saved desktop mode.
Day 11.5 completed the verified integration fixes, deterministic RM read
surfaces, and documentation reconciliation before the final feature freeze was
restored. It did not change
the MCP, RAG, structured-artifact, reminder, email-approval, or evaluation
architecture.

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
- `vectorstore/knowledge-base/` contains eight explicitly synthetic Markdown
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
- each chat response includes a fresh `CrmContextSnapshot`. The Assistant
  current-context strip displays only its server-owned customer/opportunity/campaign
  references and clears with New Conversation;
- email/reminder audit excludes recipient, subject, body, credentials, raw
  SMTP responses, and raw chat/CRM payloads.

### Day 10 evaluation and demo readiness

- `tools/Crab.Evaluation` is an explicit live-Gemini runner; normal automated
  tests do not call external AI. `CRAB-EVAL-v1` contains 26 source-reviewed
  cases and eight `DemoCritical` cases covering CRM, RAG, CRM plus RAG,
  context/ambiguity, Vietnamese/no-diacritics/abbreviations, artifacts,
  unsupported knowledge, nonsense, and session isolation;
- each completed evaluation produces an immutable safe JSON snapshot and only
  then atomically publishes `artifacts/evaluation/latest.json`; `/evaluation`
  renders the current report with filters, expandable expected/observed case
  detail, and safe MCP/RAG/context provenance;
- chat responses now expose metadata-only tool evidence for the current turn;
  no CRM payload, prompt, hidden reasoning, embedding, secret, email body, or
  credential is added to evaluation output;
- CRM customer search normalizes Vietnamese diacritics, so the no-diacritics
  name path resolves the same synthetic customer; the evaluator also applies
  its no-tool assertion to the final turn rather than the entire prior
  conversation;
- read-only chat failures retain their current context and offer a retry
  control. Approved email/reminder actions remain outside that retry path;
- `scripts/demo-check.ps1` verifies local Docker, pgvector/knowledge, Mailpit,
  Mock CRM, MCP tool discovery, API, demo data, and the latest DemoCritical
  result without printing secrets. `scripts/reset-demo.ps1` is explicit,
  Development-only, and removes only demo reminders and CUS-001 action
  metadata;
- a second runtime provider remains deferred: `Microsoft.Extensions.AI` keeps
  the agent/provider boundary portable in principle, but a tested fallback
  requires an actual provider package, credentials, and tool-calling
  verification.
- `CRAB-DRAFT-v1` has a dedicated Evaluation-launched runner with persisted
  repeatable runs, prescribed alternating condition order, browser-monotonic
  wall-clock timing, five-second active-edit diagnostics, paste/interruption
  flags, a manual-entry fallback, and explicit server-validated publication.
  It stores aggregate field durations only—never keystrokes or clipboard
  content—and does not rerun Gemini when publishing onto the existing 26-case
  report.

### Workflow

- `AGENTS.md` defines purpose-based local commits, explicit staging, review
  gates, and the permanent no-automatic-push rule.
- `docs/codex-workflow.md` defines the cost-aware parent-agent and read-only
  specialist-subagent workflow.

## Known limitations

- real Gemini requires `AI:ApiKey` through user-secrets or an environment
  variable;
- assistant conversations are process-local and resumable across route changes
  and reloads through one opaque `sessionStorage` handle; the process-local
  snapshot disappears on Web/API restart, New Conversation, or sign-out;
- the Docker password remains local-only in ignored `.env`/user-secrets;
- synthetic demo knowledge is not authoritative Bank A policy;
- CRM data remains synthetic development data only.
- Mailpit is local/demo SMTP only. No real corporate SMTP integration,
  production authentication, durable chat history, or background reminder
  scheduler is implemented.
- `CRAB-DRAFT-v1` currently represents one internal evaluator across four
  synthetic scenarios. Formal three-RM productivity validation remains future
  pilot work.
- the latest small local observation met median latency targets, while P95 was
  5.63 seconds simple and 16.99 seconds complex, above both corresponding
  challenge thresholds; this is an observed provider/local-stack result, not
  an SLA claim.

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
- Day 10 evaluation: pass — the deliberately paced real-Gemini
  `CRAB-EVAL-v1` full run completed on 2026-08-25 with 26/26 scored cases
  passed (100.0%), context continuity 10/10, and Vietnamese robustness 9/9.
  Observed median simple/complex latency was 3.94s/6.48s; P95 was 5.63s/16.99s.
  Both P95 observations exceed their corresponding challenge thresholds and
  remain visible on the Evaluation page.
- Day 10 addendum: the Evaluation page now has explicit Evaluation identity,
  a checkmark navigation icon distinct from System Status, clear median/P95
  latency wording, a report reload label, methodology disclosure,
  interactive case-detail affordance, and an explicit zero-failure filter
  state. It continues to describe `26/26` as a pass rate for `CRAB-EVAL-v1`,
  not universal model accuracy.
- Day 10 drafting measurement: `CRAB-DRAFT-v1` is a reviewable four-scenario
  benchmark with participant attribution, full-scenario coverage validation,
  weighted aggregate reduction logic, report-detail support, and an
  Evaluation-launched smart timer. The current published run records 528.7
  seconds of manual wall-clock drafting and 90.7 seconds of CRAB generation
  plus human editing: 82.8% weighted human drafting-time reduction. It is an
  internal single-user demonstration measurement, not formal three-RM
  validation. The 60-WPM synthetic typing baseline remains a secondary,
  reproducible engineering comparison rather than human productivity evidence.
- Day 10 demo-check: pass — Docker PostgreSQL and Mailpit, pgvector and four
  documents/18 chunks, SMTP/UI reachability, Mock CRM, MCP health and five
  tools, API, CUS-001, and the latest DemoCritical result all passed.
- Day 10 browser verification: pass — Edge/Playwright opened `/evaluation`,
  verified the primary-sidebar link and real 26/26 report, then expanded the
  insurance-opportunity case to inspect expected checks and safe MCP/RAG/
  context evidence.
- Day 10 addendum browser verification: pass — Edge/Playwright confirmed the
  distinct Evaluation checkmark and System Status monitor icons, explicit
  Evaluation page identity, methodology disclosure, derived median/P95
  wording, case-detail affordance, and the empty Failures filter state.
- Day 10 smart-runner verification: pass — Tailwind build, solution build
  (0 warnings/errors), format verification, and 129 deterministic tests (102
  API, 18 Mock CRM, 9 Web) passed. The freshly built API served the safe
  public CRAB-DRAFT-v1 benchmark and Edge/Playwright confirmed the guided
  runner plus a measurement-free normal Assistant. Docker Compose configuration
  remains valid with PostgreSQL/pgvector and Mailpit healthy.

- Day 10 measurement publication: pass. `CRAB-DRAFT-v1` published one valid
  four-scenario internal run onto the existing 26/26 report without rerunning
  Gemini. The report shows 82.8% weighted human drafting-time reduction, 95.2%
  active-edit reduction, and a 50.6% 60-WPM synthetic comparison; the latter
  two remain secondary diagnostic/supporting metrics.

### Day 11 final product refinement

- Today / Follow-ups at `/today` is a small projection over existing active
  reminder persistence. It groups due and upcoming reminders, supports the
  existing deterministic Complete operation, and opens CRAB Assistant with a
  prefilled natural-language follow-up; it does not add a scheduler,
  notification worker, recurrence, or new reminder store.
- Focus Assistant now presents one compact current-context strip beside the
  conversation. Current CRM orientation is fetched through the
  existing Web-to-API projection, while the expanded evidence disclosure shows
  MCP tool names, knowledge sources, and references only—never CRM payloads or
  hidden reasoning.
- Focus Assistant also provides a real adaptive Work / Follow-ups / Evidence
  rail. Collapsing it removes its grid column so the conversation reclaims the
  width; Docked Assistant remains rail-free and narrow navigation uses one
  coherent top-bar presentation for either desktop navigation preference.
- Customer/workspace selection, chat-resolved customer orientation, and New
  Conversation share one reactive scoped workspace state while retaining their
  ownership boundary. New Conversation clears context references, chat
  orientation, session-local messages, and artifact action state; an explicit
  Workspace selection remains available for safe entity-bound Quick Actions.
- Contextual action buttons remain convenience prompts through the established
  agent path. They use Vietnamese by default and adapt to the RM's current
  English/Vietnamese input; no alternate business-action path was introduced.
- Day 11 verification: Tailwind build, solution build (0 warnings/errors),
  formatting, and 136 deterministic tests (107 API, 18 Mock CRM, 11 Web)
  passed. Edge verified Today handoff, collapsed/expanded Assistant context,
  safe evidence, language-adaptive actions, and New Conversation isolation.

### Day 11.5 integration hardening

- Customer-relative Quick Actions now retain the deliberate separation between
  Workspace selection and server-owned conversation context. When the
  conversation is new, their normal-language prompt explicitly carries the
  selected customer's display name and CRM ID rather than silently assigning
  conversation context.
- Assistant Context **Open record** uses `/workspace?customerId=...`; Customer
  Workspace then fetches and opens current CRM facts for that exact record.
  Work Rail **Open** and Evidence **Go to answer** now scroll to existing
  conversation targets without route navigation, API calls, or model calls.
- The Assistant describes the real human-approved Email Draft and Reminder
  Proposal flows without presenting internal function names to an RM. The
  composer supports Ctrl/Command+Enter to send while Enter remains a newline.
- At medium/narrow widths the Work Rail begins collapsed behind an explicit
  drawer control so it cannot cover the conversation; wide Focus mode retains
  the persistent right rail.
- The resumable Assistant session uses one opaque `sessionStorage` ID and a
  process-local Web snapshot for messages, artifacts, evidence, and CRM
  references. It is not durable chat history and is cleared by New
  Conversation, sign-out, browser-session end, or application restart.
- `/today` is the richer follow-up management surface: global workload counts,
  filters, search, safe edit/reschedule, confirmation-required Mark done,
  CompletedAt history, and Reopen. The Assistant rail remains a capped glance
  projection with Open and Mark done actions.
- Relationship Insights is a deterministic read-only CRM/reminder projection;
  Knowledge Center reads the persisted RAG catalog without exposing embeddings;
  About CRAB explains the RM-facing product and demo boundaries.
- Knowledge ingestion is current and idempotent: eight documents and 52
  chunks are persisted with the existing 768-dimensional embedding contract;
  an unchanged re-ingestion skipped all eight documents.
- The final local verification set passes 142 deterministic tests (112 API,
  18 Mock CRM, 12 Web) after the Day 11.5 changes. Edge smoke coverage also
  verified the entity-bound Quick Action, CRM response, F5 restoration,
  Work/Evidence in-place navigation, responsive rail, and mobile navigation.
- Assistant answers and structured work products now expose local Copy actions
  for the current rendered content, including edited email fields; these do
  not alter the human approval boundary for sending or creating reminders.
- The final bounded insurance regression pass kept `TopK=5`,
  `MaxCosineDistance=0.30`, `gemini-embedding-2`, and the eight-document,
  52-chunk corpus unchanged. It made category/product metadata matching
  case-insensitive, strengthened generic retrieval-query and
  attribute-reference instructions, and explicitly prevents CRM segment,
  wealth, holdings, campaign membership, or opportunity value from being
  treated as suitability proof.
- The final `CRAB-EVAL-v1` run completed on 2026-08-27 with 25/26 scored cases
  passed (96.2%), 10/10 context continuity, and 8/9 Vietnamese robustness.
  The targeted `crm-rag-insurance-sources` repair passed and DemoCritical
  passed 8/8. One non-DemoCritical standalone insurance-guidance case still
  retrieved an approved SME insurance source rather than the specifically
  expected `insurance-guidance` category; the evaluator was not weakened after
  the run. The prior 24/26 Day 11.5 snapshot and Day 10's immutable 26/26
  baseline remain preserved. Observed simple median/P95 latency was
  4.032s/13.071s and complex median/P95 was 5.191s/12.347s.

## Current boundary

**PRODUCT FEATURE FREEZE ACTIVE.** Preserve the MCP CRM capability boundary,
CRM/RAG source-of-truth split, human-approval boundary, evaluation
architecture, and small-corpus retrieval policy. Day 12–13 are for
understanding, rehearsal, and presentation; only a critical demo-blocking bug
or factual documentation correction may reopen implementation.
