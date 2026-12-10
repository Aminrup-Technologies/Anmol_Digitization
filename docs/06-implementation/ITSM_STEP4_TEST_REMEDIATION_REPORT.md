# ITSM Step 4 — Targeted Test Infrastructure Remediation Report

| Field | Value |
| --- | --- |
| **What** | LocalDB RBAC fixture for Notification tests; `Release\|AnyCPU` for Attachment tests; evidence hygiene for `AnmolDristi.dll.config` |
| **Why** | Step 2 left Notification scenarios failing on missing `dbo.UserRole` / related RBAC objects, and Attachment Release builds blocked by missing project configuration |
| **When** | 2026-12-09 |
| Authorization | Owner Step 4 — test infrastructure only |
| Mode | Isolated remediation worktree; **no** production source changes; **no** commit/push/publish; LocalDB test DBs only |

**Not** UAT acceptance or Go-Live approval.

---

## 1. Repository identity

| Item | Value |
| --- | --- |
| Worktree | `D:\PersonalRnD\AminrupWorks\Anmol_Digitization_itsm_project_remediation` |
| Branch | `release/itsm-project-remediation` |
| Starting HEAD | `2a28191201ed64a94adf14d9b6c3419406be9c66` |
| Ending HEAD | `2a28191201ed64a94adf14d9b6c3419406be9c66` (unchanged — **no commit**) |
| Primary checkout | `D:\PersonalRnD\AminrupWorks\Anmol_Digitization` @ `de8de545…` / `cursor/itsm-phase1b-controlled-uat-consolidated` — **untouched** |

---

## 2. Exact changed files

| Path | Change |
| --- | --- |
| `tests/ITSM.NotificationTests/NotificationDb.cs` | LocalDB schema + seed: `MST_UserMaster.Id`, `dbo.Role`, `dbo.UserRole`; seed `ITSM_Agent` for mapped/other agents |
| `tests/ITSM.AttachmentTests/ItsmAttachmentTests.csproj` | Added `Release\|AnyCPU` property group (Debug preserved) |
| `docs/06-implementation/ITSM_STEP4_TEST_REMEDIATION_REPORT.md` | This report (untracked) |

**Diffstat:** 2 source/project files, +28 / −2 lines.  
**Production `AnmolDristi/`:** no diffs.

---

## 3. Root causes and corrections

### A. Notification LocalDB fixture

| Item | Detail |
| --- | --- |
| Symptom (Step 2) | 25 scenario failures: `SqlException: Invalid object name 'dbo.UserRole'` |
| Root cause | Gate 1 `ItsmAgentRoleLookup` joins `dbo.Role` / `dbo.UserRole` / `MST_UserMaster.Id`. Those objects are **not** in the EF `ItsmDbContext` model. `AuthDb.CreateSchema` (Authorization tests, lines 147–155 + seed) already provisions them; `NotificationDb` did not. Create/assign paths therefore hit missing tables when projecting agent eligibility via production `ProjectIndividuals` / `ItsmAgentRoleLookup`. |
| Correction | Reuse AuthDb Decision A pattern in `NotificationDb.CreateSchema`; seed `Role` (`ITSM_Agent`, `ITSMAdmin`) and `UserRole` for `NT_AGT` / `NT_AG2` after user insert. |
| Preserved | Real `ItsmAgentRoleLookup` SQL; no bypass of eligibility; assertions unchanged; production code unchanged. |

### B. Attachment Release configuration

| Item | Detail |
| --- | --- |
| Symptom | Release build: `OutputPath` not set for `Release\|AnyCPU` |
| Root cause | csproj only defined `Debug\|AnyCPU` |
| Correction | Add `Release\|AnyCPU` block matching other ITSM console tests (`pdbonly`, `Optimize`, `bin\Release\`, `TRACE`) |

### C. Evidence hygiene — `AnmolDristi.dll.config`

| Item | Detail |
| --- | --- |
| Observation | After MSBuild 14 Release to dedicated output, `build-out\Release\bin\AnmolDristi.dll.config` exists and is **byte-identical** to worktree `AnmolDristi\Web.config` (SHA256 match recorded without printing contents) |
| Action | **Excluded** from shared evidence/release packaging. Contents **not** logged. Note file: `D:\PersonalRnD\AminrupWorks\_itsm_step4_validation_20261209\dll-config-exclusion.txt` |
| Risk | Accidental packaging of this file would ship host configuration / secrets shape — keep out of RC zips and review packs |

---

## 4. Validation commands and results

Toolchain: MSBuild **14.0.25420.1** (`C:\Program Files (x86)\MSBuild\14.0\Bin\MSBuild.exe`).

### Application Release (no app source change)

```
MSBuild AnmolDristi.sln /t:Rebuild /p:Configuration=Release /p:Platform="Any CPU"
  /p:OutputPath=...\build-out\Release\bin\
  /p:BaseIntermediateOutputPath=...\build-out\Release\obj\
  /p:IntermediateOutputPath=...\build-out\Release\obj\
```

| Result | Value |
| --- | --- |
| Exit | **0** |
| Errors | **0** |
| Warnings | **33** (pre-existing zkemkeeper / unused locals — unchanged class) |
| DLL SHA256 | `43046F9C3DE1B02049DBAB23E8B17CF6DD0F77946887906660E7FB9B539810EF` |
| Log | `...\logs\msbuild14-app-release.log` |

### Test suites (Release)

| Suite | Build | Run exit | PASS | FAIL | Outcome |
| --- | --- | --- | --- | --- | --- |
| Notification | 0 | 0 | **312** | **0** | All ITSM notification tests passed (incl. R-3/R-6/R-7) |
| Attachment | 0 | 0 | **114** | **0** | All ITSM attachment tests passed |
| AuthorizationIntegration | 0 | 0 | **55** | **0** | All authorization integration tests passed |
| SupportGroup | 0 | 0 | **167** | **0** | All Phase E support-group tests passed |

Commands (pattern):

```
MSBuild tests\ITSM.<Name>\<Proj>.csproj /t:Rebuild /p:Configuration=Release /p:Platform=AnyCPU
tests\ITSM.<Name>\bin\Release\<Exe>.exe
```

Logs: `D:\PersonalRnD\AminrupWorks\_itsm_step4_validation_20261209\test-logs\run-*-Release.log`

---

## 5. Build warnings and errors

| Scope | Errors | Warnings |
| --- | --- | --- |
| App Release | 0 | 33 |
| Notification / Attachment / Auth / SupportGroup test builds | 0 | App-project COM/unused warnings when AnmolDristi rebuilt as dependency (Auth/Notification); Attachment has no AnmolDristi project ref |

No new compile errors introduced by Step 4 edits.

---

## 6. Evidence locations

| Artifact | Path |
| --- | --- |
| Validation root | `D:\PersonalRnD\AminrupWorks\_itsm_step4_validation_20261209\` |
| App build log | `logs\msbuild14-app-release.log` |
| Test build/run logs | `logs\testbuild-*-Release.log`, `test-logs\run-*-Release.log` |
| Summary CSV | `test-summary.csv` |
| DLL (no `.config` packaged) | `build-out\Release\bin\AnmolDristi.dll` |
| Config exclusion note | `dll-config-exclusion.txt` |
| This report | `docs/06-implementation/ITSM_STEP4_TEST_REMEDIATION_REPORT.md` |

---

## 7. Final Git status (remediation worktree)

```
## release/itsm-project-remediation
 M tests/ITSM.AttachmentTests/ItsmAttachmentTests.csproj
 M tests/ITSM.NotificationTests/NotificationDb.cs
?? docs/06-implementation/ITSM_FREEBUFF_RELEASE_VALIDATION_REVIEW.md
?? docs/06-implementation/ITSM_RELEASE_BUILD_VALIDATION_REPORT.md
?? docs/06-implementation/ITSM_STEP4_TEST_REMEDIATION_REPORT.md
```

HEAD remains `2a28191201ed64a94adf14d9b6c3419406be9c66`. Commit **not** created (await authorization).

---

## 8. Outstanding risks

| ID | Risk | Status |
| --- | --- | --- |
| R-1 | MSBuild 18 BuildTools still lacks WebApplication.targets — Release app build depends on MSBuild 14 | Open (environment) |
| R-2 | `AnmolDristi.dll.config` auto-emitted beside DLL; must stay out of packages | Mitigated by exclusion policy; process risk remains |
| R-3 | Notification fixture seeds only agents with `ITSM_Agent`; intentional — non-agents stay fail-closed | By design |
| R-4 | Step 4 changes uncommitted | Awaiting owner commit authorization |
| R-5 | Primary checkout still dirty / still has dangling csproj refs | Expected — not this worktree |

---

*End of Step 4 report. Stopped after validation — no commit, push, publish, or deploy.*
