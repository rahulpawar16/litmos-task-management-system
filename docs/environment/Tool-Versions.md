# Tool Versions

Inspected **2026-12-12** by read-only commands (no installs, no changes, no databases created). Host: Windows 11 Pro 10.0.26100.

## 1. Installed vs. Required

| Tool | Found | Required / recommended | Status |
|------|-------|------------------------|--------|
| Git | 2.37.0.windows.1 | any recent | ✅ OK (old but sufficient; upgrade optional) |
| Node.js | v26.14.0 | ≥ 20.9 (Next.js engine); current LTS line | ✅ OK (see note N1) |
| npm | 11.21.3 | ≥ 10 | ✅ OK |
| .NET SDK | **9.0.302 only** | **10.0.x (LTS)** | ❌ **Missing .NET 10 SDK** |
| .NET runtimes | NETCore.App 5.0.17, 6.0.36, 8.0.14/18/34, 9.0.7/9.0.23, **10.0.15**; WindowsDesktop to 10.0.15 | NETCore.App 10 + **AspNetCore.App 10** | ⚠️ ASP.NET Core **10 runtime missing** (only 6.0.36, 8.0.18, 9.0.7, 9.0.23 present); the 10 SDK install provides it |
| `dotnet-ef` (EF Core CLI) | **not installed** (no global or local tool) | `dotnet-ef` 10.0.16 (local tool) | ❌ Missing |
| SQL Server | **SQL Server 2022 Express 16.0.1220.3**, named instance `.\SQLEXPRESS`, service running | any supported SQL Server | ✅ Running — see N2 |
| SQL default instance (`localhost`) | not present (connection failed) | — | ℹ️ Use the named instance |
| SQL Server auth mode | Windows + SQL (IsIntegratedSecurityOnly = 0); Windows login works | Windows auth | ✅ OK |
| **Permission to create a database** | **No**: login is not `sysadmin`, not `dbcreator`, no `CREATE ANY DATABASE` | needed for dev DB + integration tests | ❌ **Blocker** (see N3) |
| `sqlcmd` | present (ODBC 17 tools; also SqlLocalDB 150 tools) | optional | ✅ |
| SQL Server LocalDB | `SqlLocalDB.exe` (SQL 2019, v150) present | fallback only | ℹ️ |
| SSMS | SQL Server Management Studio 20 | any | ✅ |
| VS Code | 1.150.0 | any | ✅ |
| Visual Studio | Community 2022 **17.14.36301.6** | VS 2026 needed to build .NET 10 in the IDE | ⚠️ see N4 |
| Claude Code Desktop | running (this session) | — | ✅ |
| winget | v1.30.320 | for approved installs | ✅ available |
| Global npm packages | `eslint@10.16.0` only | none needed | ℹ️ see N5 |
| Disk space | checked drive C (see Setup) | ≥ 5 GB free | ✅ |

## 2. Compatibility Notes

- **N1 Node 26.14.0** — Next.js 16.5.1 declares `node >= 20.9.0`, so it is allowed. Node 26 is new; if any dependency misbehaves, the fallback is the previous LTS (Node 24) via a side-by-side install — **do not downgrade without approval**. Playwright 1.66 and Jest 30 support current Node.
- **N2 SQL Express instance** — the architecture docs say "default/localhost instance"; the real server is **`.\SQLEXPRESS`**. Connection string: `Server=.\SQLEXPRESS;Database=TaskManagement_Dev;Integrated Security=true;TrustServerCertificate=true;`. (Docs to be updated with this value at scaffolding; not a design change.) Other databases already exist on the instance (BluePrism_Dev, ScapeIQ, ScapeIQMVP, sparkCheck, SparkCheck_Dev): this project never touches them; ours use the `TaskManagement_` prefix only.
- **N3 No CREATE DATABASE permission** — the Windows login can connect but cannot create `TaskManagement_Dev` or the per-run `TaskManagement_Test_<guid>` databases. It needs the `dbcreator` server role (or an admin creating the dev DB for you). This is a system-wide SQL Server permission change, so it needs **your approval and a sysadmin to perform it**. Command is in Setup-Instructions.md §3. Fallback: LocalDB `(localdb)\MSSQLLocalDB` (no admin needed, SQL 2019 engine, differs from your Express 2022).
- **N4 Visual Studio 2022 17.14** supports up to .NET 9; it cannot build/debug `net10.0` projects. Use the CLI + VS Code (or install VS 2026 later). SSMS 20 supports SQL Server 2022.
- **N5 Global ESLint 10.16.0** — not used by this project. The project pins its own ESLint **9.x** because `eslint-plugin-react` (via `eslint-config-next`) supports ESLint ≤ 9. No global change is required or proposed.
- **N6 TypeScript 7.0.2 is `latest` on npm**, but `eslint-config-next@16.5.1` peers `typescript <6.1.0`. Pin **TypeScript 5.9.3**.
- **N7 .NET 11 packages are the newest stable on NuGet (11.0.1).** They must **not** be used with `net10.0`. Pin every Microsoft package to the **10.0.x** line (10.0.16).
- **N8 Git 2.37.0** works; Windows CRLF warnings on commit are harmless (a `.gitattributes` with `* text=auto` can be added at scaffolding).
- **N9 Hooks** (`.claude/hooks/*.js`) need Node on PATH — satisfied.

## 3. Recommended Pinned Versions (to be confirmed at install time)

| Component | Version | Why |
|-----------|---------|-----|
| .NET SDK | **10.0.405** (winget `Microsoft.DotNet.SDK.10`) | LTS target; installs side-by-side with 9.0.302, no existing tool changed |
| Target framework | `net10.0` | approved |
| EF Core packages | **10.0.16** | must match target framework |
| `dotnet-ef` | **10.0.16** (local tool via `dotnet-tools.json`) | match EF; no global install |
| Next.js | **16.5.1** | latest stable; Node ≥ 20.9 |
| React / React DOM | **19.3.1** | within Next.js peer range (`^19`) |
| TypeScript | **5.9.3** | satisfies `eslint-config-next` (<6.1) |
| ESLint | **9.39.5** | plugin compatibility (N5) |
| eslint-config-next | **16.5.1** | matches Next.js |
| Prettier | **3.10.2** | formatter (new dev dependency, needs approval) |
| Jest + jsdom env | **30.5.2** | current |
| @testing-library/react / jest-dom / user-event | 16.3.3 / latest / 14.6.15 | component tests |
| @playwright/test | **1.66.0** | E2E |
| SQL Server | existing Express 2022 | no change |

Versions come from npm / NuGet metadata queried today; re-verify at install (`npm view`, `dotnet package search`) because registries change.
