# CRAB Project Status

## Last inspected

2026-08-18. This status reflects the executable repository state after the
Day 5 implementation pass.

## Current milestone

Day 5 P0 complete: Campaign is the third CRM context, and the CRAB Assistant
now has a real Agent Framework/Gemini path behind the existing API boundary.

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
- Blazor assistant message list, composer, busy/error handling, reset action,
  typed model selector, and subtle response model metadata.

### Documentation and tests

- runtime decision documented in ADR 0002;
- Gemini key setup documented without committing secrets;
- deterministic fake-provider tests; normal tests do not call Gemini.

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
model-profile resolution, and in-memory sessions. `Crab.MockCrm` owns EF
entities, migrations, seed data, and SQLite. Agent tools do not access the mock
database directly.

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
- `dotnet test CRAB.sln`: pass — 52 tests (34 API, 18 Mock CRM);
- `dotnet format CRAB.sln --verify-no-changes`: pass;
- manual HTTP check: pass — seeded Campaign data returned through `Crab.Api`
  and chat without a key returned a safe 503;
- rendered `/workspace` check: pass — assistant, Campaigns, and model selector
  are present and no key is rendered;
- native pgvector check: no PostgreSQL process/listener was available, so no
  extension command was run; Docker was not started;
- real Gemini manual call: not run because no configured key was present in
  environment variables or user-secrets.

## Next milestone

Design encrypted durable conversation/audit storage and a provider evaluation
boundary. Do not begin RAG implementation automatically.
