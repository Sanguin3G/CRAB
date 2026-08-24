# ADR 0005: Use a standalone local MCP server for assistant CRM capabilities

Status: Accepted

Date: 2026-08-24

## Context

CRAB's assistant already used read-only CRM tools, but those functions called
the CRM client directly inside `Crab.Api`. Day 8 requires a real MCP boundary
that the main assistant demo path actually consumes, without making MCP own
conversation state or bypassing the separate Mock CRM HTTP/SQLite boundary.

## Decision

Create `backend/Crab.McpServer` as a native ASP.NET Core MCP server. It exposes
the five existing read-only CRM capabilities over stateless Streamable HTTP and
reuses `ICrmClient`/`MockCrmClient` to reach `Crab.MockCrm` over HTTP.

`Crab.Api` connects through an intentional long-lived MCP client, discovers the
allowlisted tools, and exposes context-aware agent wrappers with the existing
tool names. Those wrappers update `CrmConversationContext` only after
unambiguous structured CRM results. They do not retain CRM payloads.

Use the `ModelContextProtocol` 1.2 package line, matching the Agent Framework
MCP sample compatibility surface evaluated for this .NET 10 repository. Keep
RAG outside MCP.

## Consequences

- The assistant's CRM path is now protocol-backed and independently testable.
- Mock CRM remains the external-system simulation and SQLite owner; the MCP
  server has no direct database dependency.
- Local development starts one additional `Crab.McpServer` process on port
  7401. The endpoint is local, unauthenticated, and synthetic-demo-only.
- MCP tool calls have the `mcp_tool` audit type, without storing payloads or
  secrets.
- A future shared CRM integration library could remove the pragmatic
  `Crab.McpServer -> Crab.Api` project reference. That extraction is deferred
  because it would broaden Day 8 beyond the integration boundary.
