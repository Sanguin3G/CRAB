# Demo script

Status: Day 7 manual verification complete for the synthetic demo scope.

Current demo:

1. View synthetic customer `CUS-001` and verify the CRM customer context resolves.
2. Ask for the customer's opportunities and verify the two CRM opportunities
   are returned without silently selecting one.
3. Ask whether the insurance opportunity is suitable. Verify that CRAB combines
   CRM facts with synthetic insurance guidance, names the sources, does not
   assert a final suitability decision, and identifies missing customer facts.
4. Ask whether yacht financing is available. Verify the assistant reports that
   the available knowledge does not support an answer rather than inventing a
   product.
5. Start a new conversation and verify CRM entity context is empty and isolated.
6. Show Docker PostgreSQL `ai_audit_events` metadata for LLM and tool calls;
   retrieved content, prompt text, embeddings, and secrets must remain absent.

The current demo uses deterministic synthetic CRM data only. It does not claim
production accuracy, banking compliance, or authoritative Bank A policy. All
knowledge sources are explicitly synthetic demo content.
