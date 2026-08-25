# CRAB evaluation and demo operations

## Purpose

Day 10 makes CRAB quality observable without putting live Gemini calls in the
normal test suite. `CRAB-EVAL-v1` is a source-controlled, synthetic-demo case
set. Its explicit runner sends requests through the real `Crab.Api` chat path,
then records only safe observable evidence: logical MCP/knowledge tool names,
knowledge source metadata, structured context references, artifacts, checks,
and timings.

It does not store prompts beyond the reviewed synthetic test turns, raw CRM
payloads, embeddings, provider credentials, audit payloads, or model hidden
reasoning.

## Run an evaluation

Start local infrastructure and native services first:

```powershell
docker compose up -d
dotnet run --project backend/Crab.MockCrm --launch-profile https
dotnet run --project backend/Crab.McpServer
dotnet run --project backend/Crab.Api
```

Then run the read-only readiness check:

```powershell
./scripts/demo-check.ps1
```

Run the fast presentation subset explicitly:

```powershell
dotnet run --project tools/Crab.Evaluation -- --profile demo-critical
```

Run the complete set explicitly:

```powershell
dotnet run --project tools/Crab.Evaluation -- --profile full
```

The runner defaults to a 12-second minimum interval between user turns. This
deliberately reduces avoidable Gemini free-tier rate-limit failures; that wait
is excluded from latency metrics. It never retries a failed case silently. To
override the pace for an approved provider configuration, pass
`--minimum-turn-interval-seconds <seconds>`.

Normal `dotnet test` remains deterministic and makes no Gemini requests.

## Set and scoring

`tools/Crab.Evaluation/EvaluationSets/CRAB-EVAL-v1.json` contains 26 reviewed
cases. It covers CRM lookup, Vietnamese/no-diacritics/abbreviation inputs,
customer-opportunity-campaign continuity, safe ambiguity, RAG, CRM plus RAG
suitability, unsupported knowledge, structured RM artifacts, nonsense, and
new-conversation isolation. Eight cases are marked `DemoCritical` for the
fast regression profile.

Evaluation scores observable behavior rather than exact model prose. A case
may require a resolved context reference, a successful MCP tool, a knowledge
source category, a structured artifact, no accepted knowledge, or a stated
limitation. Failed checks use a bounded failure taxonomy such as entity
resolution, context continuity, tool selection, knowledge retrieval,
grounding, artifact generation, and infrastructure failure.

Accuracy is calculated as passed scored cases divided by all scored cases.
Context continuity is separately calculated from the context-tagged cases.
Vietnamese robustness is shown as an informational breakdown. Latency is the
sum of actual HTTP response times for a scenario's turns; it is local observed
evaluation latency, not a production SLA. The visible challenge targets are
at least 85 percent accuracy, 100 percent context continuity, five seconds
simple median latency, and 15 seconds complex median latency.

## Results and Evaluation page

The explicit runner writes an immutable timestamped JSON result to
`artifacts/evaluation/` and publishes `latest.json` only after a complete run.
A partial run cannot overwrite the last complete report. Result JSON is
ignored by Git; the directory README is tracked.

`Crab.Api` serves the latest safe report at `/api/evaluation/report`.
`Crab.Web` renders it at `/evaluation`, linked from the primary sidebar. The
page intentionally handles no-report and unavailable-report states, offers
local case filters, and uses native expandable case details for expected and
observed evidence. It shows median and P95 simple/complex observations, and
does not expose chain-of-thought.

### Latest completed live observation

The completed Day 10 run on 2026-08-25 used the configured Gemini Economy
profile against the native local stack. `CRAB-EVAL-v1` passed 26 of 26 scored
cases (100.0%); context continuity passed 10 of 10 and the Vietnamese subset
passed 9 of 9. Observed median latency was 3.94 seconds for simple scenarios
and 6.48 seconds for complex scenarios. P95 was 5.63 seconds simple and 16.99
seconds complex. The complex P95 is above the 15-second challenge target in
this small local sample and is intentionally reported rather than normalized
away.

## Drafting productivity measurement

Drafting reduction is not invented by the evaluator. Supply an explicitly
recorded JSON array with this shape when an internal demo measurement is made:

```json
[
  {
    "scenario": "Follow-up email",
    "artifactType": "EmailDraft",
    "manualSeconds": 0,
    "crabGenerateSeconds": 0,
    "crabEditSeconds": 0,
    "participantNote": "Replace with the actual internal observation."
  }
]
```

Run with `--measurements path/to/actual-measurement.json`. The page labels
these as internal demonstration measurements. Formal validation with three
relationship managers remains a pilot/demo-day activity until it is actually
performed.

No drafting-time measurement has been supplied for the Day 10 run. The report
therefore displays `Not measured`; it does not claim a 50-percent reduction.

## Demo reset

The reset is intentionally explicit and Development-only:

```powershell
./scripts/reset-demo.ps1 -ConfirmDemoReset -EnvironmentName Development
```

It removes only `rm-demo-01` reminders and CUS-001 approved-email action
metadata. It preserves knowledge documents/vectors, Mock CRM seed data, audit
history, and the Mailpit inbox. It never runs on startup.

## Reliability and provider fallback

Chat-provider, MCP/CRM, RAG, and SMTP failure paths have deterministic tests.
Read-only chat failures preserve existing structured context and expose a
retry control; consequential email/reminder approval remains separately
idempotent and is never automatically retried.

The current runtime provider is Gemini through `Microsoft.Extensions.AI` and
the Google adapter. Agent tools are framework-level and therefore not tied to
Gemini in principle, but the repository has no second provider package,
credentials, or verified tool-calling configuration. A real fallback is
medium-to-large pilot work, not a dormant adapter. This demo intentionally
does not claim provider redundancy.
