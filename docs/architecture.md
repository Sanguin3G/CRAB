# Architecture

## Day 13 temporary attachments

Temporary attachments enter through `Crab.Api` multipart upload and are stored only in the process-local `ConversationAttachmentStore`, bound to the authenticated user and Agent conversation ID. Documents are extracted locally. Gemini audio is uploaded transiently through Gemini Files, transcribed through the Gemini Interactions API, then deleted from Gemini before CRAB retains only the transcript; Local Whisper transcribes PCM WAV locally. The browser snapshot holds safe references only. Extracted text/transcripts are bounded untrusted user context for an Assistant turn, never CRM facts, approved Knowledge, RAG ingestion, browser storage, or durable history. Conversation deletion and sign-out remove the same attachment bucket.

## Implemented architecture

```mermaid
flowchart LR
    Browser -->|sessionStorage signed token| Web[Crab.Web<br/>Blazor Interactive Server]
    Web -->|Bearer HTTP| API[Crab.Api<br/>ASP.NET Core Web API]
    API --> Adapter[ICrmClient<br/>MockCrmClient]
    Adapter -->|HTTP| Mock[Crab.MockCrm<br/>ASP.NET Core API]
    Mock --> EF[EF Core]
    EF --> DB[(SQLite<br/>synthetic data)]
    API --> Agent[CRAB Agent Service<br/>ChatClientAgent]
    Agent --> Chat[IChatClient<br/>Google.GenAI Gemini]
    Agent --> Session[(In-memory AgentSession)]
    Agent --> McpClient[CRM MCP client<br/>context-aware tool adapter]
    McpClient -->|forwards bearer| Mcp[Crab.McpServer<br/>signed identity + policy]
    Mcp -->|allow only| Adapter
    Agent --> Search[search_knowledge<br/>on-demand tool]
    Search --> RAG[Knowledge search<br/>embedding + cosine retrieval]
    Agent --> Artifacts[Turn-scoped productivity<br/>presentation tools]
    Artifacts --> Web
    Web -->|approved email only| Email[Email API + IEmailSender]
    Email --> SMTP[SMTP / Mailpit]
    Web -->|confirmed reminder only| Reminders[Reminder API]
    Reminders --> PG
    API --> Audit[AI audit boundary<br/>IChatClient + function callback]
    Audit --> PG[(Docker PostgreSQL + pgvector<br/>CRAB AI store)]
    RAG --> PG
    Browser -->|SpeechRecognition interim/final| Web
    Browser -->|selected mic PCM16 16 kHz| GeminiLive[Gemini Live Transcribe]
    API -->|short-lived one-use constrained token| Browser
    GeminiLive -->|interim/final text| Web
    Browser -->|16 kHz mono PCM WAV| API
    API --> Whisper[Local Whisper.net<br/>multilingual CPU model]
    Web -->|multipart upload| API
    API --> Attachments[ConversationAttachmentStore<br/>process-local extracted text/transcript]
    Attachments --> Agent
    Attachments --> Document[PDF / TXT / Markdown extraction]
    Attachments --> GeminiSpeech[Gemini Transcribe]
    Attachments --> Whisper
    Whisper --> Web
    GeminiSpeech -.-> Web
    Web --> Preferences[Browser UI preferences<br/>theme/model/speech choices]
    Web --> Scoped[Scoped assistant presentation state<br/>opaque session handle + UI selection]
```

The current customer flow is:

```text
Browser -> Crab.Web -> HTTP -> Crab.Api -> ICrmClient/HTTP -> Crab.MockCrm -> EF Core -> SQLite
```

Responsibilities and boundaries:

- `Crab.Web` renders the Blazor UI, owns local page state, and calls only `Crab.Api`.
- `Crab.Web` exposes `/workspace` as the CRM-first view and `/assistant` as the
  assistant-first CRAB Intelligence view. Both reuse the same assistant panel.
- `Crab.Api` exposes normalized application endpoints, owns the CRM provider
  boundary, and hosts the CRAB agent application service.
- `ICrmClient` hides provider-specific HTTP details from API controllers.
- `MockCrmClient` calls the separate mock CRM service and explicitly maps its responses.
- `Crab.Contracts` contains dependency-free normalized public contracts.
- `Crab.MockCrm` owns EF Core entities, migrations, seed data, and its SQLite database.
- EF Core entities are not exposed as public API contracts.
- `Crab.Api` and `Crab.Web` do not access the SQLite file or `MockCrmDbContext`.
- CRM failures are translated into safe validation, not-found, gateway, and timeout responses.
- Current CRM records and source metadata describe a local synthetic provider only.
- The agent uses `ChatClientAgent` for generic orchestration, session history,
  and function-tool dispatch. Its CRM tools call the real, stateless
  `Crab.McpServer` through an MCP client; `Crab.McpServer` reuses `ICrmClient`
  and therefore does not access Mock CRM SQLite directly.
- Gemini is supplied by `Google.GenAI` as an `IChatClient` through
  `Microsoft.Extensions.AI`.
- The knowledge path uses `Google.GenAI` `gemini-embedding-2` embeddings at 768
  dimensions and PostgreSQL pgvector exact cosine search.
- `search_knowledge` is invoked only when product, policy, process, or
  suitability evidence is needed. It returns source metadata and never stores
  retrieved chunks in the CRM conversation context.
- When optional PostgreSQL storage is not configured, the API still starts for
  CRM-only use and `search_knowledge` returns no accepted evidence; ingestion,
  storage probes, and direct knowledge search commands require the configured
  store.
- The agent may use non-consequential, turn-scoped presentation tools to
  return typed Next Best Action, email draft, call script, and reminder
  proposal artifacts. They do not send email, persist reminders, or mutate
  CRM data. Application code associates every artifact with current
  server-owned conversation references.
- The Web renders artifacts as work products rather than parsing assistant
  Markdown. Its compact current-context strip is a `CrmContextSnapshot`
  returned by the API, not client-side inference from prose. The separate Work
  Rail consumes the same conversation state for artifacts, follow-ups, and safe
  evidence. New Conversation clears the presentation snapshot and process-local
  API session references without clearing persisted reminders.
- Email delivery is a deterministic `IEmailSender` boundary. An RM reviews
  and edits an `EmailDraft` and explicitly selects **Approve & Send**; the API
  sends exactly the approved To, Subject, and Body through SMTP. The model has
  no `send_email` tool. Development routes SMTP to Docker Mailpit; a different
  approved SMTP relay can be configured without changing the agent/UI path.
- A metadata-only approved-email action ledger keys delivery by conversation
  and artifact ID. It prevents a completed approval from being sent again when
  its assistant card is remounted or a request is repeated; it deliberately
  stores no recipient, subject, body, credentials, or SMTP response.
- Reminders are CRAB productivity data, not CRM records and not MCP tools.
  A model proposal is shown with a resolved UTC timestamp; an explicit UI
  confirmation creates an `rm_reminders` row owned by the single demo RM.
  The row stores its conversation/artifact identity and returns the original
  reminder for a repeated confirmation. The service supports active/completed
  state, `CompletedAt`, edit, reschedule, and confirmed reopen; it has no
  scheduler, recurrence, or notification worker.
- `Economy` maps to `gemini-3.5-flash-lite`; `Demo` maps to `gemini-3.6-flash`.
- Sessions are process-local `AgentSession` instances for the demo; there is
  no Redis or permanent chat history.
- `AgentSession.StateBag` stores only CRM entity references in
  `CrmConversationContext`: `ActiveCustomerId`, `ActiveOpportunityId`, and
  `ActiveCampaignId`. It does not cache CRM facts. MCP is capability access,
  not conversation memory; it is deliberately stateless.
- `Crab.Api` records LLM round-trips through an `IChatClient` audit decorator
  and records function calls through the installed Agent Framework function
  invocation callback. MCP-backed CRM tool calls are identified as
  `mcp_tool`; all audit events remain metadata-only and write through
  `CrabAiDbContext` when PostgreSQL audit storage is enabled.
- PostgreSQL is an AI-side operational store; it does not replace the
  MockCrm-owned SQLite database. Audit writes contain metadata and timings,
  not raw prompts, CRM payloads, API keys, or connection credentials.
- Email audit rows record only event metadata, correlation references,
  duration, and success/failure. They deliberately exclude email recipient,
  subject, body, SMTP credentials, and raw provider responses.
- Evaluation is an explicit developer operation, not a normal test-suite
  dependency. The versioned CRAB-EVAL case set invokes the real API chat path,
  writes immutable safe JSON snapshots, and atomically publishes only the
  latest complete result for the read-only `/evaluation` report. Per-turn
  provenance contains logical MCP/knowledge tool names, source metadata, and
  context references; it contains neither raw CRM payloads nor hidden model
  reasoning.
- The Web shell owns presentation-only layout state: expanded/compact
  navigation and Docked/Focus/Hidden assistant mode. A scoped
  `AssistantWorkspaceState` preserves the Web-side conversation presentation,
  conversation configuration, and explicit Workspace customer reference across
  route changes; it does not replace the API's authoritative `AgentSession`
  storage or silently assign conversation context.
- Assistant conversation resume is intentionally ephemeral. The browser stores
  only one opaque `crab.assistant-session.v1` ID in `sessionStorage`. The Web
  process stores the corresponding messages, artifacts, safe evidence, and
  reference projections in memory; the API session remains process-local. A
  valid shared ID is required to restore after F5. New Conversation, sign-out,
  browser-session end, or Web/API restart clears or invalidates the session.
  No raw conversation text, CRM payload, artifact content, or evidence is
  stored in browser storage, and this is not durable chat history.
- Browser localStorage contains only `crab.user-preferences.v1` with
  System/Dark/Light theme, default model profile, and reasoning preference.
  CRM data, conversation history, agent state, responses, and secrets remain
  outside localStorage.
- Home, Relationship Insights, and Today are deterministic application views.
  Home and Insights read current CRM/reminder projections without Gemini or
  RAG; Today reads persisted RM reminders and owns management actions. Knowledge
  Center reads safe metadata/content previews from the same persisted corpus
  used by RAG and never returns embeddings or secrets to the browser.

The separate mock CRM preserves a realistic HTTP boundary for local OJT work.
It is a development substitute, not a real Bank A CRM integration.

## Current AI decisions

- Microsoft Agent Framework owns generic agent orchestration, session plumbing,
  and function-tool dispatch.
- CRAB owns CRM business semantics, allowlisted model profiles, and the
  `CrmConversationContext` StateBag shape.
- CRAB owns knowledge schema/metadata, deterministic chunking, ingestion
  idempotency, retrieval policy, source mapping, and grounding rules. Libraries
  own vector plumbing, provider calls, and generic Agent Framework mechanics.

## Deferred production architecture

The current implementation already includes the local MCP boundary, Gemini
chat/embedding providers, and PostgreSQL + pgvector retrieval shown above.
They are not planned components. Deferred work is deliberately limited to a
real CRM adapter behind `ICrmClient`, production authentication/security and
knowledge governance, and any separately approved durable-conversation design.
The local SQLite database remains a synthetic development substitute, not the
final Bank A CRM database.

## Current design decisions

- Interactive Server provides straightforward server-side Blazor interactivity without a WebAssembly client project.
- The separate API boundary keeps the web application independent from provider implementations.
- Tailwind CSS is compiled locally; Bootstrap and additional frontend frameworks are not used.
- Docker PostgreSQL + pgvector is current for the CRAB AI-side audit,
  knowledge, productivity, and evaluation store. The schema contains
  `ai_audit_events`, `knowledge_documents`, `knowledge_chunks`,
  `rm_reminders`, `approved_email_actions`, `draft_measurement_runs`, and
  `draft_scenario_measurements`. The drafting tables hold safe aggregate
  productivity timing and participant metadata, not CRM data or keystrokes.
  Redis and durable chat history remain future work.
- CORS is deferred because current API calls originate from the Blazor server rather than directly from the browser.
- The local mock CRM decision is recorded historically in `docs/decisions/0001-local-mock-crm.md`.
- The Day 5 agent/runtime decision is recorded in
  `docs/decisions/0002-agent-framework-gemini.md`.
- The Day 6 AI audit persistence decision is recorded in
  `docs/decisions/0003-postgres-ai-audit.md`.
- The Day 8 local CRM MCP decision is recorded in
  `docs/decisions/0005-crm-mcp.md`.
- The Day 9 human-approval boundary for outbound email is recorded in
  `docs/decisions/0006-human-approved-outbound-communication.md`.
## Day 12–13 identity, MCP authorization, speech, and attachments

Identity, authorization, and CRM conversation context are separate. `Crab.Api`
validates a short-lived signed demo token issued by its server-owned synthetic
user store. It forwards the bearer token to the API's MCP client transport;
`Crab.McpServer` validates that token independently and applies the centralized
`DemoToolAuthorizationPolicy`. Unknown roles and tools are denied by default.
The API's agent session is bound to the authenticated `UserId` and role, and
MCP connections are cached per bearer identity so role changes cannot reuse a
previous user's authenticated connection.

The role matrix is intentionally a changeable demo assumption: Relationship
Manager and Branch Manager can use all five current CRM read tools; Intern can
use only `search_customer` and `get_customer`. Discovery is filtered for the
agent where practical, but MCP invocation enforcement remains authoritative.

Speech has two deliberately separate provider concepts. Live dictation uses
Browser SpeechRecognition (`vi-VN` or `en-US`) when available, Gemini Live
(`auto`, `vi`, or `en`) using the selected microphone, or local Whisper.net as
the selectable private/offline fallback. Gemini Live uses mono PCM16 at 16 kHz
in bounded browser chunks over a direct Gemini WebSocket. `Crab.Api` mints the
short-lived, one-use constrained token for the fixed transcription model; it
does not proxy or retain microphone audio, and the Gemini API key never reaches
the browser. Browser and Gemini interim text are presentation-only; final text
is committed once to the editable composer. Local Whisper uses one multilingual
small model with `auto`, `vi`, and `en` modes and transient 16 kHz mono PCM WAV
audio. Uploaded-audio attachments are modeled
separately as Gemini Transcribe or Local Whisper. Gemini uses a temporary Files
upload plus the Interactions API and deletes the provider file after each call;
Local Whisper retains its PCM WAV-only boundary. Neither provider bypasses the
human-controlled Send action.
