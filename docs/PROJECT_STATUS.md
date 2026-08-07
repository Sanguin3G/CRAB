# CRAB Project Status

## Last inspected

2026-08-07. This status was checked against the solution, project files,
configuration, controllers, integrations, migrations, tests, documentation,
and CI workflow.

## Current milestone

Day 4 complete, with a dedicated frontend identity pass complete -- the
read-only SQLite-backed interactions and opportunities flow now sits inside a
record-centric CRAB workstation shell.

## Implemented

### Repository foundation

- .NET 10 solution with six projects under `backend/` and `frontend/`;
- nullable reference types, implicit usings, deterministic builds, and CI metadata;
- ASP.NET Core controller APIs, health checks, ProblemDetails, and built-in OpenAPI;
- GitHub Actions restore, Tailwind, Release build, tests, and format verification;
- API and mock CRM automated tests;
- repository, setup, scope, architecture, and integration documentation.

### Web application

- Blazor Web App with global Interactive Server rendering;
- Tailwind CSS v4 with locally compiled output;
- home, system-status, and responsive customer workspace pages;
- fixed demo Relationship Manager identity;
- global light/dark theme with persisted browser preference;
- customer ID/name search and optional 30-day maturity filter;
- customer selection, masked profile details, and product holdings;
- functional Overview, Interactions, and Opportunities tabs;
- lazy related-data loading with cancellation, retry, loading, empty, and error states;
- maturity states, no-results, CRM-unavailable, and synthetic-data indicators;
- source metadata display for customer details;
- left application sidebar with real-route navigation, RM identity, and theme
  control;
- semantic teal CRM, berry Assistant, neutral-surface, and status tokens;
- compact customer record header, product rows, interaction timeline, and
  opportunity rows;
- living blue-crab SVG mark, object-style icon set, tactile controls, and
  graphite/light theme refinements;
- calibrated standard-size workstation treatment at the normal 100% browser
  setting, with selectively enlarged readable text, controls, CRM rows, and
  tabs while preserving useful information density;
- spacious desktop application rail widened to approximately 255px, with
  compact responsive behavior preserved below laptop widths;
- compact diagnostic system-status rows and start screen using the shared
  application shell;
- assistant panel remains an unavailable placeholder.

### CRM simulation

- separate `Crab.MockCrm` ASP.NET Core application;
- EF Core SQLite database owned only by the mock CRM;
- development migrations and idempotent synthetic seed data;
- customer, product-holding, interaction, and opportunity entities;
- customer search, customer details, interaction, opportunity, maturity-filter,
  and health endpoints.

### CRM integration

- `ICrmClient` abstraction in `Crab.Api`;
- typed HTTP client from `Crab.Api` to `Crab.MockCrm`;
- explicit external-response mapping into normalized CRAB contracts;
- `SourceReference` metadata on customer details;
- `LocalMock` provider status at `/api/crm/status`;
- controlled validation, not-found, unavailable, timeout, and bad-response handling;
- API and adapter tests for customer, interaction, and opportunity flows.

## Current architecture

```text
Crab.Web
    -> HTTP
Crab.Api
    -> ICrmClient / HTTP
Crab.MockCrm
    -> EF Core
SQLite
```

`Crab.Web` owns presentation and local UI state. `Crab.Api` owns normalized
application endpoints and the CRM adapter boundary. `Crab.Contracts` owns
shared public models. `Crab.MockCrm` owns synthetic CRM data, EF Core,
migrations, and SQLite.

## Known limitations

- CRM data is synthetic development data only.
- No real Bank A CRM Sandbox is connected or verified.
- Interactions and opportunities are read-only in this milestone.
- The assistant chat panel is not functional.
- No authentication, authorization, production security, or compliance model exists.
- The application is intended for local development and OJT demonstration.

## Deferred

- campaigns;
- conversation context;
- MCP;
- RAG and embeddings;
- PostgreSQL and pgvector;
- LLM integration;
- product recommendations;
- email and call-script drafting;
- persistent audit logging;
- authentication and authorization;
- Docker and deployment;
- real Bank A CRM integration.

## Next milestone

Prepare the read-only CRM flow for later assistant work. Chat, LLM, MCP, and
grounded generation remain deferred until their requirements and integration
boundaries are explicitly introduced.

## Verification status

Commands executed for this milestone:

- Tailwind build: pass;
- git diff --check: pass;
- Playwright/Edge inspection: pass -- workspace in light at 1440x900, dark at
  1366x768, and responsive workspace at 1024x768; System Status in dark at
  1366x768; search, customer selection, Interactions and Opportunities tabs,
  theme persistence, disabled Assistant state, and horizontal overflow were
  inspected.
- `dotnet restore CRAB.sln`: pass;
- `dotnet build CRAB.sln`: pass;
- `dotnet test CRAB.sln`: pass -- 41 tests;
- `dotnet build CRAB.sln --configuration Release`: pass;
- `dotnet test CRAB.sln --configuration Release --no-build`: pass -- 41 tests;
- `dotnet format CRAB.sln --verify-no-changes`: pass.

Future tasks must rerun checks appropriate to their changes rather than
treating this document as permanently current.
