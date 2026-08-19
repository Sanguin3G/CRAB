# Demo script

Status: Day 6 manual verification complete. Draft generation and approvals
remain future work.

Current demo:

1. Retrieve customer information.
2. Continue across customer, opportunity, and interaction context.
3. Retrieve campaigns for the same active customer.
4. Start a new conversation and verify the customer context is empty.
5. Show PostgreSQL `ai_audit_events` records for LLM and tool calls.

Future demo additions:

1. Generate a grounded email or call-script draft.
2. Review source references.

The current demo uses deterministic synthetic CRM data only. It does not claim
production accuracy or banking compliance.
