# 201-toolchain · Implementation plan

[Specification](spec.md) · [Tasks](tasks.md) · [Constitution](../../.specify/memory/constitution.md) · 24 December 2026

## Entry and outcome

200 is verified, including the HDF fixture suite, configuration restart and CLI service dispatch. Read the 200 handoff. An operator can verify the entire selected toolchain in one Docker image before configuring an assessment. A maintainer can trace each input through its supported operation or import path to retained, validated evidence.

## Technical context

Use the 200 contracts and CLI. Host process-specific adapters in the .NET 10 runtime. Keep service selection, process lifecycle, collection and conversion separately testable. Reuse compatible HDF and SAF facilities before writing format-specific conversion. Preserve schema identity across any compatibility path. Use isolated benign test inputs or existing sanitised exports.

Build and publish first, then assemble the single Docker image from validated runtime outputs. Keep compiler tooling, project sources, local settings and secrets out of the image build context. Include required runtime assets, version and licence notices. Test the actual release candidate and health behaviour independently of optional provider readiness.

Use the C# framework targets, validation, naming and test conventions in the constitution. Use xUnit with Shouldly and isolate service collaborators with NSubstitute. Verify integration behaviour separately against the actual provider, process or host. These are planned paths in the standalone Trex repository.

## Project structure

| Repository path | Responsibility |
| --- | --- |
| `src/Trex.Toolchain/` | Catalogue, adapters, tool lifecycle, result collection and conversion. |
| `src/Trex.Cli/` | Tool readiness and full self-test operations bound to shared services. |
| `tests/Trex.Toolchain.Tests/` | Readiness, interaction, failure, conversion and compatibility tests. |
| `tests/fixtures/tools/` | Sanitised native samples, expected HDF and isolated controlled inputs. |
| `Dockerfile` and `scripts/` | Image assembly, tool provenance and repeatable packaged self-test. |
| `specs/201-toolchain/` | Decision and evidence references in the numbered handoff. |

## Integration boundaries

Use `netstandard2.1` for portable shared contracts. Compose host-specific services under `net10.0` and keep framework-only dependencies out of shared models. Test public behaviour with xUnit, Shouldly and Microsoft.NET.Test.Sdk. For each protected or externally visible operation, test validation and access rejection before calls, successful collaborator calls, failure diagnostics, cancellation where relevant, and secret-free telemetry. Use configured options and standard dependency injection. Test each required persistence operation against a real isolated provider.

## Implementation sequence

### US1 · Check the packaged installation

Package the selected runtime and expose version, installation, enablement, configuration, last check and meaningful diagnostic state per entry.

Start the image with an isolated configuration and check readiness before supplying provider accounts. **Expected outcome.** All catalogue entries have an explicit disposition and the packaged readiness tests distinguish each documented unavailable state.

### US2 · Collect usable evidence

Exercise Validate, Prepare, Execute, Collect, Parse and Report for the applicable integration role, preserving attribution and error state.

Exercise each selected path with known data and inspect retained original and converted output. **Expected outcome.** Every selected path has a successful controlled case and relevant failure cases. No failed conversion or cancellation creates a successful assessment result.

### US3 · Accept the full toolchain

Provide a repeatable whole-toolchain check with explicit evidence for each integration, comparisons, applicable HDF and SAF conversions and the intended Heimdall exchange.

Use a clean instance of the exact image and the previously recorded selection. Repeat the entire self-test and inspect evidence independently. **Expected outcome.** The [toolchain acceptance record](../acceptance.md#toolchain-acceptance) reconciles the selection with individual and combined successes on the same candidate.

## Parallel integration work

After common contracts and fixture conventions are established, different contributors may own separate adapter and fixture directories. Keep one owner for catalogue registration, CLI composition and image assembly. The 201 fixture exchange tests document compatibility only. They do not implement 203's policy or reporting workflows.

## Verification matrix

| Design test | Evidence required | Result (2026-12-25, candidate `trex:201` `sha256:c821194a…`) |
| --- | --- | --- |
| T04 | Start the actual Docker image. Check tool availability, dependencies, versions, enablement and configuration. Exercise the diagnostic paths for missing or misconfigured tools. | Pass. `scripts/test-packaged.sh` exit 0; live `toolchain verify` shows Ready/Misconfigured/Suggested/Optional per entry. Tests: `ReadinessTests` 11/11, `PackagedImageTests` 4/4. |
| T05 | Run every selected integration on a representative controlled input. Exercise import-only paths with representative files. Confirm native report collection, applicable HDF conversion, validation and attribution. | Pass for all 11 selected entries in the packaged self-test (exit 0). Adapter tests 15/15 validate every generated document against HDF 3.9.0. |
| T06 | Exercise invalid output, failed conversion, tool failure and cancellation. Verify that results already collected remain accessible and the failed part is visible. | Pass. `ToolRunnerTests` 8/8, `RunnerIntegrationTests` 3/3, `AdapterTests` failure cases. Gate rejection tests 5/5. |
| T07 | Run the full toolchain self-test from the packaged runtime. Verify the selected HDF and SAF conversions and comparisons, and test an actual exchange with the intended Heimdall consumer. Identify any incompatible path explicitly. | Partial. Packaged self-test passes on one candidate; HDF CLI validates fixtures; SAF conversion demonstrated with a documented version bridge (see handoff). **Heimdall exchange not demonstrated**: the only Heimdall Lite release (2.2.7, 2020) predates HDF 3.9.0 and has no current distribution. T020 stays open on this item. |

## Decision boundary

NEEDS CLARIFICATION — the candidate catalogue is not a final shipping list. Determine the redistributable selection, versions, separate enablement and format compatibility from actual evidence. Account for every candidate. Document gaps before attempting acceptance. Do not remove a failing selection merely to pass.

## Constitution check

Review before implementation and again after integration. Keep project and assembly names aligned, dependencies one-way and private inputs outside the repository. Check the following feature-specific invariants.

- Account for the complete selected set. A version check, a missing provider, a mock or a passing negative test cannot qualify an integration.
- Keep import-only support distinct from included third-party software. Retain licence, version and format evidence.
- Accept interoperability only after a real exchange. Retain the source when a parser or converter fails.

Record deviations and affected verification in `handoff-201.md`. This plan does not certify a passing build.
