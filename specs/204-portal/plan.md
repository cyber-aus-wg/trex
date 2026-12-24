# 204-portal · Implementation plan

[Specification](spec.md) · [Tasks](tasks.md) · [Constitution](../../.specify/memory/constitution.md) · 24 December 2026

## Entry and outcome

200 and 201 are verified. Check the 201 handoff and packaged acceptance record. This feature can proceed alongside the other two downstream features. An operator can set up Trex, start an assessment, follow its progress, inspect and export results, then reassess without repeating setup. The UI is a responsive Blazor WebAssembly application using MudBlazor.

## Technical context

Use a .NET 10 ASP.NET Core Minimal API host and the published Blazor WebAssembly assets in the existing image. Register shared services through DI. Test HTTP binding, runtime validation, configured claims, failure mapping, cancellation and service calls. Keep provider credentials server-side. Emit operation traces, metrics and redacted logs. Use host readiness checks and test the published asset paths.

Use xUnit for view-model methods and API integration tests, then component tests and Playwright Chromium. Select a representative viewport for each layout. Verify displayed content, navigation, state and resulting service effects, not just successful page loads.

Use the C# framework targets, validation, naming and test conventions in the constitution. Use xUnit with Shouldly and isolate service collaborators with NSubstitute. Verify integration behaviour separately against the actual provider, process or host. These are planned paths in the standalone Trex repository.

## Project structure

| Repository path | Responsibility |
| --- | --- |
| `src/Trex.Api/` | Host composition, thin API adapters and delivery of the published web client. |
| `src/Trex.Web/Layout/` | Wizard and main layouts, bar and drawer. |
| `src/Trex.Web/ViewModels/` | Setup, inventory, assessment, remediation, settings and shared presentation state. |
| `src/Trex.Web/Components/` and `src/Trex.Web/Dialogs/` | Shared components and D01–D07. |
| `src/Trex.Web/Pages/` | Overview and Setup, Inventory, Assessments, Remediation and Settings pages. |
| `src/Trex.Web/Services/` | Typed API clients and presentation coordination. |
| `tests/Trex.Api.Tests/` | Host and service interaction tests. |
| `tests/Trex.Web.Tests/` | View-model and component tests. |
| `tests/Trex.Browser.Tests/` | Playwright Chromium page and workflow tests. |

## Integration boundaries

Use `netstandard2.1` for portable shared contracts. Compose host-specific services under `net10.0` and keep framework-only dependencies out of shared models. Test public behaviour with xUnit, Shouldly and Microsoft.NET.Test.Sdk. For each protected or externally visible operation, test validation and access rejection before calls, successful collaborator calls, failure diagnostics, cancellation where relevant, and secret-free telemetry. Use configured options and standard dependency injection. Test each required persistence operation against a real isolated provider.

## Implementation sequence

### US1 · Establish service and presentation boundaries

Compose the API and typed client, establish tested shared presentation state, then implement reusable controls and responsive navigation.

Start a test host with recording service implementations and exercise valid, malformed and denied requests. **Expected outcome.** Tests prove validation and authorisation before side effects. Shared view models and controls render empty, ready, limited and error states.

### US2 · Complete the three-step wizard

Deliver W01–W03 and D01–D04, retained draft state, editing, authorisation acknowledgement and a single start operation.

Render W01, W02 and W03 independently with known state before running a first-use browser sequence. **Expected outcome.** All three pages pass in isolation and as a sequence, including edits and deferred services, with one recorded start.

### US3 · Follow a run and open the right report

Deliver O01, P05, P04, D05, D06 and D07 with group activity, cancellation, report tabs, evidence, history and downloads.

Drive an active, cancelled and partial run, then select an older report while a later result exists. **Expected outcome.** Reconnecting creates no duplicate run. Both confirmation paths work. Every report tab and export retains its selected assessment.

### US4 · Move from a finding to a fix

Deliver P02, P03, P06, P07 and finally P01 using the same run-specific projections and navigation described in the catalogue.

Use the 203 example of 21 findings and eight affected assets, plus one incomplete coverage group. **Expected outcome.** Inventory, remediation and dashboard counts agree. Severity links retain their filters and all 21 findings remain accessible without duplicate asset rows.

### US5 · Maintain and verify the assembled portal

Deliver P08, shared forms, tool diagnostics, help and end-to-end responsive verification. Supply the final published client and API for integrated release.

Change and discard a setting, save a different change and reopen the application. Repeat the complete workflow on the assembled image. **Expected outcome.** All twelve routes and seven dialogs have browser evidence across the specified layouts. T19 is verified against the combined candidate at integrated release.

## Component and test ownership

Use `MainLayout.razor` and `WizardLayout.razor` with the shared application bar and navigation menu. Reuse organisation and infrastructure forms in settings. Share service cards, severity cards and summary, coverage chart and list, finding, remediation, asset and tool lists, execution progress, status chips and empty states. Use the MudBlazor timeline and card layout. Preserve the desktop, tablet and mobile behaviours in the [feature specification](spec.md#presentation-requirements).

| Order | Scope | View models and details |
| --- | --- | --- |
| 1 | Shared | Application and wizard state, severity, coverage, findings, controls, references, tool activity, metadata and notifications. |
| 2 | W01–W03 | [Setup properties](../../design/Trex-design.md#wizard). D01–D04 use service-specific content in reusable dialogs. |
| 3 | O01 | [Progress properties](../../design/Trex-design.md#progress-and-overview). D07 must allow continuing the run. |
| 4 | P05 and P04 | [Report properties](../../design/Trex-design.md#assessment-history-and-reports). D05 evidence and D06 exports must retain selection. |
| 5 | P02 and P03 | [Inventory properties](../../design/Trex-design.md#inventory). Preserve source-linked data on detail views. |
| 6 | P06 and P07 | [Remediation properties](../../design/Trex-design.md#remediation). Do not regroup results in the client. |
| 7 | P01 | [Overview properties](../../design/Trex-design.md#progress-and-overview). Reuse validated summaries and deep links. |
| 8 | P08 | [Settings properties](../../design/Trex-design.md#settings-and-tools). Reuse the forms and tool readiness service. |

Parallel work is possible on separate component test files once shared contracts pass. Keep the wizard sequence after individual pages, the overview after its detail views and full workflow verification after integration. Use fixture projections during parallel delivery and require real 202 and 203 services at integrated release.

## Verification matrix

| Design test | Evidence required |
| --- | --- |
| T11 | Close and reopen the browser during execution. Confirm that the same assessment continues. Exercise cancellation, failure and partial completion and verify retained results. |
| T15 | Test each view model's validation, derived values, selections and actions in xUnit. Verify API operations call the expected services and do not duplicate assessment behaviour. |
| T16 | Test W01, W02 and W03 individually in Chromium, then as a sequence. Cover website suggestion and override, no website, deferred connections, Back, Edit, scope review, authorisation and duplicate-start prevention. |
| T17 | Exercise O01 and P01–P08, including empty and partial states. Verify filters, paging, parent navigation, dialogs, downloads, settings persistence, discarded changes and tool diagnostics. |
| T18 | Verify desktop, tablet and mobile layouts in Chromium. Confirm the wizard, navigation, primary actions, findings and evidence remain usable at each layout. |
| T19 | Start from a fresh installation. Complete setup and an assessment, review a priority action, follow it to an asset and its evidence, and export the report. Reopen Trex, reassess with the saved configuration, compare the results and reopen the original report. |

## Decision boundary

NEEDS CLARIFICATION — use verified host authorisation settings and provider permissions. API route names beyond the specified browser routes, provider-specific inputs and exact responsive breakpoints remain implementation details. Use the agreed service interfaces and observable layout requirements.

## Constitution check

Review before implementation and again after integration. Keep project and assembly names aligned, dependencies one-way and private inputs outside the repository. Check the following feature-specific invariants.

- Keep the host responsible for authorisation, execution and durable records. Never rely on hidden browser controls to enforce scope.
- Keep setup state, execution outcome, severity and coverage distinct. Support missing connections and partial results.
- Prove each wizard step independently before its navigation sequence. Preserve draft choices and prevent duplicate starts.

Record deviations and affected verification in `handoff-204.md`. This plan does not certify a passing build.
