#!/usr/bin/env sh
# Deterministic pre-commit checks, called by client/.husky/pre-commit (installed by `npm ci` in client/).
# Staged files only; each check skips itself when nothing relevant is staged, and the first failure
# blocks the commit. Run it by hand from the repo root: sh scripts/precommit/pre-commit.sh
# Bypass once (CI still runs everything): git commit --no-verify
set -eu
H="$(dirname "$0")"

# Format + lint (Phase 2)
sh "$H/fe-lint.sh"
sh "$H/be-format.sh"

# Later phases add: type check / build, gitleaks, related tests, coverage, dependency scan.
