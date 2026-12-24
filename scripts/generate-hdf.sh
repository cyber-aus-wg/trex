#!/usr/bin/env bash
# Regenerates the C# HDF models and validators from the vendored schemas.
# Usage: scripts/generate-hdf.sh [output-directory]
set -euo pipefail
root="$(cd "$(dirname "$0")/.." && pwd)"
schemas="$root/src/CyberAus.Trex/Hdf/Schemas"
out="$(realpath -m "${1:-$root/src/CyberAus.Trex/Hdf/Generated}")"

cd "$root/scripts/hdf-codegen"
npm ci --ignore-scripts --no-audit --no-fund >/dev/null
(cd "$root" && dotnet tool restore >/dev/null)

rm -rf "$out"
mkdir -p "$out/Validators"
node models.mjs "$schemas" "$out/Models.g.cs"

for spec in results:Results baseline:Baseline comparison:Comparison system:System plan:Plan \
    amendments:Amendments evidence-package:EvidencePackage requirement-change-event:RequirementChangeEvent; do
  file="${spec%%:*}" name="${spec##*:}" tmp="$(mktemp -d)"
  (cd "$root" && dotnet tool run generatejsonschematypes -- jsonschema "$schemas/hdf-$file.schema.json" \
    --rootNamespace "CyberAus.Trex.Hdf.Validators.${name}Schema" --outputRootTypeName "Hdf${name}" \
    --outputPath "$tmp" --engine V5 --codeGenerationMode SchemaEvaluationOnly --useUnixLineEndings >/dev/null)
  mkdir "$out/Validators/$name"
  cp "$tmp"/*.cs "$out/Validators/$name/"
  rm -rf "$tmp"
done
