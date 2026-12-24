# Trex acceptance and traceability

[Design](../design/Trex-design.md) · [Constitution](../.specify/memory/constitution.md) · [Implementation status](../status.md)

This file defines two shared checkpoints. Record results in the relevant handoffs and update the status page. Each observation identifies the candidate, environment, command, expected result, observed result and sanitised evidence location. A missing result remains pending.

## Toolchain acceptance

The 201 owner completes this checkpoint **before 202, 203 or 204 starts**. Test the packaged candidate without depending on downstream features. Use controlled fixtures and real tool or importer boundaries.

- [ ] G01 · Record the component selection and all candidate dispositions. For each entry identify its role, version, redistribution and data terms, availability, format and owner. Document any change of scope explicitly.
- [ ] G02 · Identify the image and source revision. Verify installation, startup, actual tool versions, notices, health and diagnostics from a clean instance.
- [ ] G03 · For every selected integration retain an individual successful run or import, original output reference, applicable schema-validation result and expected semantic assertion. Include negative cases separately.
- [ ] G04 · Prove interruption, failed conversion, unusable settings and mixed outcomes are represented honestly and do not erase successful evidence.
- [ ] G05 · Demonstrate the selected HDF and SAF conversion and comparison paths and actual Heimdall consumer compatibility. Record exact versions, relevant source values and what the consumer displayed.
- [ ] G06 · Run the complete self-test against the same selection and image. Compare the successful set to all selected entries. A blank selection, skipped entry or successful version query cannot qualify the chain.
- [ ] G07 · Record redacted evidence, outstanding gaps and the resulting decision in `specs/201-toolchain/handoff-201.md` and [status](../status.md). Release dependent features only on a complete pass.

## Integrated release

Begin when 202, 203 and 204 have delivered their working increments and individual evidence. They may be **Awaiting verification** for shared T11 or T19. Do not wait for those two integrated checks before starting this checkpoint. One owner assembles the candidate and records the shared outcome. Keep each affected feature open until its shared evidence is linked.

- [ ] IR01 · Identify the combined revision and run build, source, dependency and secret checks. Run the feature suites. Publish tested outputs and assemble the single image. Inspect and scan the final image, configuration and notices. Fix confirmed defects, add regressions and repeat affected checks against the rebuilt candidate. Verify 201 acceptance still holds for the distributed image.
- [ ] IR02 · Start a clean installation. Use the actual CLI readiness path. Complete W01–W03 with controlled data, reviewed selections and an optional service deferred. Verify one start reaches the shared service. Use real 202 and 203 services throughout.
- [ ] IR03 · Verify T11 by closing and reopening Chromium during execution. Check the same run continues. Exercise cancellation and a partial run separately. Confirm historical state and evidence for both.
- [ ] IR04 · Compare approved inputs to the component inventory. Verify that affected resources, findings and action counts reconcile across pages, exports and native evidence. Check at least one coverage gap and the paired Goat evidence.
- [ ] IR05 · Verify actual report and remediation downloads against their selected runs. Reopen the application with retained state. Confirm the latest overview and earlier report can both be viewed.
- [ ] IR06 · Repeat the assessment after a controlled change. Confirm the result distinguishes a verified fix from absent evidence. Open the original report again. Record T19 on the combined image.
- [ ] IR07 · Record the exact commands, sanitised results, any open limitations and linked evidence in the affected handoffs and root status. Only mark release verified when all applicable checks have passed.

## Design test ownership

Three-digit task numbers are local to their feature. Use the [design tests](../design/Trex-design.md#test-requirements) as the cross-feature reference. All five contribute to T19. The portal owner coordinates its execution.

| Test | Design feature ownership | Implementation tasks |
| --- | --- | --- |
| T01 | 200 | [200](200-foundation/tasks.md) T003–T007 |
| T02 | 200 | [200](200-foundation/tasks.md) T003–T007, T008–T012 |
| T03 | 200 | [200](200-foundation/tasks.md) T008–T012, T013–T016 |
| T04 | 201 | [201](201-toolchain/tasks.md) T003–T008 |
| T05 | 201 | [201](201-toolchain/tasks.md) T009–T015 |
| T06 | 201 | [201](201-toolchain/tasks.md) T009–T015 |
| T07 | 201 | [201](201-toolchain/tasks.md) T016–T020 |
| T08 | 202 | [202](202-assessment/tasks.md) T003–T006 |
| T09 | 202 | [202](202-assessment/tasks.md) T007–T012 |
| T10 | 202 | [202](202-assessment/tasks.md) T007–T012 |
| T11 | 202, 204 | [202](202-assessment/tasks.md) T013–T017, [204](204-portal/tasks.md) T015–T019 |
| T12 | 203 | [203](203-reporting/tasks.md) T003–T006, T007–T009 |
| T13 | 203 | [203](203-reporting/tasks.md) T010–T012 |
| T14 | 203 | [203](203-reporting/tasks.md) T013–T016 |
| T15 | 204 | [204](204-portal/tasks.md) T003–T008, T009–T014, T015–T019, T020–T023, T024–T027 |
| T16 | 204 | [204](204-portal/tasks.md) T009–T014 |
| T17 | 204 | [204](204-portal/tasks.md) T015–T019, T020–T023, T024–T027 |
| T18 | 204 | [204](204-portal/tasks.md) T003–T008, T009–T014, T015–T019, T020–T023, T024–T027 |
| T19 | 200–204 | [204](204-portal/tasks.md) T024–T027 and IR01–IR07 |

## Requirements index

Each link identifies a feature that implements or consumes the requirement. The linked specification narrows responsibility. Use the story table and its task ranges to find the verification work.

| ID | Design requirement | Features |
| --- | --- | --- |
| C01 | Trex is a free, open-source CyberAus project under the MIT licence. Third-party software and data retain their own terms. Include only redistributable components in the image. | [200](200-foundation/spec.md), [201](201-toolchain/spec.md) |
| C02 | Provide one Docker image. Make tools available in the image or easy to install or enable where applicable. Make their availability visible. | [201](201-toolchain/spec.md) |
| C03 | Use HDF one-to-one for assessment documents. Generate the C# representations from the corresponding schemas. Preserve native tool output. | [200](200-foundation/spec.md), [201](201-toolchain/spec.md), [202](202-assessment/spec.md), [203](203-reporting/spec.md) |
| C04 | Reuse MITRE HDF and Security Automation Framework (SAF) capabilities where compatible. Demonstrate compatibility with the selected versions and formats. | [200](200-foundation/spec.md), [201](201-toolchain/spec.md), [203](203-reporting/spec.md) |
| C05 | Keep the application accessible to a user without a detailed inventory. Defer optional connections and technical settings. | [202](202-assessment/spec.md), [203](203-reporting/spec.md), [204](204-portal/spec.md) |
| C06 | Use the same assessment behaviour through the CLI and the portal. Use a .NET Minimal API, Blazor WebAssembly and MudBlazor for the web experience. | [200](200-foundation/spec.md), [202](202-assessment/spec.md), [203](203-reporting/spec.md), [204](204-portal/spec.md) |
| C07 | Keep the assessment within the reviewed scope and exclusions. Suggestions do not confer authority to assess a resource. | [200](200-foundation/spec.md), [201](201-toolchain/spec.md), [202](202-assessment/spec.md), [204](204-portal/spec.md) |
| C08 | Use test-driven development throughout. Accept the complete toolchain before implementing assessment-specific behaviour. | [200](200-foundation/spec.md), [201](201-toolchain/spec.md), [202](202-assessment/spec.md), [203](203-reporting/spec.md), [204](204-portal/spec.md) |
| FR01 | Open the setup wizard on first use. Return a configured user to the security overview. | [204](204-portal/spec.md) |
| FR02 | Collect the organisation name, business email and website. Accept a website with or without a scheme. Support an organisation without a website. | [200](200-foundation/spec.md), [204](204-portal/spec.md) |
| FR03 | Derive the email and website domains. Suggest a website from the business email domain, allow corrections and preserve entries on Back. | [200](200-foundation/spec.md), [204](204-portal/spec.md) |
| FR04 | Present known and suggested services as cards. Explain the source of a suggestion in plain language. Let the user review, connect, add information, add another service or defer optional configuration. | [202](202-assessment/spec.md), [204](204-portal/spec.md) |
| FR05 | Let the operator select a provider account and applicable resources, review required access and choose whether to include the service. | [202](202-assessment/spec.md), [204](204-portal/spec.md) |
| FR06 | Show organisation details, included and unconfigured services, scope, exclusions and warnings before starting. Allow edits and require the authorisation acknowledgement. Prevent duplicate submissions. | [200](200-foundation/spec.md), [202](202-assessment/spec.md), [204](204-portal/spec.md) |
| FR07 | Save organisation and infrastructure configuration for reuse. Settings must reuse the setup forms. | [200](200-foundation/spec.md), [204](204-portal/spec.md) |
| FR08 | Establish an inventory from the information available for the selected environment. Support internal inventory discovery without requiring the operator to enter every device and accept existing inventory reports. | [202](202-assessment/spec.md), [204](204-portal/spec.md) |
| FR09 | Reconcile repeated observations of a resource. Retain the source and confidence of identification. Distinguish an observed service from an inferred product or version. | [202](202-assessment/spec.md), [204](204-portal/spec.md) |
| FR10 | Show installed tools, versions, readiness, configuration needs and enablement. Allow individual configuration and a check of the whole toolchain. | [201](201-toolchain/spec.md), [204](204-portal/spec.md) |
| FR11 | Select applicable tools and baselines for the approved components. Show missing configuration or unavailable tools and how they affect coverage. | [202](202-assessment/spec.md), [204](204-portal/spec.md) |
| FR12 | Run the assessment on the host. Track group and tool status, elapsed time, available results and errors. Allow the browser to close and later reconnect to the same run. | [201](201-toolchain/spec.md), [202](202-assessment/spec.md), [204](204-portal/spec.md) |
| FR13 | Allow the operator to cancel an active run after confirmation. Retain completed results and identify the run as cancelled. | [201](201-toolchain/spec.md), [202](202-assessment/spec.md), [204](204-portal/spec.md) |
| FR14 | Collect native outputs, convert them to the appropriate HDF representation and validate them. Keep results attributable to their source and assessment. | [200](200-foundation/spec.md), [201](201-toolchain/spec.md), [202](202-assessment/spec.md), [203](203-reporting/spec.md), [204](204-portal/spec.md) |
| FR15 | Support completed, partially completed, failed and cancelled outcomes. Preserve available evidence and make errors reviewable. Missing evidence must never count as a pass. | [201](201-toolchain/spec.md), [202](202-assessment/spec.md), [203](203-reporting/spec.md), [204](204-portal/spec.md) |
| FR16 | Present the latest assessment time and state, finding counts by severity, priority actions, coverage and access to the report. Show an active run when present. | [203](203-reporting/spec.md), [204](204-portal/spec.md) |
| FR17 | Support inventory search, type and severity filters, paging and selection of an asset. Show its relevant properties, services, findings and evidence. | [203](203-reporting/spec.md), [204](204-portal/spec.md) |
| FR18 | Show assessment history with status, dates, counts and access to each report. Preserve the relationship between the selected run and its results. | [203](203-reporting/spec.md), [204](204-portal/spec.md) |
| FR19 | Provide a consolidated report with Summary, Findings, Coverage and Technical views. Show expected coverage alongside actual execution. | [203](203-reporting/spec.md), [204](204-portal/spec.md) |
| FR20 | Group findings by corrective action. Keep action, finding and distinct affected-asset counts separate. Allow severity and category filtering, search and access to the individual findings. | [203](203-reporting/spec.md), [204](204-portal/spec.md) |
| FR21 | Explain why each action matters, list corrective steps and affected assets, and link to supporting evidence, controls and references. | [203](203-reporting/spec.md), [204](204-portal/spec.md) |
| FR22 | Offer report download and remediation export. Present only applicable formats from PDF, HTML, CSV and HDF JSON. Allow supporting evidence to be included where applicable. | [203](203-reporting/spec.md), [204](204-portal/spec.md) |
| FR23 | Reassess using the saved configuration without repeating setup. Compare assessments and distinguish a verified fix from a result that is simply absent on the later run. | [202](202-assessment/spec.md), [203](203-reporting/spec.md), [204](204-portal/spec.md) |
| FR24 | Provide help and access to documentation from the setup and application layouts. Keep tool diagnostics and raw HDF available on demand. | [204](204-portal/spec.md) |
| RT01 | Distribute the application and packaged runtime tools in a single Docker image. A user must be able to check the installation before configuring an assessment. | [201](201-toolchain/spec.md) |
| RT02 | Provide CLI access to configuration, toolchain verification and assessment execution. The portal uses the Minimal API to reach the same underlying operations. | [200](200-foundation/spec.md), [201](201-toolchain/spec.md), [202](202-assessment/spec.md), [203](203-reporting/spec.md), [204](204-portal/spec.md) |
| RT03 | The server owns configuration, tool execution, progress and results. The Blazor WebAssembly client presents state and requests operations. Closing a browser must not end a running assessment. | [202](202-assessment/spec.md), [204](204-portal/spec.md) |
| RT04 | Retain configuration, assessment history, original outputs, HDF documents and their associations so the user can reopen a report and compare runs. The storage technology is unspecified. | [200](200-foundation/spec.md), [201](201-toolchain/spec.md), [202](202-assessment/spec.md), [203](203-reporting/spec.md), [204](204-portal/spec.md) |
| RT05 | Report the availability, version and configuration of each tool. Distinguish a disabled tool, a missing dependency, a missing connection and an execution failure. | [201](201-toolchain/spec.md), [204](204-portal/spec.md) |
| RT06 | Handle progress, cancellation and errors both for the run and for contributing tools. Show percentages only where progress can be measured. Keep technical details accessible. | [200](200-foundation/spec.md), [201](201-toolchain/spec.md), [202](202-assessment/spec.md), [204](204-portal/spec.md) |
| RT07 | Make website, business email, internal infrastructure, provider and recovery coverage depend on available evidence. A container's location alone cannot establish complete coverage. | [202](202-assessment/spec.md), [203](203-reporting/spec.md), [204](204-portal/spec.md) |
| RT08 | Keep reporting available for usable partial results. Display limitations in the assessment and its report. Maintain the association between each finding, the affected component and its source. | [201](201-toolchain/spec.md), [202](202-assessment/spec.md), [203](203-reporting/spec.md), [204](204-portal/spec.md) |
