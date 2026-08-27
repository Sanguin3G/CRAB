# Repository structure

```text
crab/
├── backend/
│   ├── Crab.Api/               # API, agent, CRM adapter, audit, RAG, reminders
│   ├── Crab.Api.Tests/         # API, agent, RAG, and integration tests
│   ├── Crab.Contracts/         # dependency-free public HTTP contracts
│   ├── Crab.McpServer/         # local read-only CRM MCP capability server
│   ├── Crab.MockCrm/           # synthetic CRM HTTP service and SQLite owner
│   └── Crab.MockCrm.Tests/
├── frontend/Crab.Web/          # Blazor Interactive Server RM workstation
├── tools/Crab.Evaluation/      # explicit live-Gemini evaluation runner
├── vectorstore/knowledge-base/ # synthetic knowledge sources and manifest
├── docs/                       # canonical product, architecture, setup, and ADR docs
├── scripts/                    # demo readiness and reset helpers
├── artifacts/evaluation/       # ignored local evaluation snapshots
├── compose.yaml                # PostgreSQL + pgvector and Mailpit
├── CRAB.sln
└── README.md
```

`Crab.Web` calls `Crab.Api`; it does not access Mock CRM SQLite. Assistant CRM
capabilities flow through `Crab.McpServer`, while the Web workspace uses the
normal API/`ICrmClient` boundary. See `docs/architecture.md` for ownership and
runtime topology rather than duplicating it here.
