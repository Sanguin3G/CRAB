# CRAB

CRAB means **Customer Relationship Assistant for Banking**. It is a .NET 10 mock project for exploring a small, understandable foundation for banking relationship assistance.

## Current phase

Day 2 — CRM workspace shell and CRM client configuration. The repository includes:

- an ASP.NET Core controller-based API;
- a Blazor Web App using global Interactive Server rendering;
- a dependency-free shared `SystemInfoResponse` contract;
- Tailwind CSS v4;
- health checks and built-in OpenAPI;
- API integration tests;
- a browser -> `Crab.Web` -> `Crab.Api` system-status path;
- a responsive `/workspace` shell with honest CRM and assistant empty states;
- a fixed, clearly labeled demo Relationship Manager identity;
- a global light/dark theme toggle with `crab-theme` persistence;
- disabled CRM client configuration prepared in `Crab.Api`;
- GitHub Actions CI.

CRM calls, customer data, LLM, PostgreSQL, pgvector, Redis, RAG, authentication, and persistent audit behavior remain deferred.

## Repository structure

```text
backend/Crab.Api/           ASP.NET Core controller-based API
backend/Crab.Contracts/     Dependency-free shared contracts
backend/Crab.Api.Tests/     API integration tests
frontend/Crab.Web/          Blazor Web App with global Interactive Server
vectorstore/knowledge-base/ Reserved future non-sensitive knowledge sources
data/                       Reserved synthetic/sample data location
docs/                       Architecture, setup, scope, and future proposals
```

See [TRAINING_PLAN.md](TRAINING_PLAN.md), [DAILY_SCHEDULE.md](DAILY_SCHEDULE.md), [references.md](references.md), and [docs/repo-structure.md](docs/repo-structure.md).

## Prerequisites

- .NET SDK 10.0.301 or a compatible .NET 10 feature band
- Node.js and npm
- Git
- A trusted local ASP.NET Core HTTPS development certificate

Docker availability is checked during Phase 0, but Docker is not required to build or run this phase. PostgreSQL and pgvector setup begins in Week 2.

## Initial setup

```bash
npm ci --prefix frontend/Crab.Web
npm run css:build --prefix frontend/Crab.Web

dotnet restore CRAB.sln
dotnet build CRAB.sln
dotnet test CRAB.sln
```

## Development

Use three terminals from the repository root:

```bash
dotnet watch --project backend/Crab.Api --launch-profile https
```

```bash
dotnet watch --project frontend/Crab.Web --launch-profile https
```

```bash
npm run css:watch --prefix frontend/Crab.Web
```

Expected URLs:

- API: `https://localhost:7101`
- Health: `https://localhost:7101/health`
- System information: `https://localhost:7101/api/system/info`
- OpenAPI JSON: `https://localhost:7101/openapi/v1.json`
- Web: `https://localhost:7201`
- Workspace: `https://localhost:7201/workspace`
- System Status: `https://localhost:7201/system-status`

## Tests and formatting

```bash
dotnet test CRAB.sln
dotnet format CRAB.sln --verify-no-changes
```

## Configuration and secrets

`.env.example` lists future configuration names only. No credentials are required for Phase 0. Do not commit `.env`, API keys, CRM tokens, LLM credentials, database passwords, customer information, or API exports.

Future local secrets should use .NET Secret Manager, with deployment-specific secret storage later.

The demo identity is configuration only; CRAB has no login or authentication system. CRM integration is disabled by default, and the `/workspace` search and assistant controls do not call external services yet.

## Git workflow

Use the simple team flow:

```text
main
<- develop
<- feature/<feature-name>
```

Keep `main` stable. Make small feature branches, open Pull Requests into `develop`, and merge `develop` into `main` when the team has a working checkpoint. Do not claim branches exist until they are created.

Use Conventional Commit messages such as:

```text
chore: correct CRAB repository structure
feat(crm): add customer connector
test(crm): cover CRM timeout response
docs: update integration proposal
```

## Future phases

1. CRM API connectivity and mock fallback
2. Customer workspace and supported intents
3. LLM-assisted grounded drafting
4. Context management and persistence
5. Evaluation, hardening, and demo preparation

See [docs/architecture.md](docs/architecture.md), [docs/development-setup.md](docs/development-setup.md), [docs/scope.md](docs/scope.md), [docs/crm-api-notes.md](docs/crm-api-notes.md), [docs/integration-proposal.md](docs/integration-proposal.md), and [docs/demo-script.md](docs/demo-script.md).
