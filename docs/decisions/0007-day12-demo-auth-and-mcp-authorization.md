# ADR 0007: Day 12 demo identity and MCP authorization boundary

## Status

Accepted and implemented for the synthetic Day 12 demo.

## Context

CRAB needs multiple demo identities and least-privilege CRM capabilities
without claiming production banking authentication. The earlier MCP decision
described a local unauthenticated endpoint, which is no longer sufficient once
CRM tools are role-sensitive.

## Decision

`Crab.Api` owns a small server-side seeded demo user store and issues short-
lived signed JWTs. `Crab.Web` keeps the token in tab-scoped `sessionStorage`.
The API validates the token and forwards the bearer token through its MCP
client. `Crab.McpServer` validates the same token independently and applies a
centralized default-deny role-to-tool policy at invocation time.

The initial synthetic matrix is:

- RelationshipManager: all five CRM read tools;
- BranchManager: all five CRM read tools;
- Intern: `search_customer` and `get_customer` only.

The matrix is a changeable demo assumption, not Bank A policy. Tool discovery
may be filtered for the Assistant, but discovery filtering never replaces MCP
server enforcement. Unknown roles, unknown tools, missing tokens, and forged
plain role headers are denied.

Assistant sessions are process-local and owned by the authenticated user ID
and role. Sign-out explicitly deletes the server session before clearing the
browser token and temporary client context.

## Consequences

The demo requires one shared `DemoAuth:SigningKey` in local user-secrets or an
environment variable for the API and MCP server. It has no database-backed
users, refresh tokens, OAuth/OIDC, MFA, password reset, or production IAM
properties. The Day 8 MCP decision remains as the historical record of the
original unauthenticated local boundary; this ADR records the Day 12
replacement.
