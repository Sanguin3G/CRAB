# CRAB Repository Instructions

## Project identity

CRAB means Customer Relationship Assistant for Banking. It is a one-person,
one-month .NET fresher OJT proof of concept adapted from the Bank A AI Agent
CRM hackathon brief.

CRAB is not a production banking system and is not connected to a real Bank A
environment. All local CRM records are synthetic development data. The
planned hackathon functionality may be reduced to a realistic OJT scope.

## Required reading

Before substantial changes, inspect:

- `docs/PROJECT_STATUS.md`;
- `docs/architecture.md`;
- `docs/scope.md`;
- `docs/development-setup.md`;
- `docs/crm-api-notes.md`;
- relevant files under `docs/decisions/`;
- `TRAINING_PLAN.md` when milestone order matters;
- `DAILY_SCHEDULE.md` when the daily task depends on it.

Do not assume planned functionality is implemented. Confirm it from code,
configuration, migrations, or tests.

## Verified solution areas

- `frontend/Crab.Web` — Blazor Web App user interface;
- `backend/Crab.Api` — CRAB application API and integration layer;
- `backend/Crab.Contracts` — dependency-free shared contracts;
- `backend/Crab.MockCrm` — synthetic CRM API and SQLite owner;
- `backend/Crab.Api.Tests` — API integration and adapter tests;
- `backend/Crab.MockCrm.Tests` — mock CRM and SQLite tests.

## Stable architecture boundaries

The primary flow is:

```text
Crab.Web -> HTTP -> Crab.Api -> ICrmClient/HTTP -> Crab.MockCrm -> EF Core -> SQLite
```

- `Crab.Web` calls `Crab.Api` only.
- `Crab.Web` must not call `Crab.MockCrm` directly or access SQLite.
- `Crab.Api` must not reference `MockCrmDbContext` or open the mock database.
- `Crab.Api` accesses CRM behavior through `ICrmClient`.
- `Crab.MockCrm` owns its database, migrations, entities, and seed data.
- EF Core entities must not be exposed as public API contracts.
- External CRM responses must be explicitly mapped into CRAB contracts.
- Synthetic data must not be described as real Bank A data.
- The mock CRM is a development substitute for a future real CRM provider.

Architecture changes require an explicit task and appropriate documentation.

## Change discipline

1. Inspect the current code, status, and recent history before editing.
2. Preserve unrelated working-tree changes.
3. Follow existing repository conventions.
4. Prefer the smallest complete vertical slice.
5. Avoid unnecessary abstractions and infrastructure.
6. Report uncertainty instead of guessing.

Do not use `git reset --hard` or `git clean -fd`. Do not rewrite history,
push automatically, or merge automatically. Codex may create local commits at
meaningful, verified checkpoints for coherent code or documentation work.
Do not claim checks passed unless they were executed.

## Codex orchestration

The parent implementation agent owns repository truth, architecture-sensitive
decisions, edits, verification, semantic commits, and the final report. Treat
an external ChatGPT/Sol plan as intent and constraints, not as repository
truth; inspect the current repository before acting on it. Codex must not
depend on Sol being available.

Use specialist subagents selectively and only for bounded, read-only questions
that materially reduce uncertainty. Do not delegate a small, known-surface
task that direct inspection can settle quickly. Route repository tracing to
`@explore`, installed-version or official API questions to
`@docs_researcher`, current external evidence to `@web_researcher`, and
documentation audits to `@technical_writer`.

When relevant specialist investigations are delegated, wait for all of them
and consolidate their evidence before implementation or a final
recommendation. Specialists do not edit files, make architecture decisions,
stage, commit, push, or own Git history. The parent retains those duties.

The current operational mapping is Terra high for the parent; Luna high for
specialists; and Luna xhigh only for a bounded, materially difficult unresolved
investigation. These names are changeable mappings, not repository
dependencies. See [the detailed Codex workflow](docs/codex-workflow.md).

## Scope discipline

Do not introduce authentication, ASP.NET Identity, JWT, Redis, PostgreSQL,
pgvector, RAG, embeddings, MCP, LLM integration, email sending, Docker, cloud
deployment, or another frontend framework unless the current task explicitly
requests it. When explicitly introduced, inspect the architecture first,
update project status, update architecture documentation, and create an ADR
when the decision is meaningful.

## Verification

These commands are valid from the repository root:

```bash
npm run css:build --prefix frontend/Crab.Web
dotnet restore CRAB.sln
dotnet build CRAB.sln
dotnet test CRAB.sln
dotnet format CRAB.sln --verify-no-changes
```

Run checks appropriate to the changes. CI also restores, builds Tailwind,
builds Release, tests Release, and verifies formatting.

## Documentation maintenance

After a substantial verified milestone, update `docs/PROJECT_STATUS.md` with
only completed functionality and honest command results. Update
`docs/architecture.md` only when implemented architecture changes. Preserve
historical ADRs; create a new ADR when an old decision is replaced. Do not use
this file as a feature log or create a giant development diary. Git history is
the detailed record of individual changes.

## Local commit workflow

Codex may create local commits for this repository when a coherent change has
been implemented and verified. Codex must never push automatically.

### Before implementation

Always inspect:

```text
git status
git diff
git log --oneline -10
```

Identify pre-existing modifications, untracked files, and files unrelated to
the task. Preserve unrelated user work. Never stage blindly with `git add .`;
stage only reviewed, explicit paths.

### Commit boundaries

One commit represents one coherent purpose or capability. A commit should
answer, “What capability or change does this commit introduce?” rather than,
“What files happened to change?”

Commit when the unit is internally consistent, appropriately verified, and a
safe checkpoint. Do not create one giant milestone dump or meaningless
micro-commits. Tests that directly verify a capability travel with that
capability. Migrations normally travel with the schema/domain change that
requires them. Infrastructure should remain separately reviewable from future
feature implementation.

### Before every commit

Run and inspect:

```text
git status
git diff
git diff --staged
```

Verify that only intended files are staged and that no `.env`, password,
Gemini key, generated junk, or unrelated user file is included. Run the
smallest meaningful verification for the checkpoint, such as
`docker compose config`, `dotnet build`, or the relevant test project.

Prefer purpose-oriented Conventional Commit messages, for example:

```text
chore(workflow): add purpose-based Codex commit policy
chore(infra): run CRAB AI database on Docker pgvector
docs(rag): document Day 7 RAG implementation decisions
```

Codex must not push, force-push, rewrite published history, reset/remove user
commits, or rebase shared history without explicit user instruction. At the
end of a task, report each local commit hash, message, purpose, remaining
uncommitted files, and confirm that nothing was pushed.
