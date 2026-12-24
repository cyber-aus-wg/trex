# Trex foundation: CLI, configuration and HDF

Trex cannot run tools or assessments yet. Those commands report that they are unavailable.

## Prerequisites

Run `tools/setup-dev-tools.sh` to install them (`--check` only reports, `--with-docker` adds Docker).

- .NET SDK 10
- To regenerate or verify the HDF code only: Node.js with npm, and Python 3 with `jsonschema` 4.18 or later

## Use

```bash
dotnet build Trex.slnx
trex() { dotnet "$PWD/src/Trex.Cli/bin/Debug/net10.0/Trex.Cli.dll" "$@"; }

trex config validate --from my-settings.json
trex config save --from my-settings.json
trex config show                  # add --output json for the document alone
trex config delete
trex toolchain verify             # unavailable until 201
trex assess run --acknowledge-authorisation   # unavailable until 202
```

A minimal settings file:

```json
{
  "organisation": { "name": "Example Org", "businessEmail": "admin@example.org", "website": "example.org" },
  "infrastructure": {
    "services": [{ "id": "web", "name": "Website" }],
    "scope": "www.example.org",
    "exclusions": ["staging.example.org"]
  },
  "toolConfigurations": {
    "scanner": {
      "name": "scanner",
      "settings": { "region": "au" },
      "secretReferences": { "apiToken": "env:SCANNER_TOKEN" }
    }
  }
}
```

`website` is optional. Never put a secret in the file: name where to find it with `env:NAME` or `file:/path`.

The store is `--config <path>`, else `$TREX_CONFIG`, else `./trex.config.json`. It is replaced atomically and
readable only by its owner on Unix. Concurrent writers are not coordinated: the last save wins.

## Errors and exit codes

Documents go to standard output. Logs and diagnostics go to standard error and name the field, not its value.

| Code | Meaning |
| --- | --- |
| 0 | Success |
| 1 | Invalid input, nothing saved, or the operation failed |
| 2 | Unsupported or incomplete command |
| 3 | Not available in this build |
| 4 | Caller lacks the required claim (hosts that configure one) |
| 130 | Cancelled |

Add `--verbose` for detail on startup failures.

## For 201 and later

| Boundary (namespace `CyberAus.Trex`) | Implemented by |
| --- | --- |
| `IToolchainVerifier`, `IToolRunner`, `IEvidenceStore` | 201 |
| `IAssessmentCoordinator` | 202 |
| `IAssessmentHistory` | 203 |

Hosts call `services.AddTrex(...)`, then register implementations. `ConfigurationService` and
`AssessmentService` check access and validate settings before calling anything, and the API must use them too.

HDF: `HdfSerializer.Load<T>` and `Serialize<T>` validate both ways. `HdfValidator.Validate` returns
diagnostics without throwing. Retain native tool output unchanged.

## Verify

```bash
dotnet test Trex.slnx
scripts/verify-hdf.sh      # deterministic generation and independent validation
```

Fixtures and their provenance are in `tests/fixtures/hdf/`.
