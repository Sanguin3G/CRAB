# Architecture

```mermaid
flowchart LR
    Browser --> Web[Crab.Web<br/>Blazor Interactive Server]
    Web --> API[Crab.Api<br/>ASP.NET Core Web API]

    API -->|HTTP| Mock[Crab.MockCrm<br/>ASP.NET Core + SQLite]
    Mock --> DB[(SQLite<br/>synthetic data)]

    API -. Future .-> CRM[CRM Sandbox API]
    API -. Future .-> LLM[LLM Provider]
    API -. Future .-> PG[(PostgreSQL + pgvector)]
    API -. Future .-> Redis[(Redis or in-memory context)]
```

## Implemented now

- Blazor Web App with global Interactive Server rendering;
- responsive customer workspace shell at /workspace;
- fixed demo Relationship Manager identity from web configuration;
- global light/dark theme with local preference persistence;
- ASP.NET Core controller-based API;
- system-status HTTP flow;
- Tailwind CSS v4;
- health endpoint;
- built-in OpenAPI;
- Crab.MockCrm with EF Core SQLite, migrations, and synthetic seed data;
- customer search and details endpoints in the mock CRM;
- ICrmClient HTTP adapter and normalized customer contracts in Crab.Api;
- LocalMock provider status and safe source metadata on customer details;
- customer search, profile, holdings, and maturity display in /workspace;
- visible synthetic-data provider indicator in the workspace;
- controlled CRM unavailable and timeout responses;
- API integration tests;
- GitHub Actions CI.

## Not implemented yet

The supplied real CRM API, interactions, opportunities, PostgreSQL, pgvector, RAG, an LLM gateway, chat, MCP, audit persistence, authentication, context management, and Redis are future components. The current mock CRM is synthetic local infrastructure, not a real bank provider.

Interactive Server was chosen because the mock project needs straightforward server-side interactivity without a WebAssembly client project. A separate API boundary remains useful for future external integrations and keeps the web project dependent on HTTP plus shared contracts rather than the API implementation.

Tailwind is locally compiled and Bootstrap is not used. PostgreSQL is deferred until persistence is required. Interactive Auto and WebAssembly are not enabled.

The current system-status page and customer workspace use HTTP clients on the Blazor server. CORS is deferred because there is no direct browser-origin API request. A restricted policy will be introduced only if a future browser-origin request requires it.

## Local mock CRM decision

The separate Crab.MockCrm service exists because the original hackathon brief assumes a Bank A CRM Sandbox API, while the OJT environment does not currently provide that sandbox. Keeping the mock behind an HTTP boundary gives the team deterministic synthetic relational data and a realistic replacement point. Crab.Api depends on `ICrmClient`; the current `MockCrmClient` can later be replaced by a verified `BankACrmClient` without making Crab.Web depend on provider-specific details.

All current CRM records are synthetic development data. They contain no real customer, account, contact, or banking information. Customer details carry safe logical source metadata for future grounded responses.

The data boundary is intentionally:

```text
Crab.Web -> HTTP -> Crab.Api -> HTTP -> Crab.MockCrm -> SQLite
```

Crab.Api does not reference the mock CRM project or its EF Core context. Ordinary session state is not an MCP implementation. MCP and context management remain future work.
