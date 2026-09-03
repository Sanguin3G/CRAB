# CRAB scope

## Current prototype boundary

CRAB is a synthetic relationship-manager demo. It includes multi-role demo
authentication, MCP-enforced CRM read authorization, approved-Knowledge
retrieval, human-approved email/reminder actions, and a process-local Assistant
conversation.

The Assistant can accept temporary PDF, TXT, Markdown, and bounded audio
attachments. Attachments are supplemental user material only: they are not CRM
facts, approved Knowledge, RAG input, or durable file history. Live dictation
offers Browser SpeechRecognition, Gemini Live, and Local Whisper; uploaded
audio separately offers Gemini Transcribe or Local Whisper. Speech always ends
as editable composer text and never sends a request automatically.

## Deliberately outside this prototype

- a real Bank A CRM adapter;
- production identity, compliance, retention, or Knowledge governance;
- durable conversation or file storage;
- image attachments, vision, OCR, DOCX, and attachment RAG;
- new CRM write operations, background automation, and additional MCP tools.

All data, identities, email addresses, and recordings used by the demo are
synthetic. **FINAL FEATURE FREEZE ACTIVE.**

## Historical Phase 0 scope

## Included in Phase 0

- repository foundation;
- corrected submission structure;
- API foundation;
- Blazor foundation;
- Tailwind toolchain;
- web-to-API system-status path;
- health checks;
- OpenAPI;
- integration tests;
- CI;
- documentation;
- configuration placeholders.

## Excluded from Phase 0

- CRM integration;
- `POST /chat`;
- customer endpoints;
- opportunity endpoints;
- interaction endpoints;
- DeepSeek integration;
- embeddings;
- RAG;
- pgvector;
- PostgreSQL runtime;
- Entity Framework Core;
- Redis;
- MCP/context implementation;
- authentication;
- authorization;
- persistent audit logs;
- email sending;
- deployment.

## Current implementation note

This file records the original Phase 0 boundary, not the current product
scope. Later milestone work has
implemented the CRM foundation, the Agent Framework/Gemini assistant, and an
optional PostgreSQL-backed AI audit store. Day 7 also implemented synthetic
knowledge ingestion, Gemini embeddings, PostgreSQL + pgvector retrieval,
grounded source metadata, and a local MCP CRM capability boundary. The Phase 0
exclusions remain historical rather than a claim that those features are absent
from the current repository. Redis, durable chat history, production security,
and production knowledge approval remain deferred.
## Day 12–13 demo authentication, speech, and attachment boundary

CRAB now has a small synthetic demo identity model. The API owns three seeded
accounts and issues short-lived signed tokens; this is not Bank A IAM and does
not claim production authentication, MFA, OAuth/OIDC, password reset, or
database-backed user management.

The MCP server independently validates the bearer token and applies a
centralized default-deny role-to-tool policy. Live speech supports browser
SpeechRecognition, direct browser-to-Gemini Live transcription using a
constrained short-lived token, and local CPU-first Whisper as separate
providers. Temporary
conversation attachments support PDF, TXT, Markdown, and provider-bounded
uploaded audio; they remain untrusted process-local supplemental context, not
CRM, approved Knowledge, RAG ingestion, or durable file history. Browser
recognition may use an online browser-provided service; Gemini Live streams
microphone PCM directly to Gemini and Local Whisper processes audio locally.
Neither retains captured audio in CRAB. Uploaded raw audio is discarded after
transcription, and speech text is placed in the editable composer without
automatically sending an Assistant request. Gemini Developer API use is a
synthetic demo integration subject to current provider limits and is not a
claim that real bank recordings are safe for this prototype.
