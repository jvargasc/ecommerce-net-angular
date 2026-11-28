#!/usr/bin/env sh
# Biome format + lint on the staged client files. Blocks on errors; never rewrites files.
set -eu
. "$(dirname "$0")/lib.sh"
files=$(staged "^$FRONTEND_DIR/.*\.(ts|js|json)$")
[ -z "$files" ] && exit 0
echo "[fe-lint] biome check on staged client files"
cd "$FRONTEND_DIR"
# Files outside biome.json "includes" (package.json, angular.json, ...) are ignored.
# shellcheck disable=SC2046
npx --no-install biome check --no-errors-on-unmatched $(for f in $files; do rel "$FRONTEND_DIR" "$f"; done) \
  || { echo "[fe-lint] FAIL. Fix with: cd $FRONTEND_DIR && npx biome check --write <file>"; exit 1; }
