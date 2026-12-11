# Instructions for coding agents

CRAB (Customer Relationship Assistant for Banking) is a .NET 10 prototype that
runs on synthetic data only. It is not a production banking system. Never
describe synthetic records as real bank data.

Start with [README.md](README.md) and [docs/architecture.md](docs/architecture.md).
Confirm behaviour from code, configuration, migrations or tests before
assuming a feature exists.

## Boundaries that must hold

- `Crab.Web` calls `Crab.Api` only. It never calls Mock CRM or opens SQLite.
- `Crab.Api` reaches CRM data through `ICrmClient`. The Agent reaches it only
  through `Crab.McpServer`, which re-validates the caller's token and role.
- `Crab.MockCrm` owns its entities, migrations and seed data. EF entities are
  never public contracts; map them to `Crab.Contracts` types.
- The model has no side-effect tools. Email and reminders need explicit human
  approval in the UI.
- Conversation state holds entity references, not cached CRM facts.
  Attachments are untrusted user context, never Knowledge.
- Audit and logs carry metadata only: no prompts, CRM payloads or secrets.

## Working conventions

- Make the smallest complete change and follow existing patterns. Packages
  are managed centrally in `Directory.Packages.props`. Shared build settings
  live in `Directory.Build.props`.
- Add or update tests with each behaviour change. Tests use fakes and never
  call Gemini.
- Record a new design decision as a new entry in `docs/decisions.md`.
  Change an old entry only by adding a dated note.
- Do not commit `.env`, keys or local databases. Do not push or rewrite
  history unless asked.

## Verify

```powershell
npm run css:build --prefix frontend/Crab.Web
dotnet build CRAB.sln
dotnet test CRAB.sln
dotnet format CRAB.sln --verify-no-changes
```

CI runs the same steps on Release.
