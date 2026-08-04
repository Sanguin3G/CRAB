# Repository structure

```text
crab/
├── CRAB.sln
├── global.json
├── Directory.Build.props
├── .editorconfig
├── .gitignore
├── .env.example
├── README.md
├── TRAINING_PLAN.md
├── DAILY_SCHEDULE.md
├── references.md
├── docs/
├── backend/
│   ├── Crab.Api/
│   ├── Crab.Contracts/
│   └── Crab.Api.Tests/
├── frontend/
│   └── Crab.Web/
├── vectorstore/
│   └── knowledge-base/
└── data/
```

The existing projects were moved without regenerating their source:

```text
src/Crab.Api         -> backend/Crab.Api
tests/Crab.Api.Tests -> backend/Crab.Api.Tests
src/Crab.Contracts   -> backend/Crab.Contracts
src/Crab.Web         -> frontend/Crab.Web
```
