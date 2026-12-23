# ITSM — Branch Routing Layer: Build Plan

| | |
| :--- | :--- |
| **Status** | `phases-1-to-5-code-written-locally · uncommitted · uat-sql-applied-on-AnmolDristiDev-2026-12-21 · app-not-deployed-to-uat · no-uat-walkthrough` (see §3.0 and "UAT database step" under Phases 4 and 5) |
| **Date** | 2026-12-21 |
| **Design** | [`itsm_branch_routing_layer_design.md`](itsm_branch_routing_layer_design.md) (decisions O-1…O-10 recorded there) |
| **Baseline** | `77273fb` on `Q3_Oct26_Dec26_AILWorks_AminrupSupport` |
| **Authorises** | Nothing. Each phase below starts only on the user's go-ahead. Any SQL against UAT or LIVE needs that environment named for that run. Commits and pushes happen only when asked. |

---

## 1. Facts that shape the plan (verified read-only, 2026-12-21)

| Fact | Consequence |
| --- | --- |
| Neither LIVE (`AnmolDristi`) nor UAT (`AnmolDristiDev`) has `dbo.__MigrationHistory`; `ItsmDbContext` sets a null initializer and automatic migrations are off. | Schema changes reach a database only through a hand-written, idempotent script in `Database/Deployments/` (pattern: `ITSM_AllowMultipleResolutionAttachments_20261217.sql` — database-name guard, `IF EXISTS` checks, post-apply guard). The EF migration class is written for model parity only, as with `202612171800000_AllowMultipleResolutionAttachments`. |
| EF entities are mapped to real columns. | The application build that maps `ServiceBranchId` and the new tables must be deployed **after** the schema script on each environment, never before. |
| LIVE: `MST_SupportMapping` and `MST_SupportGroupMapping` have 0 rows. | The index change is safe on LIVE; the precondition passes. |
| UAT: **6 active agent mappings, all with `BranchId = 6` ("Corporate East")**, `IsBranchDefault = 0`, created 2026-11-26 to 2026-12-01 (Ids 5–10; agents AHO004, AHO523, AHO526, BS636, AHO489, AHS1767). Group mappings: 0 active. | Today Phase E ignores that branch, so these rows act company-wide. Under the new meaning they would become Corporate East-only. The schema script must not run on UAT until decision **D-1** (§2) is made. |
| `MST_SupportMapping` still has the retired `IsBranchDefault` column. | The branch layer must ignore it (R-2 retired branch defaults). |
| Tests are console projects under `tests/` (e.g. `tests/ITSM.SupportGroupTests/Program.cs`, `Expect(...)` style). `DRY-01` already checks 2,916 combinations of `ExplainDispatch` against the legacy decision. | Parity is proven by extending `DRY-01`, not by a new framework. No test project is added to a CI system (none exists). |
| Mapping administration lives on `CategoryConfig.aspx` (`ITSM.CategoryConfig.Manage`) and `SupportGroupConfig.aspx` (`ITSM.ApprovalConfig.Manage`). | The branch selector on mappings goes onto those existing pages. |

---

## 2. Decisions needed before a phase can start

| ID | Needed before | Question | Recommendation |
| --- | --- | --- | --- |
| D-1 | Phase 1 on UAT | What happens to the 6 UAT agent mappings tagged "Corporate East"? | **Answered 2026-12-21: deactivate them** (the recommendation to null the branch was not chosen). The cleanup script sets `IsActive = 0` with audit fields and prints the Ids. Consequence on UAT: those Parent Categories / Sub-Categories route by group mapping or the company default group until new mappings are made. |
| D-2 | Phase 6 | Is the ITSM business owner's confirmation of `C-11` on the record (beyond the chat answer)? | Required before the LIVE schema script runs. Not required for building and UAT. |

*D-2 answered in chat, 2026-12-23 10:16 IST:* "D-2 : Yes, Accepted." The row above is kept as written. This is a chat answer; no signature, role or document reference came with it, and the repository does not say whether the requester is the ITSM business owner, so whether it satisfies "on the record" is for the ITSM business owner / release owner to say. It does not authorise a LIVE run: a named LIVE authorisation, backup confirmation and the other Phase 6 gates stay open (`docs/itsm_branch_routing_layer_commit_and_golive_readiness_20261223.md` §6).

---

## 3. Phases

Every phase keeps today's routing outcome until an admin configures a branch,
so each one can be built, tested and, if needed, released on its own.

### 3.0 Progress (2026-12-21, local working tree only)

The user authorised "Phase 1 + Phase 2: scripts, entities, routing rules and
parity tests" as local code. Nothing has been committed, and no script has been
run against any database.

| Check | Observed result |
| --- | --- |
| Solution build (`AnmolDristi.sln`, Debug, MSBuild 17) | Succeeded. Rebuild after the final edits: 0 errors, 0 warnings reported (incremental build). |
| `tests/ITSM.SupportGroupTests` | Exit 0; 236 PASS, 0 FAIL. Includes `DRY-01` and `BR-01` parity: 2,916 cases each, 0 mismatches. |
| `tests/ITSM.ReopenTests` | Exit 0; 50 PASS, 0 FAIL. |
| `tests/ITSM.SlaTests` | Exit 0; 197 PASS, 0 FAIL. |
| `tests/ITSM.ApprovalRulesTests` | Exit 0; 27 PASS, 0 FAIL. |
| `tests/ITSM.InvalidRequestTests` | Exit 0; 302 PASS, 0 FAIL. |
| `tests/ITSM.AttachmentTests` | Exit 0; 110 PASS, 0 FAIL. |
| EF6 model, built offline from the compiled assembly (`DbModelBuilder` with the context's 44 `DbSet` types, provider manifest `2008`, no connection) | Built without error. `Tickets.ServiceBranchId` maps as `int NULL`; the three new tables map to schema `itsm`. This does not run `ItsmDbContext.OnModelCreating`. |

Not run (limitations, not passes):

- The Phase 1 exit check "the script runs twice cleanly on a disposable or local copy". No disposable database was available, and UAT or LIVE was not authorised.
- The test projects that open a database connection (`ApprovalSeedingIntegration`, `AuthorizationIntegration`, `NotificationTests`, `SlaMonitorIntegration`, `TicketClosureTests`) and `EfInitializerTests`.

Deviations from the Phase 2 table below:

- **New method instead of an overload.** The routed dispatch is a new method, `SupportGroupRules.ExplainRoutedDispatch(…, RoutingContext)`, plus `ResolveRoutedAgent`. `ExplainDispatch` and `ResolveDispatch` keep their signatures and behaviour. A null context reproduces them exactly, as proven by `BR-01`.
- **One step state instead of two.** The new state is `SwitchedOff` ("Switched off"). The applicability case reuses `NotApplicable`, with the reason "Branch routing is switched off for this request type and Parent Category."
- **Test 10 changed.** It asserted that mapping rows carry no `BranchId`, which encodes Phase E decision R-1. It now asserts that rows carry no `IsBranchDefault` and that `ResolveDispatch` ignores a mapping's `BranchId`. It changes because the layer reintroduces branch scope on mappings.
- **Reassignment to an unenrolled branch (O-11).** `ServiceBranchRules.OnReassign` leaves the service branch unchanged when the new assignee's home branch is **not an enrolled, active branch** of the company (test `SB-04d`). Design §3.4 did not state this case. **Answered by the user in chat on 2026-12-21: keep the current service branch.** Recorded in design §3.4 and §8.

#### Phase 3 (2026-12-21, local working tree only)

The user chose "Phase 3: data access and dispatch wiring, local code only". Nothing has been committed, and no SQL has been run against any database.

| File | What changed |
| --- | --- |
| `ITSM/BLL/DispatchService.cs` | Every dispatch and mapped-agent decision now goes through `SupportGroupRules.ExplainRoutedDispatch` with a `RoutingContext`, and the Phase E rules are no longer called. Mapping rows carry `BranchId`. An agent's home branch is resolved through `Branch_ID` only when a branch-scoped row is loaded. New methods: `ResolveMappedAgent`, `IsMappedAgent(…, requestTypeId, serviceBranchId, …)`, `LoadCompanyGroups`, `LoadRoutingConfiguration`, `LoadRoutingContext`, `ResolveMappedAgentFromRows`. Removed: `ResolveFromMappings`, `ResolveEligibleAgentFromMappings`, and the old `IsMappedAgent` signature, so no caller can skip the branch inputs. |
| `ITSM/BLL/ServiceBranchData.cs` (new) | Database reads: enrolled branches, an employee's home branch (legacy `Branch_ID` → `MST_Branch.Id`), and branch text for audit rows. |
| `ITSM/BLL/RoutingPolicyRules.cs` | `CompanyRoutingConfiguration` and `BuildContext` moved here from `DispatchService` so the console tests cover them. |
| `ITSM/BLL/TicketCreationPlanner.cs` | New `PlanServiceBranch`. With no enrolled branch it sets null and adds no step. Otherwise the branch must be enrolled; a missing or unenrolled branch blocks with `ServiceBranchRules` text. `PlanDestinationAndApprovals` routes with the request type, Parent Category and service branch. |
| `ITSM/BLL/TicketService.cs` | `CreateTicket(…, int? serviceBranchId = null)`, added as the last optional parameter so existing callers compile unchanged; it stores `Tickets.ServiceBranchId`. |
| `ITSM/BLL/RoutingDryRunService.cs` | Calls `PlanServiceBranch` with the Create Ticket pre-selection (home branch when enrolled) until Phase 5 adds a selector. |
| `ItsmTicketAccess.cs`, `TicketDetailService.cs`, `TicketUpdateService.TakeOwnership`, `TicketListService.GetMappedUnassignedQueue` | The mapped-agent checks pass the ticket's `RequestTypeId` and `ServiceBranchId`. `CanViewTicket` reads both from the ticket, so its callers are unchanged. The list loads the company rows and configuration once per request. |
| `TicketUpdateService.ReassignTicket` | Applies `ServiceBranchRules.OnReassign` (O-6, O-11) only when the ticket has a service branch. In the same transaction it writes a `ServiceBranchChange` audit row: old → new branch, with the reassignment reason as detail. |
| `ItsmNotificationMessage.cs`, `TicketShareExport.cs` | Audit label "Service branch" for `ServiceBranchChange`. |
| `tests/ITSM.SupportGroupTests/Program.cs` | New tests `BR-13`–`BR-13d` (context from the configuration) and `BR-14`–`BR-14d` (per-ticket mapped agent from loaded rows, as the list queue does). |

| Check | Observed result |
| --- | --- |
| Solution build | 0 errors. |
| `tests/ITSM.SupportGroupTests` | Exit 0; 246 PASS, 0 FAIL. `DRY-01` and `BR-01`: 2,916 cases each, 0 mismatches. |
| `ReopenTests` / `SlaTests` / `ApprovalRulesTests` / `InvalidRequestTests` / `AttachmentTests` | Exit 0 each; 50 / 197 / 27 / 302 / 110 PASS, 0 FAIL. |
| Integration test projects (`ApprovalSeedingIntegration`, `AuthorizationIntegration`, `EfInitializer`, `Notification`, `SlaMonitorIntegration`, `TicketClosure`) | **Compiled only**, 0 errors. Not run. |
| EF6 SQL generation for the new queries | A throwaway harness outside the repository called `IQueryable.ToString()` (no connection) with a fixed provider manifest. A negative control (an untranslatable query) was refused. 12 queries copied from the production methods and the real `TicketListService.BuildQueueQuery` all generated SQL. An earlier variant that executed the real methods against a closed port was discarded: its control showed that EF opens the connection before translating, so that variant proved nothing. |

Not run (limitations, not passes):

- No path was executed against a database: create, reassign, take ownership, the detail view, the mapped queue, or the dry run.
- The integration test projects were not run.
- The Phase 3 exit "existing integration test projects pass where they can run" is **not met** yet. It needs an authorised environment.

Release constraints found while building Phase 3:

- **Deploy the schema script before the application.** Every dispatch now reads `itsm.MST_RoutingPolicyStep` and `itsm.MST_BranchRoutingApplicability`, and every ticket query maps `ServiceBranchId`. Deploying the application first would break ticket creation and ticket reads.
- **Do not enrol a branch before Phase 5 ships.** `CreateTicket.aspx` does not pass a service branch yet. Once a company has an enrolled branch, the planner blocks creation with "Select the service branch for this ticket.", which is the designed rule for a missing choice. Phase 4 (enrolment) and Phase 5 (the dropdown) must reach an environment together, or branches stay unenrolled until Phase 5 is there.
- **UAT legacy mappings.** Once the code is on UAT, the 6 "Corporate East" agent mappings would apply only to tickets whose service branch is Corporate East. The D-1 cleanup script deactivates them, and the schema script's precondition refuses to run until they are handled.

#### Phases 4 and 5 (2026-12-21, local working tree only)

The user chose "Phases 4 and 5 together: admin pages, Create Ticket dropdown, dry-run selector, ticket detail; local code only". Nothing has been committed, and no SQL has been run against any database.

| File | What changed |
| --- | --- |
| `ITSM/BLL/BranchRoutingAdminService.cs` (new) | `ServiceBranchLookupService` (enrolled branches; Create Ticket options with the home branch pre-selected), `CompanyBranchAdminService` (list `MST_Branch` with enrolment state and active employees per branch; enrol / re-enrol / deactivate, company-scoped), `RoutingPolicyAdminService` (request types; the list for "All types" or one type with its source; whole-list save validated by `RoutingPolicyRules.Validate`, delete then insert in one transaction; remove a saved list; applicability grid read and save in one transaction, where "no setting" deletes the row). |
| `ITSM/UI/CompanyBranchConfig.aspx` (new) | `ITSM.CategoryConfig.Manage`. Branch grid with Enrol / Deactivate and a browser-side filter. |
| `ITSM/UI/RoutingPolicyConfig.aspx` (new) | `ITSM.ApprovalConfig.Manage`. Order editor for "All types" or one request type: 12 steps, Up / Down, Active; fixed footer (company default group, then fail closed); Save, Reset editor to built-in default, Remove saved order. Applicability grid: Parent Category × All types and each request type, each cell "no setting / On / Off". |
| `SupportMappingAdminService.cs`, `SupportGroupAdminService.cs` | Optional `branchId` on `Add` and `SaveMapping` (null = company-wide). A branch must be enrolled and active; an agent mapping for a branch needs an agent based in that branch (O-3), checked on add and whenever a row is saved active. Duplicate and row lookups compare `BranchId`, matching the company-wide and `_Branch` unique indexes of the schema script. Rows carry `BranchId` and a scope name. |
| `CategoryConfig.aspx`, `SupportGroupConfig.aspx` | Scope list ("Company-wide" / "Branch: …") on the agent and group mapping bars, shown only when the company has an enrolled branch; a Scope column on the grids. The agent-grid filter script reads the Parent Category and Category labels by cell position, so its indexes moved from 1 and 2 to 2 and 3. |
| `Dristi.Master` (+ `.cs`, designer) | Menu entries "Company Branches" (`ITSM.CategoryConfig.Manage`) and "Routing Policy" (`ITSM.ApprovalConfig.Manage`), same gate pattern as Company IT Team and Routing Dry Run. |
| `CreateTicket.aspx` (+ `.cs`, designer) | "Service branch" section above step 1, hidden when nothing is enrolled (O-8), home branch pre-selected and marked "(your branch)", required validator in the `CreateTicket` group. The value is passed to `TicketService.CreateTicket`, whose planner validates it again. While hidden, the list is rebound on postback, so a branch enrolled after the form opened appears instead of leaving the requester blocked with nothing to choose. |
| `RoutingDryRunService.cs`, `RoutingDryRun.aspx` | Service branch selector (default = Create Ticket pre-selection), shown when branches are enrolled. Summary rows: service branch, routing order source, whether branch routing was used and why not. Trace gains a Scope column and the "Switched off" label. The intro sentence "Any eligible agent beats every group" was replaced, because a saved order can place a group step before an agent step. |
| `TicketDetailService.cs`, `TicketDetail.aspx.cs` | `ServiceBranchName` loaded by a separate query; the Branch card shows "Home: … / Service: …" when the ticket has a service branch, otherwise the home branch as before. History already lists `ServiceBranchChange` rows with old and new branch (Phase 3). |
| `itsm_branch_routing_layer_design.md` | Additive conflict notice in §4.3 and new pending decision **O-12** (§8): the design asks for an audit row per policy save, but ITSM has no configuration audit table (`TicketAuditLog.TicketId` is required). The code keeps the row-level created / modified fields that the other ITSM admin pages use. |

| Check | Observed result |
| --- | --- |
| Solution rebuild (`AnmolDristi.sln`, Debug) | Exit 0. No error, and no warning in any `ITSM\` file or in the new `Dristi.Master.cs` lines. |
| Page markup compile (`aspnet_compiler`) on a throwaway copy: `bin\`, `Dristi.Master`, the 14 `.aspx`/`.ascx` files of `ITSM\UI`, and a minimal `web.config` written for the check (the repository `Web.config` was not copied or read) | Exit 0. A negative control (an undefined name added to the copy of `RoutingPolicyConfig.aspx`) failed with `CS0103`, exit 1. Copies deleted. A whole-site run stops at four pages outside ITSM that are not in the project (`RM_Class_3_FinalApproval`, `RM_Class_3_Report`, `frmmastering_home`, `ClaimsApproval`: "Could not load type"); this is unrelated to this change. |
| `tests/ITSM.SupportGroupTests` | Exit 0; 246 PASS, 0 FAIL. |
| `SlaTests` / `ApprovalRulesTests` / `InvalidRequestTests` / `AttachmentTests` / `ReopenTests` | Exit 0 each; 197 / 27 / 302 / 110 / 50 PASS, 0 FAIL. |
| Integration test projects (`ApprovalSeedingIntegration`, `AuthorizationIntegration`, `EfInitializer`, `Notification`, `SlaMonitorIntegration`, `TicketClosure`) | **Compiled only**, 0 errors. Not run. |
| EF6 SQL generation | A throwaway harness outside the repository (fixed provider manifest, dummy connection string to an unreachable port, `IQueryable.ToString()` only) generated SQL for 16 query shapes copied from the new and changed methods, including the nullable `BranchId == branchId` comparisons and the employee count `GroupBy`. A negative control (`PadLeft`) was refused with `NotSupportedException`. The harness re-states the LINQ; it does not call the service methods. Harness deleted. |

Not run (limitations, not passes):

- No page was opened in a browser, and no admin service or page path was executed against a database.
- The Phase 4 exit (manual walkthrough of each page and the refusal paths) and the Phase 5 exit (UAT scenarios of §4) are **not met**. They need an authorised UAT run.
- No new console tests: the new services are database-bound, and their rules (`RoutingPolicyRules.Validate`, `ServiceBranchRules`) are already covered by Phase 2 tests.

#### UAT database step (2026-12-21, `AnmolDristiDev`)

The user said "We should step into UAT on the AnmolDristiDev". The environment was named; the two database scripts were run through the `user-AnmolDristi-UAT` MCP profile, each as one batch, after the UAT write was approved on the native approval card. The application was **not** built for UAT, published, or deployed in this step. Nothing was run on LIVE.

| Step | Observed result |
| --- | --- |
| Connection check | Database `AnmolDristiDev`, server `MUMANMOAPP01\SQLEXPRESS`. |
| Pre-check (read-only) | 6 active branch-tagged agent mappings (Ids 5–10, BranchId 6), 0 group mappings; no `ServiceBranchId` column; none of the three new tables; 156 tickets; the six mapping indexes had no `BranchId` in their filters. |
| `ITSM_BranchRoutingLayer_UatLegacyBranchCleanup_20261221.sql` | Listed 6 rows and deactivated Ids 5, 6, 7, 8, 9, 10 (no group rows). Printed "UAT legacy branch-tagged mappings deactivated." Rows 5–10 now show `ModifiedByCode = ITSM_BRANCH_LAYER_D1`, `ModifiedOn = 2026-12-21 18:36:30`. |
| `ITSM_BranchRoutingLayer_Schema_20261221.sql` | Printed the added column, six company-wide filters, six `_Branch` twins, three created tables and "ITSM branch routing layer schema applied." No error. |
| Read-only verification afterwards | `itsm.Tickets.ServiceBranchId` exists and is `NULL` on all 156 tickets; `IX_ServiceBranchId` exists; 12 mapping indexes (6 filtered `BranchId IS NULL`, 6 `_Branch` twins filtered `BranchId IS NOT NULL`); `MST_CompanyBranch`, `MST_RoutingPolicyStep`, `MST_BranchRoutingApplicability` exist with 0 rows; active agent mappings 0, active group mappings 0. |

Consequence on UAT now: until new mappings are made, categories route to the company default group. No branch is enrolled, so behaviour of the currently deployed application is unchanged apart from that. The idempotent re-run of the schema script and the rollback script were **not** exercised. The §4 scenarios are **not** run.

UAT walkthrough status (2026-12-21, evening): the app was run once through IIS Express (port 53713) against `AnmolDristiDev`, using the owner's own `Web.config` switched by the owner. The database showed the app's session-cleanup statement on that connection, and the owner logged in as AHO445 (home branch Corporate East, `MST_Branch.Id` 6). Then the owner asked to stop IIS and rework later; IIS Express was stopped. **No scenario U-1 to U-9 was executed or observed**, and no ticket was created. The AHO445 `ActiveUserSession` row was left active.

*Correction (read-only check, 2026-12-22):* the sentence above originally also said "no branch was enrolled". That was wrong. `itsm.MST_CompanyBranch` holds 6 active rows created through the Company Branches page by AHO445 between 2026-12-21 19:02:53 and 19:04:02, before IIS was stopped: Corporate East (6), Corporate North (4), Hajipur Plant (9), Thakurganj Plant (8), Ghaziabad Plant (2), BBSR Plant (7). By 2026-12-22 the AHO445 session row (23085) shows `IsActive = 0`.

*Change during UAT (2026-12-22, local working tree, uncommitted):* on `CategoryConfig.aspx` the agent dropdown in the **Add mapping** bar was replaced by the shared `~/Controls/EmployeePicker.ascx` (search by name or employee code, 2+ characters, active employees; the same control `VMS_OrganizationDetails.aspx` uses). *Later the same day the grid's Support Agent column also moved to the same picker (`pickAgent` per row, pre-filled with the saved agent in `gvMappings_RowDataBound`; Save reads `SelectedCode`; the Active checkbox and Save button are unchanged; the unused employee-list field was removed). Each row's picker looks its saved agent up with one small query on render, so a page with N mappings runs N extra lookups; that was not measured. Observed for this second change: solution build exit 0; markup compile exit 0; a name-error negative control failed with `CS0103` at both picker locations.* The server checks are unchanged: `SupportMappingAdminService.Add` still requires an active employee of the company and, for a branch scope, an agent based in that branch. Observed: solution build exit 0; page markup compile on a throwaway copy exit 0, with a negative control that failed (`ASPPARSE`, exit 1, a parse error and not a name error). **Not observed:** the picker in a browser, and a mapping saved through it.

*Addition during UAT (2026-12-22, local working tree, uncommitted; outside the branch routing scope):* new hub page `ITSM/UI/ItsmAdminHome.aspx` ("Admin Home", first entry of the ITSM menu), like `datamastering_home.aspx`. Owner choices: launcher hub; sections in this order: 1 Master Data, 2 Agent Mapping Hierarchy, 3 SLA & TAT Master, 4 Routing, 5 Approvals, 6 Notifications, 7 Verify & Operate; read-only status badge per tile (`ItsmAdminHomeService`); tiles greyed out by the Manage key each target page demands (no `UiControlMap` rows, no database change); menu shown when the user holds any of `ITSM.CategoryConfig.Manage`, `ITSM.ApprovalConfig.Manage`, `ITSM.SlaConfig.Manage`, `ITSM.NotificationConfig.Manage`. Deep links use new `id` attributes on panel headings in `CategoryConfig`, `SlaConfig`, `RoutingPolicyConfig`, `ApprovalConfig` and `NotificationConfig`. Observed: build exit 0; markup compile exit 0 with a `CS0103` negative control; unauthenticated request returns 302 to `/login.aspx`. **Not observed:** the page signed in, the badge values as rendered, and the deep links in a browser. *Follow-up the same day:* every tile link carries `?from=itsmadmin` (before any `#panel` anchor). `Dristi.Master` shows a "← ITSM Admin Home" button in the top bar when that marker is present and the user holds one of the four Manage keys; the marker stays in the form action, so it survives the target page's postbacks. Observed: build exit 0; markup compile exit 0 with a `CS0103` negative control in `Dristi.Master`; unauthenticated requests to the hub and to `CategoryConfig.aspx?from=itsmadmin` return 302 to `/login.aspx`. **Not observed:** the button signed in.

*Deferred work agreed 2026-12-22 (owner answers in chat; not started):* split `CategoryConfig.aspx` **after** the branch-routing UAT scenarios are run and recorded. Two pages: **Taxonomy** keeps `CategoryConfig.aspx` (Parent Categories, Categories, Sub-Categories, Request Type Parents; same URL, menu key and permissions), and a new **Support Mapping** page takes Support Agent Mapping and Group Fallback Mapping. The Support Groups page keeps its own Taxonomy Mappings panel for now, so group mappings stay editable in both places (both call `SupportGroupAdminService.SaveMapping` / `DeactivateMapping`). Admin Home tiles and the back-button marker move to the new page.

#### UAT scenario U-3, first half (2026-12-22, `AnmolDristiDev`)

| Source | Observed |
| --- | --- |
| Read-only query | `itsm.MST_SupportMapping` Id 12: CompanyId 1094, BranchId 6 (Corporate East), CategoryId 1 (Non-SAP Apps, Parent level only), agent AHO445, active, created 2026-12-22 16:02:49 by AHO445. It is the only active agent mapping; no active group mapping; no routing policy rows; no applicability rows; default group "IT-HOD Group". Tickets unchanged (156, highest Id 159): no ticket was created. |
| Two screenshots supplied by the owner (not captured by the agent), Routing Dry Run, 17:12, simulated as AHO445, service branch "Default" = Corporate East (6), Non-SAP Apps / Laptop/Desktop / Testing | **IR:** "Ticket creation would succeed. Destination: agent Kaushik Kumar Majhi (AHO445). First status: New." **SR:** same destination, "First status: Pending Approval." Both show "Routing order: the built-in default order: service branch first, then company-wide" and "Branch routing: Used". Only the top of each page is visible; the routing trace table was not in the screenshots. |

This is consistent with the expected result for a Corporate East ticket. **Not yet observed:** the second half of U-3 (a ticket for a different service branch should not use this mapping and should follow the company-wide path), the routing trace rows, any real ticket, and U-4 to U-9. Note that the simulated requester and the mapped agent are the same person (AHO445); a different requester has not been tried.

*U-3 other-branch half, reported by the owner in chat (not observed by the agent, no trace seen):* the same dry run (SR and IR) goes to "IT-HOD Group". *Change the same day:* `RoutingDryRun.aspx` "Simulate as (employee)" now uses the shared `EmployeePicker` (`pickRequester`, name or employee code, active employees, defaults to the signed-in admin) instead of the company dropdown; `RoutingDryRunService.Run` is unchanged and still refuses a requester from another company. Observed: build exit 0; markup compile exit 0; `CS0103` negative control failed. **Not observed:** the picker in a browser, or a dry run for another requester.

*U-3 other-branch half, owner-supplied screenshots reviewed 2026-12-22 17:33-17:34 (read from images, not re-run by the agent):* requester picked through the new `EmployeePicker` = Soumendu China (AHO215), company 1094; Parent Category Non-SAP Apps, Category Laptop/Desktop, Sub-Category Testing; service branch **Corporate North (4)**. IR: "Ticket creation would succeed", destination support group queue IT-HOD Group, first status New. SR: same destination, first status Pending Approval, approvers Manager Ram Kumar Sinha (AHO450) and IT Head Subrat Kumar Patra (AHO540). Both: "Branch routing: Used", routing order "built-in default order"; IR trace rows 1-12 all "No mapping" (six service-branch, six company-wide) and row 13 "Company default group" wins, IT-HOD Group (Team Leader AHO540, 5 active members). For SR only trace rows 7-13 are visible in the screenshots (rows 1-6 not shown). This matches the expected result for a branch with no mapping and explains the owner's earlier report. **Not observed:** the Corporate East run for AHO215 through the new picker; the requester's home branch (the picker label is cut off at "Sales And Development, Corpor..."); a refused Corporate North mapping (U-4).

*UAT run by the agent, 2026-12-23 ~07:25 IST, local IIS Express (port 53713) against `AnmolDristiDev`, browser logged in as AHO445 by the owner.*

| Step | Observed result |
| --- | --- |
| U-3 / U-9, Corporate East with another requester | Routing Dry Run, requester picked through `EmployeePicker` = Soumendu China (AHO215; picker shows Sales And Development, Corporate East), IR, Non-SAP Apps / Laptop/Desktop / Testing, service branch Corporate East (6). Result: "Ticket creation would succeed. Destination: agent Kaushik Kumar Majhi (AHO445). First status: New." Trace: rows 1-2 No mapping, row 3 (Agent, Service branch, Parent Category) **Wins** AHO445, rows 4-13 Not evaluated. "Routing: Pass. Routed to agent AHO445." Together with the 2026-12-22 Corporate North run (company default group), this shows the branch-A / branch-B split of U-3 in the dry run. **Dry run only: no real ticket yet.** |
| U-4, agent based in another branch | Category Config, Support Agent Mapping add bar: scope Branch: Corporate North, Parent Network, agent AHO445 (picker shows AHO445 based in Corporate East). After Add mapping the page showed: "A branch mapping must name an agent based in that branch. Choose an agent of that branch, or map the agent company-wide." Read-only SQL afterwards: `itsm.MST_SupportMapping` has 10 rows, highest Id 12 (the 2026-12-22 row), so no row was added; the only `BranchId = 4` row is legacy Id 1, inactive since 2026-12-04. **Observed: the save is refused.** The second half of U-4 ("if the agent moves later, routing skips them") was not tested. |
| Side observation | 156 tickets in `itsm.Tickets`, unchanged by these steps. |
| U-5, applicability Off for (IR, Non-SAP Apps) | Baseline read first: 0 rows in `MST_BranchRoutingApplicability`, 0 in `MST_RoutingPolicyStep`. On Routing Policy the IR cell for Non-SAP Apps was set to Off and saved ("Applicability saved."). Dry run, requester AHO445, Non-SAP Apps / Laptop/Desktop / Testing, service branch Corporate East: **IR** → support group queue IT-HOD Group (company default group), "Branch routing: Not used: branch routing is switched off for this request type and Parent Category.", trace rows 1-6 "Not applicable", rows 7-12 "No mapping", row 13 Wins. **SR**, same selection → agent AHO445 (trace row 3 wins), "Branch routing: Used". **Observed: matches U-5.** Undone afterwards: the cell was set back to "Same as All types" and saved; SQL shows 0 applicability rows. |
| U-6, CR policy with all branch steps off | Baseline CR dry run (no saved order): agent AHO445, trace row 3 wins. On Routing Policy, "Order for" = CR, the six Service-branch steps unchecked (active flags `000000111111`), Save order ("Routing order saved for CR - Change Request."). Dry run CR, same selection, Corporate East: routing order "This request type's own order", trace rows 1-6 "Switched off by the routing policy", rows 7-12 "No mapping", row 13 Wins → IT-HOD Group, first status Pending Approval. **Observed: matches U-6.** Undone afterwards: "Remove saved order" for CR, confirmed in the dialog; SQL shows 0 policy steps. Wording note: the summary row still says "Branch routing: Used" in this case, although all six branch steps are switched off. |
| U-2 (partly) and U-9, real ticket | Create Ticket as AHO445: the "Branch where the work is needed" dropdown listed the 6 enrolled branches with "Corporate East (your branch)" pre-selected. IR, Non-SAP Apps / Laptop/Desktop / Testing, impact Low, urgency Low, title "UAT TEST - branch routing U-2/U-7/U-8 - safe to close". Result in `itsm.Tickets`: Id 160, `TicketNumber` IR26120037, `RequesterCode` AHO445, `AssigneeCode` AHO445, `SupportGroupId` NULL, `StatusId` 1, `BranchId` 6, **`ServiceBranchId` 6**. Same destination as the dry run for the same selection (agent AHO445). Ticket count 156 → 157. Not covered: "no branch mappings" half of U-2. |
| U-7, reassign to an agent of another branch | Ticket 160 reassigned from AHO445 to B0704 (Sachin Srivastava; home branch Corporate North, enrolled) with a reason. `itsm.Tickets` afterwards: `AssigneeCode` B0704, `BranchId` **6 (unchanged)**, `ServiceBranchId` **4**. `itsm.TicketAuditLog` has Id 492 `Reassignment` AHO445 → B0704 and Id 493 `ServiceBranchChange` "Corporate East (6)" → "Corporate North (4)", both with the reason in Detail and actor AHO445. Ticket Detail Branch card: "Home: Corporate East / Service: Corporate North". The Closure TAT card showed "4 hours left" and Resolution due 25-Dec-2026 15:00 after the change; the pre-change values were not captured side by side, so "SLA unchanged" is only supported by `BranchId` staying 6 (SLA uses the home branch by design). **Observed: matches U-7.** |
| U-7 variant (O-11), not run | Reassign to AHS1312 (Sales East, not enrolled) was planned but could not be run: after the first reassignment AHO445 is no longer the assignee and the reassign controls are gone from the page. Covered only by test `SB-04d`. |
| Ticket 160 lifecycle, completed 07:38-07:39 | Using Switch User (impersonating B0704, original user AHO445): In Progress (audit 494), then Resolved with a resolution summary (audit 495, `ResolvedOn` 07:39:07). Back as AHO445 (requester): Closed (audit 496, `ClosedOn` 07:39:35). `BranchId` 6 and `ServiceBranchId` 4 unchanged through these steps. Note: the impersonated actions are recorded with `ActorCode` B0704, not the original user AHO445 (existing Switch User behaviour, not changed by this layer). |
| U-8, Take Ownership by a group member of another branch | AHO445 created IR26120038 (Id 161) with service branch **Corporate North (4)**, Non-SAP Apps / Laptop/Desktop / Testing: `AssigneeCode` NULL, `SupportGroupId` 3 (IT-HOD Group), `ServiceBranchId` 4, `BranchId` 6 (same destination as the Corporate North dry run). Switch User to AHO523 (IT-HOD Group member, home branch Corporate East); Ticket Detail showed "Home: Corporate East / Service: Corporate North" and a "Take ownership" button. After Take ownership: `AssigneeCode` AHO523, `ServiceBranchId` **4 (unchanged)**; audit 498 `Reassignment` Unassigned → AHO523 and **no `ServiceBranchChange` row**. **Observed: matches U-8.** Cycle completed: AHO523 In Progress (499) and Resolved (500); AHO445 Closed (501). |
| Test data left in UAT | Tickets 160 (IR26120037) and 161 (IR26120038), both **Closed**, with audit rows 491-501 and their notification mail. Ticket count 158. Routing configuration unchanged: 0 policy steps, 0 applicability rows, 1 active mapping (Id 12). |
| State after U-5 and U-6 (read-only SQL) | `MST_RoutingPolicyStep` 0 rows, `MST_BranchRoutingApplicability` 0 rows, active support mappings 1 (Id 12), highest mapping Id 12, tickets 156. |

*Second UAT session, 2026-12-23 ~07:44-07:48 IST, same environment (local IIS Express against `AnmolDristiDev`, browser logged in as AHO445 by the owner).*

| Step | Observed result |
| --- | --- |
| U-1, no branch enrolled | Baseline (read-only SQL): `itsm.MST_CompanyBranch` 6 rows, Ids 1-6 (BranchId 6, 4, 9, 8, 2, 7), company 1094, all active. On Company Branches all six were deactivated one at a time (each with the confirm dialog; the page said "Branch deactivated."). SQL afterwards: 0 active rows. **Create Ticket** (as AHO445): no "Branch where the work is needed" control on the page (checked by a DOM query for the dropdown and for any label containing "branch"). **Routing Dry Run**: the page has no service-branch selector; IR, Non-SAP Apps / Laptop/Desktop, requester AHO445 gives "Ticket creation would succeed. Destination: support group queue IT-HOD Group. First status: New."; "Service branch: None. A company with no enrolled branch has no service branch"; "Branch routing: Not used: the ticket has no service branch, so only company-wide steps are tried." **Observed: matches U-1.** Not checked: the full trace rows, and a real ticket with no branch enrolled. |
| U-1 restore | All six branches re-enrolled from the Enrol buttons. Re-enrolling **reactivated the existing rows**: SQL shows still 6 rows, Ids 1-6, same BranchIds, all `IsActive` 1, `ModifiedByCode` AHO445, no new row. Create Ticket again shows the dropdown with the six branches and "Corporate East (your branch)" pre-selected. |
| O-11 live, reassign to an agent of a non-enrolled branch | AHO445 created IR26120039 (Id 162, IR, Non-SAP Apps / Laptop/Desktop / Testing, impact and urgency Low, service branch Corporate East): `AssigneeCode` AHO445, `BranchId` 6, `ServiceBranchId` 6. Reassigned as AHO445 to AHS1312 (Pralay Kumar Bhowmick; home branch Sales East, not enrolled) with a reason. SQL afterwards: `AssigneeCode` AHS1312, `BranchId` 6, **`ServiceBranchId` 6 (unchanged)**; audit Id 503 `Reassignment` AHO445 → AHS1312 and **0 `ServiceBranchChange` rows** for the ticket. **Observed: matches O-11 and test `SB-04d`.** Cycle completed: Switch User to AHS1312, In Progress (audit 504) and Resolved (505), both with `ActorCode` AHS1312; back as AHO445, Closed (506). |
| Test data left in UAT after this session | Tickets 160, 161 and 162 (IR26120037, 38, 39), all **Closed**; audit rows 491-506 plus mail. Ticket count 159, highest Id 162. `MST_CompanyBranch` back to 6 active rows. Routing policy, applicability and support mappings were not touched in this session (not re-queried at the end); only the company-branch enrolment was changed and restored. |

*Third UAT session, 2026-12-23 ~07:50-08:05 IST, same environment. The owner selected these items in chat ("U-2, U-4, integration, scripts") and then asked to complete them. The two `dbo.MST_UserMaster` changes and the rollback run went through the tool approval prompt.*

| Step | Observed result |
| --- | --- |
| U-2, enrolled branches but no branch mappings | Baseline: one active mapping, Id 12 (Corporate East, Non-SAP Apps, AHO445), 10 rows in total, highest Id 12. Id 12 switched off with the grid "Active" checkbox and Save; SQL: 0 active mappings. AHO445 created IR26120040 (Id 163; IR, Non-SAP Apps / Laptop/Desktop / Testing, service branch Corporate East, pre-selected): `AssigneeCode` NULL, `SupportGroupId` **3 (IT-HOD Group, company default group)**, `BranchId` 6, `ServiceBranchId` 6. **Observed: matches U-2** (routing falls through to the company default group, as before branch routing). Restored by ticking Active on the same row: SQL shows Id 12 active again, still 10 rows, highest Id 12 (no new row). Ticket 163: AHO445 Take ownership (audit `Reassignment` Unassigned → AHO445), In Progress, Resolved, Closed. |
| U-4 second half, agent moves branch after the mapping is saved | Added mapping Id 13: Branch Corporate North (4), Parent Network (3), agent B0704 (home branch Corporate North, legacy `Branch_ID` 1966). Dry run as AHO445, IR, Network / VPN, service branch Corporate North: destination agent B0704, trace row 3 (Agent, Service branch, Parent Category) **Wins**. Then, in UAT only, `UPDATE dbo.MST_UserMaster SET BranchId = 1959 WHERE Id = 1252 AND EmployeeCode = 'B0704' AND BranchId = 1966` (1 row; 1959 = Corporate East). Same dry run: destination support group queue IT-HOD Group; row 3 **Skipped** "Mapping #13 to agent B0704 skipped: the employee is not based in the service branch."; rows 4-12 No mapping / Not applicable; row 13 company default group Wins. **Observed: matches U-4 second half (dry run only; no real ticket was created while moved).** Restored with the reverse guarded update (1 row); SQL shows B0704 `BranchId` 1966. Mapping 13 then switched off from the grid; SQL: Id 13 inactive, active mappings 1 (Id 12). Row 13 remains as an inactive test row. |
| Schema script idempotent re-run | `ITSM_BranchRoutingLayer_Schema_20261221.sql` run unchanged on `AnmolDristiDev`. Messages: only "ITSM branch routing layer schema applied." (no "Added", "Created", "filter applied" or "twin created" lines, so the post-apply guard passed and nothing was created). Before/after read-only comparison identical: 12 `UIX%` indexes (6 company-wide `BranchId IS NULL`, 6 `_Branch` twins), `create_date`/`modify_date` of the three new tables and of `Tickets`, `MST_SupportMapping`, `MST_SupportGroupMapping` unchanged, row counts unchanged. **Observed: re-run is a no-op.** |
| Rollback script, refusal path | `ITSM_BranchRoutingLayer_Rollback_20261221.sql` run unchanged on `AnmolDristiDev`. Result: error "Rollback refused: branch routing data exists (listed above). Nothing was changed." (UAT holds 6 enrolled-branch rows and 4 tickets with a `ServiceBranchId`). Read-only check afterwards: the three tables, `Tickets.ServiceBranchId` and the 6 twin indexes still exist; 6 active branches; 4 tickets with a service branch. **Observed: the refusal guard works.** **Not observed:** an actual rollback (drop) and re-apply; on UAT that would first need the branch business data removed, which the script deliberately leaves to the owner. It needs a disposable copy of the database. |
| Integration test projects | `ITSM.AuthorizationIntegrationTests` and `ITSM.ApprovalSeedingIntegrationTests` (and `ITSM.SlaMonitorIntegrationTests`) create and drop their own catalog on `(localdb)\MSSQLLocalDB` and refuse any other `DbConn`; they never use UAT. LocalDB is **not installed** on this machine (`sqllocaldb` not on PATH, no `SqlLocalDB.exe` under `C:\Program Files\Microsoft SQL Server`, no winget package). **Not run** at that point. |
| LocalDB installed, integration tests run (~08:05-08:15 IST, owner chose "Install LocalDB, then build and run") | Microsoft's `SQL2022-SSEI-Expr.exe` (Authenticode Valid, Microsoft Corporation) downloaded the LocalDB media; `SqlLocalDB.msi` (Valid, Microsoft Corporation) installed through an elevated `msiexec` (exit 0). Installed version: **Microsoft SQL Server 2025 (17.0.1000.7)**; instance `MSSQLLocalDB` created and running. The three projects were built in Debug from the current working tree (MSBuild exit 0 each). Results: **Authorization 55 passed, 0 failed** (exit 0). **SLA Monitor 41 passed, 0 failed** (exit 0). **Approval Seeding 10 failed** (exit 1): the SR and CR "flags disabled" cases, missing Reporting Manager / missing IT Head rollback, same-employee sequential approval, and three Ticket Detail approval-action cases; the IR, hidden-CR, parent-mapping and isolation cases pass. The runner prints only the test names, not the cause. **Same build of HEAD (`77273fb`, temporary detached `git worktree`, removed afterwards): the same 10 tests fail with identical names**, so these failures already exist in the committed code and are **not caused by the branch routing layer** (the uncommitted diff to `TicketService` / `TicketCreationPlanner` only adds the service branch and routing context). Root cause traced 2026-12-23 (~08:12 IST): `9e0582d` (2026-12-14) committed `ITSM.ApprovalSeedingIntegrationTests` expecting the uncommitted 2026-12-11 R10 package (`docs/06-implementation/evidence-r10-uat-localhost-20261211/R10_RELEASE_READINESS_20261211.md` §1: mandatory SR/CR approvals even when `RequiresManagerApproval`/`RequiresItHeadApproval` are `false`, plus HIGH-1/LOW-1 two distinct rows without `skipDuplicateItHead` and Manager-first selection via `ApprovalPendingSelectionRules`, which `ab62f3f` added with zero callers), whereas `HEAD` keeps flag-driven `ApprovalAuthorityRules.ResolveSeedingFlags`, `skipDuplicateItHead = true` in `TicketCreationPlanner`/`TicketService`, and `.FirstOrDefault(...)` in `TicketDetailService`/`TicketUpdateService`; additionally `MissingReportingManagerRollsBack` predates `f990746`'s `QUEUE-1` fallback (missing RM on SR seeds IT Head-only). Pending owner choice on whether to wire the R10 rules or align the tests to current `HEAD` + `QUEUE-1` behaviour. After the runs no user database remains on LocalDB. The Phase 3 exit "existing integration test projects pass where they can run" is therefore **met for Authorization and SLA Monitor, not met for Approval Seeding** (pre-existing). |
| Disposable LocalDB full rehearsal of deployment scripts (~08:14 IST) | Without touching UAT or LIVE, all three unmodified scripts in `Database/Deployments/` were exercised end-to-end against disposable catalogs on `(localdb)\MSSQLLocalDB` and then dropped: (1) wrong-DB guard on `Schema` and `Rollback` against `WrongDbName` → both refused (`Refusing to run: expected AnmolDristi or AnmolDristiDev, current is WrongDbName.`); (2) missing-table guard on `Schema` → refused (`a required ITSM or dbo table is missing`); (3) active branch-mapping precondition on `Schema` (seeded Phase E schema + 6 Phase E filtered unique indexes + active `MST_SupportMapping` row with `BranchId = 6`) → refused (`Precondition failed: active mappings carry a BranchId...`); (4) `ITSM_BranchRoutingLayer_UatLegacyBranchCleanup_20261221.sql` run #1 deactivated the row and run #2 succeeded idempotently; (5) `Schema` apply #1 created `Tickets.ServiceBranchId` + FK + `IX_ServiceBranchId`, rewrote all 6 company-wide filtered indexes (`AND BranchId IS NULL`), created all 6 `_Branch` twin indexes (`AND BranchId IS NOT NULL`), created the 3 tables and passed the post-apply guard; apply #2 was a no-op; (6) `Rollback` with enrolled-branch + `ServiceBranchId` data → refused; (7) **actual `Rollback` after clearing branch data** → succeeded (`ITSM branch routing layer schema rolled back.`), verified `MST_CompanyBranch` / `MST_RoutingPolicyStep` / `MST_BranchRoutingApplicability` = NULL, `Tickets.ServiceBranchId` = NULL, FK = 0, `IX_ServiceBranchId` = 0, `_Branch` twins = 0, and all 6 Phase E filtered unique indexes restored without `BranchId`; (8) **`Schema` re-apply after rollback** → succeeded (`Tables=3;SvcCol=4;CwIdx=6;Twins=6`); (9) `Rollback` run again twice in a row → both succeeded idempotently; disposable catalogs dropped (`0` user DBs remaining on LocalDB). **Phase 1 exit and actual rollback/re-apply verification met on disposable LocalDB.** |
| UAT state at the end of this session | Tickets 160-163 all Closed; ticket count 160, highest Id 163. Active mappings 1 (Id 12); Id 13 inactive. B0704 `BranchId` 1966. 6 active branches, 0 policy steps, 0 applicability rows. |

*Fourth UAT session, 2026-12-23 ~08:40-10:10 IST, same environment (local IIS Express against `AnmolDristiDev`; browser logged in as AHO445 by the owner). The request was "Complete all UAT test scenarios and build the report for commit and Go-Live Readiness". The one `dbo.MST_UserMaster` change (B0704 branch, moved and restored) went through the tool approval prompt. Additive: earlier rows are unchanged.*

| Step | Observed result |
| --- | --- |
| Rebuild before this session | IIS Express (started 07:22) stopped. `AnmolDristi.sln` full Rebuild, Debug: 0 errors, 33 warnings; none of the 33 is in a file added or changed by this layer (six are in older lines of `Dristi.Master.cs`, our addition there is lines 325-359). A Release rebuild also ended with 0 errors. IIS Express restarted on port 53713. |
| Unit tests after the rebuild (exit code and PASS lines counted from the run output) | ApprovalRules 27 PASS; Attachment 110; InvalidRequest 302; Reopen 50; Sla 197; SupportGroup 246; TicketClosure 24; EfInitializer exit 0. All 0 FAIL, exit 0. |
| `ITSM.NotificationTests` | 230 passed, 26 failed, exit 1. 25 failures are `Invalid object name 'dbo.UserRole'` on the disposable LocalDB test schema, 1 is "R-7 ClaimAuditorRouting.cs is not part of this notification RC". The same project built from a temporary detached worktree of HEAD `77273fb` gave the **same 230 / 26**; the worktree was removed. **Not caused by the branch routing layer; owner decision pending (see the readiness report).** |
| Regression, Create Ticket | Branch dropdown lists the 6 enrolled branches, "Corporate East (your branch)" pre-selected. |
| Regression, dry run | IR, Non-SAP Apps / Laptop/Desktop / Testing: Corporate East → agent AHO445 (trace row 3 wins); Corporate North → support group IT-HOD Group (row 13 company default wins, rows 1-12 No mapping). Same as the earlier sessions. |
| Regression, real ticket IR26120041 (Id 164) | AHO445, IR, Non-SAP Apps / Laptop/Desktop / Testing, service branch Corporate East: `AssigneeCode` AHO445, `BranchId` 6, `ServiceBranchId` 6, status New; same destination as the dry run. In Progress, Resolved (with resolution summary) and Closed all executed; SQL: status 5, `ResolvedOn` 10:02:22, `ClosedOn` 10:02:33. (One earlier attempt to resolve it was not run: the tool approval was not granted. The ticket stayed In Progress until 10:02.) |
| Admin Home hub (`ItsmAdminHome.aspx`), signed in as AHO445 | Rendered with the 7 sections in the agreed order and 25 tile links, every one carrying `?from=itsmadmin`; no error. Badges read: 8 Parent Categories, 14 Categories, 20 Sub-Categories, 17 Request Type Parents, 6 Company Branches enrolled, 14 Company IT Team members, 1 Support Agent Mapping, 2 Support Groups, Company Default Group Set, 1 SLA policy; routing order Default, applicability None. The 6-enrolled and 1-active-mapping badges match SQL at that moment. |
| Back button and postback marker | `CategoryConfig.aspx?from=itsmadmin`: the top-bar link "ITSM Admin Home" is present, the form action is `./CategoryConfig.aspx?from=itsmadmin`, and after a postback (Add mapping with nothing chosen: "Select a parent category.") the link and the form action are still present. `CompanyBranchConfig`, `SupportGroupConfig` and `RoutingPolicyConfig` with the marker: each loads without error and shows the link. |
| Pages after the rebuild | `CategoryConfig`: Support Agent Mapping grid with a Scope column and 27 picker elements; the add bar has a scope list "Company-wide" plus the 6 enrolled branches, for agents and for groups. `CompanyBranchConfig`: 31 `MST_Branch` rows, 6 Enrolled. `RoutingPolicyConfig`: 15-row order table and 9-row applicability table. `SupportGroupConfig`: 3 group rows. No error on any. |
| Phase 4 refusal, wrong permission | Switch User to B0704 (not a config admin): `RoutingPolicyConfig.aspx` → Access denied, "Required permission: ITSM.ApprovalConfig.Manage"; `CompanyBranchConfig.aspx` and `CategoryConfig.aspx` → Access denied, "Required permission: ITSM.CategoryConfig.Manage". Returned to AHO445 with `?action=return`. |
| Phase 4 refusal, wrong-branch agent | Earlier row (U-4, 2026-12-23 ~07:25). Not repeated. |
| Phase 4 refusals not observed | **Unenrolled branch posted to Create Ticket or a mapping** (the dropdown offers only enrolled branches and ASP.NET event validation rejects an injected value; the planner rule is covered by test `SB-03b`, not by a UI run) and **invalid policy list** (the Routing Policy page builds the list; covered by tests `BR-09` to `BR-09d`, not by a UI run). |
| U-1, real ticket with no branch enrolled | Company Branches: all six branches deactivated one at a time with the confirm dialog (SQL: 0 active rows, 6 rows kept). Create Ticket: no "Branch where the work is needed" control (DOM query: no select, no label text). AHO445 created IR26120042 (Id 165; IR, Non-SAP Apps / Laptop/Desktop / Testing): `AssigneeCode` NULL, `SupportGroupId` **3 (IT-HOD Group)**, `BranchId` 6, **`ServiceBranchId` NULL**, status New. Re-enrolled all six with the Enrol buttons (no dialog): SQL shows still 6 rows, Ids 1-6, all active, `ModifiedByCode` AHO445, no new row. Ticket 165: Take ownership (audit 517 `Reassignment` Unassigned → AHO445, **no `ServiceBranchChange`**), In Progress (518), Resolved (519), Closed (520). **Observed: matches U-1 with a real ticket.** |
| U-3 real ticket, branch agent for a branch other than the requester's | Mapping 13 (Corporate North, Network parent, agent B0704, home branch Corporate North 1966) switched on from the grid. AHO445 created IR26120043 (Id 166; IR, Network / VPN, service branch **Corporate North**): `AssigneeCode` **B0704**, `SupportGroupId` NULL, `BranchId` 6, `ServiceBranchId` 4. **Observed: matches U-3 (service branch with a mapped branch agent → that agent) with a real ticket.** |
| U-4 second half, agent moved, real ticket | `UPDATE dbo.MST_UserMaster SET BranchId = 1959 WHERE Id = 1252 AND EmployeeCode = 'B0704' AND BranchId = 1966` (1 row; B0704 now based in Corporate East). AHO445 created IR26120044 (Id 167; same selection, service branch Corporate North): `AssigneeCode` NULL, `SupportGroupId` **3 (IT-HOD Group)**, `ServiceBranchId` 4. The mapped agent was skipped. Restored with the reverse guarded update (1 row; SQL: B0704 `BranchId` 1966). **Observed: matches U-4 second half with a real ticket** (the earlier dry run showed the skip reason "not based in the service branch"; this run did not open the trace). Ticket 167: AHO445 Take ownership (audit 528 `Reassignment` Unassigned → AHO445; `ServiceBranchId` stays 4; 0 `ServiceBranchChange` rows, which is U-8 again), In Progress (529), Resolved (530), Closed. |
| U-7, side by side | Ticket 166 before reassignment (SQL): `AssigneeCode` B0704, `BranchId` 6, `ServiceBranchId` 4, `PriorityId` 4; `TicketSlaClock` Response `TargetDue` 14:06:55, `WarningDue` 13:18:55; Resolution `TargetDue` 2026-12-25 16:06:55, `WarningDue` 11:18:55; policy 1, snapshot 106, `BreachState` Ok. Switch User to B0704 (page banner "Impersonating: Sachin Srivastava (B0704) | Original User: Kaushik Kumar Majhi"), Reassign to AHO445 (home branch Corporate East) with a reason. After (SQL): `AssigneeCode` AHO445, **`BranchId` 6 (unchanged)**, **`ServiceBranchId` 6 (was 4)**, `PriorityId` 4; **the two SLA clock rows are identical** (same `ClockStart`, `TargetDue`, `WarningDue`, policy 1, snapshot 106); audit 523 `Reassignment` B0704 → AHO445 and 524 `ServiceBranchChange` "Corporate North (4)" → "Corporate East (6)". **Observed: matches U-7 including "SLA unchanged".** Not checked in this run: the Ticket Queue branch filter after the change (it reads `BranchId`, which did not change). Cycle completed by AHO445: In Progress, Resolved, Closed (status 5, `ClosedOn` 10:08:38). |
| Test data left in UAT | Tickets 164-167 (IR26120041 to IR26120044), all **Closed**. Ticket count 164, highest Id 167. 6 enrolled branches active (Ids 1-6). Mapping 12 active, mapping 13 switched off again (SQL: Id 13 inactive; the add-then-off pattern left 11 mapping rows, highest Id 13). 0 policy steps, 0 applicability rows. B0704 `BranchId` 1966. |

Release constraints after Phases 4 and 5:

- **Schema before application** still applies.
- The Phase 3 constraint "do not enrol a branch before Phase 5 ships" is met by shipping this working tree as one release: enrolment and the Create Ticket dropdown arrive together. `CreateTicket.aspx` is the only production caller of `TicketService.CreateTicket`.
- **O-12** is open; it does not block UAT. *Answered in chat on 2026-12-21: row-level who/when fields are enough for now; no history table.*

### Phase 1 — Schema (size: M)

| Deliverable | Content |
| --- | --- |
| `Database/Deployments/ITSM_BranchRoutingLayer_Schema_<date>.sql` | DB-name guard → **precondition**: stop if any active mapping has a non-null `BranchId` (prints the Ids) → `itsm.Tickets.ServiceBranchId int NULL` + FK `dbo.MST_Branch.Id` + index → replace the six Phase E filtered unique indexes (add `AND BranchId IS NULL`) and add six branch twins → `itsm.MST_CompanyBranch` → `itsm.MST_RoutingPolicyStep` → `itsm.MST_BranchRoutingApplicability` → post-apply guards. Idempotent. No data rows. |
| `Database/Deployments/ITSM_BranchRoutingLayer_UatLegacyBranchCleanup_<date>.sql` | D-1: deactivates active mappings that carry a `BranchId` (`IsActive = 0`, `ModifiedOn`, `ModifiedByCode`), prints the Ids before and after. Guarded to `AnmolDristiDev`. |
| `Database/Deployments/ITSM_BranchRoutingLayer_Rollback_<date>.sql` | Refuses while any active branch-scoped mapping, policy row, applicability row or ticket with `ServiceBranchId` exists; otherwise drops the three tables, the column and the branch twins, and restores the original index filters. |
| EF6 | Entities `CompanyBranch`, `RoutingPolicyStep`, `BranchRoutingApplicability`; `Ticket.ServiceBranchId`; `DbSet`s; migration `2026122x…_BranchRoutingLayer` mirroring the script; update the "retired" comments on `SupportMapping.BranchId` / `SupportGroupMapping.BranchId`. |

Exit: the script runs twice cleanly on a disposable or local copy; the solution
builds; all existing `tests/ITSM.*` projects pass.

### Phase 2 — Pure rules (size: M)

| File | Change |
| --- | --- |
| `ITSM/BLL/SupportGroupRules.cs` | `IndividualMappingRow` and `GroupMappingRow` gain `BranchId`; `IndividualMappingRow` gains the agent's home branch. New `ExplainDispatch` overload taking a `RoutingContext` (service branch, ordered steps, branch-applies flag). Existing signatures call it with the default policy and no branch, so every current caller is unchanged. Branch steps: match `BranchId == serviceBranchId`, agent home branch must equal it (O-3); company steps match `BranchId == null` only. New step states: "Not evaluated by policy", "Branch routing off for this type and Parent Category". |
| `ITSM/BLL/RoutingPolicyRules.cs` (new) | Default 12-step order (§3.2 of the design); validation (no duplicates, contiguous order); resolution request type → company → default; applicability resolution (§4.5). |
| `ITSM/BLL/ServiceBranchRules.cs` (new) | Default branch for Create Ticket (home branch if enrolled, else none; no dropdown when nothing enrolled — O-8); reassign rule (new assignee's home branch differs → change; null or same → keep — O-6, O-9). |
| `tests/ITSM.SupportGroupTests/Program.cs` | Extend `DRY-01` so the 2,916 cases also pass through the new overload with the default policy, with and without a service branch, and no branch rows. Add the cases of design §7. |

Exit: all tests pass; parity case count reported in the test output (no PASS is recorded in documents unless observed).

### Phase 3 — Data access and dispatch wiring (size: M)

| File | Change |
| --- | --- |
| `ITSM/BLL/DispatchService.cs` | Load branch and company mapping rows (still filtered by company and taxonomy), the resolved policy, the applicability flag, and each candidate agent's home branch (`MST_UserMaster.BranchId` → `MST_Branch.Branch_ID` → `Id`, the resolution `TicketService` already uses). `ResolveAssignee`, `IsMappedAgent`, `ResolveFromMappings` gain `serviceBranchId` and `requestTypeId` (optional; null = today). |
| `ITSM/BLL/TicketCreationPlanner.cs` | `BeginPlan`/`Plan` accept the chosen service branch; Phase 1 validates it is enrolled and active for the requester's company; new plan step "Service branch"; `PlanDestinationAndApprovals` passes the routing context. |
| `ITSM/BLL/TicketService.cs` | `CreateTicket(..., int? serviceBranchId = null)`; persists it. |
| `TicketUpdateService.cs`, `TicketDetailService.cs`, `ItsmTicketAccess.cs`, `TicketListService.cs` | Pass the ticket's `ServiceBranchId` and request type to the mapped-agent checks. List filters and SLA keep `BranchId` (O-2). |
| `TicketUpdateService.ReassignTicket` | Apply `ServiceBranchRules` after the target checks; same transaction; audit row "Service branch" old → new. Take Ownership untouched (O-9). |

Exit: with no UI yet, every ticket gets `ServiceBranchId` null and routes as
today; existing integration test projects (Authorization, ApprovalSeeding) pass
where they can run.

### Phase 4 — Admin pages (size: L)

| Page | Permission | Content |
| --- | --- | --- |
| `ITSM/UI/CompanyBranchConfig.aspx` (new) + `CompanyBranchAdminService` | `ITSM.CategoryConfig.Manage` | List `MST_Branch`, enrol / deactivate per company, audit fields. |
| `ITSM/UI/RoutingPolicyConfig.aspx` (new) + `RoutingPolicyAdminService` | `ITSM.ApprovalConfig.Manage` | Request type selector (All, IR, SR, CR); 12 steps with up/down and on/off; fixed footer (company default, fail closed); Reset to default; request type × Parent Category applicability grid. Whole-list save in one transaction. |
| `CategoryConfig.aspx` / `SupportGroupConfig.aspx` + `SupportMappingAdminService` / `SupportGroupAdminService` | unchanged | Scope selector on agent and group mappings ("Company-wide" or an enrolled branch); refuse an agent mapping whose home branch differs (O-3); grid shows scope. Stop forcing `BranchId = null` only when a branch is chosen. |
| `Dristi.Master` | — | Menu entries gated by the same permissions as the pages. |

Exit: manual UAT walkthrough of each page; refusal paths checked (wrong
permission, unenrolled branch, wrong-branch agent, invalid policy list).

### Phase 5 — Requester and agent surfaces (size: M)

| Page | Change |
| --- | --- |
| `CreateTicket.aspx` | "Service branch" dropdown: enrolled branches, default home branch, hidden when none are enrolled (O-8). |
| `RoutingDryRun.aspx` + `RoutingDryRunService` | Service branch selector; trace shows the effective policy, B-steps and applicability reason. |
| `TicketDetail.aspx` | Shows service branch next to home branch; history shows service-branch changes from reassignment. |

Exit: UAT scenarios of §4 pass, observed and recorded with dates.

### Phase 6 — Release (size: S, gated by D-2)

1. UAT: schema script (and D-1 cleanup) on `AnmolDristiDev` → UAT app publish →
   scenarios of §4 → record results.
2. LIVE (only after D-2 and a named authorisation): backup confirmation → schema
   script on `AnmolDristi` → Release publish to `D:\DeployPackages-LIVE` → deploy
   by the release owner → post-deploy checks: Routing Dry Run for IR/SR/CR with and
   without a branch shows the same destination as before (IT HOD Group); Create
   Ticket shows no dropdown until branches are enrolled.
3. Rollback: redeploy the previous package, then the rollback script (it refuses
   while branch data exists).

---

## 4. UAT scenarios (to be executed and recorded in Phase 5/6)

| # | Setup | Expected |
| --- | --- | --- |
| U-1 | No branches enrolled | No dropdown on Create Ticket; routing identical to before. |
| U-2 | Enrol two branches; no branch mappings | Dropdown defaults to home branch; routing identical to before. |
| U-3 | Branch agent mapping on a Parent Category for branch A (agent based in A) | Ticket with service branch A → that agent; service branch B → company-wide path. |
| U-4 | Same, agent based in another branch | Mapping save refused; if the agent moves later, routing skips them. |
| U-5 | Applicability off for (IR, that Parent Category) | IR goes company-wide; SR still uses the branch agent. |
| U-6 | Policy for CR with all branch steps off | CR ignores branch mappings. |
| U-7 | Reassign to an agent of another branch | `ServiceBranchId` changes, audit row present; `BranchId`, SLA, list filter unchanged. |
| U-8 | Take Ownership by a group member of another branch | `ServiceBranchId` unchanged. |
| U-9 | Routing Dry Run for U-3…U-6 | Same destination as the real ticket, with the reasons shown. |

---

## 5. Risks

| Risk | Mitigation |
| --- | --- |
| UAT legacy "Corporate East" rows silently become branch-only. | Precondition in the schema script plus decision D-1. |
| App deployed before the schema script → EF errors on every ticket query. | Release order fixed in Phase 6; post-apply guards in the script. |
| A branch is enrolled before Create Ticket offers the dropdown, so creation is blocked with "Select the service branch". (Added 2026-12-21 during Phase 3.) | Ship Phases 4 and 5 together, or keep branches unenrolled until Phase 5 is deployed (§3.0). *Phases 4 and 5 were written together on 2026-12-21; ship them as one release.* |
| Policy saves keep no history of the previous order (O-12 pending). (Added 2026-12-21 during Phase 4.) | Row-level created fields; Routing Dry Run before and after a change; decide O-12 before LIVE if history is required. *O-12 answered 2026-12-21: row-level fields are enough for now.* |
| Post-creation checks disagree with creation routing. | Single rule implementation (`ExplainDispatch`) used by both; Phase 2 tests cover `IsMappedAgent`. |
| Admins misconfigure the policy and route everything to the default group. | Fixed footer, Reset to default, Routing Dry Run preview before save. |
| `dbo.MST_Branch` is shared with HRMS/VMS. | Read-only use; no changes to that table. |

---

## 6. Not done by this plan

No code, script, data change, build, test run, commit, or deployment was
produced. LIVE and UAT were only read.

*(This was true when the plan was written. Later local, uncommitted work is
recorded in §3.0.)*
