# 203-reporting · Evaluation, remediation and consolidated reporting

**Feature specification · 24 December 2026 · Planned**  
[Design](../../design/Trex-design.md) · [Local constitution](constitution-part.md) · [Plan](plan.md)

## Purpose and scope

Give the operator one report that explains scope, findings, corrective actions and change over time. Allow a reviewer to trace any summary back to a component, requirement, run and source.

Own baselines, evaluation projections, comparisons, grouped actions and exports. Consume the system, plan and results from 202 or agreed fixtures. The portal owns interaction and rendering of these projections.

**Entry condition.** 200 and 201 are verified. Check the 201 handoff and packaged acceptance record. This feature can proceed alongside the other two downstream features.

## Prioritised user scenarios

### US1 · Explain the assessment (P1)

A reviewer can identify the intended checks, observed outcomes and coverage limitations of a selected run.

**Priority rationale.** All later presentation and export totals depend on a consistent interpretation of the evidence.

**Independent test.** Use three complete groups, one partial and one unknown, plus a run with no previous assessment.

1. **Given** three of five areas completely assessed, **when** coverage is computed, **then** the count is three of five and both remaining states are visible
2. **Given** a historical assessment, **when** a newer run is stored, **then** the older summary still refers to its original results

### US2 · Turn findings into corrective work (P1)

An operator can open one practical recommendation and see every affected resource and supporting result.

**Priority rationale.** This is the main user-facing value of Trex.

**Independent test.** Use the 21-finding example and a second fixture where one device belongs to several actions.

1. **Given** 21 related findings on eight devices, **when** the operator views grouped remediation, **then** one update action links all eight devices and 21 findings
2. **Given** an action with no recorded commitment, **when** the report is produced, **then** it remains a recommendation

### US3 · Compare evidence after changes (P2)

An operator can see which requirements improved, regressed or simply disappeared from the assessed set.

**Priority rationale.** A follow-up assessment needs an earlier run.

**Independent test.** Compare two controlled runs and separately open a single run.

1. **Given** a previously failed check later passed with comparable coverage, **when** results are compared, **then** the change is distinguishable as fixed
2. **Given** the same check was omitted, **when** results are compared, **then** the change is absent rather than fixed

### US4 · Download the selected report (P2)

A reviewer can take away the consolidated report or remediation data and inspect supporting evidence.

**Priority rationale.** Sharing the work depends on stable projections and source attribution.

**Independent test.** Generate each supported export from the same known assessment and independently inspect its contents.

1. **Given** a report selected in history, **when** a file is generated, **then** the file contains that run and its limitations
2. **Given** an unsupported format for the requested content, **when** the available choices are returned, **then** the combination is unavailable

## Functional requirements

| ID | Story | Required behaviour | Design checks |
| --- | --- | --- | --- |
| 203-R01 | US1 | Apply available baseline references, project results and inventory, and compute separate scope, severity and coverage summaries for a selected run. | T12 |
| 203-R02 | US2 | Group by supported corrective guidance, retain explanations, steps, controls, references and evidence, and support searching and filtering without conflating counts. | T12 |
| 203-R03 | US3 | Use the accepted HDF comparison path and change events for comparable results. Preserve context when coverage or baseline content changes. | T13 |
| 203-R04 | US4 | Support applicable PDF, HTML, CSV and HDF JSON outputs, evidence inclusion where available, remediation export and actual Heimdall exchange. | T14 |

### Applicable design requirements

Only the responsibilities assigned above belong to this feature. Shared requirements are verified again at integration.

| Source | Requirement |
| --- | --- |
| C03 | Use HDF one-to-one for assessment documents. Generate the C# representations from the corresponding schemas. Preserve native tool output. |
| C04 | Reuse MITRE HDF and Security Automation Framework (SAF) capabilities where compatible. Demonstrate compatibility with the selected versions and formats. |
| C05 | Keep the application accessible to a user without a detailed inventory. Defer optional connections and technical settings. |
| C06 | Use the same assessment behaviour through the CLI and the portal. Use a .NET Minimal API, Blazor WebAssembly and MudBlazor for the web experience. |
| C08 | Use test-driven development throughout. Accept the complete toolchain before implementing assessment-specific behaviour. |
| FR14 | Collect native outputs, convert them to the appropriate HDF representation and validate them. Keep results attributable to their source and assessment. |
| FR15 | Support completed, partially completed, failed and cancelled outcomes. Preserve available evidence and make errors reviewable. Missing evidence must never count as a pass. |
| FR16 | Present the latest assessment time and state, finding counts by severity, priority actions, coverage and access to the report. Show an active run when present. |
| FR17 | Support inventory search, type and severity filters, paging and selection of an asset. Show its relevant properties, services, findings and evidence. |
| FR18 | Show assessment history with status, dates, counts and access to each report. Preserve the relationship between the selected run and its results. |
| FR19 | Provide a consolidated report with Summary, Findings, Coverage and Technical views. Show expected coverage alongside actual execution. |
| FR20 | Group findings by corrective action. Keep action, finding and distinct affected-asset counts separate. Allow severity and category filtering, search and access to the individual findings. |
| FR21 | Explain why each action matters, list corrective steps and affected assets, and link to supporting evidence, controls and references. |
| FR22 | Offer report download and remediation export. Present only applicable formats from PDF, HTML, CSV and HDF JSON. Allow supporting evidence to be included where applicable. |
| FR23 | Reassess using the saved configuration without repeating setup. Compare assessments and distinguish a verified fix from a result that is simply absent on the later run. |
| RT02 | Provide CLI access to configuration, toolchain verification and assessment execution. The portal uses the Minimal API to reach the same underlying operations. |
| RT04 | Retain configuration, assessment history, original outputs, HDF documents and their associations so the user can reopen a report and compare runs. The storage technology is unspecified. |
| RT07 | Make website, business email, internal infrastructure, provider and recovery coverage depend on available evidence. A container's location alone cannot establish complete coverage. |
| RT08 | Keep reporting available for usable partial results. Display limitations in the assessment and its report. Maintain the association between each finding, the affected component and its source. |

## Data and relationships

Use `HdfBaseline` for requirements, `HdfResults` and `HdfPlan` for evaluation and coverage, `HdfEvidencePackage` for document references and `HdfAmendments` for applicable recorded commitments. `HdfComparison` and `HdfRequirementChangeEvent` support change analysis. `ReportGenerator` projects data for the current or a selected historical run. No separate finding store is required.

## Edge cases

- A complete check may find a failure. A partial area can still have zero findings. Show both facts independently.
- Eight distinct devices can account for 21 related findings and one action. The same device may occur under another action.
- A requirement missing from the second result is absent, even when the former result failed. Check corresponding coverage before asserting resolution.
- An initial run may lack comparisons or amendments. A partial run may still have exportable results.

## Success criteria

- **SC01 · US1** — The expected group and severity counts agree across detail, summary and historical queries. No unknown group is presented as passed.
- **SC02 · US2** — The controlled example gives exactly one action, eight distinct assets and 21 accessible findings. Every drill-down agrees with the source.
- **SC03 · US3** — New, absent, updated, fixed and regressed fixtures are classified correctly. The first report is available without comparison data.
- **SC04 · US4** — Each supported file opens in its intended reader and agrees with the selected run. The HDF output validates and the actual viewer exchange succeeds.

## Assumptions and decisions

NEEDS CLARIFICATION — record the approved Australian baseline content, the selected severity and action mappings, supported format and content combinations, and compatible rendering dependencies. Do not invent maturity claims, thresholds, an aggregate score or unseen corrective guidance.
