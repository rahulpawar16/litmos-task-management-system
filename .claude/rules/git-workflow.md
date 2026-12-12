# Git workflow rules

- Work on `feature/<short-name>` or `fix/<short-name>` branches; `main` only receives reviewed work. The repository may be used by several agents: touch only files you own for the task.
- **Commit only when the user asks.** Stage explicit paths (`git add <paths>`), never `git add -A` blindly; check `git status` and `git diff --staged` first.
- Commit messages: imperative subject ≤72 chars, blank line, body explaining *why*; end with the attribution line given by the environment.
- One logical change per commit: docs, migration, feature and tests may be separate commits; a migration is committed with its model change.
- **Never**: push, force-push, rebase/amend published commits, reset --hard, clean -fd, delete branches, or merge PRs without explicit user approval (`git push` and destructive commands require approval; force-push is denied).
- Never commit: secrets, `.env*`, `secrets.json`, keys, `bin/`, `obj/`, `node_modules/`, `.next/`, test output, `.claude/settings.local.json`.
- Before committing code: run build + relevant tests and include honest results in your report; before committing docs: check links and that no duplicated/contradictory instructions were introduced.
- Pull requests (when requested) describe: what, why, how verified (commands + results), risks, and approvals needed (migrations, dependencies).
- Line endings: let git normalise; do not reformat unrelated files.
