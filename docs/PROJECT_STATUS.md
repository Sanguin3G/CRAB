# CRAB Project Status

## Last inspected

2026-08-24. This status reflects the verified Day 8 implementation pass. The
repository uses Docker Desktop for local PostgreSQL + pgvector, a small,
synthetic end-to-end RAG path, and a real local MCP boundary for assistant CRM
capabilities.

## Current milestone

Day 8 implementation complete for the demo scope: native Windows CRAB
applications reach the Dockerized PostgreSQL 18.6 AI store at
`127.0.0.1:5433`; pgvector 0.8.6 is enabled; deterministic ingestion and exact
cosine retrieval work; the Agent Framework combines CRM facts with accepted
knowledge evidence; and its CRM capability path now calls a real local MCP
server.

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

## Deferred

- broader retrieval evaluation and threshold calibration beyond the Day 7
  manual probe set;
- production approval/review workflows for knowledge sources;
- durable/encrypted chat history, Redis, context compaction, long-term memory,
  attachments, multimodal input, email, approvals, and multi-agent/
  workflow/harness architectures;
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

## Next milestone

Day 9 should begin with only the next explicitly approved productivity feature.
Keep the MCP CRM capability boundary, CRM/RAG source-of-truth split, and
small-corpus retrieval threshold intact unless new evidence justifies change.
