# ADR 0004: Use Docker PostgreSQL with pgvector for local AI infrastructure

## Status

Accepted — 2026-08-20

## Context

Day 6 introduced an optional PostgreSQL store for CRAB-side AI audit metadata.
The previous local verification used FlyEnv PostgreSQL 18.4, which did not
provide the `vector` extension. Day 7 needs a repeatable PostgreSQL + pgvector
environment while keeping CRAB applications native on Windows and preserving
the Mock CRM’s SQLite ownership.

## Decision

Use the pinned `pgvector/pgvector:0.8.6-pg18-trixie` image in the repository-root
`compose.yaml`. Bind it to `127.0.0.1:5433`, persist data in the named
`crab-postgres-data` volume, and expose database `crab_ai` through the local
`crab_app` role. Mount `/var/lib/postgresql` because PostgreSQL 18 uses a
major-version-specific data directory layout.

Run `Crab.Api`, `Crab.Web`, and `Crab.MockCrm` natively. Crab.Api connects to
Docker through Npgsql; Crab.MockCrm continues to own its SQLite database.
FlyEnv remains installed but is not a CRAB runtime dependency. WSL PostgreSQL,
WSL IP discovery, and `netsh portproxy` are not part of the workflow.

Enable the `vector` extension in `crab_ai` as infrastructure preparation. Do
not add the Day 7 knowledge schema or RAG behavior in this prep.

## Consequences

- Local setup is reproducible and includes the required vector extension.
- Native Windows development reaches PostgreSQL through one documented local
  port without a forwarding layer.
- The named volume preserves audit data across container recreation and
  `docker compose down`/`up` cycles.
- A local password remains in ignored `.env`/user-secrets only.
- Docker Desktop becomes a development prerequisite for the AI audit store.
- The existing Day 6 EF migration remains unchanged; no RAG migration is added.

## Follow-up outcome

This decision records the Day 7 preparation boundary, not a permanent ban on
knowledge storage. Day 7 later added the separate
`20260820040838_Day7KnowledgePersistence` migration, synthetic knowledge
ingestion, and exact pgvector retrieval. Those changes use the Docker
infrastructure selected here; this infrastructure decision remains unchanged.
