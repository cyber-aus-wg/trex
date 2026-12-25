#!/usr/bin/env bash
# Build the 201 candidate image and exercise it from a clean instance:
# startup, health, readiness diagnostics, image contents and the packaged self-test.
# Usage: scripts/test-packaged.sh [image-tag]   (default trex:201)
set -euo pipefail
cd "$(dirname "$0")/.."

image="${1:-trex:201}"
echo "Building $image ..."
docker build -t "$image" .

echo "Startup: version"
docker run --rm --entrypoint /app/Trex.Cli "$image" version

echo "Readiness (isolated config saved in-container, no provider accounts)"
docker run --rm --entrypoint sh "$image" -c '
  printf "%s" "{\"organisation\":{\"name\":\"Packaged check\",\"businessEmail\":\"check@example.org\"},\"infrastructure\":{\"services\":[],\"scope\":\"www.example.org\",\"exclusions\":[]},\"toolConfigurations\":{}}" > /tmp/settings.json
  /app/Trex.Cli config save --from /tmp/settings.json --config /tmp/trex.config.json
  # Exit 1 is expected here: unconfigured entries are diagnosed, not hidden.
  /app/Trex.Cli toolchain verify --config /tmp/trex.config.json --output json || test $? -eq 1'

echo "Image contents: no sources, build outputs or VCS data"
docker run --rm --entrypoint sh "$image" -c \
    'test ! -e /src && test ! -e /.git && test ! -e /app/bin && echo contents-ok'
docker run --rm --entrypoint sh "$image" -c \
    'for t in trivy syft naabu conftest osv-scanner gitleaks goss hdf saf; do command -v "$t" >/dev/null || { echo "missing: $t"; exit 1; }; done; echo tools-ok'

echo "Healthcheck present"
docker inspect --format '{{json .Config.Healthcheck}}' "$image"

echo "Packaged self-test"
docker run --rm --entrypoint /app/Trex.Cli "$image" toolchain self-test --output json

echo "Packaged checks passed for $image"
