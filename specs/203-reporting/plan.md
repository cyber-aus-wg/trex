# 203-reporting · Implementation plan

[Specification](spec.md) · [Tasks](tasks.md) · [Constitution](../../.specify/memory/constitution.md) · 24 December 2026

## Entry and outcome

200 and 201 are verified. Check the 201 handoff and packaged acceptance record. This feature can proceed alongside the other two downstream features. Give the operator one report that explains scope, findings, corrective actions and change over time. Allow a reviewer to trace any summary back to a component, requirement, run and source.

## Technical context

Use schema-authoritative C# contracts and the accepted HDF conversion and comparison boundaries. Define projection and export interfaces before implementations. Keep selection and historical lookup on the service side. Provide Summary, Findings, Coverage and Technical views of one assessment. Aggregate by action without discarding result links. Reuse compatible native HDF comparison and viewer paths.

Generate human-readable and machine-readable outputs from the selected evidence set. Preserve HDF meaning in JSON. A PDF, HTML or CSV rendering is a presentation of the data. Check real generated files independently of the browser download path. Test the actual selected Heimdall viewer against the resulting export.

Use the C# framework targets, validation, naming and test conventions in the constitution. Use xUnit with Shouldly and isolate service collaborators with NSubstitute. Verify integration behaviour separately against the actual provider, process or host. These are planned paths in the standalone Trex repository.

## Project structure

| Repository path | Responsibility |
| --- | --- |
| `src/Trex.Reporting/` | Evaluation, projections, corrective actions, comparisons, report generation and export. |
| `tests/Trex.Reporting.Tests/` | Semantic, counting, historical isolation, format and interoperability checks. |
| `tests/fixtures/reporting/` | Comparable runs, known component and finding sets, partial evidence and expected projections. |
| `docs/` | Operator guidance on interpreting findings, coverage, exports and comparisons. |

## Integration boundaries

Use `netstandard2.1` for portable shared contracts. Compose host-specific services under `net10.0` and keep framework-only dependencies out of shared models. Test public behaviour with xUnit, Shouldly and Microsoft.NET.Test.Sdk. For each protected or externally visible operation, test validation and access rejection before calls, successful collaborator calls, failure diagnostics, cancellation where relevant, and secret-free telemetry. Use configured options and standard dependency injection. Test each required persistence operation against a real isolated provider.

## Implementation sequence

### US1 · Explain the assessment

Apply available baseline references, project results and inventory, and compute separate scope, severity and coverage summaries for a selected run.

Use three complete groups, one partial and one unknown, plus a run with no previous assessment. **Expected outcome.** The expected group and severity counts agree across detail, summary and historical queries. No unknown group is presented as passed.

### US2 · Turn findings into corrective work

Group by supported corrective guidance, retain explanations, steps, controls, references and evidence, and support searching and filtering without conflating counts.

Use the 21-finding example and a second fixture where one device belongs to several actions. **Expected outcome.** The controlled example gives exactly one action, eight distinct assets and 21 accessible findings. Every drill-down agrees with the source.

### US3 · Compare evidence after changes

Use the accepted HDF comparison path and change events for comparable results. Preserve context when coverage or baseline content changes.

Compare two controlled runs and separately open a single run. **Expected outcome.** New, absent, updated, fixed and regressed fixtures are classified correctly. The first report is available without comparison data.

### US4 · Download the selected report

Support applicable PDF, HTML, CSV and HDF JSON outputs, evidence inclusion where available, remediation export and actual Heimdall exchange.

Generate each supported export from the same known assessment and independently inspect its contents. **Expected outcome.** Each supported file opens in its intended reader and agrees with the selected run. The HDF output validates and the actual viewer exchange succeeds.

## Handoff to the portal

Publish known input and expected projection pairs for all four report tabs, the dashboard, inventory, evidence dialog, grouped remediation and export choices. Agree these shapes with 204 before parallel page implementation. Use the selected run throughout. Do not expose backend types or duplicate reporting policy in browser code.

## Verification matrix

| Design test | Evidence required | Result (2026-12-25) |
| --- | --- | --- |
| T12 | Reconcile the inventory, severity counts, report, actions and individual evidence against the same fixture. For 21 related findings across eight devices, verify one grouped action, eight distinct devices and 21 accessible findings. | Pass. `RunDocumentTests` 5/5, `ActionsTests` 4/4: one `apply-os-updates` action, 21 findings, 8 distinct assets; summary and history agree. |
| T13 | Compare two runs with known changes. Verify that a previously failing requirement that now passes is distinguishable from one no longer assessed. | Pass. `ComparisonTests` 6/6: fixed, regressed, new, absent and updated classified per (requirement, resource); generated HDF Comparison and change events validate. |
| T14 | Validate report content, selected run, applicable formats, evidence inclusion and HDF JSON. Confirm technical and human-readable outputs agree. | Pass. `ExportTests` 8/8: HDF JSON validates, HTML/CSV/PDF contents inspected, unsupported evidence-in-PDF refused. Heimdall Lite 2.15.0 loaded the legacy export and displayed 22 failed checks, matching the source (screenshot in `evidence/`). |

## Decision boundary

NEEDS CLARIFICATION — record the approved Australian baseline content, the selected severity and action mappings, supported format and content combinations, and compatible rendering dependencies. Do not invent maturity claims, thresholds, an aggregate score or unseen corrective guidance.

## Constitution check

Review before implementation and again after integration. Keep project and assembly names aligned, dependencies one-way and private inputs outside the repository. Check the following feature-specific invariants.

- Keep findings, actions and affected components separate in every total. Grouping must retain individual evidence.
- Preserve the selected historical run across queries, comparisons, technical views and downloads.
- Missing coverage cannot establish a fix. Recommendations cannot be represented as work already performed.

Record deviations and affected verification in `handoff-203.md`. This plan does not certify a passing build.
