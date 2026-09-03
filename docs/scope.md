# Historical Phase 0 scope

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
## Day 12 demo authentication and speech boundary

CRAB now has a small synthetic demo identity model. The API owns three seeded
accounts and issues short-lived signed tokens; this is not Bank A IAM and does
not claim production authentication, MFA, OAuth/OIDC, password reset, or
database-backed user management.

The MCP server independently validates the bearer token and applies a
centralized default-deny role-to-tool policy. Live speech supports browser
SpeechRecognition and local CPU-first Whisper as separate providers. Temporary
conversation attachments support PDF, TXT, Markdown, and provider-bounded
uploaded audio; they remain untrusted process-local supplemental context, not
CRM, approved Knowledge, RAG ingestion, or durable file history. Browser
recognition may use an online browser-provided service; local Whisper processes
audio locally and does not retain it. Uploaded raw audio is discarded after
transcription, and speech text is placed in the editable composer without
automatically sending an Assistant request. Gemini Developer API use is a
synthetic demo integration subject to current provider limits and is not a
claim that real bank recordings are safe for this prototype.
