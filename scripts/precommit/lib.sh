# Helpers for the pre-commit checks. Source it from a check script: . "$(dirname "$0")/lib.sh"
. "$(dirname "$0")/config.sh"

# Staged files (added/copied/modified/renamed; deletions skipped), optionally filtered by an ERE.
staged() { git diff --cached --name-only --diff-filter=ACMR | grep -E "${1:-.}" || true; }

# Strip a leading folder: rel client "client/src/a.ts" -> "src/a.ts"
rel() { echo "$2" | sed "s#^$1/##"; }
