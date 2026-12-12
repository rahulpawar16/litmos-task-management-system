---
name: project-code-review
description: Review pending changes in this repository against the approved architecture, ADRs, API contract, security and testing rules, and report findings by severity. Use before committing or when asked to review a diff, branch or set of files. Read-only; does not edit code.
allowed-tools: Read, Grep, Glob, Bash(git status:*), Bash(git diff:*), Bash(git log:*)
---

# Project code review

## Steps
1. Scope: `git status` and `git diff` (or the paths given). Read only changed files plus the docs they touch.
2. Check, in order:
   1. **Hard rules** (`CLAUDE.md` §5): no Vite/React Router/Dapper/MongoDB, no project management, default project automatic, no secrets, no unapproved dependency, backend authorization intact.
   2. **Architecture**: layer direction, no EF outside Infrastructure, thin controllers, frontend has no business rules, all fetch via `apiClient`.
   3. **Contract**: endpoints/DTOs/status codes match `API-Contracts.md`; `types/api.ts` parity.
   4. **Security**: JWT/cookie handling, CSRF on writes, over-posting, parameterized SQL, log hygiene.
   5. **Database**: configs match `Database-Schema.md`; migration reviewed, not applied; soft-delete predicates.
   6. **Tests**: AC coverage, 401/403/404, no weakened tests, evidence actually run.
   7. **Simplicity**: dead code, speculative abstraction, duplication, scope creep.
3. Report findings: **Blocker / Should-fix / Nit**, each with `file:line`, the rule or ADR violated, and a concrete fix. Say explicitly what you did *not* verify (e.g., tests not run).
4. Verdict: approve / changes needed. Do not claim tests pass unless you saw their output.
