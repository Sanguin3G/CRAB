# Demo script

Status: current synthetic-demo presenter flow. Start the local stack and run
the readiness check in [development setup](development-setup.md) before
presenting. See [evaluation and demo operations](evaluation.md) for the
published evidence and measurement methodology.

Current demo:

1. Open **CRAB Assistant** and ask to view synthetic customer Nguyễn Văn An.
   Verify the Context Rail shows CUS-001 and the MCP-backed customer evidence.
2. Ask for opportunities, then campaign participation. Verify that ambiguous
   lists do not select an opportunity/campaign arbitrarily and customer context
   remains visible.
3. Ask whether the insurance opportunity is suitable. Verify that CRAB combines
   CRM facts with synthetic insurance guidance, names its sources, does not
   assert a final suitability decision, and identifies missing customer facts.
4. Ask for a Next Best Action, then prepare an editable Email Draft. Edit the
   draft, explicitly approve it, and verify the exact approved synthetic email
   arrives in Mailpit at http://127.0.0.1:8025. The model never sends it.
5. Prepare a Call Script and a Reminder Proposal. Confirm reminder creation;
   it persists only after the explicit RM action.
6. Open **Today / Follow-ups**. Show the newly created reminder, then use
   **Open in Assistant** to prefill a natural-language follow-up without
   silently establishing CRM context. Complete it only if the demo flow calls
   for it.
   When demonstrating Quick Actions from Customer Workspace before the chat
   has identified a customer, show that the composed request includes the
   selected display name and CUS ID rather than assuming hidden context.
7. Open https://localhost:7201/evaluation. Show `CRAB-EVAL-v1` 26/26 pass
   rate, safe MCP/RAG/context provenance, and the current internal
   `CRAB-DRAFT-v1` result. Explain that the drafting result is one internal
   evaluator, not formal three-RM validation.
8. Ask whether yacht financing is available. Verify the assistant reports that
   the available knowledge does not support an answer rather than inventing a
   product. Send a nonsense message and verify it does not corrupt context.
9. Start a new conversation and verify the compact context summary, customer
   orientation, and CRM entity references all clear together.
   In Focus Assistant, show that the Work / Follow-ups / Evidence rail can be
   collapsed and reopened; the conversation should reclaim the rail width.
   **Open** and **Go to answer** return to the existing artifact/response in
   the same Assistant route. At medium/narrow width the rail opens only from
   its explicit drawer control.
10. If required, show Docker PostgreSQL `ai_audit_events` metadata for LLM and
   MCP tool calls. Retrieved content, prompts, raw CRM data, email body,
   embeddings, and secrets must remain absent.

The current demo uses deterministic synthetic CRM data only. It does not claim
production accuracy, banking compliance, or authoritative Bank A policy. All
knowledge sources are explicitly synthetic demo content.
