# ADR 0003: Use PostgreSQL for optional CRAB AI audit metadata

## Status

Accepted — 2026-08-19. Its local-host choice is superseded by ADR 0004;
the audit schema and privacy boundary remain accepted.

## Context

Day 6 needs an auditable record of real LLM and CRM-tool operations without
making normal tests depend on Gemini or a developer database. The existing
SQLite database belongs to `Crab.MockCrm` and must continue to represent the
external CRM system. It is not an appropriate store for CRAB application-side
AI operations.

## Decision

Add a small optional PostgreSQL persistence boundary in `Crab.Api` using EF
Core and Npgsql. It owns one `ai_audit_events` table for LLM and tool events.
The migration is explicit and the store is disabled by default through
`AI:Postgres:Enabled`.

Use the installed Microsoft Agent Framework function-invocation callback for
tool timing/success capture and an `IChatClient` audit decorator for provider
round-trips. Store only:

- conversation identifier;
- event type and timestamp;
- provider/model profile/model ID;
- tool name when applicable;
- duration and success/failure metadata;
- nullable provider token counts when a future provider integration exposes
  trustworthy values.

Do not store raw prompts, CRM payloads, API keys, authorization headers, or
database passwords. Audit persistence failures are logged and fail open for a
customer-facing answer; cancellation still propagates normally.

The original verification used FlyEnv/native PostgreSQL. The current local
runtime uses Docker PostgreSQL with pgvector as documented in ADR 0004.
PostgreSQL + pgvector is enabled as infrastructure, but no vector/RAG schema
is added to this migration.

## Consequences

- Real local agent runs can be inspected by conversation, model, tool, result,
  and duration.
- `dotnet test CRAB.sln` remains independent of PostgreSQL and Gemini quota by
  using the null audit store and fake chat clients.
- The API has an AI-side database boundary separate from Mock CRM SQLite.
- A future banking-grade audit design still needs encryption, retention,
  access control, and durable conversation policy before production use.
- pgvector availability must be resolved before the Day 7 RAG migration.
