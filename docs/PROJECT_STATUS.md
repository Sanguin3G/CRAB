# CRAB Project Status

## Last inspected

2026-08-20. This status reflects the verified Day 7 preparation pass. The
repository now uses Docker Desktop for local PostgreSQL + pgvector; no
production RAG implementation has been started.

## Current milestone

Day 7 prep complete: the native Windows CRAB applications can reach the
Dockerized PostgreSQL 18.6 AI store at `127.0.0.1:5433`, pgvector 0.8.6 is
enabled, the existing Day 6 audit migration and real Gemini audit path work,
and the RAG implementation boundary is documented. The knowledge-base is
still empty apart from its placeholder README, so grounded product answers
remain future work.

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
- `vector` extension enabled for infrastructure preparation only. No knowledge
  tables, RAG migration, or embedding schema exists.

### RAG readiness

- `docs/rag-prep.md` records the package baseline, pgvector integration choice,
  Gemini embedding model/dimension, source-of-truth rules, domain shape,
  chunking/retrieval/testing policies, target demo, and unresolved questions;
- `vectorstore/knowledge-base/` contains only its placeholder README;
- the required insurance/product/policy knowledge for the Nguyễn Văn An
  suitability scenario is explicitly identified as missing. No authoritative
  policy content was invented.

### Workflow

- `AGENTS.md` defines purpose-based local commits, explicit staging, review
  gates, and the permanent no-automatic-push rule.

## Known limitations

- real Gemini requires `AI:ApiKey` through user-secrets or an environment
  variable;
- agent sessions remain process-local and disappear on API restart;
- the Docker password remains local-only in ignored `.env`/user-secrets;
- the real `gemini-embedding-2` request has not been run during prep;
- approved demo-safe product/policy source material has not been supplied;
- CRM data remains synthetic development data only.

## Deferred

- KnowledgeDocument/KnowledgeChunk production schema;
- chunking, ingestion, Gemini embeddings, vector retrieval, SearchKnowledge,
  grounding, citations, and RAG agent behavior;
- durable/encrypted chat history, Redis, context compaction, long-term memory,
  MCP, attachments, multimodal input, email, approvals, and multi-agent/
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
- EF: pass — existing `InitialAiAudit` migration applied; no Day 7 migration;
- Day 6 native regression: pass — real Economy Gemini calls resolved synthetic
  Nguyễn Văn An/CUS-001 from the exact punctuated prompt and retrieved two
  opportunities in the same session;
- Docker audit write: pass — eleven rows inspected with LLM/tool metadata only;
  prompts, CRM payloads, keys, and passwords were absent;
- `npm run css:build --prefix frontend/Crab.Web`: pass;
- `dotnet restore CRAB.sln`: pass;
- `dotnet build CRAB.sln`: pass, 0 warnings and 0 errors;
- `dotnet test CRAB.sln`: pass — 58 tests (40 API, 18 Mock CRM);
- `dotnet format CRAB.sln --verify-no-changes`: pass;
- no production RAG code, vector knowledge tables, alternate vector store, or
  Dockerized CRAB application was added.

## Next milestone

Supply approved synthetic/demo-safe insurance and policy knowledge, then begin
the separately planned Day 7 implementation with the documented chunking and
embedding API spike. Do not treat similarity as suitability and do not begin
from an empty knowledge base without approved content.
