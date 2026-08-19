# ADR 0002: Use Microsoft Agent Framework with Gemini through IChatClient

## Status

Accepted — 2026-08-18

## Context

CRAB needs a small conversational CRM copilot without bypassing the existing
`Crab.Api -> ICrmClient -> Crab.MockCrm` boundary. The application needs
multi-turn sessions and narrowly scoped CRM tools, while automated tests must
not call an external model.

## Decision

Use one Microsoft Agent Framework `ChatClientAgent` as the CRAB agent. Supply
Gemini with Google’s official `Google.GenAI` .NET client adapted to
`Microsoft.Extensions.AI.IChatClient`. The CRAB application service owns
conversation lookup, in-memory `AgentSession` storage, model-profile
resolution, and CRM-specific tool definitions. `AgentSession.StateBag` holds
the small `CrmConversationContext`, currently `ActiveCustomerId`.

The public model choice is an enum with two configuration-backed profiles:

- `Economy` -> `gemini-3.5-flash-lite`;
- `Demo` -> `gemini-3.6-flash`.

Tests substitute a deterministic fake `IChatClient`; a Gemini API key is not
required by `dotnet test`.

The selected profile is applied to each run through `ChatOptions.ModelId`.
Changing Economy/Demo therefore preserves the same AgentSession while making
the model choice explicit and deterministic for that turn.

## Consequences

- Agent Framework owns generic session/history and function invocation plumbing.
- CRAB does not add an `ILlmGateway` that merely wraps `IChatClient`.
- CRM tools remain application capabilities and call `ICrmClient`, never EF or
  SQLite directly.
- Sessions are process-local until a later encrypted persistence decision.
- RAG, embeddings, MCP, Redis, compaction, approvals, and durable chat history
  remain separate future work. Optional AI audit persistence was added in ADR
  0003 without changing the agent/provider boundary decided here.
