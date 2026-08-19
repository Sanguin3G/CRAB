# CRAB Project Status

## Last inspected

2026-08-19. This status reflects the executable repository state after the
Day 6 stateful-agent and audit pass. The FlyEnv PostgreSQL check was repeated
after the service was re-enabled and completed successfully.

## Current milestone

Day 6 complete: Campaign is the third CRM context, the CRAB Assistant has a
real Agent Framework/Gemini path, CRM context survives natural Vietnamese
follow-ups within an AgentSession, and AI/tool operations can be durably
audited in the optional PostgreSQL AI store. The Blazor workstation supports
focused assistant layouts, compact navigation, quick appearance preferences,
AI defaults, and a dedicated `/assistant` CRAB Intelligence workspace.

## Implemented

### Repository and CRM

- .NET 10, ASP.NET Core controllers, OpenAPI, health checks, ProblemDetails,
  and Tailwind CSS v4;
- Blazor Interactive Server customer workspace with Overview, Interactions,
  Opportunities, and Campaigns tabs;
- separate `Crab.MockCrm` EF Core/SQLite application with deterministic
  synthetic customers, holdings, interactions, opportunities, campaigns, and
  campaign-customer targeting links;
- `Crab.Web -> Crab.Api -> ICrmClient/HTTP -> Crab.MockCrm -> SQLite` boundary;
- Campaign endpoints for all campaigns, one campaign, and campaigns for a
  customer, with explicit mapping into shared contracts;
- controlled CRM unavailable, timeout, bad-response, validation, and not-found
  behavior.

### Agent application

- one Microsoft Agent Framework `ChatClientAgent` as the CRAB agent;
- Google `Google.GenAI` adapted to `Microsoft.Extensions.AI.IChatClient`;
- typed `/api/chat` request/response contracts with blank and 2,000-character
  validation;
- allowlisted `Economy` and `Demo` profiles resolved from configuration;
- in-memory `ConversationId -> AgentSession` storage with multi-turn history;
- `search_customer`, `get_customer`, `get_customer_interactions`,
  `get_customer_opportunities`, and `get_customer_campaigns` CRM tools calling
  only `ICrmClient`;
- session-scoped `CrmConversationContext` in Agent Framework StateBag with
  `ActiveCustomerId`, `ActiveOpportunityId`, and `ActiveCampaignId` references;
- successful customer resolution sets `ActiveCustomerId` and clears stale
  opportunity/campaign references; CRM facts are always retrieved through
  `ICrmClient` rather than cached in session state;
- structured logs for conversation, profile/model, duration, and tool name;
- optional PostgreSQL-backed `ai_audit_events` storage for LLM and tool events;
- Agent Framework function-invocation audit callback and `IChatClient` audit
  decorator record success/failure, model/tool metadata, and duration without
  persisting prompts, CRM payloads, or secrets;
- Blazor assistant message list, safe Markdown rendering, composer,
  busy/error handling, reset action, and subtle response model metadata;
- `Docked`, `Focus`, and `Hidden` assistant layout modes without destroying the
  conversation component;
- expanded/compact desktop navigation rail with an anchored demo user menu;
- centered compact-rail navigation control and avatar-only compact user trigger;
- `/assistant` as an assistant-first intelligence route reusing the existing
  assistant panel and active CRM context;
- scoped `AssistantWorkspaceState` for conversation presentation state across
  `/workspace` and `/assistant` navigation. The API remains authoritative for
  `ConversationId` and the server-side `AgentSession`;
- separate CRM-readiness, model-profile, and active-customer metadata in the
  assistant header/context area;
- nested `Appearance -> System / Dark / Light` menu with immediate theme
  application and system-theme reaction;
- local `crab.user-preferences.v1` storage for theme, default model, and
  reasoning preference only;
- `/settings` AI surface for new-conversation defaults. The assistant no
  longer exposes a day-to-day model selector in its header.

### Documentation and tests

- runtime decision documented in ADR 0002; PostgreSQL AI audit boundary in ADR
  0003;
- Gemini key setup documented without committing secrets;
- deterministic fake-provider tests, including reasoning-option forwarding,
  CRM tool coverage, context reuse, and tool audit callbacks; normal tests do
  not call Gemini or require PostgreSQL.

## Current architecture

```text
Crab.Web
    -> HTTP
Crab.Api
    -> ICrmClient / HTTP
Crab.MockCrm
    -> EF Core
SQLite

Crab.Api
    -> ChatClientAgent
    -> IChatClient
    -> Google.GenAI / Gemini
    -> optional CrabAiDbContext / PostgreSQL
```

`Crab.Web` owns presentation state and calls only `Crab.Api`. `Crab.Api` owns
normalized contracts, CRM integration, the agent application service, typed
model-profile/reasoning resolution, in-memory sessions, and the AI audit
boundary. `Crab.Web` keeps
theme/default AI preferences in browser localStorage through a small typed
service; it does not store CRM records, chat history, agent state, responses,
or secrets. `Crab.MockCrm` owns EF entities, migrations, seed data, and SQLite.
Agent tools do not access the mock database directly.

## Known limitations

- Real Gemini requires `AI:ApiKey` through user-secrets or `AI__ApiKey`.
- Agent sessions are process-local and disappear on API restart.
- The requested model IDs are configuration-backed and allowlisted; Economy
  (`gemini-3.5-flash-lite`) was manually verified with the CRM tool sequence.
- PostgreSQL audit persistence is optional and fail-open for the customer
  response; persistence failures are logged. It is disabled by default.
- CRM data remains synthetic development data only.

## Deferred

- durable/encrypted chat history;
- Redis, context compaction, long-term memory, RAG, embeddings, pgvector, MCP,
  attachments, multimodal input, email, approvals, and
  multi-agent/workflow/harness architectures;
- real Bank A CRM integration and production security.

## Verification status

- `npm run css:build --prefix frontend/Crab.Web`: pass;
- `dotnet restore CRAB.sln`: pass;
- `dotnet build CRAB.sln`: pass, 0 warnings and 0 errors;
- `dotnet test CRAB.sln`: pass — 58 tests (40 API, 18 Mock CRM);
- `dotnet format CRAB.sln --verify-no-changes`: pass;
- manual HTTP check: pass — seeded Campaign data returned through `Crab.Api`
  and chat without a key returned a safe 503;
- rendered `/workspace`, `/assistant`, and `/settings` check: pass — assistant, Campaigns,
  compact-navigation markup, AI defaults surface, and no key are rendered;
- generated asset check: pass — flexible assistant width, uncapped message
  scrolling, nested appearance menu styles, and System theme media-query logic
  are present in served assets;
- FlyEnv PostgreSQL check: pass — existing PostgreSQL 18.4 is running at
  `127.0.0.1:5432` as local `root`; `crab_ai`, the EF migration table, and
  `ai_audit_events` are present. The database contained 60 audit events at the
  time of this check. PostgreSQL was not reinstalled and Docker was not used;
- native pgvector check: unavailable in this FlyEnv PostgreSQL installation;
  `pg_available_extensions` has no `vector` entry. No RAG schema or embedding
  work was started;
- rendered `/assistant` smoke check: pass - intelligence heading, assistant
  route link, separated context/model metadata, and no legacy combined profile
  badge are present;
- Playwright Edge pass: pass - verified `/assistant` and `/workspace` route
  navigation, expanded/compact navigation, avatar-only compact user control,
  Appearance submenu, theme switching, assistant hide/reopen, and the
  viewport-safe compact Appearance submenu;
- real Gemini manual call: pass — Economy / `gemini-3.5-flash-lite`; one
  conversation resolved CUS-001 and then retrieved opportunities, campaigns,
  and interactions through the same AgentSession; audit rows were inspected in
  PostgreSQL;
- context isolation manual check: pass — a new conversation did not inherit
  CUS-001.

## Next milestone

Resolve the native pgvector prerequisite before Day 7 RAG work, then design
encrypted durable conversation history and a provider evaluation boundary. Do
not begin RAG implementation automatically.
