# ITSM Step 5 — Independent Review of Step 4 Test Remediation

| Field | Value |
| --- | --- |
| **What** | Read-only review of Step 4 remediation commit `ff504f935a665450b3f32eb5a833f8bc968ed1d0` |
| **Reviewed against** | Baseline `2a28191201ed64a94adf14d9b6c3419406be9c66` (confirmed as the commit parent) |
| **Reviewer** | Freebuff (independent review; separate session from the Step 4 authoring session) |
| **When** | 2026-12-09 |
| **Mode** | Read-only. No source, test, SQL, database, commit, push, merge, package or deploy action. |
| **Not** | UAT acceptance, Go-Live approval, or release sign-off |

**Method.** The review read the three changed blobs and the full commit diff from Git
objects, compared the fixture with the production SQL it must support, and inspected
the Step 4 and Step 2 validation logs directly. The review did not run any test or
build. All counts below were re-counted from the log files, not copied from the
Step 4 report.

---

## 0. Repository state at review time

| Item | Observed |
| --- | --- |
| Commit under review | `ff504f93…` — "test(itsm): fix notification and attachment release tests", authored 2026-12-09 15:04:40 +0530 |
| Parent | `2a28191…` (confirmed by `git rev-list --parents`) |
| Branch holding it | `release/itsm-project-remediation`, checked out in the separate worktree `D:\PersonalRnD\AminrupWorks\Anmol_Digitization_itsm_project_remediation` |
| Primary checkout | `D:\PersonalRnD\AminrupWorks\Anmol_Digitization` on `cursor/itsm-phase1b-controlled-uat-consolidated` @ `de8de54…` |
| Diffstat | `docs/…STEP4_TEST_REMEDIATION_REPORT.md` 162/0, `ItsmAttachmentTests.csproj` 8/0, `NotificationDb.cs` 20/2 — 3 files, +190 / −2 |

The review request named `ff504f93…` as the current HEAD. That commit is not on the
primary checkout branch; it is the HEAD of the remediation worktree. This review
therefore read the commit's content from Git objects and did not switch branches.

---

## 1. Findings — A. Notification fixture

| ID | Check | Result | Severity |
| --- | --- | --- | --- |
| F-A1 | `MST_UserMaster.Id` definition | **PASS** | — |
| F-A2 | `dbo.Role` / `dbo.UserRole` definitions | **PASS** (with limit) | Low |
| F-A3 | Seed records and relationships | **PASS** | — |
| F-A4 | Supports the production authorization lookup | **PASS** | — |
| F-A5 | Tenant / company isolation assumptions | **NOT VERIFIED** | Low |
| F-A6 | Assertions weakened or bypassed | **PASS** | — |

**F-A1 — PASS.** The fixture adds `Id int IDENTITY(1,1) NOT NULL` only when the column
is absent (`IF COL_LENGTH('dbo.MST_UserMaster','Id') IS NULL`). This matches the
production table script `Database/Tables/MST_UserMaster.sql`, which declares
`[Id] int IDENTITY(1,1) NOT NULL` (line 12) and `UQ_MST_UserMaster_Id` (line 57).
The EF model does not map `Id`, so the fixture must add it; the guard makes the
statement idempotent.

*Limit (Low):* the fixture's `Id` has no `UNIQUE` constraint, and it is the only
identity column. No reviewed query depends on that constraint, so there is no
read-path effect.

**F-A2 — PASS, with a stated limit.** The fixture creates
`dbo.Role (RoleId int NOT NULL PRIMARY KEY, RoleKey nvarchar(100) NOT NULL)` and
`dbo.UserRole (UserId int NOT NULL, RoleId int NOT NULL)`. The production reader
`AnmolDristi/ITSM/DAL/ItsmAgentRoleLookup.cs` uses exactly these columns:
`ur.UserId = u.Id`, `r.RoleId = ur.RoleId`, `r.RoleKey = N'ITSM_Agent'`. The fixture
matches the read surface column for column.

*Limit (Low):* the repository holds no DDL for `dbo.Role` / `dbo.UserRole`.
`Database/Tables/` contains only `MST_UserMaster.sql`. Full column parity with the
deployed database can therefore not be proven from this repository.
`AnmolDristi/UserRoleManager.aspx.cs:148` inserts `dbo.UserRole (UserId, RoleId, AssignedBy)`,
which shows a third column exists in the deployed table. The fixture omits it; no
reviewed query reads it, so this does not weaken the lookup.

**F-A3 — PASS.** Seed behaviour:

- `dbo.Role` gets `(1, N'ITSM_Agent')` and `(2, N'ITSMAdmin')`.
- `dbo.UserRole` grants Role 1 only to `NT_AGT` (`MappedAgent`) and `NT_AG2` (`OtherAgent`),
  selected by `EmployeeCode` against the rows inserted earlier in the same batch.
- Role 2 (`ITSMAdmin`) is created but granted to nobody in this fixture.
- `NT_REQ` (requester), `NT_MGR` (manager) and `NT_ITH` (IT head) hold no role.

This is the correct direction for fail-closed behaviour: only the two agents that the
notification scenarios assign work to become role holders. No non-agent becomes an
agent, and no agent is seeded as `ITSMAdmin`.

**F-A4 — PASS.** The fixture does not reimplement or stub the eligibility check. The
tests call the real `TicketService` / `TicketUpdateService`, which reach the real
`ItsmAgentRoleLookup` SQL against the LocalDB. The change supplies the missing tables,
and the production query text stays unchanged.

**F-A5 — NOT VERIFIED (Low).** `NotificationDb.Company` is a single constant, `10`, and
every seeded `MST_UserMaster` row carries it (`User(...)` in `NotificationDb.cs:307`).
The fixture therefore cannot express a second company, so this suite exercises no
cross-company negative. That is a coverage gap, not a weakened assertion. Tenant
isolation is asserted elsewhere and was re-observed in the same validation run:
Authorization `G1-7b`, `G1-7c`, `G1-7d` and SupportGroup `DA-4` cross-company tests all
passed.

A second, related limit: `dbo.Role` in the fixture has no tenant column. If the
deployed `Role` is company-scoped, the fixture cannot model it. No production code in
the reviewed queries reads a tenant column on `Role`, and no DDL is available to
settle it. This item stays open for whoever owns the RBAC schema.

**F-A6 — PASS.** No assertion changed. `git diff` between the baseline and the commit
touches only `NotificationDb.cs` and `ItsmAttachmentTests.csproj`;
`tests/ITSM.NotificationTests/Program.cs`, `ScenarioRunner.cs`, `UrlPolicyTests.cs` and
`ConfigurationTests.cs` are unchanged. The Step 2 failure class was a thrown
`SqlException`, which skipped each scenario's assertions. With the tables present those
assertions now run: the same suite reports 312 passes in Step 4 against
202 passes + 25 failures in Step 2.

---

## 2. Findings — B. Attachment Release configuration

| ID | Check | Result | Severity |
| --- | --- | --- | --- |
| F-B1 | `Release\|AnyCPU` follows project conventions | **PASS** | — |
| F-B2 | Debug configuration unchanged | **PASS** | — |
| F-B3 | Release output and dependencies correct | **PASS** | — |

**F-B1 — PASS.** The added block is textually identical to the `Release|AnyCPU` block in
`tests/ITSM.SupportGroupTests/ItsmSupportGroupTests.csproj`:
`DebugType pdbonly`, `Optimize true`, `OutputPath bin\Release\`, `DefineConstants TRACE`,
`ErrorReport prompt`, `WarningLevel 4`. The build log confirms the compiler received
`/debug:pdbonly /optimize+ /define:TRACE`
(`logs/testbuild-ItsmAttachmentTests-Release.log`).

**F-B2 — PASS.** The diff for the project file is +8 / −0. The `Debug|AnyCPU` block is
byte-identical before and after.

**F-B3 — PASS.** The build log shows
`Copying file … to "bin\Release\ItsmAttachmentTests.exe"` and
`ItsmAttachmentTests -> …\tests\ITSM.AttachmentTests\bin\Release\ItsmAttachmentTests.exe`,
then `Build succeeded. 0 Warning(s) 0 Error(s)`. The project compiles the six
production BLL source files directly (`AttachmentModels.cs`, `AttachmentValidationService.cs`,
`AttachmentAccessRules.cs`, `AttachmentUploadService.cs`, `ResolutionAttachmentRules.cs`,
`ResolutionSummaryRules.cs`). It has no `ProjectReference` to `AnmolDristi`, so it needs
no application config file and cannot pick up `AnmolDristi.dll.config`. The run that
followed reported all attachment tests passed.

---

## 3. Findings — C. Validation evidence (inspected, not copied)

Validation root: `D:\PersonalRnD\AminrupWorks\_itsm_step4_validation_20261209\`.

| Check | Claimed in Step 4 report | Observed in log | Result |
| --- | --- | --- | --- |
| Application Release build | 0 errors, 33 warnings | `Build succeeded.` (line 155); `33 Warning(s)`, `0 Error(s)` (lines 199–200); no `error CS`/`error MSB` line | **PASS** |
| DLL SHA256 | `43046F9C…B539810EF` | `sha256sum` of `build-out\Release\bin\AnmolDristi.dll` = `43046f9c…539810ef` | **PASS** |
| Notification | 312 passed, 0 failed | `312 passed, 0 failed, 0 blocked.` (line 317); 312 `PASS` lines, 0 `FAIL` | **PASS** |
| Attachment (Release) | 114 passed, 0 failed | `All ITSM attachment tests passed.` (line 115); 114 `PASS` lines, 0 `FAIL` | **PASS** |
| Authorization | 55 passed, 0 failed | `55 passed, 0 failed.` (line 56); 55 `PASS` lines | **PASS** |
| SupportGroup | 167 passed, 0 failed | `All ITSM Phase E support-group tests passed.` (line 168); 167 `PASS` lines | **PASS** |

Test-build logs: `0 Error(s)` in all four
(`testbuild-ItsmAttachmentTests-Release.log:20`,
`testbuild-ItsmAuthorizationIntegrationTests-Release.log:391`,
`testbuild-ItsmNotificationTests-Release.log:302`,
`testbuild-ItsmSupportGroupTests-Release.log:22`). The 33 warnings appear in the
Notification and Authorization builds because each rebuilds `AnmolDristi` as a
dependency; Attachment and SupportGroup link BLL sources only and show 0 warnings.

Step 2 root cause re-confirmed from evidence, not from the report: Step 2's
`run-ItsmNotificationTests.log:232` reads `202 passed, 25 failed, 0 blocked.`
with `FAIL … SqlException: Invalid object name 'dbo.UserRole'.` on the N-1/N-2/N-3/N-4/
N-5…N-11 notifications paths. The Step 4 fixture addresses exactly that error.

| ID | Observation | Result | Severity |
| --- | --- | --- | --- |
| F-C1 | Exit codes are not recorded in any log | **ENVIRONMENTAL** | Low |
| F-C2 | Attachment and SupportGroup logs have no numeric total line | **PASS** (counted) | Low |
| F-C3 | App Release depends on MSBuild 14 | **ENVIRONMENTAL** | Low |

**F-C1 — ENVIRONMENTAL (Low).** No log records a process exit code; the report's
"run exit 0" is an inference. The inference is sound but not recorded:
`tests/ITSM.NotificationTests/Program.cs` returns 1 on failure and 2 when blocked, so
the final line `All ITSM notification tests passed.` can print only when both counters
are zero. The Attachment and SupportGroup programs use the same pattern.

**F-C2 — PASS.** Attachment and SupportGroup print only a success sentence.
Their counts were re-counted from `PASS` lines and match the report (114 and 167).
The distinguishing pattern is that those two suites report one result per assertion
line, and the counts are exact.

**F-C3 — ENVIRONMENTAL (Low).** The build used MSBuild 14.0.25420.1. The
`WebApplication.targets` gap in the newer BuildTools (report risk R-1) is unchanged by
this commit and does not affect the reviewed change. It stays an environment
prerequisite for any repeat of this evidence.

---

## 4. Findings — D. Regression and security

| ID | Check | Result | Severity |
| --- | --- | --- | --- |
| F-D1 | Unintended production-source changes | **PASS** | — |
| F-D2 | Fixture could conceal an authorization defect | **PASS** | — |
| F-D3 | Sensitive Web.config-derived output | **PASS** (one residual risk) | Medium |
| F-D4 | Step 4 report accuracy | **FAIL** | Medium |
| F-D5 | Local copy of `AnmolDristi.dll.config` in evidence root | **FAIL** (process) | Medium |

**F-D1 — PASS.** `git diff --name-status` for the commit lists exactly three paths:
the two test-side files and the report. Nothing under `AnmolDristi/` changed.
The built `AnmolDristi.dll` from the same worktree reproduces the reported hash, which
is consistent with an unchanged application source.

**F-D2 — PASS.** Three concealment routes were checked:

1. *Replaced production logic* — not present; the real lookup runs.
2. *Over-broad seed that hides a gate* — the fixture grants `ITSM_Agent` only to the two
   employees the scenarios use as assignees. Non-agents stay unprivileged, so a broken
   gate would still surface in other suites. Authorization `G1-1`/`G1-2` (ITSMAdmin alone
   rejected) and SupportGroup `DA-5`/`DA-5c` (role presence alone insufficient) passed in
   the same run.
3. *Removed or relaxed assertion* — not present; see F-A6.

One coverage note, not a defect: the notification suite contains no role-negative
assertion of its own (`grep` for `ineligible|eligib|role` in
`run-ItsmNotificationTests-Release.log` returns no test line). Role gating on the
notification paths is therefore exercised only implicitly, through role-positive
seeding. The explicit negatives live in the Authorization and SupportGroup suites,
which is acceptable because they cover the same BLL gate, but the notification paths
themselves carry no negative.

**F-D3 — PASS, with one residual risk.** A scan of `logs/`, `test-logs/`,
`test-summary.csv` and `dll-config-exclusion.txt` for `DbConn`, `Password`,
`Integrated Security`, `data source`, `connectionstring` and `Server=` found no
configuration value. The only hits are the compiler warning
`qaqc_overwrap.aspx.cs(15,24): warning CS0414: The field 'qaqc_overwrap.connectionString' is assigned but its value is never used` —
a source symbol name, not a value. `dll-config-exclusion.txt` records only
`byte-identical to Web.config=True; Contents not logged.` The protected
`AnmolDristi/Web.config` was not read during this review. No `.config` file was found
inside either Git worktree; every `.config` hit is under the external validation root.

**F-D5 — FAIL (Medium, process).** The exclusion note is correct, but
`build-out\Release\bin\AnmolDristi.dll.config` still exists on disk in the validation
root. The report itself records this copy as byte-identical to `Web.config`. Exclusion
from *shared* evidence is a policy, not a control: a plain zip or attach of
`_itsm_step4_validation_20261209\build-out` would ship host configuration and its
secret shape. The same folder also holds `ApplicationInsights.config` and `NLog.config`.
This is the report's own risk R-2, and it remains open.

**F-D4 — FAIL (Medium, documentation accuracy).** The Step 4 report does not describe
the state that now exists:

| Report statement | Observed |
| --- | --- |
| §1 "Ending HEAD `2a28191…` (unchanged — **no commit**)" | Commit `ff504f93…` exists, parent `2a28191…` |
| §7 "Commit **not** created (await authorization)" | Commit created 2026-12-09 15:04:40, ~1 minute after the report was written |
| §7 status lists all three files as ` M` / `??` | They are committed (`A`/`M` in the commit) |
| §8 R-4 "Step 4 changes uncommitted — awaiting owner commit authorization" | No longer true |

The report is itself committed in the same commit that it says was not made. The
quantitative claims do hold (source diffstat +28 / −2 = 8 + 20 additions and 2
deletions; file list; all five result figures). The defect is limited to the repository
and commit state, and it weakens traceability: a reader cannot tell from the record
which commit the evidence describes.

Corrective action: add an additive correction notice to the report. Keep the original
text intact, cite `ff504f93…`, and state that the "no commit" statements were true when
written and were superseded at 15:04:40. Do not rewrite the report body, and do not
retro-fit a commit hash into certified text.

---

## 5. Status summary

| Objective | Status |
| --- | --- |
| A. Notification fixture | **PASS** (two open limits: F-A2 DDL parity, F-A5 tenant coverage — both NOT VERIFIED, Low) |
| B. Attachment Release configuration | **PASS** |
| C. Validation evidence | **PASS** (independent re-count matches the report on all five figures) |
| D. Regression and security | **FAIL** — two Medium process/documentation findings (F-D4, F-D5); no code defect |

Counts: PASS 15, FAIL 2, NOT VERIFIED 2, ENVIRONMENTAL 2. No BLOCKED item.
No High-severity finding. No production source, SQL, or workflow state is touched by
this commit.

---

## 6. Recommendation

**Accept Step 4.** The remediation is correct, minimal, and limited to test
infrastructure. The fixture restores the exact RBAC objects the production lookup
reads, and it grants roles narrowly enough to keep the fail-closed behaviour intact.
The Attachment project configuration matches the established convention and leaves
Debug untouched. Every reported figure was reproduced from the logs.

Acceptance is subject to two conditions:

1. **C-1 (F-D4).** Add the additive correction notice to
   `ITSM_STEP4_TEST_REMEDIATION_REPORT.md` that names `ff504f93…` as the commit the
   evidence describes. Owner action; no body rewrite.
2. **C-2 (F-D5).** Delete, or keep strictly local and never package,
   `_itsm_step4_validation_20261209\build-out\Release\bin\AnmolDristi.dll.config`
   (and treat the sibling `ApplicationInsights.config` / `NLog.config` the same way)
   before any evidence folder is zipped, attached, or shared.

Follow-ups, not conditions: record RBAC DDL for `dbo.Role` / `dbo.UserRole` in
`Database/Tables/` so fixture parity becomes verifiable (F-A2, F-A5); capture process
exit codes in the run logs (F-C1).

**Release-baseline preparation.** The evidence supports starting it, with limits.
Step 4 shows that the application Release build is clean (0 errors, reproducible DLL
hash) and that these four suites pass in Release. It does not show that the rest of the
`tests/` portfolio passes, that any UAT case passed, or that the remediation is
complete for the whole solution. Per `docs/INDEX.md` §10, Step 4 evidence answers
"is the test infrastructure fixed", not "what was certified" and not "what should ship
next". The unresolved procedure-pair conflict (`docs/INDEX.md` §8) and the baseline
choice for the release package remain owner decisions and are untouched here.

---

## 7. Working-tree preservation (read-only proof)

| Item | State |
| --- | --- |
| Primary checkout `Anmol_Digitization` | Unchanged. Same pre-existing modified/untracked set before and after the review; no files added or removed by this review except the new review document. |
| Remediation worktree | `?? docs/06-implementation/ITSM_FREEBUFF_RELEASE_VALIDATION_REVIEW.md`, `?? docs/06-implementation/ITSM_RELEASE_BUILD_VALIDATION_REPORT.md` — **both preserved**, no other entries |
| Branches, tags, commits | Untouched. No checkout, stash, reset, clean, commit, push, merge, package or deploy. |
| SQL / database | No statement executed. All database statements reviewed are test-fixture SQL read as text. |

This review created one file: `docs/06-implementation/ITSM_FREEBUFF_STEP4_REVIEW.md`.

---

*End of Step 5 review. Stopped after reporting.*
