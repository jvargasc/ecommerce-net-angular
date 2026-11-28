#!/usr/bin/env sh
# dotnet format (whitespace, code style, analyzers) on the staged .cs files. Blocks; never rewrites files.
set -eu
. "$(dirname "$0")/lib.sh"
files=$(staged "$BACKEND_RE.*\.cs$")
[ -z "$files" ] && exit 0
echo "[be-format] dotnet format --verify-no-changes on staged .cs files"
# shellcheck disable=SC2086
dotnet format "$BACKEND_SLN" --verify-no-changes --include $files \
  || { echo "[be-format] FAIL. Fix with: dotnet format $BACKEND_SLN --include <file>"; exit 1; }
