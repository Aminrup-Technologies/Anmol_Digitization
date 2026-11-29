# ITSM R10 — ITSM Manager / Configurable Approvals Plan

| | |
| :--- | :--- |
| **When** | 27 November 2026. Corrected the same day against `docs/itsm-r8-r10-freebuff-review.md`. |
| **Branch observed** | `cursor/itsm-category-order-filters` @ `fdb3cf64a07ce7256b96def765d2e81a4e357d5d` |
| **Tree** | Working tree, including uncommitted R1–R7 files. This plan does not treat that work as tester-accepted. |
| **Review** | FreeBuff, 27 November 2026. Verdict: **PASS WITH CONDITIONS**. Not ready to implement as first written. |
| **This document** | Planning only. No source, schema, or data change is authorized by it. |

## Labels

| Kind | Meaning |
| :--- | :--- |
| **Inspected** | Present in the working tree cited below |
| **Approved** | Stated in the R10 planning request |
| **Specified** | Written in `docs/05-data-architecture/phase-1-schema.md` §4.2 and §5.3. May differ from code |
| **Proposed** | Design in this plan. Not implemented |
| **Open** | Not settled by the approved text, the repository, or the FreeBuff review |

The first draft said a new SQL script could insert `dbo.Role` if the key was absent. That path is not in source control. Finding R10-1 replaces it. Decision IDs from the review replace the first draft’s colliding names: FreeBuff AUTH-1 is the approval-tab grant, FreeBuff UI-1 is the manager capability set, and FreeBuff QUEUE-1 is coverage when the manager is absent. This plan’s earlier QUEUE-1 (the grant) is now AUTH-1. This plan’s earlier SCOPE-1 is R10-SCOPE.

## 1. Requirement and scope

**Approved.**

- Roles that exist today: ITSM Agent and ITSM Admin.
- Add ITSM Manager.
- The manager approves Service Requests and Change Requests.
- Approval authority and workflow are driven by configurable rules.
- Existing Agent and Admin behaviour must remain.

**What “configurable” means in the code that exists today (finding R10-5).** It means two flags on `MST_RequestType` and one active global IT Head row. It does not mean per-company or per-category routing. Decision R10-SCOPE asks whether R10 should grow into that second meaning. Until the owner picks it, the delivered scope of this plan is the role and its grants only. Approval precedence, approver identity, and the configuration screen stay as they are (decision WHO-1 option A). Option B, where role holders become approvers, is not designed.

This plan does not add approval stages, escalation chains, or a return-for-information status. Those are not in the approved text and they are not in the code. Where the repository and the schema disagree, both are recorded and the choice stays open.

The new role, under option A, does not change who can approve. A person approves because `TicketApprovals.ApproverCode` is their employee code, not because they hold `ITSM_Manager`.

## 2. Current repository findings

### 2.1 Roles are global keys, not company or branch rows

**Inspected.** Permission scripts resolve roles by `RoleKey`, never by a company id:

| RoleKey | Where it is used |
| :--- | :--- |
| `ITSM_Agent` | `AnmolDristi/Database/itsm_role_permissions.sql`, `itsm_phase1b_permissions.sql` |
| `ITSMAdmin` | Same files, plus `itsm_category_admin_permissions.sql` and `itsm_r7_sla_tat.sql` |

`RoleList.aspx.cs` reads `RoleId, RoleKey, RoleName, IsSystem` from `dbo.Role`. No company or branch column is selected. Grants are `dbo.RolePermission` rows.

**Finding R10-1.** The ITSM SQL never inserts `dbo.Role` and never creates it. `RoleList.aspx.cs` creates a role only by calling `dbo.usp_CreateRole` with `@RoleKey`, `@RoleName`, `@IsSystem`, `@CreatedBy`, and output `@OutRoleId`. Updates call `dbo.usp_UpdateRole`. No file under `Database/` or `ITSM/DAL/Migrations` defines `dbo.Role` or `usp_CreateRole`. Column lengths are not in Git. A script that `INSERT`s into `dbo.Role` with a guessed column list is not reproducible. On a database where someone already created a similarly named role by hand, a local test can pass and a clean database can fail.

**Inspected.** `ITSM_TicketView_Permission.sql` comments that an "ITSM Manager role" should receive `ITSM.Ticket.View`. There is no `INSERT`, no `usp_CreateRole` call, and no `RoleKey` for it. Agent and Admin key spellings do not match (`ITSM_Agent` versus `ITSMAdmin`). Decision KEY-1 remains open. The proposed key `ITSM_Manager` is still only a proposal. It must be checked against the live `RoleKey` length before use, because that length is not in Git (finding R10-6).

**Finding R10-6. `IsSystem`, not chosen.** `RoleList.aspx.cs` hides the Delete button when `IsSystem` is true and refuses a posted delete with “Cannot delete system roles!”. The delete that does run is `DELETE FROM dbo.Role WHERE RoleId = @r`. A foreign key from `RolePermission` or `UserRole` makes that statement throw, and the page shows the exception text. `IsSystem = 1` therefore blocks the Role List delete. `IsSystem = 0` does not. The procedure body that might also block delete is not in Git. This plan does not pick the bit.

**Inspected grants that must stay.**

| Permission | ITSM_Agent | ITSMAdmin |
| :--- | :--- | :--- |
| `UI.ITSM_Module.View`, `UI.ITSM_TicketList.View`, `UI.ITSM_CreateTicket.View`, `ITSM.Ticket.View` | Yes | Yes |
| `ITSM.Queue.View` | Yes | Yes |
| `UI.ITSM_ApprovalConfig.View`, `ITSM.ApprovalConfig.Manage` | No | Yes |
| `ITSM.Approval.View` | No | Yes (`itsm_phase1b_permissions.sql`) |

The Agent exclusion of ApprovalConfig is an explicit comment in `itsm_role_permissions.sql`. Category, support-group, and SLA admin scripts grant further keys to `ITSMAdmin` only. This plan does not change those grants. The admin grant of `ITSM.Approval.View` stays. Decision AUTH-1 is only whether the new role receives that key as well.

Company isolation is not on the role. `ItsmTicketAccess.CanViewTicket` and `LoadMutableTicket` require `Tickets.CompanyId` to equal the actor's `UserMaster.CompanyId`. A global role does not open another company's ticket.

### 2.2 Who actually approves today

**Inspected.** "Manager" in the workflow is not a role. `TicketService.CreateTicket`:

- Reads `MST_RequestType.RequiresManagerApproval` and `RequiresItHeadApproval`.
- Manager row: `ApprovalLevel = "Manager"`, `ApproverCode = requester.ReportingManagerCode`, status `Pending`.
- IT Head row: `ApprovalLevel = "ItHead"`, `ApproverCode` from the single active `itsm.MST_ApprovalConfiguration` row (`ResolveActiveItHead`). The filtered unique index `UIX_MST_ApprovalConfiguration_IsActive` allows one active row. The table has no `CompanyId` and no `BranchId`.
- If the reporting manager and the IT Head are the same employee, the IT Head row is skipped (`skipDuplicateItHead`).
- If the requester is the reporting manager, or is the IT Head, create throws a separation-of-duties exception.
- Initial status is `Pending Approval` when either flag is on, otherwise `New`.

**Specified, different from code.** `phase-1-schema.md` §5.3 says the IT Head approver is resolved from branch-level or plant-level configuration, and that the Manager acts in `~/ITSM/UI/ApproveTicket.aspx`. There is no `ApproveTicket.aspx` in the tree. Approval buttons are `btnApprove` and `btnReject` on `TicketDetail.aspx`. The code's IT Head is one global employee. This plan does not invent branch rows to close that gap (decision HEAD-1 stays open and unresolved).

**Inspected configuration UI.** `ApprovalConfig.aspx` is gated by `ITSM.ApprovalConfig.Manage` on load and on mutation. `ApprovalConfigurationService.UpdateRequestTypeApproval` edits the two flags on an active request type. `GetRequestTypes` is not filtered by company. A flag change applies to every company. The service also replaces the single active IT Head inside a transaction so the filtered index holds. Those methods do not write `TicketAuditLog`. A configuration change has no ticket-audit row today. This plan does not add one.

There is no rule table beyond those two bits and that one IT Head row. Precedence is hardcoded in `TicketUpdateService.ApproveTicket`: an `ITHead` row cannot be approved while a `Manager` row for the same ticket is still `Pending`.

### 2.3 How an approver finds the ticket

**Inspected. Findings R10-2 and the discovery path.**

- `TicketList.ApplyTabVisibility` shows `tabApprovals` only when the session has `ITSM.Approval.View`. `IsTabAuthorized("Approvals")` is the server gate and uses the same permission. A direct request for that tab without the permission is refused.
- `GetApprovalQueue` then keeps rows whose `ApproverCode` is the current `WORKMAN` and whose ticket company matches. The tab is not every company’s approval queue. An admin who is not the assigned approver sees an empty list. Granting the same key to another role shows that person their own pending rows, not everyone else’s.
- `tabUnassigned` and `tabMyTickets` are visible to every authenticated user (`Visible = true`, and `IsTabAuthorized` returns true). Unassigned *contents* are still filtered in the BLL. There is no separate “see unassigned” grant to give or withhold.
- `CanViewTicket` allows a pending approver of the same company to open `TicketDetail.aspx?id=` without `ITSM.Ticket.View` and without `ITSM.Approval.View`.
- **Notification link, inspected.** `ItsmNotification.EnqueueForEmployee` appends an absolute `TicketDetail.aspx?id=` link when a configured origin is http or https. Create sends that notice to `ReportingManagerCode` when manager approval is required. If the origin is missing or not http(s), the notice is skipped and the ticket still commits. The link does not require the approvals tab. It opens the detail page, where `CanApproveTicket` is the pending-row check.

Without AUTH-1, a new role that lacks `ITSM.Approval.View` has no approvals tab. The reporting manager can still open a ticket from the notification link, or from a known id, because those paths do not use the tab. That is the current discovery path. It is not a substitute for deciding AUTH-1.

### 2.4 States the code supports

**Inspected.** `TicketApproval.ApprovalStatus` is documented as `Pending`, `Approved`, or `Rejected`. No return status exists.

| Action | What the code does |
| :--- | :--- |
| Approve | Pending row for this approver becomes Approved. Optional comments, max 500. If no pending row remains, ticket status becomes `In Progress` (not `New`). Audit `Approval`. `ActorCode` is the approver’s employee code. The role name is not stored. |
| Reject | Reason required, trimmed, max 500. This row and every other pending row become Rejected. Ticket becomes `Rejected` if that status is active, otherwise `Cancelled`. Audit `Rejection` with the reason. Same actor shape. |
| Requester cancel while Pending Approval | Allowed by `TicketActionPolicy` from `New` or `Pending Approval`. Refused after any row is already Approved. Pending rows are marked Rejected with a fixed comment. |
| Return for information | No status, no method, no button. |
| Approver cancel | No method. Cancel is the requester's. |
| Admin acts on a row assigned to someone else | Refused. There is no override path. |

**Finding R10-7.** A manager who is the `ApproverCode` produces the same audit shape an admin produces today: the acting employee code, not the role. After grants change, the audit row does not by itself say which role the person held. Adding the role name into `Detail` would be a new audit shape. It is not decided. Preserving the current shape does not require a code change on option A.

**Inspected.** `CanApproveTicket` is true only when the actor is not the requester and has a pending `TicketApprovals` row. `CanProcessTicket` is the assignee only. A pending approver is not a processor. `TicketDetailService` also hides IT Head approve while the Manager row is pending.

### 2.5 Separation of requester, approver, and implementer

**Inspected.** Three different columns: `Tickets.RequesterCode`, `TicketApprovals.ApproverCode`, `Tickets.AssigneeCode`. Create blocks requester = manager and requester = IT Head. Approve and reject block requester = actor again. Dispatch sets the assignee and does not check that the assignee differs from the requester. The implementer is the assignee (and, for an unassigned group ticket, the team leader who claims or assigns). The approver does not become the assignee when they approve.

**Finding R10-4. Decision QUEUE-1, open.** Nothing in the code covers an absent approver. There is no delegate, no second manager pool, and no admin override. R9’s 72-hour window starts at Resolved, so a ticket sitting in Pending Approval is not closed by that job. This plan does not invent coverage. The owner chooses: more than one eligible approver, a delegate, an admin override with an audit shape, or an explicit wait.

## 3. Existing components to reuse

- `MST_RequestType.RequiresManagerApproval` and `RequiresItHeadApproval` as the configurable on/off rules that exist today. SR and CR approve only when those flags are on. IR stays without approval rows when its flags are off.
- `ApprovalConfig.aspx` and `ApprovalConfigurationService` for editing those flags and the IT Head. Keep `ITSM.ApprovalConfig.Manage` on `ITSMAdmin` only.
- `TicketApprovals` levels `Manager` and `ITHead`, statuses `Pending`, `Approved`, `Rejected`.
- `ApproveTicket` / `RejectTicket` transaction, mandatory rejection reason, Manager-before-IT-Head gate, separation-of-duties checks, and the move to `In Progress` when the last pending row is approved.
- `GetApprovalQueue` filtered by the caller's own approver code and company.
- `usp_CreateRole` as the only creation call present in source. Not a guessed `INSERT`.
- Grant scripts that look up `RoleKey` and `PermissionKey` and skip rows that already exist. No hard-coded role id. No `USE`.
- Company check already on ticket load. Do not add a company column to `dbo.Role`.

Do not treat the new role as a substitute for `ReportingManagerCode` unless WHO-1 option B is specified in a later plan. Option B is not specified here.

## 4. Proposed UI, BLL, DAL, and database changes

### 4.1 Role — proposed, and not an INSERT

**Finding R10-1.** Role creation, when the owner accepts KEY-1 and R10-6:

1. Confirm `dbo.usp_CreateRole` exists on the target database. If it does not, stop. Do not create the table or the procedure from this repository. Their DDL is not in Git.
2. Call `usp_CreateRole` with `@RoleKey` = the KEY-1 value, `@RoleName` = the owner’s display name, `@IsSystem` = the R10-6 bit, `@CreatedBy` = the operator identity, and capture `@OutRoleId`.
3. Verify with the same projection `RoleList` uses: `RoleId`, `RoleKey`, `RoleName`, `IsSystem` for that key. Confirm the key fits the column by the procedure succeeding, not by a length guessed here.
4. Grant permissions by `RoleKey` lookup after the procedure returns. Do not grant before the role exists.

The ITSM permission scripts today assume the Agent and Admin roles already exist and no-op the grants if the lookup returns null. A Manager script that no-ops when the role is missing would hide finding R10-1. The Manager script must fail if the key is absent after the procedure step.

No EF migration. No `UserRole` seed. Existing Agent and Admin `RolePermission` rows are not updated or deleted.

| Item | Proposed value | Status |
| :--- | :--- | :--- |
| `RoleKey` | `ITSM_Manager` | **KEY-1, open.** Length unverified. |
| `IsSystem` | Unset | **R10-6, open.** See delete behaviour in section 7. |
| Scope | Global role. Company is enforced on the ticket. Branch is not a role scope. | Inspected. A company-scoped or branch-scoped role would be a new model. Not proposed. |
| Seeded users | None | Existing assignments stay. |
| Grants copied from Admin | None | Admin keeps configuration, catalog, SLA admin, and `ITSM.Approval.View`. |
| Grants that do not wait on UI-1 | `UI.ITSM_Module.View`, `UI.ITSM_TicketList.View`, `ITSM.Ticket.View` | The comment in `ITSM_TicketView_Permission.sql` names ticket view. Module and list view are the navigation needed to open a ticket from the menu. They do not make the holder an approver. |
| Not granted | `ITSM.ApprovalConfig.Manage`, `UI.ITSM_ApprovalConfig.View`, `ITSM.Queue.View`, category, group, and SLA admin keys | Agent or Admin behaviour. |
| `UI.ITSM_CreateTicket.View` | Not in the script | **UI-1, open.** There is no inherited bundle. An ungranted key means the surface is absent. |
| `ITSM.Approval.View` | Not in the script | **AUTH-1, open.** Admin grant stays either way. The tab would show this user’s own pending rows only (`GetApprovalQueue`). |
| Unassigned tab | Already visible to every authenticated user | Not a grant. UI-1 cannot hide it with a missing permission. Contents stay BLL-filtered. |

No C# role check should replace `CanApproveTicket`. Approval stays “this employee has a pending row”. Adding a role check would block a reporting manager who does not hold the new role, or would authorize every holder against every SR. Both change current behaviour. WHO-1 option A forbids that change. Option B is a different plan.

### 4.2 Configurable rules — delivered scope versus the open decision

**Finding R10-5. Decision R10-SCOPE, open.**

| Scope | What it is | In this plan? |
| :--- | :--- | :--- |
| (a) Admin-editable single global IT Head row, plus the two request-type flags | The code. Precedence: Manager pending blocks IT Head; last approval sets `In Progress`; flags are global across companies. | This is the behaviour that must keep working. This plan does not edit it under WHO-1 option A. |
| (b) Per-company or per-category routing | Not in the schema or in `ApproveTicket`. | Out of scope until R10-SCOPE selects it and a later plan names keys and precedence. Not designed here. |

| Rule | Where it lives | Precedence already in code |
| :--- | :--- | :--- |
| Does this request type need a manager? | `RequiresManagerApproval` | If true, create a Manager row, or fail when `ReportingManagerCode` is missing. |
| Does it need an IT Head? | `RequiresItHeadApproval` | If true, create an IT Head row from the one active configuration, unless that person is already the Manager row. |
| Who is the manager approver? | `UserMaster.ReportingManagerCode` | Not the new role. **WHO-1.** |
| Who is the IT Head? | Single active `MST_ApprovalConfiguration` | Global. **HEAD-1** remains the unresolved schema-versus-code conflict. Do not invent branch rows. |
| Order | Code | Manager pending blocks IT Head approve. Reject at either level rejects the ticket and the other pending rows. |
| Effect of the last approval | Code | Status `In Progress`. Assignee is unchanged. |

`ApprovalConfig` remains the admin screen. The new role does not get that screen.

### 4.3 What is not proposed

- No new `ApprovalLevel` values.
- No escalation timer, no delegate, and no pool of “any Manager in the company” (QUEUE-1 would have to ask for those).
- No `Returned` or return-for-information status.
- No change to `TicketWorkflow` for Pending Approval.
- No rewrite of in-flight `TicketApprovals`. Flags are read inside `CreateTicket`, not again on approve.
- No branch-level IT Head.
- No change to notification text. The existing create-time link is the verified discovery path.

## 5. Proposed workflow and transaction / audit behaviour

Unchanged approval path under WHO-1 option A:

1. Create, in the existing ticket transaction: status `Pending Approval`, Manager row, IT Head row if required, audits, notification to those approver codes with `TicketDetail.aspx?id=` when an absolute origin exists.
2. The assigned approver approves or rejects on `TicketDetail`. Rejection reason stays mandatory. Approval comments stay optional. One transaction covers the approval row, any sibling pending rows, the ticket status when it changes, and the audit.
3. IT Head can approve only after the Manager row is no longer pending.
4. Last approval sets `In Progress`. The assignee works the ticket. The approver still cannot process the ticket unless they are also the assignee.
5. Requester cancel remains the only cancellation, and only before an approval has been granted.

The role procedure and the grant script are not inside a ticket transaction.

**Finding R10-7.** Audit stays `Approval` or `Rejection` with `ActorCode` = the employee who clicked. Role is not written. A manager and an admin are distinguishable only by which employee code acted, which is the same rule as today. A configuration-flag edit still writes no ticket audit row.

If QUEUE-1 later adds an admin override, that override needs its own audit sentence. This plan does not write it.

## 6. Tenant and authorization controls

| Control | Rule |
| :--- | :--- |
| Role scope | Global `RoleKey`. Not company-scoped. Not branch-scoped. |
| Ticket tenant | Unchanged. Approve, reject, and queue all go through company match. |
| Approver | The employee on the pending row. The new role is not sufficient. |
| Requester | Cannot approve or reject their own ticket. |
| Agent | Keeps the grants in section 2.1, including `UI.ITSM_CreateTicket.View` and `ITSM.Queue.View`. Does not gain ApprovalConfig. Does not gain approve unless they are the stored approver. |
| Admin | Keeps ApprovalConfig, `ITSM.Approval.View`, and every current grant. Does not gain a separation-of-duties bypass. |
| New role, option A | RBAC only. No approval behaviour change. Create-ticket and approval-tab grants wait on UI-1 and AUTH-1. |
| Implementer | `AssigneeCode`, or the group team leader for an unassigned group ticket. |
| Switch User | **Open IMP-1.** Not FreeBuff AUTH-1. Approve uses `WORKMAN`. Switch User can already act as the approver. The approved R10 text does not mention impersonation. Do not add a ban inside this plan. |

## 7. Migration and rollback

**Create**

1. Operator or script calls `usp_CreateRole` as in section 4.1. No `USE` database name. No guessed `INSERT`.
2. Idempotent grants for the keys that are not waiting on UI-1 or AUTH-1.
3. Do not insert `UserRole`.
4. Do not update Agent or Admin grants.

**Rollback**

1. Delete `RolePermission` rows for this role only for the permission keys this change inserted.
2. If any other `RolePermission` row exists for the role (added later by hand or by another script), stop. List those keys. Do not delete the role.
3. If any `UserRole` row references the role, stop. Do not delete those assignments.
4. Only if no `RolePermission` and no `UserRole` remain, delete the role row. Do not use the Role List button as the rollback. That button refuses `IsSystem = 1` and is a direct `DELETE` that fails on a leftover foreign key.
5. `IsSystem = 1` does not by itself remove grants. The SQL rollback above is the path that removes the grants this change added. It does not depend on the page allowing delete.
6. No change to `itsm.TicketApprovals`, `MST_RequestType`, or `MST_ApprovalConfiguration` on option A. In-flight approvals keep their `ApproverCode`.

If WHO-1 option B is chosen later, pending rows whose approver is a reporting manager need a backfill this document does not contain.

Do not run the procedure or the grants in this task. Do not point them at a database the tester is using.

## 8. UAT scenarios

| Case | Expected | Finding |
| :--- | :--- | :--- |
| Database where `usp_CreateRole` is absent | The documented step stops. No partial grants. | R10-1 |
| Procedure present, KEY-1 and R10-6 supplied | Role exists. `RoleList` shows that key, name, and `IsSystem`. `@OutRoleId` matches the row. | R10-1, R10-6 |
| Key longer than the live column | Procedure fails. No grant script runs. Length is not asserted from Git. | R10-6 |
| User with `ITSM_Agent` only, not the approver | Same queue as today. Approve buttons absent. A posted approve fails. | |
| `ITSMAdmin` opens ApprovalConfig | Still allowed. Flags and IT Head save as today. No new ticket-audit row for that save. | R10-5 |
| New role exists, user not assigned | No behaviour change. | |
| User assigned the new role only, not the reporting manager, option A | Ticket view in their company if `ITSM.Ticket.View` was granted. Approve still fails without a pending row. Agent and Admin grants unchanged. | WHO-1 |
| Create-ticket surface | Present only if UI-1 grants `UI.ITSM_CreateTicket.View`. Otherwise the surface is absent, not an error page. | UI-1 / R10-3 |
| Approvals tab | Hidden, and `IsTabAuthorized` refuses it, until AUTH-1 grants `ITSM.Approval.View`. Admin grant still works. If granted, the list is that user’s own pending rows only. | AUTH-1 / R10-2 |
| Reporting manager without the new role, with the flag on | Still the approver. Notification link opens `TicketDetail` when an absolute origin exists. Approve still moves the ticket toward `In Progress`. | Discovery |
| Notification origin missing | Create still commits. No notice. The id URL still works for a pending approver of that company. | |
| Requester posts approve | Refused. | |
| IT Head approves while Manager is pending | Refused. | |
| Reject with a blank reason | Refused. | |
| Reject with a reason | Ticket `Rejected`, or `Cancelled` only if Rejected is inactive. Reason in the audit and in `Comments`. Actor is the employee code. | R10-7 |
| Requester cancels after one level already approved | Refused. | |
| Same user is requester and reporting manager | Create still throws. | |
| Manager and IT Head are the same employee | One pending row. | |
| Two browsers approve the last row | One `In Progress`. The other gets the concurrency message. One approval audit for the winner. | |
| No approver available | Matches QUEUE-1 once chosen. Until then, the row stays Pending. R9 does not close it. | R10-4 |
| Cross-company ticket id | Not found. | |
| Rollback after extra grants or a user assignment | Stops and lists them. Agent and Admin rows still present. | §7 |
| Rollback of only this change’s grants, `IsSystem` either bit | Those grants are gone. The role row remains if anything else references it. | R10-6 |
| IR with both flags off | Status `New`. No approval rows. | |
| Unassigned tab for the new role | Visible, as it is for every authenticated user. Contents still follow the BLL filter. | UI-1 |

Option B has no UAT script. R10-SCOPE option (b) has no UAT script.

## 9. Regression risks

- An `INSERT` into `dbo.Role` with a guessed shape fails on a clean database or collides with a hand-created role.
- A grant script that no-ops when the role lookup is null looks successful and leaves the manager with nothing.
- Granting Admin keys would let the new role edit IT Head, catalog, groups, or SLA.
- A role check inside `CanApproveTicket` changes who can approve.
- Re-seeding request-type flags would overwrite admin configuration.
- Rebuilding `MST_ApprovalConfiguration` would violate the one-active-row index or change the live IT Head.
- Deleting the role while extra grants or user assignments exist either throws or drops work this change did not add.
- `IsSystem = 1` makes Role List refuse delete; a rollback that only tells the operator to press Delete will not run.
- Copying `USE AnmolDristiDev` from `itsm_phase1b_permissions.sql` targets that database by name.
- The working-tree `Web.config` is dirty and is out of bounds.
- Editing `ApproveTicket` while R1–R7 is under test changes `TicketDetail`. Option A does not need that edit.

## 10. Dependencies and unresolved decisions

| Id | Kind | Item |
| :--- | :--- | :--- |
| **WHO-1** | Open decision | Option A: role is RBAC only; `ReportingManagerCode` still approves. Option B: role holders become approvers. B is not designed. |
| **KEY-1** | Open decision | `RoleKey` string. Proposal `ITSM_Manager`. Length not in Git. |
| **R10-6** | Open decision | `IsSystem` 0 or 1, with the delete consequences in section 7. |
| **UI-1** | Open decision | Grant `UI.ITSM_CreateTicket.View` or not. Unassigned tab visibility is already on for every authenticated user and is not this grant. Blocks finding R10-3. |
| **AUTH-1** | Open decision | Grant `ITSM.Approval.View` to the new role or not. Admin grant stays. The tab is the caller’s own pending rows. Blocks finding R10-2. This is not the R8 Switch User question. |
| **QUEUE-1** | Open decision | Coverage when the approver is absent. Blocks finding R10-4. Not an automatic R9 close. |
| **R10-SCOPE** | Open decision | Stay on the single global row and two flags, or design per-company / per-category routing later. Blocks finding R10-5. |
| **HEAD-1** | Open decision | Schema text says branch or plant IT Head. Code is one global row. Do not invent branch rows. |
| **IMP-1** | Open decision | Whether Switch User may approve. |
| **R10-7** | Open only if the owner wants the role name in the audit | Current shape, which this plan keeps on option A, is the employee code. |
| **Return for information** | Unsupported | No status, no actor, no target state. |
| **Dependency R8 / R9** | Isolated | Option A does not edit `TicketDetail` or the closure job. Shared audit display: R9’s sentinel, if ACTOR-1 chooses one, is a different `ActorCode` from this employee-code audit. |
| **Dependency R7** | None on approval code | Approval already moves a fully approved ticket to `In Progress`, which is an existing `SlaClockService` trigger. Option A does not change that call. |

The approved sentence “Manager approves Service Requests and Change Requests” is already true when `RequiresManagerApproval` is set, and the approver is the reporting manager. It does not say the new role replaces that person.

## 11. Implementation sequence

After R1–R7 tester acceptance only if a later option edits ticket pages. Option A does not edit those pages. It still waits on KEY-1, R10-6, and a database where `usp_CreateRole` is known to exist. UI-1 and AUTH-1 may be left ungranted; the script must then omit those keys rather than guess them. QUEUE-1, WHO-1 option B, and R10-SCOPE option (b) stop this sequence.

1. Record KEY-1 and R10-6. Confirm the procedure exists. Do not start option B.
2. Procedure call plus grant script and rollback script. No database name. No user assignments. No edits to Agent or Admin grants.
3. Apply UI-1 and AUTH-1 only after those decisions, as additional idempotent grants.
4. UAT section 8 on a non-production database the owner names. Confirm a reporting manager who does not hold the new role can still approve, and an Admin can still open ApprovalConfig.
5. No EF migration and no `TicketService` or `TicketDetail` edit on option A.

Review order places this role work before R8 and R9 because it does not share their migrations. It does not establish an upload actor or an auto-close actor.

## 12. Explicit out of scope

- Replacing `ReportingManagerCode`.
- New approval levels, escalation, delegation, or return-for-information.
- Company-scoped or branch-scoped roles, and branch-scoped IT Head rows.
- Seeding or moving existing `UserRole` rows.
- Giving the new role ApprovalConfig, the Agent queue permission, or any key UI-1 / AUTH-1 has not granted.
- Changing IR so that it requires approval.
- Changing the implementer at approval time.
- Writing a ticket audit row for ApprovalConfig saves.
- Inventing `dbo.Role` or `usp_CreateRole` DDL.
- Any execution of the procedure or the grants, and any edit on the tree the R1–R7 tester is using.

## 13. Implementation readiness

**Not ready.**

### Blocking owner decisions

- WHO-1 (option B blocks this document entirely)
- KEY-1
- R10-6
- UI-1
- AUTH-1
- QUEUE-1
- R10-SCOPE (option (b) blocks any routing change; option (a) is the current code and does not by itself block a role-only script)
- HEAD-1 remains unresolved and blocks any branch IT Head work
- IMP-1
- R10-7 only if the owner wants the role name stored on the audit row

### Blocking technical corrections

- Create the role only through `usp_CreateRole`, after proving the procedure exists. No guessed `INSERT`. No DDL authored from this repository.
- Fail the grant script when the role key is missing. Do not no-op.
- Do not add a role check to `CanApproveTicket` on option A.
- Leave Agent and Admin grants, approval precedence, and the single IT Head row unchanged.
- Rollback stops when extra grants or user assignments exist, and does not depend on the Role List delete button.
- Approvals tab, if granted later, stays `GetApprovalQueue` (own pending rows) plus `IsTabAuthorized`.
- Audit continues to store the employee code.

### Accepted documented limitations

- `dbo.Role` and `usp_CreateRole` DDL, including `RoleKey` length, are not in Git. Presence of the role on any live database is unknown.
- The approvals tab is admin-only until AUTH-1. Discovery today is the notification link and `TicketDetail.aspx?id=` for a pending approver.
- The notification is skipped when no absolute http(s) origin is configured. The ticket still commits.
- Unassigned tab visibility is already universal; its rows are not.
- Pending Approval has no timeout. R9 does not close it.
- ApprovalConfig edits do not write `TicketAuditLog`.
- Schema text about a branch IT Head is not the code. HEAD-1 is unresolved.

### Required tests before implementation approval

Section 8: missing procedure, successful procedure plus verification query, create-ticket absence until UI-1, approvals tab server gate until AUTH-1, reporting manager without the new role, notification link, empty-origin skip, rollback with a handmade extra grant, and unchanged Agent and Admin approval behaviour.

### R1–R7 tester acceptance

Option A does not edit the ITSM pages under test. It still must not be executed against a database that tester is using. Any later edit to `ApproveTicket` or `TicketDetail` waits for tester acceptance.
