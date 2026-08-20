# Codex orchestration workflow

## Purpose

This document defines CRAB's cost-aware AI-assisted development workflow. It
keeps one parent implementation agent accountable for repository changes while
using specialist subagents only where a bounded investigation materially
reduces uncertainty.

The mandatory repository rules are concise and live in
[`AGENTS.md`](../AGENTS.md). In particular, the purpose-based local commit
workflow and the no-automatic-push rule remain authoritative there.

## Roles and current model mapping

The roles are stable; the current model names are only operational mappings and
may change without changing the workflow.

| Role | Responsibility | Current mapping |
| --- | --- | --- |
| External planner | Product thinking, feature prioritisation, architecture discussion, daily plans, and a second opinion. It does not mutate CRAB or establish repository truth. | ChatGPT web / Sol high, outside Codex |
| Parent implementation agent | Inspects the repository, resolves uncertainty, makes changes, verifies results, creates local semantic commits, and reports deviations. This is the single implementation owner. | Terra high |
| Specialist subagent | Performs a bounded read-only investigation and returns evidence for the parent to consolidate. | Luna high by default |
| Hard specialist escalation | Investigates a still-bounded question that remains materially difficult after normal specialist work. | Luna xhigh, selectively |

Sol is not used inside Codex and CRAB's workflow must not depend on it being
available. A plan supplied from ChatGPT is intent, constraints, and a proposed
approach. It is never a substitute for inspecting the checked-out repository.

## Parent-agent orchestration

The parent follows this order:

1. Understand the requested outcome and inspect enough repository context to
   identify genuine uncertainty.
2. Decide whether direct inspection is cheaper and sufficient.
3. If delegation helps, ask only bounded, independently answerable questions.
4. Wait for every relevant delegated investigation to finish.
5. Consolidate findings, resolve conflicts and unknowns, then decide on the
   implementation or recommendation.
6. Make the changes, verify them proportionately, create coherent local
   commits, and report the result.

The parent must not begin implementation while relevant delegated
investigations are still running. Subagent evidence informs the parent; it does
not make decisions by majority vote.

## Cost-aware delegation

Default to direct parent inspection when the ownership is already obvious, the
task is confined to a small known surface, the necessary API pattern already
exists in CRAB, or a short targeted search will settle the question.

Delegate only when the question is distinct and the result is likely to change
the decision: ownership crosses components, repository tracing would consume
substantial parent context, authoritative version-specific documentation is
needed, current external evidence matters, or documentation consistency needs
a separate audit. The goal is to minimise total work, not merely parent-agent
tokens.

The parent should reserve its most expensive reasoning and context for
synthesis, architecture-sensitive decisions, implementation, debugging,
verification, and commit construction. Delegation itself has a cost; spawning
specialists by default for a small CSS fix is procedural theatre.

## Specialist routing

| Specialist | Use for | Expected evidence | Do not use for |
| --- | --- | --- | --- |
| `@explore` | Repository truth: ownership, call paths, registrations, state flow, relevant files, and existing tests. | Targeted paths and symbols; observed facts separated from inference and unknowns. | External documentation or implementation. |
| `@docs_researcher` | Official, installed-version API or package behaviour, deprecation, compatibility, and supported configuration. | Primary documentation or API-reference evidence tied to the installed version. | Repository facts or general web opinion. |
| `@web_researcher` | Current external facts, tool comparisons, public material, and evidence-based recommendations where official SDK docs are not the main question. | Relevant current sources and limitations. | Repository tracing or exact installed API usage. |
| `@technical_writer` | Read-only documentation audit, stale-document detection, ownership, structure, and consistency. | Smallest justified documentation set and conflicts found. | Routine one-line README edits or applying edits. |

All specialists are read-only. They do not modify files, select architecture,
stage, commit, push, or own final recommendations. The parent owns every
repository mutation and all Git history decisions.

### Escalation

Use Luna high for normal specialist work. Escalate one bounded investigation to
Luna xhigh only when Luna high leaves a material ambiguity, evidence is
contradictory, the trace crosses several subtle layers, or an incorrect answer
would materially affect architecture. Do not use xhigh for symbol discovery,
routine documentation lookups, or ordinary audits, and do not automatically
rerun every Luna-high answer through xhigh.

## Delegation prompts and parallel work

Each specialist prompt states the exact question, relevant known context, the
evidence required, explicit exclusions, version constraints where relevant,
and the desired concise output. For example, ask `@explore` to trace a
specific lifecycle through named components and tests; do not ask it to
"explore CRAB and report back."

Parallel delegation is appropriate only for independent questions. For a
version-specific feature, `@explore` can map CRAB's current extension points
while `@docs_researcher` verifies the installed package API. The parent waits
for both and reconciles repository truth with documentation truth before
editing.

## Reconciling evidence

- When an external plan conflicts with the checked-out repository, repository
  evidence defines current implementation truth. Adapt the plan and report the
  deviation.
- When current authoritative documentation conflicts with repository usage,
  check the installed version and whether the existing implementation is an
  intentional supported pattern before changing working code.
- When specialists disagree, resolve the evidence or leave the issue explicit;
  never average incompatible conclusions.

## Git ownership

Subagent topology never determines commit topology. One coherent capability may
use several investigations, and one investigation may inform several commits.
The parent alone reviews the diff, stages explicit intended paths, runs
appropriate verification, chooses purpose-oriented commit boundaries, and
creates local commits. No agent pushes automatically.

## Decision matrix

| Task | Parent action | Specialist action |
| --- | --- | --- |
| Known two-file CSS bug | Inspect, fix, verify, commit directly. | None. |
| State ownership unclear across UI and services | Preserve decision and implementation ownership. | `@explore` with Luna high. |
| Installed SDK behaviour or deprecation | Consolidate installed-version evidence before changing code. | `@docs_researcher` with Luna high. |
| Difficult contradictory SDK evidence | Decide only after the normal investigation remains unresolved. | Targeted `@docs_researcher` escalation to Luna xhigh. |
| Current external tool comparison | Assess trade-offs in CRAB context. | `@web_researcher` with Luna high. |
| Broad documentation consistency review | Apply only justified documentation edits. | `@technical_writer` with Luna high. |
| Implementation across several boundaries | Own architecture, implementation, tests, and commits. | Only separate bounded uncertainties as needed. |

## CRAB examples

### Assistant Send-button lifecycle

For a small visual CSS defect in a known component, Terra inspects that
component, fixes it, verifies it, and commits it directly. If Send-button state
is split across components and services, Terra delegates one bounded
`@explore` request for state ownership, control flow, and relevant tests.
Terra waits, consolidates the report, implements the lifecycle fix, verifies
fast/slow/error paths, and commits
`fix(web): synchronize assistant composer send lifecycle`.

### Version-specific Agent Framework feature

Terra first identifies two independent uncertainties. In parallel,
`@explore` maps the current Agent Framework registration and extension points,
and `@docs_researcher` verifies the exact API for CRAB's installed version.
Terra waits for both reports, reconciles them, then implements and verifies the
feature. Neither specialist writes code or creates a commit.

## Future consideration

A future `@test_reviewer` could audit regression coverage, brittle tests, and
external-provider quota use. It is only a future consideration; this workflow
does not create or configure that specialist.
