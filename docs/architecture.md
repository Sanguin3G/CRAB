# Architecture

```mermaid
flowchart LR
    Browser --> Web[Crab.Web<br/>Blazor Interactive Server]
    Web -->|Bearer HTTP| API[Crab.Api]
    API --> CrmClient[ICrmClient]
    CrmClient -->|HTTP| Mock[Crab.MockCrm<br/>EF Core + SQLite]
    API --> Agent[Agent<br/>ChatClientAgent + Gemini]
    Agent -->|bearer forwarded| Mcp[Crab.McpServer<br/>role policy]
    Mcp --> CrmClient
    Agent --> Knowledge[search_knowledge<br/>pgvector]
    API --> PG[(PostgreSQL + pgvector<br/>audit, knowledge, reminders)]
    Knowledge --> PG
    API -->|approved email only| SMTP[SMTP / Mailpit]
```

## Components

| Project | Owns | Never does |
| --- | --- | --- |
| `Crab.Web` | Blazor UI, page and layout state, browser preferences | Talks to Mock CRM, SQLite or Gemini text APIs directly |
| `Crab.Api` | Auth, normalized endpoints, `ICrmClient`, the Agent, RAG, audit, email, reminders | Exposes EF entities or raw provider errors |
| `Crab.McpServer` | Stateless MCP server with the five read-only CRM tools, guarded by role | Keeps conversation memory or reads SQLite |
| `Crab.MockCrm` | Synthetic CRM API, EF Core entities, migrations, seed data | Pretends to be a real bank system |
| `Crab.Integration` | `ICrmClient` + `MockCrmClient`, demo JWT validation, roles and the tool policy, shared by API and MCP server | Knows about the Agent, EF or the UI |
| `Crab.Contracts` | Dependency-free public DTOs shared by Web and API | Depends on anything else |
| `tools/Crab.Evaluation` | Explicit, quota-consuming evaluation runs | Runs as part of `dotnet test` |

CRM failures become safe 400/404/502/504 responses at the API edge.

## An Assistant turn

1. The Web posts the message with the user's bearer token. The API binds
   the conversation to that user ID and role.
2. `ChatClientAgent` calls Gemini through `Microsoft.Extensions.AI`. The
   pipeline is function invocation, then a transient-retry decorator (for 429
   and 5xx), then an audit decorator.
3. CRM tools call `Crab.McpServer` with the same bearer token. The MCP server
   validates it again and applies `DemoToolAuthorizationPolicy`, so unknown
   roles and tools are denied.
4. `search_knowledge` runs only when product, policy or suitability evidence
   is needed. See [Knowledge retrieval](#knowledge-retrieval-rag).
5. Presentation tools return typed work products: Next Best Action, email
   draft, call script and reminder proposal. They have no side effects.
6. The response carries the reply, the artifacts, safe evidence (tool names
   and sources, no payloads) and a `CrmContextSnapshot` for the context
   strip. The snapshot is fetched through MCP as the signed-in user.

**Model profiles** are allowlisted:

| Profile | Model |
| --- | --- |
| Economy (default) | `gemini-3.5-flash-lite` |
| Demo | `gemini-4-hydrogen` |

## CRM tools (MCP)

`Crab.McpServer` exposes five read-only tools over stateless Streamable HTTP:

- `search_customer`
- `get_customer`
- `get_customer_interactions`
- `get_customer_opportunities` (optional product-type filter)
- `get_customer_campaigns`

There is no SQL, filesystem or generic HTTP tool.

The API-side wrappers update the conversation's active references only after
an unambiguous result. A two-opportunity list never selects the first one.
Changing customer clears the opportunity and campaign references.

To check the tool surface without using Gemini:

```powershell
dotnet run --project backend/Crab.Api -- --verify-crm-mcp
```

## Knowledge retrieval (RAG)

```text
INGEST    Markdown -> heading/paragraph chunks -> Gemini embedding -> pgvector
RETRIEVE  question -> query embedding -> exact cosine search -> distance cut-off -> sources
```

- The corpus is eight synthetic Markdown documents listed in
  `vectorstore/knowledge-base/manifest.json`.
- Ingestion (`--ingest-knowledge`) hashes each document and skips unchanged
  ones. A changed document has its chunks replaced in one transaction.
- `--search-knowledge "<q>"` prints the accepted sources with their distances.

All settings are under `Knowledge` in `appsettings.json`:

| Setting | Value | Why |
| --- | --- | --- |
| Embedding | `gemini-embedding-2`, 768 dims | Smallest recommended size; ample for ~50 chunks |
| `TopK` | 5 | Enough context without diluting the answer |
| `MaxCosineDistance` | 0.30 | Supported probes scored 0.21–0.27; an unsupported "yacht financing" probe scored 0.37 and is rejected |
| Chunks | 1,500 target / 2,000 max / 200 overlap (characters) | Split by heading, then paragraph |

Search is exact, with no HNSW or IVFFlat index; at this size an index gains
nothing. Results carry chunk text and source metadata, never vectors. When
there is no accepted evidence the Agent says so instead of answering from
memory. Suitability needs both CRM facts and knowledge, and a similarity
score is never treated as a suitability decision.

## Identity and authorization

- The demo sign-in issues short-lived signed JWTs for three synthetic roles.
- Relationship Manager and Branch Manager can use all five CRM tools.
  Intern can use only `search_customer` and `get_customer`.
- Tool discovery is filtered for the Agent, but the MCP server's check is the
  one that counts.
- MCP connections are cached per bearer token, so one user's connection is
  never reused for another.

## Human-approved actions

- **Email.** The model has no `send_email` tool. The RM edits the draft and
  clicks **Approve & Send**, and the API sends exactly those To, Subject and
  Body fields through `IEmailSender` (Mailpit in development). A metadata-only
  ledger keyed by conversation and artifact stops a double send.
- **Reminders.** These are CRAB data, not CRM records. A proposal becomes an
  `rm_reminders` row only after explicit confirmation. Reminders can be
  edited, rescheduled, completed and reopened. There is no scheduler or
  notification worker.

## Speech and attachments

- **Live dictation** always produces editable text and never auto-sends.
  There are three options:
  - Browser SpeechRecognition.
  - Gemini Live: the browser streams PCM16 directly to Gemini using a
    one-use constrained token minted by the API, so the key never reaches
    the browser.
  - Local Whisper.net.
- **Attachments** (PDF, TXT, Markdown, audio) are extracted or transcribed,
  then kept in a process-local `ConversationAttachmentStore` owned by the user
  and conversation.
  - Gemini audio files are deleted from Gemini after transcription.
  - Attachment text is untrusted user context. It is never CRM fact,
    Knowledge or RAG input.

## State and storage

| Data | Where | Lifetime |
| --- | --- | --- |
| CRM records | Mock CRM SQLite | Seeded synthetic data |
| Conversation and active entity references | `AgentSession` in API memory | Until New Conversation, sign-out, restart or 2 hours idle (`AI:ConversationIdleTimeout`; at most `AI:MaxConversations`, oldest idle dropped first) |
| Resume handle | One opaque ID in `sessionStorage` | Browser session |
| UI preferences | `localStorage` (`crab.user-preferences.v1`) | Persistent; theme, model, reasoning only |
| Audit, knowledge, reminders, email ledger, drafting runs | PostgreSQL | Persistent; metadata only, no prompts or CRM payloads |
| Attachments | API memory | Same as the conversation |

`CrmConversationContext` holds only `ActiveCustomerId`,
`ActiveOpportunityId` and `ActiveCampaignId`. It stores references, not
cached CRM facts.

Without PostgreSQL the API still starts for CRM-only use. In that mode
knowledge search returns no evidence and audit is a no-op.

## UI conventions

- **Colour has meaning:**
  - Teal is CRM actions and navigation.
  - Berry is the Assistant.
  - Green, amber and red are reserved for status, and status never relies
    on colour alone.
- **Themes.** Graphite dark and off-white light themes, chosen from the user
  menu (System/Dark/Light).
- **Styling.** Tailwind v4 is compiled locally from
  `frontend/Crab.Web/Styles/tailwind.css`. There is no Bootstrap and no other
  UI framework.
- **Layout.** The app is dense and record-centric. A wide desktop rail
  collapses to a top bar on narrow screens.

## Decisions

See [decisions.md](decisions.md) for why things are this way: mock CRM,
Agent Framework with Gemini, Postgres/pgvector, audit, MCP, human approval,
demo auth and speech. There is no CORS, because all API calls come from the
Blazor server. There is no Redis, and chat history is not durable.
