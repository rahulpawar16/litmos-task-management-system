# Setup Instructions

Run **nothing here until approved.** Each step states whether it needs approval (✋) and what it changes. Commands are PowerShell, run from the repository root unless stated.

## 0. Prerequisites already satisfied
Git, Node 26.14.0, npm 11.21.3, VS Code, SSMS 20, SQL Server 2022 Express (`.\SQLEXPRESS2022`), winget.

## 1. Install the .NET 10 SDK ✋ (installs a tool machine-wide, side-by-side)
Adds SDK 10.0.405 next to 9.0.302; nothing existing is upgraded or removed. Also supplies the missing ASP.NET Core 10 runtime.
```powershell
winget install --id Microsoft.DotNet.SDK.10 --exact
```
Verify (open a **new** terminal):
```powershell
dotnet --list-sdks
dotnet --list-runtimes | Select-String "AspNetCore.App 10"
```
Expected: an SDK `10.0.x` line and `Microsoft.AspNetCore.App 10.0.x`. At scaffolding a `global.json` pins `{"sdk":{"version":"10.0.405","rollForward":"latestFeature"}}` so this repo uses SDK 10 while other projects keep 9.

## 2. EF Core CLI as a repo-local tool ✋ (writes `dotnet-tools.json`; downloads one package)
Done in the scaffolding step, after step 1:
```powershell
dotnet new tool-manifest
dotnet tool install dotnet-ef --version 10.0.16
dotnet ef --version
```
No global install.

## 3. Allow database creation ✋✋ (system-wide SQL Server permission; needs a sysadmin)
The current Windows login can connect but cannot create databases. Choose **one**:

**Option A (recommended): grant `dbcreator`.** A SQL Server sysadmin (e.g., via SSMS connected as `sa`/an admin) runs, replacing the placeholder with your Windows login:
```sql
ALTER SERVER ROLE [dbcreator] ADD MEMBER [<DOMAIN_OR_MACHINE>\<your-windows-user>];
```
This lets you create/drop only databases you own (dev + test DBs); it does not touch other databases. Verify:
```powershell
sqlcmd -S ".\SQLEXPRESS2022" -E -C -Q "SELECT IS_SRVROLEMEMBER('dbcreator')"
```
Expected `1`.

**Option B: an admin pre-creates `TaskManagement_Dev` and assigns you as owner** (dev only; integration tests would still need rights to create `TaskManagement_Test_*`).

**Option C: SQL Server LocalDB** `(localdb)\MSSQLLocalDB` — no admin needed, but a different engine version (2019) than Express 2022.

No database is created until you approve the actual creation step in the scaffolding phase (`dotnet ef database update` / `--migrate`, then `--seed` for the single default project).

## 4. Backend configuration (created at scaffolding)
`src/backend/TaskManagement.Api/appsettings.json` (committed, non-secret)
```json
{
  "Jwt": { "Issuer": "TaskManagement", "Audience": "TaskManagement.Web", "AccessTokenMinutes": 60 },
  "DefaultProject": { "Name": "Default Project", "Description": "Default project for all tasks", "ProjectType": "Billable" },
  "Logging": { "LogLevel": { "Default": "Information", "Microsoft.AspNetCore": "Warning" } },
  "AllowedHosts": "*"
}
```
`appsettings.Development.json` (committed, **no secrets**)
```json
{
  "ConnectionStrings": { "Default": "Server=.\\SQLEXPRESS2022;Database=TaskManagement_Dev;Integrated Security=true;TrustServerCertificate=true;" },
  "Logging": { "LogLevel": { "Default": "Debug" } }
}
```
Secrets via user-secrets ✋ (stored outside the repo in your user profile; values are never printed or committed):
```powershell
dotnet user-secrets init --project src/backend/TaskManagement.Api
dotnet user-secrets set "Jwt:SigningKey" "<generated 48+ random chars>" --project src/backend/TaskManagement.Api
dotnet user-secrets set "Bootstrap:AdminEmail" "<admin email>" --project src/backend/TaskManagement.Api
dotnet user-secrets set "Bootstrap:AdminPassword" "<strong password>" --project src/backend/TaskManagement.Api
dotnet user-secrets set "Seed:DemoUserPassword" "<strong password>" --project src/backend/TaskManagement.Api
```
Generate the key locally, e.g. `[Convert]::ToBase64String((1..48 | % { Get-Random -Maximum 256 }))`. Do not paste secrets into chat. Non-dev environments use environment variables (`Jwt__SigningKey`, …).

## 5. Frontend configuration (created at scaffolding)
`src/frontend/.env.example` (committed, placeholders only)
```
BACKEND_BASE_URL=https://localhost:7080
SESSION_COOKIE_NAME=tm_session
```
`src/frontend/.env.local` (git-ignored; copy of the example with local values). **Never** put the JWT key or any secret in a `NEXT_PUBLIC_*` variable; the frontend needs none. `.env*` edits are blocked for Claude by settings — you create `.env.local` yourself (`Copy-Item .env.example .env.local`).

## 6. Frontend scaffolding commands (preview; run in the scaffolding phase ✋)
Manual, pinned, no generator that adds unrequested packages:
```powershell
cd src/frontend
npm init -y
npm install --save-exact next@16.5.1 react@19.3.1 react-dom@19.3.1
npm install --save-dev --save-exact typescript@5.9.3 @types/node @types/react @types/react-dom eslint@9.39.5 eslint-config-next@16.5.1 prettier@3.10.2 jest@30.5.2 jest-environment-jsdom@30.5.2 @types/jest @testing-library/react@16.3.3 @testing-library/jest-dom @testing-library/user-event@14.6.15
```
Playwright goes in `tests/e2e` later (✋ browser download).

## 7. Backend scaffolding commands (preview ✋)
```powershell
dotnet new sln -n TaskManagement
dotnet new webapi -n TaskManagement.Api -o src/backend/TaskManagement.Api --framework net10.0 --use-controllers
dotnet new classlib -n TaskManagement.Application -o src/backend/TaskManagement.Application --framework net10.0
dotnet new classlib -n TaskManagement.Domain -o src/backend/TaskManagement.Domain --framework net10.0
dotnet new classlib -n TaskManagement.Infrastructure -o src/backend/TaskManagement.Infrastructure --framework net10.0
dotnet new xunit -n TaskManagement.UnitTests -o tests/TaskManagement.UnitTests --framework net10.0
dotnet new xunit -n TaskManagement.IntegrationTests -o tests/TaskManagement.IntegrationTests --framework net10.0
```
Then project references per the layer rules, package references per Dependencies.md §1–2, and removal of template sample code. Template-added packages are reviewed against the allow-list.

## 8. Verification commands (after setup)
```powershell
git --version; node -v; npm -v
dotnet --list-sdks; dotnet ef --version
sqlcmd -S ".\SQLEXPRESS2022" -E -C -Q "SELECT SERVERPROPERTY('ProductVersion'), IS_SRVROLEMEMBER('dbcreator')"
dotnet build TaskManagement.sln
cd src/frontend; npm run lint; npm run typecheck; npm run build
```

## 9. Day-to-day commands
See `CLAUDE.md` §15. Typical ports: API `https://localhost:7080`, frontend `http://localhost:3000`.

## 10. Rollback / safety
- .NET 10 SDK: uninstall via Windows Settings or `winget uninstall Microsoft.DotNet.SDK.10`; SDK 9 is untouched.
- `dbcreator` grant: `ALTER SERVER ROLE [dbcreator] DROP MEMBER [<login>];`
- Databases are only created/dropped with your explicit approval; the dev DB is `TaskManagement_Dev`, tests use `TaskManagement_Test_<guid>`. Existing databases on the instance are never touched.
