# ITSM — Release Build and Test Validation Report (Step 2)

| Field | Value |
| --- | --- |
| **What** | Isolated Release rebuild and ITSM console-test execution against the Step 1 remediation commit |
| **Why** | Prove whether `2a28191` (dangling project-ref removal) clean-compiles and what existing ITSM automated tests report |
| **When** | 2026-12-09 |
| Document type | Build/test **evidence** for FreeBuff review — **not** UAT acceptance, **not** Go-Live approval, **not** a package certificate |
| Authorization | Owner Step 2 — build and test validation only |
| Mode | Remediation worktree only; no source/project edits; no commit/push; no publish; no SQL against app databases |

**Explicit statement:** This document records build and automated-test evidence only. It does **not** authorize UAT closure, Live packaging, deployment, or Go-Live.

---

## 1. Commit SHA and branch

| Item | Value | Status |
| --- | --- | --- |
| Repository | `D:\PersonalRnD\AminrupWorks\Anmol_Digitization_itsm_project_remediation` | **PASS** |
| Branch | `release/itsm-project-remediation` | **PASS** |
| Required HEAD | `2a28191201ed64a94adf14d9b6c3419406be9c66` | **PASS** (exact match before and after) |
| Parent | `6d764b7c6bfa0bd9f9a9c58c9be295080cc2601f` (Gate 1) | — |
| Subject | `fix(itsm): remove dangling release project references` | — |
| Working tree at preflight | Clean | **PASS** |
| Primary checkout | `D:\PersonalRnD\AminrupWorks\Anmol_Digitization` @ `de8de545…` / `cursor/itsm-phase1b-controlled-uat-consolidated` | Untouched (**PASS**) |

---

## 2. Preflight results

| Check | Result |
| --- | --- |
| Path / branch / HEAD / clean tree | **PASS** |
| Primary unchanged (porcelain before/after identical) | **PASS** |
| Solution | `AnmolDristi.sln` → `AnmolDristi\AnmolDristi.csproj` (.NET Framework **v4.8**) |
| ITSM test projects discovered | 10 under `tests/ITSM.*` (console `OutputType=Exe`, v4.8) |
| Extra | `tools\Ef6SnapshotRefresh\Ef6SnapshotRefresh.csproj` (not executed) |

**Preflight overall:** **PASS**

---

## 3. Toolchain versions

| Tool | Observed |
| --- | --- |
| MSBuild (attempt 1) | VS Build Tools 2026 / `18.11.1.51303` at `...\Visual Studio\18\BuildTools\MSBuild\Current\Bin\MSBuild.exe` |
| MSBuild (successful app build) | **14.0.25420.1** at `C:\Program Files (x86)\MSBuild\14.0\Bin\MSBuild.exe` (same tool used in prior Phase E evidence) |
| WebApplication.targets | Present under `...\MSBuild\Microsoft\VisualStudio\v14.0\WebApplications\` |
| .NET Framework targeting pack v4.8 | **Present** (`...\Reference Assemblies\Microsoft\Framework\.NETFramework\v4.8`) |
| NuGet | `nuget.exe` **8.0.1.101** (downloaded to validation root for packages.config restore; not committed) |
| dotnet SDK | `11.0.100` (present; not used for packages.config restore) |
| VS products (vswhere) | Visual Studio Build Tools 2026 `18.11.12328.437`; SSMS 22 |

Toolchain capture: `D:\PersonalRnD\AminrupWorks\_itsm_step2_validation_20261209\toolchain.txt`

**Note:** MSBuild 18 **cannot** import `Microsoft.WebApplication.targets` for this web project (MSB4226). That is a **host toolchain gap**, not a project-file defect introduced by Step 1. Successful Release rebuild used MSBuild 14 (authorized: no project edits).

---

## 4. NuGet restore results

| Item | Value |
| --- | --- |
| Command | `nuget.exe restore AnmolDristi\packages.config -PackagesDirectory packages -NonInteractive` |
| Result | `All packages listed in packages.config are already installed.` |
| Exit | **0** |
| packages.config entries vs folders | 36 / 0 missing |
| Version changes | None |
| Log | `D:\PersonalRnD\AminrupWorks\_itsm_step2_validation_20261209\logs\nuget-restore.log` |

**NuGet restore:** **PASS**

---

## 5. Clean Release build results

### 5.1 Attempt A — MSBuild 18 (FAIL)

| Item | Value |
| --- | --- |
| Command | MSBuild 18 + `AnmolDristi.sln` `/t:Rebuild` `/p:Configuration=Release` `/p:Platform="Any CPU"` + dedicated `OutputPath` / `BaseIntermediateOutputPath` under validation `build-out` |
| Exit | **1** |
| Error | **MSB4226** — `Microsoft.WebApplication.targets` not found under VS 18 BuildTools |
| Log | `...\logs\msbuild-release-rebuild.log` |
| Verdict | **FAIL** (toolchain) |

### 5.2 Attempt B — MSBuild 14 (PASS)

| Item | Value |
| --- | --- |
| Command | `"C:\Program Files (x86)\MSBuild\14.0\Bin\MSBuild.exe" AnmolDristi.sln /t:Rebuild /p:Configuration=Release /p:Platform="Any CPU" /p:OutputPath=...\build-out\Release\bin\ /p:BaseIntermediateOutputPath=...\build-out\Release\obj\ /p:IntermediateOutputPath=...\build-out\Release\obj\ /fl /flp:LogFile=...\logs\msbuild14-release-rebuild.log;Verbosity=normal` |
| Target framework | v4.8 |
| Clean | Worktree `AnmolDristi\bin` and `obj` removed before rebuild; no stale DLL used as proof |
| Exit | **0** |
| Errors | **0** |
| Warnings | **33** (MSB3305 zkemkeeper COM marshal; unused locals/fields; CS1998) — pre-existing host noise, not Step 1 specific |
| Output DLL | `D:\PersonalRnD\AminrupWorks\_itsm_step2_validation_20261209\build-out\Release\bin\AnmolDristi.dll` |
| Size | 3640320 bytes |
| SHA256 | `BF17EA1B8E3F6600422F206406D6CA74A6A9EA56EC69D762775622B3B37BFAF8` |
| Log | `...\logs\msbuild14-release-rebuild.log` |

**Release build (with MSBuild 14):** **PASS**  
**Release build (with MSBuild 18 BuildTools alone):** **FAIL** / environment **BLOCKED** unless Web Application targets are installed.

---

## 6. Test execution results

Framework: custom console executables (.NET Framework 4.8), not VSTest/NUnit.  
Build tool for tests: MSBuild 14.  
Counts below are from executed runs and log `PASS`/`FAIL` lines (except where noted).

### 6.1 Priority — Notification (`ItsmNotificationTests`)

| Item | Value |
| --- | --- |
| Project | `tests/ITSM.NotificationTests/ItsmNotificationTests.csproj` |
| Build | Release / AnyCPU — exit **0** |
| Run command | `tests\ITSM.NotificationTests\bin\Release\ItsmNotificationTests.exe` |
| Process exit | **1** |
| Counts | **202 passed, 25 failed, 0 blocked** |
| Remediation contract checks | **PASS** `R-3` (no Development.pubxml), **PASS** `R-6` (no Web.Development.config), **PASS** `R-7` (no ClaimAuditorRouting Compile) |
| Failure class | All 25 failures are LocalDB notification **scenario** cases throwing `SqlException: Invalid object name 'dbo.UserRole'` (fixture schema), not project-registration assertions |
| Log | `...\test-logs\run-ItsmNotificationTests.log` |

**Notification suite overall:** **FAIL** (executed; failures observed).  
**Notification configuration/registration subset relevant to Step 1:** **PASS** (R-3/R-6/R-7 observed).

### 6.2 Gate 1 / ITSM regression console tests

| Project | Build | Run exit | PASS lines | FAIL lines | Suite message / note | Status |
| --- | --- | --- | --- | --- | --- | --- |
| AuthorizationIntegration | 0 | 0 | 55 | 0 | All authorization integration tests passed | **PASS** |
| SupportGroup | 0 | 0 | 167 | 0 | All Phase E support-group tests passed | **PASS** |
| EfInitializer | 0 | 0 | (no `PASS` prefix) | 0 | All ITSM EF initializer tests passed | **PASS** |
| Reopen | 0 | 0 | 50 | 0 | All reopen tests passed | **PASS** |
| ApprovalRules | 0 | 0 | 23 | 0 | All approval-rule tests passed | **PASS** |
| InvalidRequest | 0 | 0 | 302 | 0 | All invalid-request tests passed | **PASS** |
| Sla | 0 | 0 | 172 | 0 | All R7 SLA / WHO-1 tests passed | **PASS** |
| SlaMonitorIntegration | 0 | 0 | 41 | 0 | All SLA monitor integration tests passed | **PASS** |
| Attachment | Release **FAIL** (no Release\|AnyCPU OutputPath in csproj); **Debug** rebuild exit 0; run exit 0 | 114 | 0 | All attachment tests passed (Debug build) | **PASS** (run) / **CONDITIONAL** (no Release config in project) |
| Notification | 0 | 1 | 202 | 25 | See §6.1 | **FAIL** |

**Attachment note:** Project only defines `Debug|AnyCPU` property group. Release build without project edits is **not possible**. Debug execution was used; result recorded honestly.

### 6.3 Aggregate (executed)

| Metric | Value |
| --- | --- |
| Test projects attempted | 10 |
| Built and executed | 10 (Attachment via Debug) |
| Suites with run exit 0 | 9 |
| Suites with run exit ≠ 0 | 1 (Notification) |
| Sum of `PASS` lines (excl. EfInitializer prose-only) | 202+55+167+50+23+302+172+41+114 = **1126** (+ EfInitializer all-passed without per-case `PASS` lines) |
| Sum of `FAIL` lines | **25** (all Notification LocalDB scenarios) |

---

## 7. Build and test log locations

Root (outside tracked source tree):  
`D:\PersonalRnD\AminrupWorks\_itsm_step2_validation_20261209\`

| Artifact | Path |
| --- | --- |
| Toolchain | `toolchain.txt` |
| NuGet restore | `logs\nuget-restore.log` |
| MSBuild 18 fail | `logs\msbuild-release-rebuild.log` |
| MSBuild 14 Release success | `logs\msbuild14-release-rebuild.log` |
| Release DLL | `build-out\Release\bin\AnmolDristi.dll` |
| Test build logs | `logs\testbuild-*.log` |
| Test run logs | `test-logs\run-*.log` |
| CSV summary | `test-summary.csv` |
| nuget.exe (tool only) | `nuget.exe` |

This report path (in worktree, untracked until separately authorized):  
`docs/06-implementation/ITSM_RELEASE_BUILD_VALIDATION_REPORT.md`

---

## 8. Warnings, failures, and unresolved blockers

| ID | Item | Status |
| --- | --- | --- |
| W-1 | 33 Release compile warnings (zkemkeeper / unused vars) | Recorded — not treated as build failure |
| F-1 | MSBuild 18 BuildTools missing WebApplication targets | **FAIL** for that toolchain; workaround MSBuild 14 |
| F-2 | Notification scenario tests: missing `dbo.UserRole` on LocalDB fixture | **FAIL** (25) — environment/schema; **not** Step 1 csproj regression (R-3/R-6/R-7 passed) |
| B-1 | Attachment project has no Release configuration | **CONDITIONAL** — Debug run **PASS**; Release build of that test project **BLOCKED** without project edit (not authorized) |
| B-2 | Live/UAT publish, packaging, DB apply | **Not in scope** |
| — | Source/project correction needed for Step 1 dangling refs | **No** — Step 1 already committed; clean Compile **PASS** on MSBuild 14 |

**Do not self-certify F-2 or F-1 as closed.** FreeBuff should review whether Notification LocalDB fixture gap is acceptable residual risk for release gating.

---

## 9. Final working-tree status

| Tree | Status |
| --- | --- |
| Remediation worktree HEAD | `2a28191201ed64a94adf14d9b6c3419406be9c66` |
| Remediation `git status --short` after validation | Clean of tracked changes; this report file is **new untracked** when present; `bin`/`obj` under ignore rules |
| Primary checkout | Unchanged — still `de8de545…`, dirty inventory preserved, dangling csproj refs still present there by design |

No additional commit was created.

---

## 10. FreeBuff review readiness

Please review independently:

1. Acceptability of **MSBuild 14** (vs Build Tools 2026) as the authorized Release compiler for this web project.
2. Whether Notification **202/25** with R-3/R-6/R-7 **PASS** but LocalDB `dbo.UserRole` scenario **FAIL** blocks packaging authorization.
3. Attachment tests runnable only in **Debug** configuration without a project edit.
4. SHA256 of the dedicated-output Release DLL above as the build artifact fingerprint for this SHA.

This agent does **not** certify Go-Live or close unresolved items.

---

*End of Step 2 validation report. Stopped — no publish/package.*
