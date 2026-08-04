# Integration proposal

Status: Planned — not implemented in Phase 0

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

An API-owned gateway may later isolate provider configuration, model selection, timeout behavior, and safety rules. No LLM client is implemented now.

## PostgreSQL and pgvector

Persistence and vector search are deferred until a concrete data model and retrieval requirement exist. PostgreSQL and pgvector setup begins in Week 2.

## Audit logging

Future audit records may capture important actions, source references, and generated drafts. Persistent audit storage is not implemented.

## Context management

Conversation context may later use an in-memory store or Redis. Session state today is not an MCP or context implementation.

## Data privacy

Use synthetic data for development. Do not commit real customer data, PII, provider exports, or secrets.

## Unresolved API schema questions

- What CRM resources and fields are available?
- Which authentication flow and scopes are required?
- Which provider error responses are retryable?
- What data may be sent to an LLM provider?
- Which source references must be retained for audit?
