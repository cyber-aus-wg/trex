#!/usr/bin/env bash
# Sets up a Trex development machine (Ubuntu or Debian). Safe to run again.
# Installs only what is missing, so existing .NET, Node.js or Docker installs are left alone.
set -euo pipefail
cd "$(dirname "$0")/.."

fail() { echo "error: $*" >&2; exit 1; }
has() { command -v "$1" >/dev/null; }

packages=()
has git || packages+=(git)
has dotnet && dotnet --list-sdks | grep '^10\.' >/dev/null || packages+=(dotnet-sdk-10.0)
has node || packages+=(nodejs)
has npm || packages+=(npm)
has python3 && python3 -c 'import ensurepip' 2>/dev/null || packages+=(python3-venv)
has docker || packages+=(docker.io)

if ((${#packages[@]})); then
  has apt-get || fail "this script installs with apt only. Install these yourself: ${packages[*]}"
  sudo=()
  ((EUID == 0)) || sudo=(sudo)
  echo "Installing: ${packages[*]}"
  "${sudo[@]}" apt-get update
  "${sudo[@]}" apt-get install -y "${packages[@]}"
  hash -r
fi

dotnet --list-sdks | grep '^10\.' >/dev/null || fail ".NET SDK 10 is required."
node -e 'process.exit(parseInt(process.versions.node) >= 18 ? 0 : 1)' || fail "Node.js 18 or later is required."

# A project virtual environment, so the distribution's Python packages do not matter.
python3 -m venv .venv
.venv/bin/pip install --quiet 'jsonschema>=4.18,<5'

dotnet tool restore
dotnet restore Trex.slnx
npm ci --prefix scripts/hdf-codegen --ignore-scripts --no-audit --no-fund

echo "Ready. Next: dotnet test Trex.slnx"
docker info >/dev/null 2>&1 || echo "Note: Docker is not usable by this user yet (needed from 201). Start it, or join the docker group."
