# Human-approved outbound communication

## Status

Accepted — Day 9.

## Context

CRAB can prepare useful relationship-manager work after grounding a response
in current CRM facts and, where necessary, synthetic product/process knowledge.
Email delivery and reminder persistence are consequential actions. Letting the
model execute them directly would make a generated interpretation an external
side effect without an RM review step.

## Decision

The agent may produce typed, non-consequential presentation artifacts:

- Next Best Action;
- Email Draft;
- Call Script;
- Reminder Proposal.

The model has no email-sending or reminder-persisting tool. The Web UI exposes
editable email fields and a visible reminder proposal. An RM explicitly clicks
**Approve & Send** or **Create reminder**. Deterministic API code then sends
the exact approved email through `IEmailSender` or persists the reminder in the
CRAB PostgreSQL store.

Mailpit is the local SMTP target. SMTP remains a configuration concern behind
`IEmailSender`, not agent or UI business logic.

## Consequences

- Generated content is reviewable before a side effect occurs.
- The recipient is never invented from a masked CRM address; the RM supplies a
  valid recipient when CRM has no unmasked sendable contact.
- Audit records action metadata only and excludes email content, recipient,
  and credentials.
- Reminders are CRAB productivity state, not Mock CRM operational data and not
  MCP capabilities.
- A future sender (for example, an approved corporate relay integration) can
  implement `IEmailSender` without changing the approval boundary.
