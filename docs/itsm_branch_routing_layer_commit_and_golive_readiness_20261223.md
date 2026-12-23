# ITSM — Branch Routing Layer: Commit and Go-Live Readiness Report

| | |
| :--- | :--- |
| **Status** | `report-only · no-sign-off-recorded · not-a-release-approval` |
| **Date** | 2026-12-23 |
| **Prepared by** | Coding assistant, from observations in the sessions recorded in the build plan |
| **Baseline** | `77273fb` on `Q3_Oct26_Dec26_AILWorks_AminrupSupport`; the work is a local, uncommitted working tree |
| **Evidence source** | [`itsm_branch_routing_layer_build_plan.md`](itsm_branch_routing_layer_build_plan.md) §3.0 and the four UAT session blocks (rows are dated and labelled observed or not observed) |
| **Design** | [`itsm_branch_routing_layer_design.md`](itsm_branch_routing_layer_design.md) |
| **Authorises** | Nothing. This report grants no approval, records no signature, and resolves no owner decision. The assessments below are the assistant's reading of the evidence; the release owner decides. |

**Additive correction.** The Status cell of the build plan still reads "…no-uat-walkthrough". That was true when written on 2026-12-21. The UAT sessions recorded in the plan since then supersede it; the cell was left unchanged on purpose.

---

## 1. Summary

| Question | Assessment |
| --- | --- |
| Is the code complete for Phases 1-5? | Yes, as a local working tree. The solution builds (Debug and Release, 0 errors). |
| Were the nine §4 UAT scenarios observed? | **Yes, all nine, on `AnmolDristiDev`**, with real tickets for U-1, U-2, U-3, U-4 (both halves), U-7, U-8 and the dry run for U-5, U-6, U-9. Details in §2. |
| Is it ready to **commit**? | **Yes, with the exclusions and the choices in §5.** Nothing blocks a local commit except the owner's decision on how to treat two unrelated test failures (§4), which does not change the code to be committed. |
| Is it ready for **LIVE**? | **No.** Gates in §6 are open: a named LIVE authorisation, backup confirmation, the UAT-server publish and formal sign-off. D-2 was answered in chat on 2026-12-23 (see G-7); whether that suffices as confirmation on the record is for the owner. |
| Anything that went wrong? | Two UAT test steps were interrupted by the browser's 10-minute auto-logout and one tool approval was not granted. No data was lost; each was repeated or completed and verified by SQL. |

---

## 2. UAT results (build plan §4), environment `AnmolDristiDev`

All rows were observed on 2026-12-22 or 2026-12-23 with local IIS Express against the UAT database, signed in as AHO445 (Switch User used for other roles). "Real" means a ticket was created in `itsm.Tickets` and read back by SQL.

| # | Scenario | Result | Evidence (ticket / audit rows) |
| --- | --- | --- | --- |
| U-1 | No branch enrolled | **Observed, real ticket** | No dropdown on Create Ticket; IR26120042 (Id 165): `ServiceBranchId` NULL, IT-HOD Group (3). Branches re-enrolled, same Ids 1-6. Earlier dry run: "Service branch: None". |
| U-2 | Branches enrolled, no mappings | **Observed, real ticket** | IR26120040 (Id 163): service branch 6, group 3 (company default), mapping 12 switched off and restored. |
| U-3 | Branch agent mapping, branch A vs branch B | **Observed, real tickets** | IR26120037 (Id 160): Corporate East → AHO445. IR26120043 (Id 166): Corporate North → B0704. Corporate North with no mapping → IT-HOD Group (dry run). |
| U-4 | Agent from another branch | **Observed** | Save refused with "A branch mapping must name an agent based in that branch…" (2026-12-23 07:25). Agent moved later: dry run showed the skip reason; **real ticket** IR26120044 (Id 167) went to IT-HOD Group with the agent skipped. |
| U-5 | Applicability off for (IR, Parent Category) | **Observed, dry run** | IR → IT-HOD Group ("Branch routing: Not used…"); SR still → AHO445. Undone, 0 rows. |
| U-6 | CR policy with all branch steps off | **Observed, dry run** | CR trace rows 1-6 "Switched off by the routing policy" → IT-HOD Group. Saved order removed, 0 rows. |
| U-7 | Reassign to an agent of another branch | **Observed, real tickets, SLA side by side** | Id 160: `ServiceBranchId` 6 → 4, audit 492/493. Id 166: 4 → 6, audit 523/524, `BranchId` 6 unchanged, SLA clock rows (`TargetDue`, `WarningDue`, policy, snapshot) identical before and after. O-11 (non-enrolled branch): Id 162 stayed 6, no `ServiceBranchChange` row. |
| U-8 | Take Ownership by a group member of another branch | **Observed, real tickets** | Ids 161, 167: `ServiceBranchId` unchanged, no `ServiceBranchChange` row. |
| U-9 | Dry run equals the real ticket | **Observed** | Same destination for the same selection (Ids 160, 164; Corporate East → AHO445). |

Other observed items (2026-12-23): Admin Home hub with 7 sections, 25 links carrying `?from=itsmadmin`, and the back button surviving a postback; access refusals for B0704 on Routing Policy (`ITSM.ApprovalConfig.Manage`), Company Branches and Category Config (`ITSM.CategoryConfig.Manage`); the schema script re-run on UAT as a no-op; the rollback script refusing while branch data exists; a full apply, rollback and re-apply of all three scripts on disposable LocalDB.

**Not observed (limitations, not passes):**

- The app was **not published to the UAT server**. Everything ran on local IIS Express against the UAT database.
- Phase 4 refusal paths "unenrolled branch posted" and "invalid policy list" were covered by tests (`SB-03b`, `BR-09` to `BR-09d`) but not by a UI run.
- The Ticket Queue branch filter after a service-branch change was not opened (it reads `BranchId`, which did not change).
- U-5 and U-6 were dry runs only; no real ticket was created for them.
- The Routing Dry Run summary row says "Branch routing: Used" when all six branch steps are switched off (wording issue, recorded earlier, not fixed).
- No scenario carries a signature, a sign-off date or an owner name.

---

## 3. Build and test status (2026-12-23)

| Check | Result |
| --- | --- |
| `AnmolDristi.sln`, Rebuild, Debug | 0 errors, 33 warnings; none in a file added or changed by this layer |
| `AnmolDristi.sln`, Rebuild, Release | 0 errors |
| ApprovalRules / Attachment / InvalidRequest / Reopen / Sla / SupportGroup / TicketClosure | 27 / 110 / 302 / 50 / 197 / 246 / 24 PASS, 0 FAIL, exit 0 |
| EfInitializer | exit 0 |
| `ITSM.AuthorizationIntegrationTests` (LocalDB) | 55 passed, 0 failed (recorded 2026-12-23, not re-run after this rebuild) |
| `ITSM.SlaMonitorIntegrationTests` (LocalDB) | 41 passed, 0 failed (recorded 2026-12-23, not re-run after this rebuild) |
| `ITSM.ApprovalSeedingIntegrationTests` (LocalDB) | 10 failed. **Same 10 fail at HEAD**; not caused by this layer. |
| `ITSM.NotificationTests` (LocalDB) | 230 passed, 26 failed. **Same 230 / 26 at HEAD**; not caused by this layer. |
| Re-run 2026-12-23 after T-1 / T-2 closure | `ITSM.ApprovalSeedingIntegrationTests` 27 passed, 0 failed; `ITSM.NotificationTests` 341 passed, 0 failed (both LocalDB, exit 0). The two rows above are kept as the state before closure. |
| Diff review | Scan of added lines in the 69 changed or new entries found no debug output, TODO markers, test user codes or credentials |

---

## 4. Decisions only the owner can make

| ID | Decision | Why it matters | Assistant's note |
| --- | --- | --- | --- |
| D-2 | Is the ITSM business owner's confirmation of `C-11` / O-7 on the record? | Required by the plan before the LIVE schema script runs. The design status was "direction approved in chat; not signed". | **Answered in chat 2026-12-23 10:16 IST: "D-2 : Yes, Accepted."** Recorded additively. Still a chat answer without a signature or role; the owner decides if it is enough. Not required to commit or to test on UAT. |
| T-1 | What to do about the 10 ApprovalSeeding failures | They expect the uncommitted 2026-12-11 R10 package that was never wired in. | Options: align tests to HEAD plus QUEUE-1, wire R10, or leave as a known issue. Not mine to pick. **2026-12-23 ~11:32 IST:** the requester's approval baseline (recorded in `docs/INDEX.md`) keeps switch-driven seeding, one row when the Reporting Manager is the IT HOD, and QUEUE-1. That points to aligning the tests to HEAD plus QUEUE-1. Tests not yet changed. **Closed 2026-12-23 (chat answer: "Align the tests to the current code plus QUEUE-1"):** the 10 tests were rewritten to switch-driven seeding, one Manager row when the Reporting Manager is the IT Head, QUEUE-1 for a missing manager on SR, and the IR fail-closed rollback. The suite now reports 27 PASS, 0 FAIL, exit 0 on LocalDB. No product code changed. |
| T-2 | What to do about the 26 Notification failures | 25 are a missing `dbo.UserRole` table in the disposable test schema; 1 is guard R-7, which asserts `ClaimAuditorRouting.cs` is **not** in the project, while `6d764b7` added it. | Both are pre-existing at HEAD. Not mine to pick. **Closed 2026-12-23 (chat answers: fix the test setup; update the guard):** the disposable schema now creates the same `dbo.Role` / `dbo.UserRole` stand-in as the other LocalDB suites, and R-7 now asserts only that `ClaimAuditorRouting.cs`, when compiled, exists on disk. The suite now reports 341 PASS, 0 FAIL, exit 0 on LocalDB; the count grew because scenarios that stopped on the missing table now run. No product code changed. |
| D-4 | Let the IT HOD raise a Change Request, approved by the IT HOD's Reporting Manager (`docs/INDEX.md` C-12) | Stated in chat on 2026-12-23. It conflicts with C3 and with HEAD, which refuses the create. | Not part of this branch-routing release. It needs a code change, flyer/SOP updates and its own UAT. Open: Company IT Team membership for the IT HOD, and the case where the IT HOD's manager is not valid. **Answered in chat 2026-12-23:** no membership needed; refuse the create when the IT HOD's manager is not valid. Implemented in the working tree after `6f0472a` (uncommitted). **Observed on `AnmolDristiDev` 2026-12-23** (basic run, test tickets only): see §5.5. |
| D-3 | Split `CategoryConfig.aspx` into Taxonomy and Support Mapping pages | Agreed on 2026-12-22 to be done **after** the UAT scenarios. Not started. | Either ship the layer first and split later, or split and re-run the Category Config pass. **Answered in chat 2026-12-23:** build it after go-live, as a separate change. Not a blocker for this release. |

---

## 5. Commit preparation

**Nothing has been committed, staged or pushed.** `AGENTS.md` forbids that unless asked.

**Additive commit record (2026-12-23).** At the requester's instruction in chat ("Commit the branch-routing work first … then build this change on top"), the 61 files in §5.1 other than the docs were staged by name and committed as `2a7a522` on `Q3_Oct26_Dec26_AILWorks_AminrupSupport`. The documentation commit follows it. The four files in §5.2 were not staged. Nothing was pushed or tagged. The sentence above is kept as the state when this report was written.

### 5.5 Additive UAT record for D-4 / C-12 (2026-12-23, `AnmolDristiDev`)

Run in the local IIS Express (port 53713) against the UAT database, as AHO445 switching to the named users. These are observations from that session and from read-only SQL afterwards. They are not a signed UAT, carry no owner approval, and do not cover LIVE.

| Check | Ticket | Observed |
| --- | --- | --- |
| IT HOD (AHO540) sees CR on Create Ticket | n/a | Yes |
| CR raised by the IT HOD | 168 (`CR26120012`) | `Pending Approval`; one `Manager` approval row for D006 (the IT HOD's Reporting Manager); no `ItHead` row; email queued |
| D006 approves | 168 | Status `New`; no IT HOD step |
| D006 rejects a second CR | 169 (`CR26120013`) | Status `Rejected` |
| IT HOD has no Approve / Reject on own CR | 169 | Only Cancel offered |
| Regression: CR by an IT team member (AHO445) | 170 (`CR26120014`) | One `ItHead` row (AHO540), no `Manager` row |
| Regression: SR by the IT HOD | 171 (`SR26120042`) | One `Manager` row (D006), no `ItHead` row |
| Non-member (AHO017) on Create Ticket | n/a | Only IR and SR offered; no CR |

Cleanup: tickets 168, 170 and 171 were cancelled in the UI; 169 was already `Rejected`. A read-only query afterwards showed `Cancelled`, `Rejected`, `Cancelled`, `Cancelled` for 168 to 171. The table held 168 tickets, up from 164, with maximum Id 171. Ticket 168 was approved by D006 before cancelling, so it passed through `New`.

Not observed on UAT: the refusal when the IT HOD's Reporting Manager is missing, inactive or in another company. The requester declined the data-changing variant. That case is covered only by the LocalDB tests (`ITSM.ApprovalRulesTests`, `ITSM.ApprovalSeedingIntegrationTests`). No approval-email delivery was checked beyond a queue row for ticket 168.

### 5.1 Files to stage (by name, never `git add -A`)

| Group | Files |
| --- | --- |
| Database scripts (new) | `Database/Deployments/ITSM_BranchRoutingLayer_Schema_20261221.sql`, `..._Rollback_20261221.sql`, `..._UatLegacyBranchCleanup_20261221.sql` |
| EF model | `AnmolDristi/ITSM/DAL/ItsmDbContext.cs`; entities `Ticket.cs`, `SupportMapping.cs`, `SupportGroupMapping.cs` (changed) and `CompanyBranch.cs`, `RoutingPolicyStep.cs`, `BranchRoutingApplicability.cs` (new); migration `Migrations/202612211200000_BranchRoutingLayer.cs` |
| Business layer | 13 changed and 5 new files under `AnmolDristi/ITSM/BLL/` (`BranchRoutingAdminService`, `ItsmAdminHomeService`, `RoutingPolicyRules`, `ServiceBranchData`, `ServiceBranchRules` are new) |
| Pages | 16 changed and 9 new files under `AnmolDristi/ITSM/UI/` (`CompanyBranchConfig`, `RoutingPolicyConfig`, `ItsmAdminHome`, each with `.cs` and `.designer.cs`) |
| Shell | `AnmolDristi/Dristi.Master`, `.cs`, `.designer.cs`; `AnmolDristi/AnmolDristi.csproj` |
| Tests | `tests/ITSM.SupportGroupTests/Program.cs` and its `.csproj`; `tests/ITSM.ReopenTests/ItsmReopenTests.csproj` |
| Docs | `docs/itsm_branch_routing_layer_design.md`, `..._build_plan.md`, this report (new); `docs/INDEX.md`, `docs/itsm_company_wide_category_routing_design.md` (modified) |

### 5.2 Must **not** be staged

- `AnmolDristi/Web.config` (security boundary; local configuration)
- `AnmolDristi/AnmolDristi.csproj.user`
- `AnmolDristi/Properties/PublishProfiles/ailqaqc.aminruptechnologies.co.in - Web Deploy.pubxml.user`
- `AnmolDristi/Logs/UserEdits/` (runtime log files)

### 5.3 Suggested shape

`AnmolDristi.csproj` lists every new source file, so a split by layer would leave the intermediate commits unable to build. The assistant suggests **one feature commit** (code, scripts, tests) and **one documentation commit**, unless the owner prefers otherwise. Do not move or reuse any `tada-*`, `rc-*` or `hotfix-*` tag.

### 5.4 Before committing

1. Re-read `git status` and confirm the four exclusions above are not staged.
2. Run `git diff --cached --stat` and read it.
3. Decide T-1 and T-2 (record them, do not hide them in the commit message).

---

## 6. Go-Live readiness gates

Order follows build plan Phase 6. "Open" means not done or not recorded; none of these is closed by this report.

| # | Gate | State |
| --- | --- | --- |
| G-1 | Code complete and building | **Met** (Debug and Release, 0 errors) |
| G-2 | UAT scenarios U-1 to U-9 observed and recorded with dates | **Met** (§2), with the limitations listed there |
| G-3 | Schema script idempotent and guarded | **Met** on UAT (re-run no-op) and on disposable LocalDB (apply, rollback, re-apply) |
| G-4 | Rollback script verified | **Met** on LocalDB (actual rollback); on UAT only the refusal path was run |
| G-5 | UAT application publish (Phase 6 step 1) | **Open.** Not published to the UAT server |
| G-6 | Sign-off of the UAT scenarios | **Open.** No owner name, signature or date recorded |
| G-7 | D-2, owner confirmation of C-11 / O-7 on the record | **Answered in chat 2026-12-23 10:16 IST ("D-2 : Yes, Accepted.")**; recorded in `INDEX.md` §8 C-11, the design §8 and the build plan §2. No signature, role or document reference was supplied, so whether it satisfies "on the record" is for the ITSM business owner / release owner. Not a LIVE authorisation. |
| G-8 | Owner decisions T-1 and T-2 recorded | **Open** (neither blocks this layer technically) |
| G-9 | Named LIVE authorisation and backup confirmation | **Open** |
| G-10 | LIVE precondition re-check (no active branch-tagged mapping rows) | **Open.** Read on 2026-12-21: 0 rows in both mapping tables; must be re-read at deployment time |
| G-11 | Config transforms (`Web.UAT.config`, `Web.LIVE.config`, `Web.Release.config`) reviewed for this release | **Open.** Not touched or reviewed in this work |
| G-12 | Release owner deploys; post-deploy checks | **Open** (§7) |

**Additive gate record (2026-12-23, afternoon).**
- **G-8:** T-1 and T-2 were answered in chat and closed in commit `31acdb2` (see §4). Neither touched product code.
- **G-10:** the requester authorised read-only queries on LIVE in chat. A read of `AnmolDristi` returned 0 active agent mappings and 0 active group mappings with a `BranchId`. The precondition still has to be re-read at deployment time.
- **C-12 on LIVE:** the same read-only session found these values.
  - The active IT Head is AHO540: `Active`, company 1094.
  - Their Reporting Manager is D006: `Active`, company 1094.
  - The request-type switches are IR off/off, SR on/on and CR off/on, with CR visible on create.
  - A Change Request raised by the IT HOD on LIVE would therefore seed one Manager row for D006 once `bcb2c63` is deployed. No LIVE ticket was created.
- **Schema state on LIVE:** the same session found these points.
  - `itsm.__MigrationHistory` ends at `202608240451107_AddApprovalConfiguration`.
  - The objects of the later migrations are present: support groups, the SLA clock, taxonomy availability, `IsVisibleOnCreate`, `TicketNotificationSetting` and attachment purpose.
  - The branch-routing tables (`MST_CompanyBranch` and the others) are not present.
  - LIVE schema has been applied by scripts rather than EF `Update-Database`. Do not run `Update-Database` against LIVE: it would try to re-apply every migration since August. Use the §7 step 3 script.
- **G-7 and C-12 (about 13:30 IST):** after being shown the C-11 / D-2 and C-12 details, the requester confirmed both as ITSM business owner in a chat form. No name, role or signature was received with it. Recorded in `docs/INDEX.md`. It is still a chat confirmation; whether it is enough for LIVE is for the release owner.
- **G-9, G-11 and G-12** stay open. A read-only query authorisation is not a deployment authorisation.

### Assessment

The layer is **technically ready for a UAT-server publish and for a commit**. It is **not ready for LIVE** until G-5 to G-12 are closed by their owners. The assistant has not judged G-6 to G-9; they are not engineering decisions.

---

## 7. Deployment runbook (from build plan Phase 6; to be run by the release owner)

**Order is fixed: schema script first, application second.** The application maps `Tickets.ServiceBranchId` and reads the new tables on every dispatch; deploying it first breaks ticket creation and reads.

1. **UAT server:** run nothing new on the database (already applied to `AnmolDristiDev`); publish the Release build to the UAT host; repeat the §8 smoke checks there; record results.
2. **LIVE, before:** backup confirmed; D-2 on the record; named authorisation for `AnmolDristi`.
3. **LIVE, database:** `ITSM_BranchRoutingLayer_Schema_20261221.sql` on `AnmolDristi`. The script is guarded to `AnmolDristi` and `AnmolDristiDev`, stops if any active mapping has a `BranchId`, and ends with post-apply guards. **Do not run the UatLegacyBranchCleanup script on LIVE** (it is guarded to `AnmolDristiDev` only).
4. **LIVE, application:** Release publish to `D:\DeployPackages-LIVE`, deployed by the release owner.
5. **LIVE, after:** Routing Dry Run for IR, SR and CR with and without a service branch shows the same destination as before (IT HOD Group); Create Ticket shows **no** dropdown until an admin enrols branches. No branch should be enrolled until the app with the dropdown is live (it ships in the same release).
6. **Rollback:** redeploy the previous package, then `ITSM_BranchRoutingLayer_Rollback_20261221.sql`. It refuses while branch data exists (enrolled branches, policy rows, applicability rows, tickets with a `ServiceBranchId`), by design; clearing that data is the owner's step.

---

## 8. Smoke checks for the UAT-server publish (and again after LIVE, read-only first)

| # | Check | Expected |
| --- | --- | --- |
| 1 | Create Ticket with branches enrolled | Dropdown lists enrolled branches; home branch pre-selected |
| 2 | Routing Dry Run, mapped branch, then another branch | Mapped agent; then company default group |
| 3 | One real ticket, read back by SQL | `ServiceBranchId` set; assignee as the dry run said |
| 4 | Company Branches, Category Config, Routing Policy open | No error; Scope column and scope list present |
| 5 | A user without config permission opens Routing Policy | Access denied naming the permission |
| 6 | Reassign across branches | `ServiceBranchId` changes, audit row present, SLA clock rows unchanged |

On LIVE, checks 3 and 6 write data; they need the same named authorisation as the deployment.

---

## 9. Risks that remain

| Risk | Note |
| --- | --- |
| Application deployed before the schema script | Breaks ticket queries. Mitigated by the fixed order in §7 and by the guard text in the script. |
| Branches enrolled before the dropdown is live | Create Ticket would block with "Select the service branch". Mitigated by shipping both together. |
| Test data on UAT | Tickets 160-167 (closed), one inactive mapping (Id 13), and audit and mail rows remain. They are harmless to the schema script and are not on LIVE. |
| Switch User attributes actions to the impersonated user | Existing behaviour, not changed by this layer. |
| Policy changes keep no history | Accepted by the owner in chat on 2026-12-21 (O-12). |
| Two unrelated suites fail at HEAD and with this change | T-1 and T-2; they would still fail after a commit of this work. |

---

## 10. What this report did not do

No commit, tag, push or deployment. No LIVE connection. UAT was read and, for named test steps, written as recorded in the build plan. `AnmolDristi/Web.config` was not read or printed.
