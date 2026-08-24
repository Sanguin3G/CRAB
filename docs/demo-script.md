# Demo script

Status: Day 8 MCP integration verification complete for the synthetic demo
scope.

Current demo:

1. View synthetic customer `CUS-001` and verify the CRM customer context resolves.
2. Ask for the customer's opportunities and verify the two CRM opportunities
   are returned through MCP without silently selecting one.
3. Ask which campaign the customer is participating in. Verify the same
   customer context remains active and an unambiguous campaign reference is
   selected only when applicable.
4. Ask whether the insurance opportunity is suitable. Verify that CRAB combines
   CRM facts with synthetic insurance guidance, names the sources, does not
   assert a final suitability decision, and identifies missing customer facts.
5. Ask whether yacht financing is available. Verify the assistant reports that
   the available knowledge does not support an answer rather than inventing a
   product.
6. Send an ordinary nonsense message and verify it does not fabricate CRM/RAG
   results or corrupt active context.
7. Start a new conversation and verify CRM entity context is empty and isolated.
8. Show Docker PostgreSQL `ai_audit_events` metadata for LLM and tool calls;
   CRM MCP calls are identified as `mcp_tool`;
   retrieved content, prompt text, embeddings, and secrets must remain absent.

The current demo uses deterministic synthetic CRM data only. It does not claim
production accuracy, banking compliance, or authoritative Bank A policy. All
knowledge sources are explicitly synthetic demo content.
