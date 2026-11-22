#!/usr/bin/env bash
# Claude Code PostToolUse hook (Edit|Write), wired in .claude/settings.json.
# Reads the hook JSON from stdin, and compile-checks only the part of the repo that was edited:
#   *.cs / *.csproj / *.sln  -> bash scripts/build.sh dotnet
#   client/src/**/*.ts       -> bash scripts/build.sh client
# On failure exits 2 so the compiler errors are fed back to Claude. Anything else: exit 0, no-op.
# Prerequisites: bash, node (to parse the JSON), plus what scripts/build.sh needs.
set -uo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"

file="$(node -e '
  let s = "";
  process.stdin.on("data", d => (s += d)).on("end", () => {
    try { const t = JSON.parse(s).tool_input || {}; process.stdout.write(t.file_path || ""); } catch {}
  });
')"
file="${file//\\//}"

case "$file" in
  *.cs|*.csproj|*.sln)  target=dotnet ;;
  */client/src/*.ts)    target=client ;;
  *) exit 0 ;;
esac

if ! output="$(bash "$ROOT/scripts/build.sh" "$target" 2>&1)"; then
  {
    echo "Build check failed after editing $file (bash scripts/build.sh $target):"
    echo "$output" | tail -40
  } >&2
  exit 2
fi
exit 0
