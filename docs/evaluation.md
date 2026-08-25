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
sum of actual HTTP response times for a scenario's turns; the page shows both
median and descriptive P95 values for simple and complex cases. These are
local observed evaluation latencies, not production SLAs. The visible
challenge targets are at least 85 percent accuracy, 100 percent context
continuity, five seconds simple median latency, and 15 seconds complex median
latency. A P95 above a target is reported honestly and is not hidden by a
median-based PASS label.

## Results and Evaluation page

The explicit runner writes an immutable timestamped JSON result to
`artifacts/evaluation/` and publishes `latest.json` only after a complete run.
A partial run cannot overwrite the last complete report. Result JSON is
ignored by Git; the directory README is tracked. The Evaluation page labels
the report as a `CRAB-EVAL-v1` pass rate, not universal model accuracy, and
uses a checkmark identity distinct from the System Status monitor.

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
seconds complex. Both P95 observations exceed their corresponding challenge
thresholds in this small local sample and are intentionally reported rather
than normalized away.

## Drafting productivity measurement

`CRAB-DRAFT-v1` is a small, source-controlled measurement set at
`evaluation/productivity/CRAB-DRAFT-v1.json`. It defines four representative
email and call-script scenarios and intentionally contains an empty
`measurements` array until an actual internal participant records timings.

For each scenario, record real stopwatch values for equivalent manual work,
CRAB generation, and RM editing. Do not use estimates or cherry-pick only the
fastest examples. A completed entry has this shape inside the measurement
set:

```json
{
  "scenarioId": "DRAFT-001",
  "scenario": "Insurance follow-up email",
  "artifactType": "EmailDraft",
  "manualSeconds": 250,
  "crabGenerateSeconds": 9,
  "crabEditSeconds": 70,
  "participantType": "Internal single-user demonstration",
  "measurementType": "Stopwatch observation",
  "measuredAtUtc": "2026-08-25T12:00:00Z",
  "note": "Actual timing note"
}
```

Run the explicit evaluator with
`--measurements evaluation/productivity/CRAB-DRAFT-v1.json`. A completed set
also identifies its participant count and role, and contains exactly one valid
measurement for each predefined scenario. The evaluator rejects missing
attribution, duplicate or incomplete scenario IDs, and zero/negative timings.
It calculates the aggregate reduction from total manual seconds versus total
CRAB generation-plus-edit seconds; it does not average scenario percentages.
The Evaluation page labels the resulting value as an internal demonstration
measurement and exposes the aggregate and per-scenario timings. Formal
validation with three relationship managers remains a future pilot/demo-day
activity until it is actually performed.

After a valid measurement set has been recorded, publish it onto the latest
completed evaluation report without rerunning Gemini:

```powershell
dotnet run --project tools/Crab.Evaluation -- --attach-measurements --measurements evaluation/productivity/CRAB-DRAFT-v1.json
```

This command reads the already-complete `latest.json`, validates the timing
set, preserves the evaluation cases and their original completion timestamp,
then writes a distinct immutable augmented snapshot before replacing only the
published `latest.json` pointer.

No drafting-time measurement has been supplied for the current Day 10 run.
The report therefore displays `Not measured`; it does not claim a 50-percent
reduction.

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

## Day 10 closure checks

- completed result publication is two-phase: the runner writes an immutable
  timestamped snapshot and only then replaces `latest.json`; an incomplete run
  cannot replace the last complete report;
- evaluation evidence contains synthetic turns, safe tool/source metadata,
  and reference-only context; it excludes raw CRM payloads, email bodies,
  credentials, embeddings, prompts outside the reviewed case set, and hidden
  reasoning;
- LLM and MCP activity remains audited through metadata-only events, while
  SMTP credentials and provider keys are configuration values rather than
  logged report data;
- `scripts/demo-check.ps1` reads the completed report without running Gemini,
  and `scripts/reset-demo.ps1` preserves evaluation history/latest snapshots,
  knowledge vectors, audit history, and read-only Mock CRM seed data.
