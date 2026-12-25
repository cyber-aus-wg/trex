# 202-assessment · Implementation plan

[Specification](spec.md) · [Tasks](tasks.md) · [Constitution](../../.specify/memory/constitution.md) · 24 December 2026

## Entry and outcome

200 and 201 are verified. Check the 201 handoff and packaged acceptance record. This feature can proceed alongside the other two downstream features. Help an operator establish an inventory, assess authorised components and distinguish available evidence from coverage gaps. Make each assessment independent of the browser session.

## Technical context

Keep decisions in shared services invoked by CLI and API. Use host-managed background work and propagated cancellation. Bind execution state to the selected assessment independently of UI lifetime. Use scoped provider configuration, managed clients where appropriate, typed settings and operation-level diagnostics. Exercise persistence and provider boundaries with real isolated dependencies.

Begin with approved inventory records, existing reports and connected provider evidence. The operator need not enumerate every device. Test scope and reconciliation with synthetic inventories. Keep the same application identity and harmless inputs in the two Goat test paths. Retain actual application observations so HTTP status alone is never the proof of an outcome.

Use the C# framework targets, validation, naming and test conventions in the constitution. Use xUnit with Shouldly and isolate service collaborators with NSubstitute. Verify integration behaviour separately against the actual provider, process or host. These are planned paths in the standalone Trex repository.

## Project structure

| Repository path | Responsibility |
| --- | --- |
| `src/Trex.Assessment/` | Inventory reconciliation, plan selection, lifecycle and category evaluations. |
| `src/Trex.Cli/` | Thin assessment operation registration and progress presentation. |
| `tests/Trex.Assessment.Tests/` | Planning, scope, state transitions, persistence and controlled integration tests. |
| `tests/fixtures/assessment/` | Organisation, component, baseline, provider and Goat fixtures. |

## Integration boundaries

Use `netstandard2.1` for portable shared contracts. Compose host-specific services under `net10.0` and keep framework-only dependencies out of shared models. Test public behaviour with xUnit, Shouldly and Microsoft.NET.Test.Sdk. For each protected or externally visible operation, test validation and access rejection before calls, successful collaborator calls, failure diagnostics, cancellation where relevant, and secret-free telemetry. Use configured options and standard dependency injection. Test each required persistence operation against a real isolated provider.

## Implementation sequence

### US1 · Build a reviewed inventory

Reconcile approved inputs into HDF components, retain origin and confidence and map applicable requirements only to in-scope components.

Supply two approved inventory sources with one shared resource, a conflicting observation and an excluded item. **Expected outcome.** Duplicate fixture observations produce one component with visible provenance. No excluded or merely suggested resource enters the executable plan.

### US2 · Assess the selected areas

Cover infrastructure, web, email, cloud, identity, software, containers and resilience through the selected evidence sources. Exercise WAF behaviour separately against Goat.

Evaluate controlled evidence across the selected areas and compare the output to a known HDF plan. **Expected outcome.** Each selected area produces a traceable outcome or explicit limitation. The Goat comparison identifies the same instance and records both observed paths.

### US3 · Keep a run independent of its viewer

Coordinate validated plans with host-owned execution, measurable progress, cancellation, errors, history and reassessment from saved configuration.

Use an isolated host, disconnect its client, reconnect and cancel after one contributor has completed. **Expected outcome.** Completed, partial, failed and cancelled cases match the expected outcomes. A returning client observes the original run and a reassessment leaves its history intact.

## Parallel work

After the system and plan contracts pass, isolate category fixtures and evaluator code by area. Share a single owner for execution state and host wiring. Use agreed baseline fixtures until 203 is available. Reconcile the same plan and results across 202, 203 and 204 at release.

## Verification matrix

| Design test | Evidence required | Result (2026-12-25) |
| --- | --- | --- |
| T08 | Start with business details and no supplied inventory. Verify suggestions, reviewed inclusions, exclusions and the distinction between known and inferred information. Repeated observations must not inflate asset totals. | Pass. `InventoryTests` 6/6, `PlanningTests` 3/3, `RevalidationTests` 2/2. Duplicate observations merge with provenance; exclusions apply to every source; unapproved observations stay suggestions. |
| T09 | Exercise the included assessment areas on controlled test inputs. Check that evidence belongs to the expected component, baseline and run. Check that unavailable provider or recovery information is shown as a coverage limitation. | Pass. `EvaluatorTests` 11/11 against controlled fixtures; missing or limited evidence yields `Limitation`, never a pass. Evaluators use the real 201 adapters. |
| T10 | Use the same Goat instance for the direct and OpenWAF-protected test paths. Compare expected application behaviour and the evidence attributed to each path. | Pass. `GoatTests` 6/6, including a real HTTP exchange against a local controlled Goat stand-in. Wrong instance or a missing path is `Inconclusive`; a blocked benign workflow is `Mismatch`. |
| T11 | Close and reopen the browser during execution. Confirm that the same assessment continues. Exercise cancellation, failure and partial completion and verify retained results. | Partial (local half). `CoordinatorTests` 6/6 and `RunStoreTests` 4/4 prove host-owned runs, duplicate-submission guard, cancellation and partial retention, plus a real CLI host session. The browser half belongs to 204; the portal integration is pending at integrated release. |

## Decision boundary

NEEDS CLARIFICATION — the exact provider permissions, supported resource set and conflict-resolution rules depend on the selected integrations. Record verified provider behaviour. Do not infer permissions, evidence quality or product versions from names alone.

## Constitution check

Review before implementation and again after integration. Keep project and assembly names aligned, dependencies one-way and private inputs outside the repository. Check the following feature-specific invariants.

- Never extend the approved boundary because a provider or inventory item was suggested. Exclusions apply to every contributing source.
- Distinguish source observations and inferences. Preserve provenance when reconciling components.
- A missing, cancelled or failed contribution cannot produce a passing result. Keep completed evidence linked to the original run.

Record deviations and affected verification in `handoff-202.md`. This plan does not certify a passing build.
