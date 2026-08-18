# CRAB Project Status

## Last inspected

2026-08-18. This status reflects the executable repository state after the
Day 5 implementation pass.

## Current milestone

Day 5 P0 plus assistant-workspace polish complete: Campaign is the third CRM
context, the CRAB Assistant has a real Agent Framework/Gemini path, and the
Blazor workstation now supports focused assistant layouts, compact navigation,
quick appearance preferences, AI defaults, and a dedicated `/assistant` CRAB
Intelligence workspace.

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
- `search_customer` and `get_customer_campaigns` CRM tools calling only
  `ICrmClient`;
- session-scoped `ActiveCustomerId` in Agent Framework StateBag;
- structured logs for conversation, profile/model, duration, and tool name;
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

- runtime decision documented in ADR 0002;
- Gemini key setup documented without committing secrets;
- deterministic fake-provider tests, including reasoning-option forwarding;
  normal tests do not call Gemini.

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
```

`Crab.Web` owns presentation state and calls only `Crab.Api`. `Crab.Api` owns
normalized contracts, CRM integration, the agent application service, typed
model-profile/reasoning resolution, and in-memory sessions. `Crab.Web` keeps
theme/default AI preferences in browser localStorage through a small typed
service; it does not store CRM records, chat history, agent state, responses,
or secrets. `Crab.MockCrm` owns EF entities, migrations, seed data, and SQLite.
Agent tools do not access the mock database directly.

## Known limitations

- Real Gemini requires `AI:ApiKey` through user-secrets or `AI__ApiKey`.
- Agent sessions are process-local and disappear on API restart.
- The requested model IDs are configuration-backed and allowlisted; provider
  availability still needs explicit manual verification.
- CRM data remains synthetic development data only.

## Deferred

- durable/encrypted chat history and banking audit storage;
- Redis, context compaction, long-term memory, RAG, embeddings, PostgreSQL,
  pgvector, MCP, attachments, multimodal input, email, approvals, and
  multi-agent/workflow/harness architectures;
- real Bank A CRM integration and production security.

## Verification status

- `npm run css:build --prefix frontend/Crab.Web`: pass;
- `dotnet restore CRAB.sln`: pass;
- `dotnet build CRAB.sln`: pass, 0 warnings and 0 errors;
- `dotnet test CRAB.sln`: pass — 53 tests (35 API, 18 Mock CRM);
- `dotnet format CRAB.sln --verify-no-changes`: pass;
- manual HTTP check: pass — seeded Campaign data returned through `Crab.Api`
  and chat without a key returned a safe 503;
- rendered `/workspace`, `/assistant`, and `/settings` check: pass — assistant, Campaigns,
  compact-navigation markup, AI defaults surface, and no key are rendered;
- generated asset check: pass — flexible assistant width, uncapped message
  scrolling, nested appearance menu styles, and System theme media-query logic
  are present in served assets;
- native pgvector check: no PostgreSQL process/listener was available, so no
  extension command was run; Docker was not started;
- rendered `/assistant` smoke check: pass - intelligence heading, assistant
  route link, separated context/model metadata, and no legacy combined profile
  badge are present;
- Playwright Edge pass: pass - verified `/assistant` and `/workspace` route
  navigation, expanded/compact navigation, avatar-only compact user control,
  Appearance submenu, theme switching, assistant hide/reopen, and the
  viewport-safe compact Appearance submenu;
- real Gemini manual call: user-confirmed successful in the preceding session;
  it was not repeated during this UI pass to avoid unnecessary quota use.

## Next milestone

Design encrypted durable conversation/audit storage and a provider evaluation
boundary. Do not begin RAG implementation automatically.
