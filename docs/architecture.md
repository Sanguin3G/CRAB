# Architecture

```mermaid
flowchart LR
    Browser --> Web[Crab.Web<br/>Blazor Interactive Server]
    Web --> API[Crab.Api<br/>ASP.NET Core Web API]

    API -. Phase 1 .-> CRM[CRM Sandbox API]
    API -. Phase 2 .-> LLM[LLM Provider]
    API -. Phase 2 .-> PG[(PostgreSQL + pgvector)]
    API -. Phase 3 .-> Redis[(Redis or in-memory context)]
```

## Implemented now

- Blazor Web App with global Interactive Server rendering;
- responsive customer workspace shell at `/workspace`;
- fixed demo Relationship Manager identity from web configuration;
- global light/dark theme with local preference persistence;
- ASP.NET Core controller-based API;
- system-status HTTP flow;
- Tailwind CSS v4;
- health endpoint;
- built-in OpenAPI;
- disabled CRM API options and named `Crm` `HttpClient` registration;
- API integration tests;
- GitHub Actions CI.

## Not implemented yet

CRM calls, customer data, PostgreSQL, pgvector, RAG, an LLM gateway, chat, MCP, audit persistence, authentication, context management, and Redis are future components. They are not implemented in Day 2.

Interactive Server was chosen because the mock project needs straightforward server-side interactivity without a WebAssembly client project. A separate API boundary remains useful for future external integrations and keeps the web project dependent on HTTP plus shared contracts rather than the API implementation.

Tailwind is locally compiled and Bootstrap is not used. PostgreSQL is deferred until persistence is required. Interactive Auto and WebAssembly are not enabled.

The current system-status page uses an HTTP client on the Blazor server. CORS is deferred because there is no direct browser-origin API request. A restricted policy will be introduced only if a future browser-origin request requires it.

Ordinary session state is not an MCP implementation. MCP and context management remain future work.
