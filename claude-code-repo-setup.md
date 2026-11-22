# Task: Set up this repo so Claude Code can build and verify it

You are working in my local repository, on a branch I created for this change. Stay on the current branch. Don't create or switch branches, don't push, and don't merge.

Goal: add the files and structure below so that you (and future Claude Code sessions) can build, run, test and verify this project reliably. Base everything on what is actually in this repo. Don't use generic placeholders when the real value can be found in the code.

## Ground rules

- **Look at the code before writing anything.** Read the solution/project files, package manifests, existing README, existing tests, CI files, Docker files and folder layout. Work out the real build, run and test commands.
- **Keep what's already there.** If a file already exists, improve it in place instead of overwriting it. Keep information that is still correct.
- **Follow the repo's existing conventions.** Don't move, rename or restructure existing source code. Any feature-folder advice applies to new code only (see step 6).
- **No secrets.** Never write real credentials, connection strings with passwords, API keys or tokens into any file. Use placeholders in `.env.example` only. Make sure `.env` and `.claude/settings.local.json` are in `.gitignore`.
- **Ask me before** deleting files, changing application code beyond what a step requires, or adding new package dependencies.
- If a step doesn't apply to this repo (for example, there's no API, so there are no HTTP integration tests), skip it and tell me why in the final report.

## Steps

### 1. `CLAUDE.md` (repo root)
Keep it short: aim for under ~60 lines. Include only:
- A one-paragraph overview of the project and its tech stack.
- The exact commands to build, run, test, lint and format, as verified in this repo.
- Constraints and decisions that can't be worked out from the code (for example, "don't edit generated migrations by hand" or "all endpoints require auth"). Ask me if you're unsure about any.
- Pointers to `.claude/rules/` and `.claude/skills/` instead of copying their contents.

Don't put long, task-specific procedures here; those go in skills (step 5). If the `/doctor` command offers a prompt or instructions audit in this Claude Code version, suggest that I run it after you finish.

### 2. `README.md`
Make sure a new developer can go from a fresh clone to running tests by following it. Cover:
- Prerequisites, with versions (SDKs, Node, database, Docker, and so on).
- Environment setup, including copying `.env.example` to `.env` (create `.env.example` with variable names and placeholder values).
- Local dependencies (for example, `docker compose up` for the database) and how to apply migrations or load seed data.
- How to build, run and test.

Then check it: follow the README's steps yourself as far as you can without real secrets, and fix anything missing or wrong.

### 3. `.claude/settings.json` (committed, shared with the team)
- Add `permissions` that allow the project's routine build and test commands, so they don't need approval every time. Don't allow destructive commands.
- Add a **hook** that enforces checks, because a sentence in CLAUDE.md doesn't enforce a passing build. For example, a `PostToolUse` hook on `Edit|Write` that runs a fast format or build check, or a `Stop` hook that runs the build. Keep it fast, and make it call a script in `scripts/` instead of inlining long commands.
- Personal overrides go in `.claude/settings.local.json`, which must not be committed. Add it to `.gitignore`.

### 4. `.claude/rules/`
Create focused rule files for specific parts of the app. Start with:
- `testing.md`: test conventions (framework, naming, arrange/act/assert style, where unit tests and integration tests go, how to run a single test). Add `paths` frontmatter so it only applies to test files, for example:
  ```markdown
  ---
  paths:
    - "tests/**"
  ---
  ```
  Adjust the glob to where tests actually live.
- `api-design.md` (if there is an API): conventions for endpoints, DTOs, validation, error responses and status codes, taken from the existing code. Scope it with `paths` to the API source folder.

Remember that a rule file without `paths` loads at startup for every session, so only leave out `paths` for rules that truly apply everywhere.

### 5. `.claude/skills/verify/SKILL.md`
Create a reusable verification skill, with frontmatter containing `name: verify` and a clear `description` (for example, "Run the project's full verification: build, tests and lint. Use before saying a task is done."). In the body, list:
- The exact commands to run, in order (restore → build → lint/format check → unit tests → integration tests).
- What counts as a pass for each one (exit code 0, zero failing tests, no warnings treated as errors, and so on).
- Instructions to report the commands run, the results, and anything skipped and why.

Then run `/verify` (or follow the skill) to check that it works end to end.

### 6. Feature-based folders (new code only)
Don't restructure existing code. If the project already groups code by feature (endpoints, DTOs and logic together), write down that convention in `CLAUDE.md` or `api-design.md`. If it doesn't, write down the existing convention instead. Either way, note the naming pattern to use for new code. Names should describe the work, for example `CreateItemEndpoint.cs`, not `Endpoint.cs`.

### 7. `tests/`
- Make sure there are runnable tests with clear pass/fail results, and that one command runs them all.
- If this is an API and there are no integration tests, propose (but don't add without asking me) an integration test project that tests behavior through HTTP and the database, for example `WebApplicationFactory` for ASP.NET Core with a test database or container.
- Add a rule (in `testing.md`): when fixing a bug, add a regression test.

### 8. `scripts/` and CI
- Add `scripts/test.sh` (and `scripts/test.ps1` if the team uses Windows). It should run the full build and tests with one command, document its prerequisites at the top, and keep failing exit codes (`set -euo pipefail` in bash). Add a `scripts/build.sh` if useful for the hook.
- Add or update `.github/workflows/ci.yml` so CI runs **the same script** as local development, on pull requests and pushes to the main branch.
- Tell me which CI checks I should make required in the branch protection settings (I'll do that myself on GitHub).

## Mistakes to avoid
- Keeping instructions after the code changes and makes them outdated. Every command you write must actually work right now.
- Putting long, task-specific procedures in CLAUDE.md.
- Saying "done" without showing what was verified.

## When finished
1. Run the verify skill and show me the actual output summary.
2. Give me a short report:
   - files created or changed, with one line each on why
   - commands you ran and their results
   - anything skipped or needing my decision
   - anything I should do manually (for example, branch protection or running `/doctor`)
3. Don't commit. Leave the changes uncommitted so I can review the diff first, unless I tell you otherwise.
