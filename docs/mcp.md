# MCP integration

## Purpose

CRAB uses Model Context Protocol (MCP) as a local capability boundary for the
assistant's CRM read operations. It does not use MCP as conversation memory,
a database, or a replacement for RAG.

## Architecture

```text
Crab.Api agent -> MCP client -> Streamable HTTP -> Crab.McpServer
    -> ICrmClient -> HTTP -> Crab.MockCrm -> SQLite
```

`Crab.McpServer` is a separate native local ASP.NET Core process. It reuses the
existing `ICrmClient` provider boundary, so it never opens Mock CRM SQLite or
duplicates CRM HTTP mapping. The normal Web/API customer endpoints continue to
use `ICrmClient` directly; the assistant's CRM tool path uses MCP.

## Transport and lifecycle

The local demo uses stateless Streamable HTTP at `http://localhost:7401/mcp`.
The server health endpoint is `http://localhost:7401/health`. `Crab.Api`
maintains one intentional MCP client/tool-discovery lifetime and disposes it on
application shutdown; it does not create a client per tool call.

`AgentSession` owns process-local conversation history. Its
`CrmConversationContext` StateBag stores only `ActiveCustomerId`,
`ActiveOpportunityId`, and `ActiveCampaignId`. MCP remains stateless, and CRM
facts are fetched again when a follow-up needs them.

## CRM tools

The allowlisted MCP tool surface is read-only:

- `search_customer`
- `get_customer`
- `get_customer_interactions`
- `get_customer_opportunities`
- `get_customer_campaigns`

There is no arbitrary SQL, filesystem, generic HTTP, or secret-management
tool. Tool descriptions identify required identifiers, returned facts, and
ambiguity expectations.

The agent owns reference updates after it receives a tool result. A customer
change clears opportunity and campaign references. Opportunity or campaign
references are set only for an unambiguous matching result; ambiguous lists
never silently select the first item.

## Agent, RAG, and audit boundaries

CRM is the source of current customer, opportunity, interaction, and campaign
facts. RAG remains an independent, on-demand source of synthetic
product/policy/process knowledge. Suitability explanations require both when
appropriate; a vector similarity score is not a business decision.

MCP-backed CRM calls are recorded as `mcp_tool` audit events with safe metadata
such as tool name, outcome, duration, and conversation ID. The audit store does
not retain prompts, raw CRM payloads, retrieved chunks, embeddings, credentials,
or connection strings.

## Local development and verification

Start Docker PostgreSQL, Mock CRM, `Crab.McpServer`, `Crab.Api`, and
`Crab.Web` as described in [development setup](development-setup.md). Verify
the MCP path without using Gemini quota:

```powershell
dotnet run --project backend/Crab.Api --launch-profile https -- --verify-crm-mcp
```

Automated tests use fakes for LLM and CRM behavior. The MCP integration test
hosts a server, discovers the five tools through an MCP client, and invokes a
representative CRM search. A real Gemini demo remains a manual, opt-in smoke
test after automated checks pass.

## Local-demo security boundary

The MCP endpoint is a localhost development endpoint carrying synthetic data
only. Tool invocation requires a valid signed demo bearer token; the MCP
server validates the token independently and applies the role-to-tool policy.
The discovery surface remains intentionally small and invocation is always
default-deny for unknown roles or tools. It is not a production network-
security design. Do not expose it beyond the local demo environment or add
credentials to committed configuration.
