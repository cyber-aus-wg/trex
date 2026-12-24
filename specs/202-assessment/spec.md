# 202-assessment · Reviewed inventory and assessment lifecycle

**Feature specification · 24 December 2026 · Planned**  
[Design](../../design/Trex-design.md) · [Local constitution](constitution-part.md) · [Plan](plan.md)

## Purpose and scope

Help an operator establish an inventory, assess authorised components and distinguish available evidence from coverage gaps. Make each assessment independent of the browser session.

Own the HDF system, plan application, coordination and execution outcomes. Consume the 201 integrations and the agreed baseline fixtures. Use report and provider data for defensive auditing. Neither remediation changes nor exploit execution belong here.

**Entry condition.** 200 and 201 are verified. Check the 201 handoff and packaged acceptance record. This feature can proceed alongside the other two downstream features.

## Prioritised user scenarios

### US1 · Build a reviewed inventory (P1)

An operator can begin with business details and review available assets without entering each one.

**Priority rationale.** Reconciliation and exclusions must precede assessment work.

**Independent test.** Supply two approved inventory sources with one shared resource, a conflicting observation and an excluded item.

1. **Given** business details without a supplied device list, **when** the service gathers available inventory from configured sources, **then** the operator sees supported observations and unconfirmed suggestions separately
2. **Given** duplicate observations and an exclusion, **when** the system and plan are prepared, **then** the component is counted once and the exclusion is respected

### US2 · Assess the selected areas (P1)

An operator receives attributable outcomes for the areas where evidence is available.

**Priority rationale.** Useful coverage requires working category integrations.

**Independent test.** Evaluate controlled evidence across the selected areas and compare the output to a known HDF plan.

1. **Given** a component with an applicable baseline, **when** a contribution is evaluated, **then** its evidence identifies component, requirement and run
2. **Given** unavailable recovery evidence, **when** other areas finish, **then** the missing area remains visible without a pass

### US3 · Keep a run independent of its viewer (P1)

An operator can leave, reconnect, cancel and review usable results after interruptions.

**Priority rationale.** Run state must be trustworthy even when a browser is closed.

**Independent test.** Use an isolated host, disconnect its client, reconnect and cancel after one contributor has completed.

1. **Given** a running assessment, **when** the browser disconnects, **then** the same run continues and a later client sees its state
2. **Given** a cancellation after partial results, **when** the host finalises the run, **then** the history marks it cancelled and retains completed evidence

## Functional requirements

| ID | Story | Required behaviour | Design checks |
| --- | --- | --- | --- |
| 202-R01 | US1 | Reconcile approved inputs into HDF components, retain origin and confidence and map applicable requirements only to in-scope components. | T08 |
| 202-R02 | US2 | Cover infrastructure, web, email, cloud, identity, software, containers and resilience through the selected evidence sources. Exercise WAF behaviour separately against Goat. | T09 T10 |
| 202-R03 | US3 | Coordinate validated plans with host-owned execution, measurable progress, cancellation, errors, history and reassessment from saved configuration. | T11 |

### Applicable design requirements

Only the responsibilities assigned above belong to this feature. Shared requirements are verified again at integration.

| Source | Requirement |
| --- | --- |
| C03 | Use HDF one-to-one for assessment documents. Generate the C# representations from the corresponding schemas. Preserve native tool output. |
| C05 | Keep the application accessible to a user without a detailed inventory. Defer optional connections and technical settings. |
| C06 | Use the same assessment behaviour through the CLI and the portal. Use a .NET Minimal API, Blazor WebAssembly and MudBlazor for the web experience. |
| C07 | Keep the assessment within the reviewed scope and exclusions. Suggestions do not confer authority to assess a resource. |
| C08 | Use test-driven development throughout. Accept the complete toolchain before implementing assessment-specific behaviour. |
| FR04 | Present known and suggested services as cards. Explain the source of a suggestion in plain language. Let the user review, connect, add information, add another service or defer optional configuration. |
| FR05 | Let the operator select a provider account and applicable resources, review required access and choose whether to include the service. |
| FR06 | Show organisation details, included and unconfigured services, scope, exclusions and warnings before starting. Allow edits and require the authorisation acknowledgement. Prevent duplicate submissions. |
| FR08 | Establish an inventory from the information available for the selected environment. Support internal inventory discovery without requiring the operator to enter every device and accept existing inventory reports. |
| FR09 | Reconcile repeated observations of a resource. Retain the source and confidence of identification. Distinguish an observed service from an inferred product or version. |
| FR11 | Select applicable tools and baselines for the approved components. Show missing configuration or unavailable tools and how they affect coverage. |
| FR12 | Run the assessment on the host. Track group and tool status, elapsed time, available results and errors. Allow the browser to close and later reconnect to the same run. |
| FR13 | Allow the operator to cancel an active run after confirmation. Retain completed results and identify the run as cancelled. |
| FR14 | Collect native outputs, convert them to the appropriate HDF representation and validate them. Keep results attributable to their source and assessment. |
| FR15 | Support completed, partially completed, failed and cancelled outcomes. Preserve available evidence and make errors reviewable. Missing evidence must never count as a pass. |
| FR23 | Reassess using the saved configuration without repeating setup. Compare assessments and distinguish a verified fix from a result that is simply absent on the later run. |
| RT02 | Provide CLI access to configuration, toolchain verification and assessment execution. The portal uses the Minimal API to reach the same underlying operations. |
| RT03 | The server owns configuration, tool execution, progress and results. The Blazor WebAssembly client presents state and requests operations. Closing a browser must not end a running assessment. |
| RT04 | Retain configuration, assessment history, original outputs, HDF documents and their associations so the user can reopen a report and compare runs. The storage technology is unspecified. |
| RT06 | Handle progress, cancellation and errors both for the run and for contributing tools. Show percentages only where progress can be measured. Keep technical details accessible. |
| RT07 | Make website, business email, internal infrastructure, provider and recovery coverage depend on available evidence. A container's location alone cannot establish complete coverage. |
| RT08 | Keep reporting available for usable partial results. Display limitations in the assessment and its report. Maintain the association between each finding, the affected component and its source. |

## Data and relationships

`HdfSystem` is the component inventory. `HdfPlan` relates reviewed components to `HdfBaseline` requirements. `AssessmentCoordinator` consumes saved configuration and the accepted `ToolChain`, emitting run progress and `HdfResults` with native evidence. Tool and group outcomes remain distinguishable from evaluated requirements.

## Edge cases

- Provider suggestions can be wrong. A suggestion can remain unconfirmed and a configured account can still be unavailable.
- Two sources may describe one component differently. Preserve conflicting evidence and avoid false certainty about identity or product version.
- Disconnected clients, cancellation after partial output and dependency failures must not erase completed contributions.
- An absent Goat observation or a difference in application instance creates inconclusive evidence.

## Success criteria

- **SC01 · US1** — Duplicate fixture observations produce one component with visible provenance. No excluded or merely suggested resource enters the executable plan.
- **SC02 · US2** — Each selected area produces a traceable outcome or explicit limitation. The Goat comparison identifies the same instance and records both observed paths.
- **SC03 · US3** — Completed, partial, failed and cancelled cases match the expected outcomes. A returning client observes the original run and a reassessment leaves its history intact.

## Assumptions and decisions

NEEDS CLARIFICATION — the exact provider permissions, supported resource set and conflict-resolution rules depend on the selected integrations. Record verified provider behaviour. Do not infer permissions, evidence quality or product versions from names alone.
