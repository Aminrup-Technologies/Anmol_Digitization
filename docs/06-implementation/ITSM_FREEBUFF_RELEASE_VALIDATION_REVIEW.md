# ITSM — Independent Release Validation Review (Step 3)

| Field | Value |
| --- | --- |
| **What** | Independent review of the Step 2 Release build and test evidence for commit `2a28191` |
| **Why** | Decide whether the release commit can move to LIVE package preparation |
| **When** | 2026-12-09 |
| **Reviewer** | FreeBuff (independent reviewer) |
| **Repository reviewed** | `D:\PersonalRnD\AminrupWorks\Anmol_Digitization_itsm_project_remediation` |
| **Branch** | `release/itsm-project-remediation` |
| **HEAD** | `2a28191201ed64a94adf14d9b6c3419406be9c66` (unchanged) |
| **Evidence root** | `D:\PersonalRnD\AminrupWorks\_itsm_step2_validation_20261209\` |
| **Report under review** | `docs/06-implementation/ITSM_RELEASE_BUILD_VALIDATION_REPORT.md` (Step 2) |

**Scope of this review.** Read only. I did not change source, project files, test files, SQL or configuration. I did not access UAT or LIVE. I did not commit, push, merge, package, publish or deploy. I did not change the Step 2 evidence.

**One exception to "no writes".** I built the application twice more, into new system temp folders. This was needed to test reproducibility. The builds used the same commit and the same toolchain. They wrote no file in the worktree and no file in the evidence root. I deleted the temp folders after the test.

**Two further notes on method.**
1. I read only these paths: the worktree, the evidence root, and one artifact inside it.
2. This report file itself is the only new file. It is untracked.

---

## 1. Baseline verification

| Check | Result | Classification |
| --- | --- | --- |
| HEAD equals `2a28191201ed64a94adf14d9b6c3419406be9c66` | Yes, before and after the review | **PASS** |
| Branch equals `release/itsm-project-remediation` | Yes | **PASS** |
| Tracked files changed by this review | None | **PASS** |
| Untracked files | `ITSM_RELEASE_BUILD_VALIDATION_REPORT.md` (Step 2) and this report | **PASS** |
| Commit time | `2026-12-09T13:12:51+05:30` | — |
| Reflog after the commit | No branch move, no checkout, no reset | **PASS** |
| Evidence root content | `toolchain.txt`, `test-summary.csv`, `nuget.exe`, `logs\`, `test-logs\`, `build-out\` | **PASS** |

The Step 2 report is untracked. That is expected. It does not change the reviewed commit.

---

## 2. Review A — Release build

### A.1 Does the build reproduce?

I rebuilt the solution two more times, with the same command shape as Step 2:

```
MSBuild 14.0.25420.1 AnmolDristi.sln /t:Rebuild /p:Configuration=Release
  /p:Platform="Any CPU"
  /p:OutputPath=<temp>\bin\ /p:BaseIntermediateOutputPath=<temp>\obj\
  /p:IntermediateOutputPath=<temp>\obj\
```

| Build | Exit | Warnings | Errors | Size (bytes) | SHA256 |
| --- | --- | --- | --- | --- | --- |
| Step 2 (evidence) | 0 | 33 | 0 | 3,640,320 | `BF17EA1B…B37BFAF8` |
| My build 1 | 0 | 33 | 0 | 3,640,320 | `2EAAB78A…370F86FCC` |
| My build 2 | 0 | 33 | 0 | 3,640,320 | `C0137F68…CF029009` |

Result:
- The **outcome reproduces**. All three builds exit 0, with 0 errors, 33 warnings and the same byte size.
- The **bytes do not reproduce**. Three builds of one commit give three SHA256 values. Build 1 and build 2 differ in 44 bytes.

Root cause: the compile is not deterministic. The project does not set `<Deterministic>true</Deterministic>`. It uses `Microsoft.Net.Compilers 1.0.0`, an early Roslyn compiler. A PE timestamp and a new module version id are written into each build. This is normal for this toolchain. It is not a defect of commit `2a28191`.

Consequence: a SHA256 value is a fingerprint of one build, not a test for reproducibility. The package must name both the commit and the artifact hash.

Classification: **PASS** for build reproducibility. Severity: Low.

### A.2 Do the 33 warnings affect deployment or runtime?

Deduplicated from `logs\msbuild14-release-rebuild.log` (the log prints each warning twice, once at compile and once in the summary):

| Warning | Count | Where | Effect |
| --- | --- | --- | --- |
| MSB3305 | 4 | COM reference `zkemkeeper` (`CZKEM.MergeTemplate`, `CZKEM.SplitTemplate`, `IZKEM.MergeTemplate`, `IZKEM.SplitTemplate`) | Arguments pass as pointers. Existing behaviour of the shared COM component. Not caused by this release. |
| CS0168 | 19 | `ZKTecoManager.cs`, `Dristi.Master.cs`, `DB_Utility_OH4Y.cs`, `Global.asax.cs`, `SessionHelper.cs`, `datamastering_home.aspx.cs`, `qaqc_*.aspx.cs`, `app_qc_inspectorreport.aspx.cs` | An `ex` variable is declared but not used. See A.3. |
| CS0219 | 7 | `AddMachine.aspx.cs`, `ApprovedClaimsView.aspx.cs`, `Dristi.Master.cs`, `login.aspx.cs`, `MyClaimsView.aspx.cs` | An assigned local is not read. No behaviour change. |
| CS0414 | 1 | `qaqc_overwrap.aspx.cs` | A field is assigned but not read. No behaviour change. |
| CS1998 | 2 | `qaqc_inspector_rpt.aspx.cs` | An `async` method has no `await`. It runs synchronously. See A.3. |

No warning is in an ITSM source file. No warning is in a project or target file. File names show that these are legacy modules, not ITSM modules. Commit `2a28191` removed three project references. It cannot create these warnings.

Finding: **no deployment or runtime effect is proven.** Warnings do not fail the build and do not change the output contract. Classification: **PASS**.

### A.3 Two warning classes need attention later

These do not block the release. They can hide defects, so they must not be called harmless.

- **CS0168 (19 cases).** A caught exception is dropped without a log line. The build is correct. But when a defect occurs on LIVE in one of these paths, there is no log record. This is a diagnosability gap.
- **CS1998 (2 cases).** An `async` method runs synchronously. `qaqc_inspector_rpt.aspx.cs` is a report page. A slow call inside such a method blocks the request thread.

Classification: **PASS** (not a release blocker). Recommended action: record as technical debt. Do not fix inside this release.

### A.4 Does the DLL come from the reported commit?

| Check | Result | Classification |
| --- | --- | --- |
| DLL SHA256 equals the Step 2 value | `bf17ea1b8e3f6600422f206406d6ca74a6a9ea56ec69d762775622b3b37bfaf8` — match | **PASS** |
| Size equals the Step 2 value | 3,640,320 bytes — match | **PASS** |
| Build time | `2026-12-09 13:22:58`, after the commit at `13:12:51`, before the Step 2 report | **PASS** |
| Source root recorded in the PDB | Contains `Anmol_Digitization_itsm_project_remediation` | **PASS** |
| Tracked file changes after the commit | None (`git status` clean apart from untracked docs) | **PASS** |
| Version metadata in the DLL | `FileVersion 1.0.0.0`, `OriginalFilename AnmolDristi.dll` | **FAIL** (no commit identity) |

The DLL matches the commit through this chain: unchanged HEAD, clean tracked tree, build after the commit, PDB path = this worktree. That chain is sound.

The artifact itself carries no commit identity. There is no SourceLink data, no stamped informational version and no commit hash. A person who receives only the DLL cannot tell which commit produced it.

Classification: **PASS** with a low-severity gap. Recommended action: stamp `AssemblyInformationalVersion` with the commit SHA for release artifacts.

### A.5 Is MSBuild 14 an acceptable release toolchain?

Facts:
- `MSBuild 14.0.25420.1` is the MSBuild of Visual Studio 2015. Microsoft no longer services it.
- The compile itself uses `csc.exe` from `packages\Microsoft.Net.Compilers.1.0.0` (Roslyn, C# 6). The MSBuild version therefore controls targets, not the C# language level.
- v4.8 reference assemblies are present. The build targets .NET Framework 4.8 correctly.
- `Microsoft.Web.Publishing.targets` v14.0 and `WebApplications\Microsoft.WebApplication.targets` v14.0 are present.
- The same toolchain produced the earlier Phase E evidence. Results are comparable.

Judgement: **acceptable for this validation**, because it builds the exact project inputs and the output is the deployable web application. It is **not acceptable as a long-term release service**: no security fixes, no support, and it is not what a current build agent has.

Classification: **PASS** with conditions. Severity: Medium (process risk, not product risk). Recommended action: pin the toolchain in the release record, and plan a move to a build agent that has the Web Applications targets.

### A.6 Is the MSBuild 18 failure environmental or project-related?

| Check | Result |
| --- | --- |
| Error | `MSB4226`, `AnmolDristi.csproj(1964,11)`: `…\18\BuildTools\MSBuild\Microsoft\VisualStudio\v18.0\WebApplications\Microsoft.WebApplication.targets` not found |
| Import statement | `<Import Project="$(VSToolsPath)\WebApplications\Microsoft.WebApplication.targets" Condition="'$(VSToolsPath)' != ''" />` — the standard import that Visual Studio writes for a web project |
| Folder `…\18\BuildTools\MSBuild\Microsoft\VisualStudio\v18.0` | Contains `CodeAnalysis`, `Python Tools`, `TextTemplating` only |
| Folder `…\18\BuildTools\MSBuild\Microsoft\VisualStudio\v17.0` | Contains `Python Tools` only |
| Folder `C:\Program Files (x86)\MSBuild\Microsoft\VisualStudio\v14.0\WebApplications` | Present |
| Fallback import at line 1965 | `Condition="false"` — disabled on purpose by the project template |

The failure comes from a missing workload on this host, not from the project file. The project uses the standard import. The Build Tools 2026 installation has no ASP.NET/web build targets.

Classification: **ENVIRONMENTAL**. Severity: Low for the product, Medium for the build process. Recommended action: install the web build workload on the release agent, or record MSBuild 14 as the approved toolchain for this project. Do not edit the project file for this.

---

## 3. Review B — the 25 `dbo.UserRole` failures

### B.1 What the run shows

From `test-logs\run-ItsmNotificationTests.log`:
- `202 passed, 25 failed, 0 blocked.` Process exit 1.
- All 25 `FAIL` lines carry the same message: `System.Data.SqlClient.SqlException: Invalid object name 'dbo.UserRole'.`
- The failing cases are `N-1`, `N-2/N-3`, `N-4`, `N-5` and `N-11`. Each of them fails in every configuration mode.
- These cases pass: `N-6`, `N-7`, `N-8`, `N-9`, `N-10`, all URL-policy checks, all configuration-transform checks and all project-registration checks.

### B.2 Root cause chain

| Step | Evidence |
| --- | --- |
| The test creates a ticket | `ScenarioRunner.cs:197-211` → `new TicketService().CreateTicket(...)` |
| The create path asks for dispatch | `TicketService.cs:178` → `DispatchService.ResolveDispatch(...)` |
| Dispatch projects mapping rows | `DispatchService.cs:257` `ProjectIndividuals` → line 288 `ItsmTicketAccess.LoadItsmAgentEmployeeCodes(context, companyId)` |
| The access layer asks the DAL | `ItsmTicketAccess.cs:265-282` |
| The DAL runs raw SQL | `ItsmAgentRoleLookup.cs:83-84`: `INNER JOIN dbo.UserRole … INNER JOIN dbo.Role …` |
| The test database does not have these tables | `NotificationDb.cs:97-130` `CreateSchema()` creates the EF model script, `NOCHECK` on foreign keys, and `dbo.NotificationQueue` only. `Seed()` (131-160) inserts users, statuses, request types, priority, category, approval configuration and support mapping. It creates no `dbo.Role` and no `dbo.UserRole`. |

The SQL itself is valid. The table is absent. The exception is therefore a **test fixture gap**, not a production code defect.

### B.3 Is the test database initialized correctly?

Partly. `NotificationDb.CreateSchema()` does the right thing for the ITSM schema: it generates DDL from `ItsmDbContext`, so the schema cannot drift from the model. It also protects the host: `GuardFailure()` refuses to run unless `DbConn` points at `(localdb)\MSSQLLocalDB` and catalog `AnmolDristi_ItsmNotificationIT`. The database is dropped and recreated per run. No UAT or LIVE data is touched.

The gap is narrower than "the schema is wrong". Two things are missing:
1. `dbo.Role` and `dbo.UserRole`. The EF model does not map them, so `CreateDatabaseScript()` cannot emit them.
2. `dbo.MST_UserMaster.Id`. `dbo.UserRole.UserId` must join to it. The ITSM model keys the user table by `EmployeeCode`.

The sibling fixture already solves both. `tests\ITSM.AuthorizationIntegrationTests\AuthDb.cs:147-155` carries this comment and code: *"Decision A (2026-12-08): EF model does not map Role/UserRole or MST_UserMaster.Id. Add the established RBAC join surface…"* followed by `ALTER TABLE dbo.MST_UserMaster ADD Id int IDENTITY(1,1)` and `CREATE TABLE dbo.Role` / `dbo.UserRole`. The Notification fixture did not receive the same update.

Classification: **FAIL** (test harness defect). Severity: Medium. It blocks the release gate because a red suite cannot certify a commit. It does not indicate a defect in the shipped code.

### B.4 Does the application have a genuine dependency?

Yes. The dependency is real and it is deliberate.

- `ItsmAgentRoleLookup` is application code, not test code. It runs inside ticket create, assignment, reassignment, reopen and the agent-picker path.
- `dbo.Role` and `dbo.UserRole` are **legacy RBAC tables**. They are not part of the ITSM EF model. No ITSM migration creates them.
- I searched the repository. The only `CREATE TABLE dbo.Role` / `dbo.UserRole` statements are in `AuthDb.cs`, a test fixture. The `Database\` folder has no `dbo.UserRole` text at all.
- The lookup fails closed by design: no row means "not an ITSM Agent", and ticket create then has no eligible agent.

Therefore this dependency is not proven to exist on UAT or LIVE by any artifact in this repository. The Step 2 report neither proves nor disproves it.

Classification: **NOT VERIFIED** against the target databases. Severity: **High**. I could not query them, and the read-only restriction forbids it. This is a **release blocker for deployment**, not for packaging.

### B.5 Are R-3, R-6 and R-7 independently supported?

Yes for the assertions. One label is imprecise.

| Check | Assertion in `ConfigurationTests.cs` | Independent result |
| --- | --- | --- |
| R-3 | `UAT.pubxml` and `LIVE.pubxml` are registered as `None`, and `Development.pubxml` is not | **PASS**. `AnmolDristi.csproj:450,452` register `LIVE.pubxml` and `UAT.pubxml`. No `Development.pubxml` entry exists. |
| R-6 | `Web.UAT.config`, `Web.LIVE.config`, `Web.Release.config` registered; `Web.Development.config` not | **PASS** (same source, lines 131-152 of the test) |
| R-7 | `ClaimAuditorRouting.cs` is not compiled | **PASS**. No `Compile` entry for it. The file does not exist at HEAD. |

Imprecision in R-3: the label says "UAT.pubxml and LIVE.pubxml **only**". `AnmolDristi.csproj:449-452` also registers `LocalDeploy.pubxml` and `ailqaqc.aminruptechnologies.co.in - Web Deploy.pubxml`. The assertion checks three named files and no more, so the **result stands**. The **label overstates** the content of the project file.

Also note: the Step 2 report labels the notification failure cause as "environment/schema" and says it is not a Step 1 regression. The second half is correct. The first half is wrong. The cause is a missing fixture update in the test project, and it is reproducible on demand.

Classification of the R checks: **PASS**. Classification of the Step 2 wording: **FAIL** (documentation accuracy). Severity: Medium, because the wrong label hides a real production schema question.

---

## 4. Review C — Attachment tests in Release

### C.1 Why has `Release|AnyCPU` no `OutputPath`?

`tests\ITSM.AttachmentTests\ItsmAttachmentTests.csproj` has one property group for `Debug|AnyCPU` only. The default `Configuration` is `Debug`. When MSBuild is asked for `Release`, no property group matches, so `OutputPath` stays empty. `_CheckForInvalidConfigurationAndPlatform` then fails the build at `Microsoft.Common.CurrentVersion.targets(724,5)`.

Exact error from `logs\testbuild-ItsmAttachmentTests.log`:

```
error : The OutputPath property is not set for project 'ItsmAttachmentTests.csproj'.
  Configuration='Release'  Platform='AnyCPU'.
```

### C.2 Is this a test-project configuration omission?

Yes. It is a plain omission, and it is isolated.

- 9 of the 10 ITSM test projects define `Release|AnyCPU`. Only `ItsmAttachmentTests.csproj` does not.
- The omission is old. It is not part of `2a28191`.
- Three build attempts were made: the first try failed, and two retries (`-retry`, `-retry2`) failed with the same message. The evidence shows an honest retry record.

### C.3 Does it affect production application compilation?

No.
- `AnmolDristi.sln` contains one project, `AnmolDristi\AnmolDristi.csproj`. The test projects are built separately.
- The web application defines `Release|Any CPU` and builds with 0 errors. See section 2.
- The attachment test project compiles application source files by relative `Compile Include` links. It produces a test executable. It does not change the product binary.

Classification: **FAIL** (test configuration gap). Severity: Low for the product, Medium for evidence quality.

### C.4 Is Debug success sufficient evidence for attachment functionality?

Mostly yes, with one explicit limit.

Supporting facts:
- The Debug run passes all 114 checks, and the log ends with `All ITSM attachment tests passed.`
- The test compiles the real application sources: `AttachmentModels.cs`, `AttachmentValidationService.cs`, `AttachmentAccessRules.cs`, `AttachmentUploadService.cs`, `ResolutionAttachmentRules.cs`, `ResolutionSummaryRules.cs`.
- There is no `#if DEBUG`, `#else` or `#endif` in any attachment source under `AnmolDristi\ITSM\BLL`. Configuration therefore does not change the code that runs.

Limit: the Debug build is not optimized, and its code paths were not executed under Release optimization. The attachment logic is pure managed code with no `Optimize`-sensitive paths (no `unsafe`, no `Debug`-conditional assertions). The risk is small, but "Release-verified" is not an accurate claim.

Classification: **PASS** for functionality; **NOT VERIFIED** for Release configuration. Severity: Low.

---

## 5. Other finding — configuration artifact in the evidence root

`build-out\Release\bin\AnmolDristi.dll.config` is byte-identical to `AnmolDristi\Web.config`:

| File | Size | SHA256 |
| --- | --- | --- |
| `build-out\Release\bin\AnmolDristi.dll.config` | 8,126 | `8ae60978352e0ffd6db66b759ef380d658426490114b3b4ec185e874653aa855` |
| `AnmolDristi\Web.config` | 8,126 | `8ae60978352e0ffd6db66b759ef380d658426490114b3b4ec185e874653aa855` |

Cause: with `OutputPath` overridden, the `_CopyAppConfigFile` target copies `Web.config` to `AnmolDristi.dll.config` next to the DLL. The build log shows this: `Copying file from "Web.config" to "…\bin\AnmolDristi.dll.config"`.

This is a normal MSBuild side effect of building a web project outside a publish profile. The artifact is still a configuration file that sits in a folder likely to be shared as evidence. If `Web.config` holds connection strings or keys, the shared folder exposes them.

Classification: **FAIL** (evidence handling). Severity: Medium. Recommended action: keep only hashes in the evidence pack, and quarantine or delete the file before the folder is shared.

---

## 6. Finding register

Severity: High = must close before deploy. Medium = must close before the evidence pack is approved. Low = record and schedule.

| ID | Finding | Evidence | Root cause | Severity | Classification | Recommended action | Blocks LIVE package prep? |
| --- | --- | --- | --- | --- | --- | --- | --- |
| F-01 | Release build compiles with 0 errors, 33 warnings | `logs\msbuild14-release-rebuild.log`; `AnmolDristi -> …\bin\AnmolDristi.dll`; exit 0 | None | — | **PASS** | Keep log with package record | No |
| F-02 | Build outcome reproduces; bytes do not | 3 builds, 3 SHA256 values, same size 3,640,320, 33 warnings, exit 0 | No `<Deterministic>`; Roslyn 1.0.0; PE timestamp and module id | Low | **PASS** | Name commit + artifact hash in the package; do not use SHA as a repro test | No |
| F-03 | DLL matches commit `2a28191` by evidence chain, not by artifact metadata | DLL SHA matches Step 2; PDB references the worktree; build at 13:22:58 after commit at 13:12:51; no HEAD move in reflog | Artifact has `FileVersion 1.0.0.0` and no commit stamp | Low | **PASS** | Stamp `AssemblyInformationalVersion` with the SHA for release builds | No |
| F-04 | 33 warnings have no proven deployment or runtime effect | Warning list by file and code; no ITSM file present | Legacy pages and shared COM reference | Low | **PASS** | Record as tech debt; fix after release | No |
| F-05 | CS0168 and CS1998 can hide defects | 19 unused `ex` in catch blocks; 2 `async` methods without `await` in `qaqc_inspector_rpt.aspx.cs` | Legacy code style | Low | **PASS** (not a blocker) | Add to backlog: log the exception; make the method synchronous | No |
| F-06 | MSBuild 18 fails with MSB4226 | `logs\msbuild-release-rebuild.log`; `v18.0` and `v17.0` folders have no `WebApplications`; `v14.0` has it | Build Tools 2026 has no web build workload | Low | **ENVIRONMENTAL** | Install the workload on the agent, or approve MSBuild 14 in writing | No |
| F-07 | MSBuild 14 is usable but unserviced | `MSBuild 14.0.25420.1`; csc from `Microsoft.Net.Compilers.1.0.0`; v4.8 targeting pack present | Ageing toolchain | Medium | **PASS** (with conditions) | Pin the toolchain in the release record; plan a current agent | No |
| F-08 | Notification fixture lacks `dbo.Role`, `dbo.UserRole` and `MST_UserMaster.Id` | `NotificationDb.cs:97-160`; `ItsmAgentRoleLookup.cs:83-84`; 25 `FAIL` lines; `AuthDb.cs:147-155` shows the fix pattern | Fixture not updated when Gate 1 added the role lookup | Medium | **FAIL** | Add the three objects to `CreateSchema()`/`Seed()` and seed `ITSM_Agent`; re-run; record new counts | Yes, until re-run is green |
| F-09 | Production dependency on `dbo.UserRole` / `dbo.Role` / `ITSM_Agent` is not proven for UAT or LIVE | No EF mapping, no ITSM migration, no repository SQL creates these tables; `Database\` has no `UserRole` | Legacy RBAC tables come from the base system | High | **NOT VERIFIED** | Owner must run a read-only existence and data check on the target catalog and attach the output | Yes, for the deployment gate |
| F-10 | Step 2 report calls F-2 "environment/schema" | Step 2 report §6.1 and §8 | Misattribution of a test-project gap | Medium | **FAIL** | Correct the wording in the Step 2 report | No, but before the pack is issued |
| F-11 | R-3 label says "UAT and LIVE only" | `AnmolDristi.csproj:449-452` also registers `LocalDeploy.pubxml` and a Web Deploy profile | Label written to the assertion, not to the file | Low | **PASS** (assertion) / label imprecise | Reword the label; no code action | No |
| F-12 | Attachment test project has no `Release\|AnyCPU` | `ItsmAttachmentTests.csproj`; `Microsoft.Common.CurrentVersion.targets(724,5)`; 9 of 10 test projects define Release | Omitted property group | Low (product) / Medium (evidence) | **FAIL** | Add the `Release\|AnyCPU` group and rebuild; needs authorisation | No |
| F-13 | Attachment functionality verified in Debug only | 114 `PASS`, `All ITSM attachment tests passed.`; no `#if DEBUG` in attachment sources | No Release configuration to build | Low | **PASS** / **NOT VERIFIED** for Release | Run once in Release after F-12 | No |
| F-14 | `build-out\Release\bin\AnmolDristi.dll.config` is a copy of `Web.config` | Equal SHA256 and size; build log `_CopyAppConfigFile` | Web project built outside a publish profile | Medium | **FAIL** | Quarantine or delete the file; publish hashes only | No, but before the pack is shared |
| F-15 | Test totals in the Step 2 report are correct | 10 projects, 9 exit 0, Notification exit 1; PASS sums 202+55+167+50+23+302+172+41+114 = 1,126; every other suite ends with `All … passed` | — | — | **PASS** | None | No |
| F-16 | UAT/LIVE schema and data state | Not accessible in this review | Read-only restriction | — | **BLOCKED** | See F-09 | Yes |

Legend: **PASS** = meets the requirement. **FAIL** = does not meet it. **BLOCKED** = cannot be checked under the restrictions. **ENVIRONMENTAL** = host or toolchain condition, not a project defect. **NOT VERIFIED** = no evidence either way.

---

## 7. Remediation items

| # | Action | Closes | Owner | Gate |
| --- | --- | --- | --- | --- |
| R-1 | In `tests\ITSM.NotificationTests\NotificationDb.cs`, mirror `AuthDb.cs`: add `MST_UserMaster.Id`, `dbo.Role`, `dbo.UserRole`, and seed RoleKey `ITSM_Agent` for the mapped agent. Then re-run `ItsmNotificationTests` and record the new counts. | F-08 | Build owner | Before package prep |
| R-2 | Correct Step 2 report §6.1 and §8 F-2. Name the cause as a test fixture gap, not "environment". | F-10 | Report owner | Before the pack is issued |
| R-3 | Remove or quarantine `build-out\Release\bin\AnmolDristi.dll.config`. Keep only its hash as evidence. | F-14 | Evidence owner | Before the pack is shared |
| R-4 | Get a read-only owner query on each target catalog: does `dbo.Role` exist, does `dbo.UserRole` exist, and is there at least one Active `ITSM_Agent` row in the company that uses ITSM? Attach the output. | F-09, F-16 | DBA / owner | Before deployment approval |
| R-5 | Add a `Release\|AnyCPU` property group to `ItsmAttachmentTests.csproj` and rebuild in Release. | F-12, F-13 | Build owner | Before the pack is issued |
| R-6 | Record the approved toolchain in writing (MSBuild 14.0.25420.1 + `Microsoft.Net.Compilers 1.0.0` + v4.8 pack). Open a task for a current build agent with the web workload. | F-06, F-07 | Release manager | Before package prep |
| R-7 | Reword the R-3 label. Add `AssemblyInformationalVersion` with the commit SHA to the release build. | F-11, F-03 | Test / build owner | Next release |

---

## 8. Overall release assessment

What is sound:
- The commit is clean. HEAD is unchanged. The tree is clean.
- The application compiles in Release with 0 errors. The 33 warnings are legacy noise with no proven effect.
- The output artifact is traceable to the commit through the evidence chain.
- The MSBuild 18 failure is a host gap. It is not a project defect.
- 9 of 10 test suites pass, with 1,126 checks green.
- The three removed project references are gone. R-3, R-6 and R-7 are independently supported.

What is not sound:
- The release commit has a red test suite. The cause is a test fixture gap, and it is fully explained, but the suite must be green before the commit can be certified.
- The production dependency on `dbo.Role`, `dbo.UserRole` and `ITSM_Agent` is not proven for the target database. If any of it is missing, ticket creation fails closed and ITSM users cannot create tickets. This is the highest risk in this review.
- The Step 2 report names the wrong cause for the 25 failures.
- The evidence folder contains a copy of `Web.config` next to the DLL.
- One test project cannot build in Release, so its evidence is Debug-only.

## 9. Recommendation

**2 — Proceed only after specified remediation.**

Conditions, all of them required before LIVE package preparation starts:
1. R-1 closes: the notification fixture is fixed and the suite is green, with new counts recorded.
2. R-2 closes: the Step 2 report states the correct cause.
3. R-3 closes: the configuration copy is removed from the evidence folder.
4. R-5 and R-6 close: the attachment project builds in Release, and the toolchain is approved in writing.

R-4 is a condition of **deployment approval**, not of packaging. Do not approve a LIVE deployment until the owner query proves that `dbo.Role`, `dbo.UserRole` and an Active `ITSM_Agent` row exist in the target catalog.

I do not recommend option 1. The red suite and the unresolved schema dependency make an unconditional "proceed" unsafe.
I do not recommend option 3. The evidence is sufficient to act: every current finding has a known cause and a small, specified fix.

---

## 10. Limits of this review

| Item | State |
| --- | --- |
| Rebuild of the application | Done twice, in temp folders, same commit and toolchain |
| Re-run of the test suites | Not done. Not needed for the findings; the logs were sufficient. |
| Database access | Not done. Forbidden by the brief. F-09 and F-16 stay open. |
| UAT or LIVE behaviour | Not tested. |
| MSBuild 18 with the web workload installed | Not tested. The workload is absent on this host. |
| Byte-identical rebuild | Not achievable with this compiler. See F-02. |
| Release-mode attachment run | Not done. Needs the project edit in R-5. |

---

*End of review. No source, project, test, SQL or configuration change. No commit, push, merge, package, publish or deploy. The Step 2 evidence is unchanged. Stopped after reporting.*
