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
