#!/usr/bin/env bash
# Fast compile check, used by the Claude Code PostToolUse hook (scripts/hooks/post-edit-check.sh).
# Not a substitute for scripts/test.sh: no tests, no format check, no Angular template build.
#
# Prerequisites: .NET SDK 9.0+; Node.js + `npm ci` already run in client/ (for the client target).
#
# Usage:
#   bash scripts/build.sh            # both targets
#   bash scripts/build.sh dotnet     # dotnet build of skinet.sln into .artifacts/ (~6s incremental)
#   bash scripts/build.sh client     # TypeScript type-check of client/src (app + specs, ~5s), no emit
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
cd "$ROOT"
TARGET="${1:-all}"

build_dotnet() {
  dotnet build skinet.sln --artifacts-path "$ROOT/.artifacts" -nologo -v q -clp:ErrorsOnly
}

build_client() {
  # tsconfig.spec.json includes every src/**/*.ts file, so one pass covers app code and specs.
  (cd client && npx tsc -p tsconfig.spec.json --noEmit)
}

case "$TARGET" in
  dotnet) build_dotnet ;;
  client) build_client ;;
  all)    build_dotnet; build_client ;;
  *) echo "usage: $0 [dotnet|client|all]" >&2; exit 64 ;;
esac
