# Repository structure

```text
crab/
├── CRAB.sln
├── global.json
├── Directory.Build.props
├── .editorconfig
├── .gitignore
├── .env.example
├── compose.yaml
├── README.md
├── TRAINING_PLAN.md
├── DAILY_SCHEDULE.md
├── references.md
├── docs/
├── backend/
│   ├── Crab.Api/              # CRAB API, agent, CRM adapter, audit and RAG services
│   ├── Crab.Contracts/        # dependency-free HTTP contracts
│   ├── Crab.Api.Tests/
│   ├── Crab.MockCrm/          # synthetic CRM HTTP service and SQLite owner
│   └── Crab.MockCrm.Tests/
├── frontend/
│   └── Crab.Web/               # Blazor Interactive Server UI
├── vectorstore/
│   └── knowledge-base/        # synthetic Day 7 sources and manifest
└── data/
```

The existing projects were moved without regenerating their source:

```text
src/Crab.Api         -> backend/Crab.Api
tests/Crab.Api.Tests -> backend/Crab.Api.Tests
src/Crab.Contracts   -> backend/Crab.Contracts
src/Crab.Web         -> frontend/Crab.Web
```
