# Integration proposal

Status: Reference proposal — external CRM integration remains planned. The
current synthetic CRM, agent/audit runtime, pgvector knowledge path, and local
CRM MCP capability boundary are implemented. Current implementation truth
belongs to `docs/PROJECT_STATUS.md`; the historical decisions are recorded in
ADRs 0002 through 0005 and `docs/rag-prep.md`.

## CRM Sandbox integration

Phase 1 may introduce a small connector to the CRM Sandbox API. The connector should remain behind the API boundary and should support a mock fallback for local development.

## Authentication approach

The authentication mechanism, token format, scopes, and credential exchange remain unresolved until the CRM Sandbox documentation is available. Do not place credentials in source control or browser code.

## Future endpoints

The future proposal may cover `/customers`, `/opportunities`, and `/interactions`. Request and response fields are intentionally unspecified until the external API schema is confirmed.

## Error handling

External failures should map to safe Problem Details responses without exposing credentials or provider internals.

## Timeout and retry policy

Timeout limits, retryable status codes, backoff, and idempotency rules must be agreed after the external API behavior is known. Retries must not duplicate writes.

## Data grounding

The current assistant uses CRM for operational customer and opportunity facts
and synthetic knowledge for product, policy, process, and suitability guidance.
It identifies source metadata in grounded answers and reports no evidence for
unsupported knowledge questions. Production approval of knowledge sources and
real external retrieval remain future requirements.

## Future provider boundary

The current implementation keeps the agent application service in
`Crab.Api`, uses Microsoft Agent Framework with Gemini through
`Microsoft.Extensions.AI.IChatClient`, and keeps model profiles allowlisted.
An API-owned provider boundary may later add durable policy, evaluation, and
audit concerns; it must not become a redundant wrapper around `IChatClient`.

## PostgreSQL and pgvector

Docker PostgreSQL with pgvector is the canonical local CRAB AI-side store. It
contains `ai_audit_events`, `knowledge_documents`, and `knowledge_chunks`; it
does not replace Mock CRM SQLite. Day 7 uses exact cosine retrieval over
768-dimensional Gemini embeddings. The implementation record and remaining
retrieval questions are in `docs/rag-prep.md`.

## Audit logging

The audit store persists limited LLM/tool operational metadata through PostgreSQL. Raw
prompts, CRM payloads, secrets, and authorization headers are intentionally not
stored. Encryption, retention, access control, and durable chat history remain
future production requirements.

## Context management

The current demo uses process-local Microsoft Agent Framework `AgentSession`
instances and a small CRM context StateBag. The assistant accesses CRM read
capabilities through the stateless local `Crab.McpServer`; MCP does not own or
retain conversation context. Redis and durable history remain future work.
See `docs/mcp.md` for the implemented boundary.

## Data privacy

Use synthetic data for development. Do not commit real customer data, PII, provider exports, or secrets.

## Unresolved API schema questions

- What CRM resources and fields are available?
- Which authentication flow and scopes are required?
- Which provider error responses are retryable?
- What data may be sent to an LLM provider?
- Which source references must be retained for audit?
