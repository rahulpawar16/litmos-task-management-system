---
paths:
  - "tests/**"
  - "src/frontend/**/*.test.ts"
  - "src/frontend/**/*.test.tsx"
  - "docs/testing/**"
---

# Testing rules

Reference: `docs/requirements/Acceptance-Criteria.md`, `docs/architecture/System-Architecture.md` §6.

| Level | Tool | Rules |
|-------|------|-------|
| Backend unit | xUnit | Hand-written fakes for repository/abstraction interfaces; fixed `TimeProvider`; no mocking library, no EF in-memory provider, no DB |
| Backend integration | xUnit + `WebApplicationFactory<Program>` | Real SQL Server (Windows auth), database `TaskManagement_Test_<guid>` created per run, migrated + reference-seeded, dropped afterwards. Log in through `/api/auth/login`. Never target the dev database |
| Frontend component | Jest + React Testing Library | **Exactly two** component test files: `StatusBadge`, `TaskForm`. Query by role/label/text; no snapshot tests; no implementation details |
| E2E | Playwright (`tests/e2e`) | Journeys: login, create task, filter, status change, delete, dashboard, admin add-user, redirects, 401 handling. Test data created via API/seed, not shared mutable state |

## Standards
- Name tests `Method_Scenario_ExpectedResult`; Arrange/Act/Assert; one behaviour per test; deterministic (no sleeps, no real clocks/random without seeds).
- Every acceptance criterion (AC-xx) is covered by at least one test or a documented manual check; mention the AC id in the test name or a comment.
- Cover authorization on every endpoint: 401 (no token), 403 (wrong role/permission), 404 (missing/soft-deleted).
- Soft-deleted tasks must be proven absent from list, get-by-id, filters and summary.
- Hostile-input test for the raw SQL summary (parameterization) and for over-posting (`role`, `projectId`, `createdByUserId` ignored).
- Test data and credentials are synthetic; no real secrets; passwords come from test configuration.

## Running
- Run the **smallest relevant** test first (`dotnet test --filter`, `npm test -- <file>`); run the full suites before declaring a phase done. Do not add hooks that run full suites after small edits.
- Report real output (counts, failures). Never claim "passing" for something not run; state skipped checks.
- Record evidence in the Evidence Log of `Acceptance-Criteria.md` (command, result, date).
- Fix the cause of a failing test, never weaken/skip the test to get green. If production code is wrong, report the defect to the coordinator.
