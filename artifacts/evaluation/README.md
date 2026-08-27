# CRAB evaluation output

`Crab.Evaluation` writes timestamped, immutable JSON snapshots here and atomically
updates `latest.json` only after a complete run. JSON output is intentionally
ignored because it is local evaluation evidence, not a source-controlled claim.

Run the explicit live evaluator after CRAB services are ready:

```powershell
dotnet run --project tools/Crab.Evaluation -- --profile full
```

Use `--profile demo-critical` for the small presentation regression subset.

The repository already contains one published internal single-user
`CRAB-DRAFT-v1` measurement. To attach a newly validated productivity result to
a latest completed report without invoking Gemini again:

```powershell
dotnet run --project tools/Crab.Evaluation -- --attach-measurements --measurements evaluation/productivity/CRAB-DRAFT-v1.json
```
