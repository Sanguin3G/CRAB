# Demo script

Status: current synthetic-demo presenter flow. Start the local stack and run
the readiness check in [development setup](development-setup.md) before
presenting. See [evaluation and demo operations](evaluation.md) for the
published evidence and measurement methodology.

Current demo:

1. Enter the clearly labelled demo workspace as **Nguyễn Minh Anh**. This is
   presentation/session identity, not production authentication.
2. Start at **Workspace Home** and show the real overdue/due workload. Open
   **Customer Workspace** for synthetic customer Nguyễn Văn An.
3. Open **CRAB Assistant** and ask to view synthetic customer Nguyễn Văn An.
   Verify the compact current-context strip shows CUS-001 and the MCP-backed
   customer evidence.
4. Ask for opportunities, then campaign participation. Verify that ambiguous
   lists do not select an opportunity/campaign arbitrarily and customer context
   remains visible.
5. Ask whether the insurance opportunity is suitable. Verify that CRAB combines
   CRM facts with synthetic insurance guidance, names its sources, does not
   assert a final suitability decision, and identifies missing customer facts.
6. Ask for a Next Best Action, then prepare an editable Email Draft. Edit the
   draft, explicitly approve it, and verify the exact approved synthetic email
   arrives in Mailpit at http://127.0.0.1:8025. The model never sends it.
7. Prepare a Call Script and a Reminder Proposal. Confirm reminder creation;
   it persists only after the explicit RM action.
8. Open **Today / Follow-ups**. Show the newly created reminder, then use
   **Ask CRAB** to prefill a natural-language follow-up without silently
   establishing CRM context. Use **Mark done** only if the demo flow calls for
   it and show its confirmation first.
   When demonstrating Quick Actions from Customer Workspace before the chat
   has identified a customer, show that the composed request includes the
   selected display name and CUS ID rather than assuming hidden context.
9. Open **Relationship Insights** or **Knowledge Center** as optional proof
   branches: the former is deterministic CRM/reminder aggregation and the
   latter is a safe view of approved synthetic guidance. Then open
   https://localhost:7201/evaluation. Show the current `CRAB-EVAL-v1` result
   (25/26 on the final full observation; the targeted DemoCritical profile is
   8/8), safe MCP/RAG/context provenance, and the current internal
   `CRAB-DRAFT-v1` result. Explain that the drafting result is one internal
   evaluator, not formal three-RM validation.
10. Ask whether yacht financing is available. Verify the assistant reports that
   the available knowledge does not support an answer rather than inventing a
   product. Send a nonsense message and verify it does not corrupt context.
11. Start a new conversation and verify the compact context summary, customer
   orientation, and CRM entity references all clear together.
   In Focus Assistant, show that the Work / Follow-ups / Evidence rail can be
   collapsed and reopened; the conversation should reclaim the rail width.
   **Open** and **Go to answer** return to the existing artifact/response in
   the same Assistant route. At medium/narrow width the rail opens only from
   its explicit drawer control.
12. If required, show Docker PostgreSQL `ai_audit_events` metadata for LLM and
   MCP tool calls. Retrieved content, prompts, raw CRM data, email body,
   embeddings, and secrets must remain absent.

The current conversation survives route changes and F5 during the active
workspace session, but it is process-local and not durable chat history. New
Conversation, sign-out, browser-session end, or application restart clears it.
The current demo uses deterministic synthetic CRM data only. It does not claim
production accuracy, banking compliance, or authoritative Bank A policy. All
knowledge sources are explicitly synthetic demo content.
## Day 12 role and voice proof

1. Sign in as `rm-demo` with `crab-rm-2026` and ask “Show Nguyễn Văn An's open
   opportunities.” The RM role can use the opportunity CRM tool.
2. Sign out, sign in as `intern-demo` with `crab-intern-2026`, and ask the same
   question. The MCP server denies the restricted capability and CRAB must not
   invent opportunity data.
3. As Intern, ask “Show Nguyễn Văn An.” Customer search/profile access remains
   allowed.
4. Use the compact microphone control beside Send. Opening its chevron starts
   the live input meter immediately; the menu contains only device, language,
   input level, and Hold to record controls. Browser live dictation is the fast
   default where supported. Record a Vietnamese or English phrase and watch
   interim text arrive before the final text is placed in the editable composer.
   Review and press Send manually; recording never auto-sends.
5. In Settings → Speech, switch Live dictation to Local Whisper to demonstrate
   the private/offline alternative and its slower CPU trade-off. The uploaded
   audio provider choice is a prepared Day 13 setting; do not demonstrate an
   attachment upload yet.

All identities, CRM records, and credentials in this script are synthetic demo
data.

## Day 13 attachment proof

1. As Relationship Manager, choose **+ → Attach document** and add a synthetic PDF, TXT, or Markdown meeting note.
2. Ask CRAB to compare the note with Nguyễn Văn An's current CRM record. Show CRM and Attachment provenance together.
3. Ask a follow-up while the compact attachment chip stays active, then remove it to stop sending it as context.
4. If the configured provider is available, choose **+ → Upload audio**, use synthetic audio only, and ask about the resulting temporary transcript.
5. Sign out, sign in as Intern, and verify an attachment does not grant restricted MCP opportunity access.
