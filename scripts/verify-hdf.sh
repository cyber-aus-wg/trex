#!/usr/bin/env bash
# 200-R01 checks beyond the unit tests:
#  1. regeneration is deterministic and matches the committed output;
#  2. emitted documents pass an independent validator (Python jsonschema).
# Needs: tools/setup-dev-tools.sh to have run (or python3 with jsonschema >= 4.18).
set -euo pipefail
root="$(cd "$(dirname "$0")/.." && pwd)"
work="$(mktemp -d)"
trap 'rm -rf "${work:?}"' EXIT

"$root/scripts/generate-hdf.sh" "$work/first"
"$root/scripts/generate-hdf.sh" "$work/second"
diff -r "$work/first" "$work/second"
diff -r "$work/first" "$root/src/CyberAus.Trex/Hdf/Generated"
echo "Generation: reproducible and up to date."

mkdir "$work/emitted"
TREX_HDF_EMIT="$work/emitted" dotnet test "$root/tests/Trex.Tests" \
  --filter 'FullyQualifiedName~ValidDocument_RoundTripsWithoutLoss' --nologo -v quiet

python="$root/.venv/bin/python"
[[ -x $python ]] || python=python3
"$python" -I - "$root" "$work/emitted" <<'PY'
import json, sys
from jsonschema import Draft202012Validator as Validator

root, emitted = sys.argv[1:]
families = ["results", "baseline", "system", "plan", "amendments", "evidence-package",
            "comparison", "requirement-change-event"]
for family in families:
    with open(f"{root}/src/CyberAus.Trex/Hdf/Schemas/hdf-{family}.schema.json") as f:
        validator = Validator(json.load(f), format_checker=Validator.FORMAT_CHECKER)
    with open(f"{emitted}/{family}.json") as f:
        validator.validate(json.load(f))
    print(f"Independent validation: {family} passed.")
PY
