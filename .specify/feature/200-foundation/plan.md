# 200-foundation · Implementation plan

[Specification](spec.md) · [Tasks](tasks.md) · [Constitution](../../.specify/memory/constitution.md) · 24 December 2026

## Entry and outcome

No feature prerequisites. Start with the saved design and the public repository constitution. Establish the shared data and execution contracts used by every feature. A contributor must be able to validate HDF documents and exercise configuration and CLI dispatch before any third-party tool is integrated.

## Technical context

Generate the C# representations from the matching HDF 3.9 schemas. Keep generation tooling outside runtime output. Use System.Text.Json and explicit validation at input boundaries. Test Data Annotations, nested contracts and invariants. Use guards only for conditions beyond declarative validation. Use Microsoft.Extensions hosting, options, DI and logging, CommandLineParser for arguments and Spectre.Console for human-readable status. Preserve machine-readable documents separately from console decoration.

Define contracts for configuration, run state, tool outcomes, retained evidence and historical lookup. Implement the configuration provider and prove persistence independently. Keep later feature implementations out of these abstractions. Verify protected service access using configured claims where applicable. Record operation outcomes and durations without payloads.

Use the C# framework targets, validation, naming and test conventions in the constitution. Use xUnit with Shouldly and isolate service collaborators with NSubstitute. Verify integration behaviour separately against the actual provider, process or host. These are planned paths in the standalone Trex repository.

## Project structure

| Repository path | Responsibility |
| --- | --- |
| `src/Trex/` | Shared types in namespace `Trex`, generated documents, validation and service interfaces. |
| `scripts/` | Repeatable schema generation and verification entry points. |
| `src/Trex.Cli/` | .NET 10 CLI composition, options and command dispatch. |
| `src/CyberAus.Trex.Services/` | Shared server-side configuration adapter and registration for CLI and API hosts. |
| `tests/Trex.Tests/` | Model, validation, naming, service and configuration tests. |
| `tests/Trex.Cli.Tests/` | Process and composition tests. |
| `tests/fixtures/hdf/` | Sanitised valid and invalid examples of each document family. |

## Integration boundaries

Use `netstandard2.1` for portable shared contracts. Compose host-specific services under `net10.0` and keep framework-only dependencies out of shared models. Test public behaviour with xUnit, Shouldly and Microsoft.NET.Test.Sdk. For each protected or externally visible operation, test validation and access rejection before calls, successful collaborator calls, failure diagnostics, cancellation where relevant, and secret-free telemetry. Use configured options and standard dependency injection. Test each required persistence operation against a real isolated provider.

## Implementation sequence

### US1 · Exchange native HDF

Support generation, loading, validation and semantic round-trip for all eight listed HDF types.

Use one valid and one invalid fixture per document family, independently of a scanner or portal. **Expected outcome.** All eight valid document families survive validation and round-trip. Invalid fixtures fail at the intended boundary.

### US2 · Reuse reviewed configuration

Define validated configuration and execution contracts, then prove the supported behaviour of the durable configuration adapter.

Save settings to an isolated real store and reopen them in a fresh host. **Expected outcome.** Valid settings survive a restart. Invalid inputs do not call a protected dependency or overwrite the last valid configuration.

### US3 · Exercise the CLI boundary

Compose the CLI host, shared operation interfaces and diagnostics. Expose the extension points required for subsequent execution, progress and cancellation.

Launch the compiled process for valid configuration, invalid configuration and unsupported input. Use an instrumented service double for dispatch until 201. **Expected outcome.** A process test proves a valid configuration path, a rejected request and exactly one dispatch for a valid service call.

## Downstream contract review

Check schema generation independently of the CLI. Register concrete dependencies at host boundaries. Document which later feature supplies execution, comparison, historical query and report behaviour. Do not deliver a simulated successful run in the production CLI.

## Verification matrix

| Design test | Evidence required |
| --- | --- |
| T01 | Generate the C# representations. Deserialise and reserialise representative instances of all eight HDF types. Validate both the source and round-tripped documents and check that their meaning and relationships survive. |
| T02 | Exercise valid and invalid configuration, malformed documents and missing required data. Confirm that errors are reported before dependent operations proceed. |
| T03 | Verify CLI configuration and shared service contracts. Exercise expected interactions and failure paths using xUnit. |

## Decision boundary

NEEDS CLARIFICATION — the design leaves the durable provider, exact CLI syntax and schema generation utility open. Record the chosen compatible options in the handoff with evidence from the round-trip and restart tests. Do not treat provider choices as new product requirements.

## Constitution check

Review before implementation and again after integration. Keep project and assembly names aligned, dependencies one-way and private inputs outside the repository. Check the following feature-specific invariants.

- Keep HDF wire names, optionality, native identifiers and document relationships schema-derived. Generated code must be reproducible.
- Keep durable settings and original assessment records independent of transient display and process state.
- The CLI and later API must use shared service contracts. Domain behaviour cannot live in a parser.

Record deviations and affected verification in `handoff-200.md`. This plan does not certify a passing build.
