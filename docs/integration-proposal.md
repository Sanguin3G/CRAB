# Integration proposal

Status: Reference proposal — CRM integration and future infrastructure remain
planned; the Day 5 agent runtime is implemented separately in ADR 0002.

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

Future assistant output should be grounded in retrieved CRM and approved knowledge-base data. The system should identify which sources support a response.

## LLM gateway

The current Day 5 implementation keeps the agent application service in
`Crab.Api`, uses Microsoft Agent Framework with Gemini through
`Microsoft.Extensions.AI.IChatClient`, and keeps model profiles allowlisted.
An API-owned provider boundary may later add durable policy, evaluation, and
audit concerns; it must not become a redundant wrapper around `IChatClient`.

## PostgreSQL and pgvector

Persistence and vector search are deferred until a concrete data model and retrieval requirement exist. PostgreSQL and pgvector setup begins in Week 2.

## Audit logging

Future audit records may capture important actions, source references, and generated drafts. Persistent audit storage is not implemented.

## Context management

The current demo uses process-local Microsoft Agent Framework `AgentSession`
instances and a small CRM context StateBag. Redis, durable history, and MCP
remain future work; the original MCP-oriented proposal below is not a current
runtime dependency.

## Data privacy

Use synthetic data for development. Do not commit real customer data, PII, provider exports, or secrets.

## Unresolved API schema questions

- What CRM resources and fields are available?
- Which authentication flow and scopes are required?
- Which provider error responses are retryable?
- What data may be sent to an LLM provider?
- Which source references must be retained for audit?
