# Development Seed Data (development only)

Production configuration never uses any of this. Run with `--seed --demo`, which is refused outside the Development environment.

## What is seeded

| Kind | Content |
|------|---------|
| Reference (all environments, `--seed`) | exactly 1 default project; first administrator **only if** `Bootstrap:AdminEmail` and `Bootstrap:AdminPassword` are supplied and no admin exists |
| Demo (`--seed --demo`) | 3 users on the reserved `.test` domain: `admin@taskmanagement.test` (Admin), `alice@taskmanagement.test`, `bob@taskmanagement.test` (User); 13 tasks, all on the default project: 12 active (all 4 statuses, all 4 priorities, 3 assignees) + 1 soft-deleted |

Idempotent: existing demo users are skipped (matched by email); tasks are inserted only when the `Tasks` table is empty.

## Passwords (no real credentials, nothing committed)

- Default: a random 20-character password per demo user is generated at seed time, hashed (`PasswordHasher<T>`), and the plaintext is written **once** to `src/backend/TaskManagement.Api/.local/dev-seed-credentials.txt` (git-ignored via `.local/`). It is never logged or printed. If you lose it, delete the demo users in your dev database or reset it with approval and re-seed.
- Alternative: set one shared demo password yourself (secret, not in files):

```powershell
dotnet user-secrets set "Seed:DemoUserPassword" "<your dev-only password>" --project src/backend/TaskManagement.Api
dotnet user-secrets set "Bootstrap:AdminEmail" "admin@example.test" --project src/backend/TaskManagement.Api
dotnet user-secrets set "Bootstrap:AdminPassword" "<your dev-only password>" --project src/backend/TaskManagement.Api
```

- Production: supply `Bootstrap__AdminEmail` / `Bootstrap__AdminPassword` through the host's secret store, run `--seed` (without `--demo`), then remove the variables.
