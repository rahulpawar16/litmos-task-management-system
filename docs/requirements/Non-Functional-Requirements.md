# Non-Functional Requirements

| ID | Category | Requirement | Verified by |
|----|----------|-------------|-------------|
| NFR-SEC-01 | Security | Passwords hashed (salted, adaptive; ASP.NET Core `PasswordHasher<T>`); min policy per PRD Q5. | Unit test: hash ≠ plaintext, verify works |
| NFR-SEC-02 | Security | JWT signed (HS256 min, key ≥32 bytes) with issuer, audience, expiry (default 60 min), clock skew ≤1 min. Key supplied via user-secrets / environment, **never committed**. | Config review; test with bad/expired token → 401 |
| NFR-SEC-03 | Security | All endpoints except register/login require auth; role policies enforced server-side. | Integration tests per endpoint (401/403) |
| NFR-SEC-04 | Security | Session cookie `HttpOnly`, `SameSite=Lax`, `Secure` outside local dev; JWT never exposed to client JS. | Manual/E2E cookie inspection |
| NFR-SEC-05 | Security | All SQL parameterized (including summary raw SQL); no string-built SQL. | Code review + test with injection-style input |
| NFR-SEC-06 | Security | Login generic error; basic brute-force mitigation (ASP.NET rate limiter on auth endpoints, built-in, no new package). | Integration test |
| NFR-SEC-07 | Security | Over-posting prevented: DTOs expose only allowed fields (no Role, CreatedBy, ProjectId from client). | Integration tests |
| NFR-SEC-08 | Security | CORS allow-list; HTTPS redirection; security headers on Next.js responses. | Config review |
| NFR-SEC-09 | Security | No secrets, real credentials, or connection strings with passwords in git. Windows auth means no DB password at all. | Repo scan before each commit |
| NFR-DATA-01 | Data | Schema only via EF Core code-first migrations; migrations reviewed by a human before applying. | Migration files in git |
| NFR-DATA-02 | Data | FKs with `Restrict`; unique index on `User.Email`; filtered unique index enforcing one default project; indexes on `Task(IsDeleted, Status)`, `Task(AssignedToUserId)`, `Task(ProjectId)`, `Task(Priority)`, `Task(CreatedDate)`. | Migration inspection |
| NFR-DATA-03 | Data | Enums stored as strings (readable, safe against reordering) with check constraints or validated conversion; all dates stored UTC (`datetime2`). | Schema inspection |
| NFR-DATA-04 | Data | Global EF query filter for `IsDeleted = false` on Task/Project; raw SQL applies the predicate explicitly. | Tests that soft-deleted rows never appear |
| NFR-PERF-01 | Performance | List/summary respond < 300 ms p95 on 10k tasks on a dev machine; list is paged; read queries use `AsNoTracking` and projection to DTOs. | Light load check with seeded volume |
| NFR-PERF-02 | Performance | Next.js: server components by default; no client JS for static pages beyond what forms/filters need. | Build output |
| NFR-SCAL-01 | Scalability | Stateless API (JWT) → horizontally scalable; no in-memory session state. | Design review |
| NFR-SCAL-02 | Scalability | `ProjectId` FK + `IDefaultProjectProvider` seam allows adding projects later without schema redesign. | ERD review |
| NFR-REL-01 | Reliability | Consistent error contract (ProblemDetails); health endpoint `/health` (built-in). | Integration test |
| NFR-OBS-01 | Observability | Structured logs with request id/correlation, user id (not PII beyond id), status codes, durations; log levels configurable. | Log sample |
| NFR-MAINT-01 | Maintainability | Layered architecture with dependencies pointing inward; DI throughout; async/await end-to-end with `CancellationToken`. | Review + build |
| NFR-MAINT-02 | Maintainability | Nullable reference types enabled, warnings as errors in CI build; TypeScript `strict`; ESLint default Next config. | Build output |
| NFR-MAINT-03 | Maintainability | No unapproved dependencies; every added package listed with justification in an ADR. | Package list diff |
| NFR-TEST-01 | Testing | xUnit unit tests for services/validators/hash/enum validation. | `dotnet test` output |
| NFR-TEST-02 | Testing | Integration tests (WebApplicationFactory + real SQL Server test database, isolated per run) covering auth, task CRUD, filters/sort, soft delete, summary SQL, authorization. | `dotnet test` output |
| NFR-TEST-03 | Testing | Jest unit tests for **exactly 2** components. | `npm test` output |
| NFR-TEST-04 | Testing | E2E (Playwright) for core journeys: login, create task, filter, status change, delete, dashboard, add user (admin). | E2E run output |
| NFR-TEST-05 | Testing | Tests are deterministic, runnable with one documented command each, and never touch the dev database. | Docs + CI run |
| NFR-USE-01 | Usability | Responsive 320 px → desktop; labelled inputs; visible focus; colour not the only status/priority indicator (WCAG 2.1 AA target). | Manual + checklist |
| NFR-ENV-01 | Environment | Local SQL Server using Windows auth (`Integrated Security=true; TrustServerCertificate=true` for local only), connection string in config; CI/other hosts override via environment. | Documented setup |
| NFR-ENV-02 | Environment | Repeatable commands (restore, build, migrate, seed, test, run) documented once in `CLAUDE.md`/README. | Fresh-clone walkthrough |
| NFR-PROC-01 | Process | No claim of "done/passing" without the command having been run and its result reported; failures reported as failures. | Evidence recorded in Acceptance-Criteria sign-off |
| NFR-PROC-02 | Process | Small, reviewable commits; no commits/pushes without approval; no force-push. | Git history |
