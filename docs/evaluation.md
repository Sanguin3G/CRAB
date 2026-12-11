# Evaluation

Two explicit measurements sit outside `dotnet test`:

- **`CRAB-EVAL-v1`** checks Assistant behaviour against the real Gemini path.
- **`CRAB-DRAFT-v1`** times RM drafting with and without CRAB.

Both are local demo evidence, not production SLAs or formal user research.

## CRAB-EVAL-v1

`tools/Crab.Evaluation/EvaluationSets/CRAB-EVAL-v1.json` has 26 reviewed
cases. They cover:

- CRM lookup, including Vietnamese input with and without diacritics;
- multi-turn context (customer → opportunity → campaign);
- safe ambiguity;
- RAG, and CRM plus RAG suitability;
- unsupported questions;
- structured work products;
- new-conversation isolation.

Eight cases are tagged `DemoCritical`.

```powershell
./scripts/demo-check.ps1                                            # services ready? (no Gemini)
dotnet run --project tools/Crab.Evaluation -- --profile demo-critical
dotnet run --project tools/Crab.Evaluation -- --profile full
```

The runner sends real requests through `Crab.Api` and spaces turns 12 seconds
apart to stay within free-tier limits. That wait is excluded from latency, and
`--minimum-turn-interval-seconds` changes it. Failed cases are never retried
silently.

**Scoring checks observable behaviour, not prose.** A check can look at:

- the resolved context reference;
- the MCP tools used;
- the knowledge source category;
- the artifact type;
- "no evidence" handling.

Failures are tagged with a fixed taxonomy: entity resolution, continuity, tool
selection, retrieval, grounding, artifact or infrastructure. Targets are:

| Measure | Target |
| --- | --- |
| Accuracy | ≥ 85% |
| Context continuity | 100% |
| Median latency, simple turns | ≤ 5 s |
| Median latency, complex turns | ≤ 15 s |

P95 is shown next to the median and is never hidden.

**Output.** Each complete run writes an immutable snapshot to
`artifacts/evaluation/`, then replaces `latest.json`, so a partial run can't
overwrite a good one. `/evaluation` renders the latest report through
`/api/evaluation/report`. The report contains tool names, source metadata and
context references only, never CRM payloads or model reasoning.

**Observed results** (Gemini Economy profile, local stack):

| Date | Accuracy | Continuity | Notes |
| --- | --- | --- | --- |
| 2026-08-25 | 26/26 | 10/10 | Baseline |
| 2026-08-27 | 24/26 | 10/10 | After corpus extension |
| 2026-08-27 | 25/26 (96.2%) | 10/10 | DemoCritical 8/8; median 4.0 s simple, 5.2 s complex |

The remaining miss retrieved a valid SME insurance source rather than the
expected guidance category. The evaluator was not loosened to hide it.

## CRAB-DRAFT-v1

Four locked email and call-script scenarios live in
`evaluation/productivity/CRAB-DRAFT-v1.json`. Start a run from **Evaluation →
Drafting measurement**. Manual and CRAB conditions alternate, and the scenario
facts are shown before the timer starts.

The headline metric weights time by elapsed seconds, not by averaging
percentages:

```text
Human drafting time reduction =
  (Σ manual wall-clock − Σ (CRAB generation + human edit wall-clock)) / Σ manual wall-clock
```

- Timing uses `performance.now()` in the browser. Only aggregates are sent:
  no keystrokes and no clipboard contents.
- A paste or a long off-page interruption invalidates that scenario.
- Publishing recomputes everything on the server and writes an immutable
  snapshot.

**Result:** one internal single-user run measured 528.7 s manual against
90.7 s with CRAB, an **82.8% reduction** (target 50%).

Two secondary figures are diagnostic only:

- active-edit reduction: 95.2%;
- comparison with a 60-WPM synthetic typing baseline: 50.6%.

Formal validation with several RMs has not been done.

## Reliability

Deterministic tests cover failures in chat, MCP/CRM, RAG and SMTP.

- Gemini 429/5xx errors are retried up to three times with backoff.
- Other chat failures keep the conversation context and offer a retry.
- Email and reminder approvals are idempotent and are never retried
  automatically.

There is no second LLM provider configured, so CRAB does not claim provider
redundancy.
