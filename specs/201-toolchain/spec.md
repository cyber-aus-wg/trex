# 201-toolchain · Packaged toolchain and interoperability

**Feature specification · 24 December 2026 · Planned**  
[Design](../../design/Trex-design.md) · [Local constitution](constitution-part.md) · [Plan](plan.md)

## Purpose and scope

An operator can verify the entire selected toolchain in one Docker image before configuring an assessment. A maintainer can trace each input through its supported operation or import path to retained, validated evidence.

This feature owns distribution, tool readiness, common execution, conversion and the acceptance gate. Assessment policy, detailed category workflows and the end-user report remain downstream.

**Entry condition.** 200 is verified, including the HDF fixture suite, configuration restart and CLI service dispatch. Read the 200 handoff.

## Prioritised user scenarios

### US1 · Check the packaged installation (P1)

An operator can see which tools are usable and why others require attention.

**Priority rationale.** A clear readiness result prevents confusing installation problems with assessment findings.

**Independent test.** Start the image with an isolated configuration and check readiness before supplying provider accounts.

1. **Given** a selected component without its required setting, **when** the operator checks all tools, **then** the reason and configuration state are visible
2. **Given** a disabled entry, **when** readiness is displayed, **then** it is distinguished from a failed execution

### US2 · Collect usable evidence (P1)

A maintainer can identify the original report and the validated representation produced by each integration.

**Priority rationale.** The combined report needs evidence that can be traced back to a source.

**Independent test.** Exercise each selected path with known data and inspect retained original and converted output.

1. **Given** a supported native report, **when** conversion completes, **then** the HDF document validates and its source and run can be established
2. **Given** an invalid report and an already completed result, **when** conversion fails or the run is cancelled, **then** the original and prior evidence remain available with the correct state

### US3 · Accept the full toolchain (P1)

A release owner can decide whether category development can start.

**Priority rationale.** This is the mandatory dependency for all three remaining features.

**Independent test.** Use a clean instance of the exact image and the previously recorded selection. Repeat the entire self-test and inspect evidence independently.

1. **Given** one selected path missing evidence, **when** the acceptance check runs, **then** the gate remains open and reports the missing path
2. **Given** all selected paths verified individually and together, **when** the actual HDF and Heimdall exchange succeeds, **then** the recorded candidate is eligible for downstream work

## Functional requirements

| ID | Story | Required behaviour | Design checks |
| --- | --- | --- | --- |
| 201-R01 | US1 | Package the selected runtime and expose version, installation, enablement, configuration, last check and meaningful diagnostic state per entry. | T04 |
| 201-R02 | US2 | Exercise Validate, Prepare, Execute, Collect, Parse and Report for the applicable integration role, preserving attribution and error state. | T05 T06 |
| 201-R03 | US3 | Provide a repeatable whole-toolchain check with explicit evidence for each integration, comparisons, applicable HDF and SAF conversions and the intended Heimdall exchange. | T07 |

### Applicable design requirements

Only the responsibilities assigned above belong to this feature. Shared requirements are verified again at integration.

| Source | Requirement |
| --- | --- |
| C01 | Trex is a free, open-source CyberAus project under the MIT licence. Third-party software and data retain their own terms. Include only redistributable components in the image. |
| C02 | Provide one Docker image. Make tools available in the image or easy to install or enable where applicable. Make their availability visible. |
| C03 | Use HDF one-to-one for assessment documents. Generate the C# representations from the corresponding schemas. Preserve native tool output. |
| C04 | Reuse MITRE HDF and Security Automation Framework (SAF) capabilities where compatible. Demonstrate compatibility with the selected versions and formats. |
| C07 | Keep the assessment within the reviewed scope and exclusions. Suggestions do not confer authority to assess a resource. |
| C08 | Use test-driven development throughout. Accept the complete toolchain before implementing assessment-specific behaviour. |
| FR10 | Show installed tools, versions, readiness, configuration needs and enablement. Allow individual configuration and a check of the whole toolchain. |
| FR12 | Run the assessment on the host. Track group and tool status, elapsed time, available results and errors. Allow the browser to close and later reconnect to the same run. |
| FR13 | Allow the operator to cancel an active run after confirmation. Retain completed results and identify the run as cancelled. |
| FR14 | Collect native outputs, convert them to the appropriate HDF representation and validate them. Keep results attributable to their source and assessment. |
| FR15 | Support completed, partially completed, failed and cancelled outcomes. Preserve available evidence and make errors reviewable. Missing evidence must never count as a pass. |
| RT01 | Distribute the application and packaged runtime tools in a single Docker image. A user must be able to check the installation before configuring an assessment. |
| RT02 | Provide CLI access to configuration, toolchain verification and assessment execution. The portal uses the Minimal API to reach the same underlying operations. |
| RT04 | Retain configuration, assessment history, original outputs, HDF documents and their associations so the user can reopen a report and compare runs. The storage technology is unspecified. |
| RT05 | Report the availability, version and configuration of each tool. Distinguish a disabled tool, a missing dependency, a missing connection and an execution failure. |
| RT06 | Handle progress, cancellation and errors both for the run and for contributing tools. Show percentages only where progress can be measured. Keep technical details accessible. |
| RT08 | Keep reporting available for usable partial results. Display limitations in the assessment and its report. Maintain the association between each finding, the affected component and its source. |

## Data and relationships

`ToolConfiguration` carries selection and settings. `ToolChain` coordinates readiness and dependencies. `ToolRunner` records each `ToolExecution`, including timing, status, diagnostics and native output. Document-producing integrations return schema-validated HDF for the applicable document family. Importers may accept existing reports without distributing the originating program.

## Edge cases

- Readiness must distinguish disabled, missing dependency, missing credentials or connection, invalid configuration and failed execution.
- An available tool with an incompatible output format is an interoperability failure. Preserve its original report.
- A cancelled or partly completed chain may have valid output. Do not mix records from two self-test runs.
- An empty selection or blanket disablement cannot satisfy acceptance.

## Lifecycle and integration candidates

Use the same lifecycle for each integration, applying the stages relevant to its role.

| Stage | Expected outcome |
| --- | --- |
| Validate | Determine whether the tool, dependencies, inputs and required configuration are available. |
| Prepare | Associate the selected tool with the approved assessment inputs. |
| Execute | Run the selected operation and expose state, timing, cancellation and failure information. |
| Collect | Retain native reports and execution information, including any available partial output. |
| Parse | Read the native format, reuse compatible conversion support and validate the relevant HDF document. |
| Report | Make the results, supporting evidence and coverage limitations available to the combined report. |

### Third-party tools and reuse

The following tools were discussed for the toolchain. This catalogue distinguishes integration candidates from release commitments. Inclusion in the distributed image depends on redistribution terms, compatibility and the toolchain acceptance checks. A name in a mockup does not establish that the tool is installed or enabled.

| Area | Tools discussed | Trex responsibility |
| --- | --- | --- |
| HDF and interoperability | MITRE HDF CLI, MITRE SAF CLI, Heimdall Lite | Reuse compatible validation, conversion, comparison and viewing capabilities. Verify the data exchanged with each consumer. |
| Inventory | Naabu, existing Nmap XML reports | Reconcile available inventory observations with HDF components. Keep imported reports distinct from bundled software. The proposed Naabu path excludes the Nmap service-probe database. |
| Software and containers | Trivy, Syft, OSV-Scanner, Gitleaks, Opengrep | Associate applicable tool reports with the assessed software or image. |
| Supply-chain evidence | Cosign, SLSA Verifier, SBOM Utility | Collect and present available verification and software inventory evidence. |
| Configuration | Conftest, Goss, Checkov | Relate configuration results to applicable requirements. |
| Web, transport and email | OWASP ZAP, testssl.sh, checkdmarc | Incorporate relevant web, transport and email audit evidence. |
| Cloud and identity | Prowler, Azure Quick Review | Relate provider evidence to the selected accounts and resources. |
| OpenWAF and Goat | go-ftw, Playwright Chromium | Record behaviour in the controlled application test environment and retain the comparison evidence. |

A tool that produces no applicable evidence cannot establish that an area passed. Compatibility must be demonstrated for the actual tool, report format and HDF version used. Keep the original output available if conversion fails.

## Success criteria

- **SC01 · US1** — All catalogue entries have an explicit disposition and the packaged readiness tests distinguish each documented unavailable state.
- **SC02 · US2** — Every selected path has a successful controlled case and relevant failure cases. No failed conversion or cancellation creates a successful assessment result.
- **SC03 · US3** — The [toolchain acceptance record](../acceptance.md#toolchain-acceptance) reconciles the selection with individual and combined successes on the same candidate.

## Assumptions and decisions

NEEDS CLARIFICATION — the candidate catalogue is not a final shipping list. Determine the redistributable selection, versions, separate enablement and format compatibility from actual evidence. Account for every candidate. Document gaps before attempting acceptance. Do not remove a failing selection merely to pass.
