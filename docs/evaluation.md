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
dotnet run --project backend/Crab.McpServer --launch-profile http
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

### Versioned live observations

The Day 10 baseline on 2026-08-25 used the configured Gemini Economy profile
against the native local stack. `CRAB-EVAL-v1` passed 26 of 26 scored cases;
context continuity passed 10 of 10 and Vietnamese robustness passed 9 of 9.
That timestamped report remains immutable historical evidence.

The Day 11.5 observation on 2026-08-27 passed 24 of 26 scored cases (92.3%);
context continuity passed 10 of 10 and Vietnamese robustness passed 8 of 9.
That immutable snapshot remains available for comparison.

The final bounded insurance-regression observation on 2026-08-27 passed 25 of
26 scored cases (96.2%); context continuity passed 10 of 10 and Vietnamese
robustness passed 8 of 9. The targeted CRM-plus-insurance path passed, and the
targeted DemoCritical profile passed 8 of 8. The remaining non-DemoCritical
miss is the standalone insurance-guidance question: it used
search_knowledge and retrieved an approved SME insurance source, but not the
specifically expected insurance-guidance category. The evaluator was not
broadened after the full run. Observed simple median/P95 latency was
4.032/13.071 seconds and complex median/P95 was 5.191/12.347 seconds. These
are local observations, not production SLAs.

## Drafting productivity measurement

`CRAB-DRAFT-v1` is a small, source-controlled measurement set at
`evaluation/productivity/CRAB-DRAFT-v1.json`. It defines four representative
email and call-script scenarios. The benchmark definition is immutable;
actual timing runs live in the application PostgreSQL store so people can
repeat the exercise without editing source files.

Start an internal run from **Evaluation → Run drafting measurement**. The
runner alternates the prescribed manual/CRAB condition order to reduce simple
learning bias. It shows equivalent scenario facts before the timer starts, so
customer-context setup is not charged to only one condition.

The primary result is **Human Drafting Time Reduction**:

```text
(sum(manual wall-clock) - sum(CRAB generation + human edit wall-clock))
/ sum(manual wall-clock)
```

It is weighted by actual elapsed time; CRAB does not average scenario
percentages. Wall-clock time includes thinking, reading, review, and field
switching. The built-in browser timer uses `performance.now()` and sends only
the completed aggregate to the server; it never sends individual keystrokes or
clipboard contents.

The runner also records two clearly secondary measures:

- **Active editing reduction** uses five-second input bursts and per-field
  aggregate durations. It excludes reading/thinking time and is diagnostic,
  not the headline claim.
- **Synthetic typing comparison** uses each scenario's fixed reference length
  at the CRAB-DRAFT-v1 standard of 60 WPM (five characters per word). It is a
  repeatable engineering baseline, not human productivity evidence.

For a standard built-in run, manual paste or a sustained off-page interruption
blocks publication and asks the participant to restart the affected scenario.
The fallback manual-entry path permits honest externally timed wall-clock
observations, but explicitly reports active-edit, paste, and interruption
telemetry as not captured. A completed run records an alias/role and capture
method; it must contain both required conditions for all four scenarios before
it can be published.

Publishing is explicit. It validates and recomputes all durations and
percentages server-side, writes an immutable augmented snapshot, and then
atomically updates only the latest completed report. It does not rerun Gemini
and does not alter the original 26 evaluation cases.

The legacy CLI remains a developer fallback. It now submits a valid
source-controlled measurement file to the same API publication path, so it
requires the local API and application database to be running:

```powershell
dotnet run --project tools/Crab.Evaluation -- --attach-measurements --measurements evaluation/productivity/CRAB-DRAFT-v1.json
```

The current report contains one valid, built-in-timer `CRAB-DRAFT-v1` run from
an internal evaluator. Across the four locked scenarios it recorded 528.7
seconds of manual wall-clock drafting and 90.7 seconds of CRAB generation plus
human editing: an 82.8% weighted **Human Drafting Time Reduction**, meeting
the 50% challenge target. It remains labelled **Internal single-user
demonstration measurement**; formal validation with three Relationship
Managers remains future pilot work.

The same run reports a 95.2% active-edit reduction and a 50.6% comparison
against the published **60-WPM synthetic typing baseline**. Those are
diagnostic/supporting figures only. The synthetic duration is not a human
drafting-time result, does not imply RM validation, and cannot replace the
headline human wall-clock metric.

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
