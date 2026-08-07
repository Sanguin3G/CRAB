# Architecture

## Implemented architecture

```mermaid
flowchart LR
    Browser --> Web[Crab.Web<br/>Blazor Interactive Server]
    Web -->|HTTP| API[Crab.Api<br/>ASP.NET Core Web API]
    API --> Adapter[ICrmClient<br/>MockCrmClient]
    Adapter -->|HTTP| Mock[Crab.MockCrm<br/>ASP.NET Core API]
    Mock --> EF[EF Core]
    EF --> DB[(SQLite<br/>synthetic data)]
```

The current customer flow is:

```text
Browser -> Crab.Web -> HTTP -> Crab.Api -> ICrmClient/HTTP -> Crab.MockCrm -> EF Core -> SQLite
```

Responsibilities and boundaries:

- `Crab.Web` renders the Blazor UI, owns local page state, and calls only `Crab.Api`.
- `Crab.Api` exposes normalized application endpoints and owns the CRM provider boundary.
- `ICrmClient` hides provider-specific HTTP details from API controllers.
- `MockCrmClient` calls the separate mock CRM service and explicitly maps its responses.
- `Crab.Contracts` contains dependency-free normalized public contracts.
- `Crab.MockCrm` owns EF Core entities, migrations, seed data, and its SQLite database.
- EF Core entities are not exposed as public API contracts.
- `Crab.Api` and `Crab.Web` do not access the SQLite file or `MockCrmDbContext`.
- CRM failures are translated into safe validation, not-found, gateway, and timeout responses.
- Current CRM records and source metadata describe a local synthetic provider only.

The separate mock CRM preserves a realistic HTTP boundary for local OJT work.
It is a development substitute, not a real Bank A CRM integration.

## Planned architecture

The following components are planned and are not implemented in the current
repository:

```mermaid
flowchart LR
    API[Crab.Api]
    API -. planned .-> CRM[Bank A CRM Sandbox provider]
    API -. planned .-> MCP[MCP tools and context]
    API -. planned .-> RAG[RAG retriever and embeddings]
    API -. planned .-> LLM[LLM gateway]
    API -. planned .-> PG[(PostgreSQL + pgvector)]
    API -. planned .-> REDIS[Redis context store]
    API -. planned .-> AUDIT[Persistent audit logging]
```

Planned work must not be represented as a current dependency. A future real
CRM adapter may implement `ICrmClient` after its API contract,
authentication, and approved display fields are verified. The local SQLite
database is not the final Bank A CRM database.

## Current design decisions

- Interactive Server provides straightforward server-side Blazor interactivity without a WebAssembly client project.
- The separate API boundary keeps the web application independent from provider implementations.
- Tailwind CSS is compiled locally; Bootstrap and additional frontend frameworks are not used.
- PostgreSQL, pgvector, Redis, RAG, MCP, and LLM integration are deferred until their requirements are concrete.
- CORS is deferred because current API calls originate from the Blazor server rather than directly from the browser.
- The local mock CRM decision is recorded historically in `docs/decisions/0001-local-mock-crm.md`.
