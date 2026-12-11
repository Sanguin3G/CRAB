# Decisions

Each entry gives the choice, the reason for it, and the cost of it. New
decisions go at the end. A changed decision gets a dated note; nothing is
rewritten.

## 1. A separate mock CRM over HTTP (2026-08)

**Choice.** `Crab.MockCrm` is its own ASP.NET Core service with SQLite and
synthetic data. `Crab.Api` reaches it only through `ICrmClient`.

**Why.** No bank sandbox was available, but the integration boundary should
look real. A real CRM later becomes a new `ICrmClient` implementation, and the
Web app doesn't change.

**Cost.** One more process. Mock CRM simulates neither authentication nor rate
limits.

## 2. Agent Framework + Gemini through `IChatClient` (2026-08)

**Choice.** One `ChatClientAgent`, with Gemini supplied by `Google.GenAI` as a
`Microsoft.Extensions.AI` chat client. Two allowlisted model profiles are
applied per turn through `ChatOptions.ModelId`.

**Why.** The framework handles sessions and tool dispatch. Tests swap in a
fake `IChatClient`, so no API key is needed. There is no extra
"LLM gateway" wrapper.

**Cost.** Sessions live in process memory and are lost on restart.

> 2026-12-11: Demo profile moved from `gemini-3.6-flash` to
> `gemini-4-hydrogen`. A transient-retry decorator (429/5xx) was added to the
> chat pipeline.

## 3. PostgreSQL + pgvector in Docker for AI-side data (2026-08)

**Choice.** One PostgreSQL 18 database (`pgvector/pgvector` image, Compose,
localhost only) holds:

- audit events;
- knowledge vectors;
- reminders;
- the email ledger;
- drafting measurements.

The applications themselves run natively.

**Why.** Mock CRM's SQLite represents an external system, so CRAB's own data
needs its own store. The Docker image ships the `vector` extension, which the
earlier native install did not have.

**Cost.** Docker becomes a prerequisite. The store is optional, and without it
the API runs CRM-only.

## 4. Audit metadata, never content (2026-08)

**Choice.** An `IChatClient` decorator and the function-invocation callback
record provider, model, tool name, duration and success. They never record
prompts, CRM payloads, chunks or secrets. An audit failure is logged and the
user still gets the answer.

**Why.** It is observable without creating a second copy of customer data.

**Cost.** Audit can't replay a conversation.

> 2026-12-11: LLM events now also record input and output token counts from
> the provider's usage data.

## 5. CRM tools behind a standalone MCP server (2026-08)

**Choice.** `Crab.McpServer` exposes five read-only CRM tools over stateless
Streamable HTTP and reuses `ICrmClient`. The Agent consumes them through an
MCP client. Conversation context stays in the API and holds references only.

**Why.** It is a real protocol boundary that can be tested independently, with
no database access from MCP.

**Cost.** One more process.

> 2026-12-11: The shared CRM client and demo-auth types moved into
> `Crab.Integration`. The MCP server no longer references `Crab.Api`.

## 6. Humans approve every side effect (2026-08)

**Choice.** The model has no tools that send or persist anything. It returns
typed drafts and proposals: Next Best Action, email, call script, reminder.
The RM clicks **Approve & Send** or **Create reminder**, and deterministic
API code does the rest.

**Why.** Generated text should never become an external action without review.
A recipient is never guessed from a masked CRM address.

**Cost.** One extra click per action, which is intended.

## 7. Signed demo identities, enforced again at MCP (2026-08)

**Choice.** The API issues short-lived JWTs for three synthetic roles. The MCP
server re-validates the forwarded token and applies a default-deny role/tool
matrix. Interns get `search_customer` and `get_customer` only.

**Why.** Least privilege has to hold even if the Agent's own tool filtering is
bypassed.

**Cost.** A shared signing key is needed for the API and MCP server. This is
not production IAM: no OIDC, no MFA, no user database.

## 8. Live dictation and uploaded audio are separate (2026-08)

**Choice.** Live dictation offers three providers: browser SpeechRecognition,
Gemini Live and Local Whisper. Uploaded audio is a conversation attachment,
transcribed by Gemini Transcribe or Local Whisper. Every path ends as editable
text and nothing auto-sends.

**Why.** The two have different latency, privacy and lifecycles. Gemini Live
uses a one-use constrained token, so neither the API key nor the audio passes
through CRAB.

**Cost.** Two provider settings instead of one.
