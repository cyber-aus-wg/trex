#!/usr/bin/env bash
# Installs the tools needed to build, test and regenerate Trex.
#
#   tools/setup-dev-tools.sh                 install what is missing, then restore project tools
#   tools/setup-dev-tools.sh --check         report only; change nothing
#   tools/setup-dev-tools.sh --with-docker   also install Docker (needed from 201-toolchain)
#
# Supports apt (Debian, Ubuntu), dnf (Fedora) and Homebrew. Safe to run again.
set -euo pipefail

root="$(cd "$(dirname "$0")/.." && pwd)"
check_only=false
with_docker=false
for argument in "$@"; do
  case "$argument" in
    --check) check_only=true ;;
    --with-docker) with_docker=true ;;
    -h|--help) sed -n '2,8p' "$0" | sed 's/^# \{0,1\}//'; exit 0 ;;
    *) echo "Unknown option: $argument (try --help)" >&2; exit 2 ;;
  esac
done

if command -v apt-get >/dev/null; then manager=apt
elif command -v dnf >/dev/null; then manager=dnf
elif command -v brew >/dev/null; then manager=brew
else manager=none
fi

# Each test succeeds when the tool is present and new enough.
has_git()        { command -v git >/dev/null; }
has_dotnet()     { command -v dotnet >/dev/null && dotnet --list-sdks | grep -q '^10\.'; }
has_node()       { command -v node >/dev/null && command -v npm >/dev/null &&
                   node -e 'process.exit(Number(process.versions.node.split(".")[0]) >= 18 ? 0 : 1)'; }
# verify-hdf.sh runs python3 -I, which ignores per-user packages, so test the same way.
has_jsonschema() { command -v python3 >/dev/null && python3 -I -c '
import sys
from importlib.metadata import version
sys.exit(0 if tuple(int(p) for p in version("jsonschema").split(".")[:2]) >= (4, 18) else 1)' 2>/dev/null; }
has_docker()     { command -v docker >/dev/null; }

tools=(git dotnet node jsonschema)
if $with_docker; then tools+=(docker); fi

packages() { # tool -> package names for this package manager
  case "$manager:$1" in
    *:git) echo git ;;
    apt:dotnet|dnf:dotnet) echo dotnet-sdk-10.0 ;;
    brew:dotnet) echo dotnet ;;
    apt:node) echo nodejs npm ;;
    dnf:node) echo nodejs nodejs-npm ;;
    brew:node) echo node ;;
    apt:jsonschema|dnf:jsonschema) echo python3 python3-jsonschema ;;
    brew:jsonschema) echo python ;;
    apt:docker) echo docker.io ;;
    dnf:docker) echo moby-engine ;;
    brew:docker) echo --cask docker ;;
  esac
}

install() {
  local sudo=()
  if [[ $manager != brew && $(id -u) -ne 0 ]]; then sudo=(sudo); fi
  local names
  read -ra names <<<"$(packages "$1")"
  case "$manager" in
    apt) "${sudo[@]}" apt-get install -y "${names[@]}" ;;
    dnf) "${sudo[@]}" dnf install -y "${names[@]}" ;;
    brew) brew install "${names[@]}"
          if [[ $1 == jsonschema ]]; then python3 -m pip install --break-system-packages 'jsonschema>=4.18'; fi ;;
  esac
}

missing=()
for tool in "${tools[@]}"; do
  if "has_$tool"; then echo "ok       $tool"; else echo "missing  $tool"; missing+=("$tool"); fi
done

if $check_only; then
  [[ ${#missing[@]} -eq 0 ]] && exit 0 || exit 1
fi

if [[ ${#missing[@]} -gt 0 ]]; then
  if [[ $manager == none ]]; then
    echo "No supported package manager (apt, dnf or brew). Install by hand: ${missing[*]}" >&2
    exit 1
  fi
  if [[ $manager == apt ]]; then
    if [[ $(id -u) -eq 0 ]]; then apt-get update; else sudo apt-get update; fi
  fi
  failed=()
  for tool in "${missing[@]}"; do
    install "$tool" && hash -r && "has_$tool" || failed+=("$tool")
  done
  if [[ ${#failed[@]} -gt 0 ]]; then
    echo "Still missing or too old: ${failed[*]}. This system's packages may be older than required" >&2
    echo "(.NET SDK 10, Node.js 18, Python jsonschema 4.18); install those from their publishers." >&2
    exit 1
  fi
fi

echo "Restoring project tools and packages..."
cd "$root"
dotnet tool restore
dotnet restore Trex.slnx
(cd scripts/hdf-codegen && npm ci --ignore-scripts --no-audit --no-fund)
echo "Ready. Next: dotnet test Trex.slnx"
