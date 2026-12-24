# ITSM Admin Approval-Workflow Re-trigger: As-Is and To-Be

| | |
| :--- | :--- |
| **When** | 24 December 2026 |
| **Branch** | `feature/itsm-workflow-retrigger` |
| **Status** | Implemented in the working tree and committed on the branch. Built and unit-tested locally. **Not yet verified on a running UAT site.** Not deployed to LIVE. |
| **Permission script on UAT** | The requester stated on 24 December 2026 that `ITSM_WorkflowRetrigger_Permission_20261224.sql` was executed on UAT (`AnmolDristiDev`). That is a *quoted statement*. This document records no query result from UAT. |
| **Related decisions** | WHO-1 and QUEUE-1 in `docs/itsm-r8-r10-owner-decision-register.md` are **unchanged** for ticket creation. This feature adds a correction path after creation and does not alter those rules. |

## 1. Requirement

An ITSM Admin must be able to re-trigger the approval flow of an existing ticket, from step one or for one step, to repair gaps found after ticket creation. The motivating case: a Service Request was raised while the requester's reporting manager was not mapped, or the manager's email was wrong.

## 2. As-Is

### 2.1 How the workflow exists today

- There is no workflow-definition table and no ITSM stored procedure. The "workflow" is what `TicketService.CreateTicket` writes at creation:
  - rows in `itsm.TicketApprovals` (`ApprovalLevel` `Manager` or `ItHead`, `ApproverCode`, `ApprovalStatus` `Pending`/`Approved`/`Rejected`);
  - `itsm.Tickets.StatusId` (`Pending Approval` when any approval row is seeded, otherwise `New`).
- The approver is resolved once, at creation, from `dbo.MST_UserMaster.ReportingManagerCode` (Manager) and the active row of `itsm.MST_ApprovalConfiguration` (IT Head). The rules are in `TicketCreationPlanner` and `ApprovalSeedingRules`.
- Approval mail is queued once, at creation, into `dbo.NotificationQueue`, with the address read from `MST_UserMaster.Email` at that moment.

### 2.2 The gap

| Situation at creation | What happens today | Why it cannot be repaired |
| :--- | :--- | :--- |
| Reporting manager missing, inactive, in another company, or the requester (QUEUE-1) | A Service Request gets an `ItHead` row only. The Manager row is omitted. | No code path edits or re-seeds `TicketApprovals`. Fixing the employee master afterwards does not change the ticket. |
| Manager's email wrong | The approval row is correct. The queued mail went to the wrong address. | `ItsmMailResend` can re-send a stored notice to chosen recipients. It cannot change who the approver is, and it is not a workflow action. |
| Wrong approver mapped | The ticket waits for that person. | The only exits are approve, reject, or the requester cancelling. |

- `TicketUpdateService` never writes `ApprovalStatus` other than `Approved` or `Rejected`, and never moves a ticket back to `Pending Approval`.
- `Rejected` and `Cancelled` are terminal. `TicketWorkflow` has no exit from them.

## 3. To-Be

### 3.1 Scope (confirmed with the requester during design)

| Question | Decision |
| :--- | :--- |
| Which tickets? | Only a ticket in **New** or **Pending Approval** with **no approval granted**. |
| What can the admin do? | **Restart full flow** and **Re-route a pending step**. |
| What happens to replaced rows? | They are kept with `ApprovalStatus = 'Superseded'`. |
| SLA | The existing clocks continue. |

These scope answers were given by the requester in the design session. They are not entered in the owner decision register.

### 3.2 Behaviour

**Permission.** `ITSM.Workflow.Retrigger`, granted to `RoleKey ITSMAdmin`. The page hides the card without it, and each handler checks it again on the server.

**Card.** A new "Re-trigger approval workflow (ITSM Admin)" card in the Actions section of `ITSM/UI/TicketDetail.aspx`. It shows who the ticket is waiting on now, who a restart would send it to, and the emails on file. A reason (up to 400 characters) is required.

**Restart full flow** (`WorkflowRetriggerService.RestartFlow`, one transaction):
1. Re-check eligibility against the stored status and approval rows.
2. Plan approvals with `TicketCreationPlanner.PlanApprovals`, the same code creation uses, against today's `MST_UserMaster` and IT Head configuration.
3. Mark every `Pending` row `Superseded` (with `ActionedOn` and a comment holding the reason).
4. Insert the planned rows as `Pending`.
5. Move `New` to `Pending Approval` when approvals are seeded. Write a `StatusChange` audit row and call `SlaClockService.OnStatusChanged`, so the clock pauses as it does in that status.
6. Write a `WorkflowRestart` audit row (previous and new steps, reason).
7. Queue a new `ApprovalRequested` mail per new row.
8. Refuse, with a message, when the plan is blocked or yields no approval.

**Re-route a pending step** (`RerouteStep`, one transaction): the chosen `Pending` row becomes `Superseded`. A `Pending` row of the same level is inserted for the new approver. An `ApproverReroute` audit row is written and a new approval mail is queued. The new approver must be active, have an email, not be the requester or the current approver, belong to the ticket's company (the configured IT Head is also allowed on an IT Head step), and not already hold another pending step on the ticket.

**Access.** A `Superseded` row no longer gives its approver view access, internal-note access, or closed-ticket involvement (`ItsmTicketAccess`, `TicketDetailService`, `ClosedTicketInvolvement`). Approver queues and approve/reject already filter on `Pending`, so they exclude it.

**Not changed.** Assignee, support group, priority, taxonomy, and SLA clock rows. Dispatch routing is not re-run.

### 3.3 Side-effect summary

| Area | Change |
| :--- | :--- |
| `itsm.TicketApprovals.ApprovalStatus` | New value `Superseded`. The column is `varchar(20)` and the tracked schema has no CHECK constraint. **No schema change.** UAT and LIVE constraints were not inspected. |
| `itsm.TicketAuditLog.ActionType` | New values `WorkflowRestart`, `ApproverReroute`. Labelled in the notification mail and the PDF/PNG export. |
| `dbo.Permission` / `dbo.RolePermission` | One new key and one grant, by script. |
| `dbo.NotificationQueue` | New `ApprovalRequested` rows through the existing `ItsmNotification` path. Earlier queued mail is not altered. |

## 4. Files

| Path | Change |
| :--- | :--- |
| `AnmolDristi/ITSM/BLL/WorkflowRetriggerRules.cs` | New. Pure eligibility, reason, and re-route target rules. |
| `AnmolDristi/ITSM/BLL/WorkflowRetriggerService.cs` | New. Preview, restart, and re-route. |
| `AnmolDristi/ITSM/BLL/TicketCreationPlanner.cs` | Approval planning extracted into `PlanApprovals`. Creation calls it unchanged. |
| `AnmolDristi/ITSM/BLL/TicketUpdateService.cs` | Four helpers made `internal` for reuse. |
| `AnmolDristi/ITSM/BLL/ItsmTicketAccess.cs`, `TicketDetailService.cs`, `ClosedTicketInvolvement.cs` | Superseded rows grant no access. |
| `AnmolDristi/ITSM/BLL/ItsmNotificationMessage.cs`, `TicketShareExport.cs` | Labels for the two new audit types. |
| `AnmolDristi/ITSM/UI/TicketDetail.aspx`, `.aspx.cs`, `.aspx.designer.cs` | The card, handlers, and Superseded styling. |
| `AnmolDristi/AnmolDristi.csproj` | Two new compile entries. |
| `Database/Deployments/ITSM_WorkflowRetrigger_Permission_20261224.sql` | Idempotent permission and grant script. Not run by the build. |
| `tests/ITSM.ApprovalRulesTests/*` | 14 new checks for the rules. |

## 5. Verification

| Check | Result | Basis |
| :--- | :--- | :--- |
| MSBuild of `AnmolDristi.csproj` (Debug) | Passed, no errors | Observed 24 Dec 2026 |
| `ItsmApprovalRulesTests` | 49 of 49 passed, including the 14 new | Observed 24 Dec 2026 |
| Permission script on UAT | Reported executed by the requester | Quoted statement, not re-queried |
| Rendering and clicking the card in a browser | **Not done** | MSBuild does not compile `.aspx` markup |
| Database-backed behaviour of `RestartFlow` and `RerouteStep` | **Not tested** | The service has no automated test, and no SQL was run |
| UAT or LIVE constraint on `ApprovalStatus` | **Not checked** | Repository only |

## 6. UAT acceptance steps (to be executed and recorded)

1. Deploy the build to UAT. Sign in again as an ITSM Admin.
2. Raise a Service Request for an employee with a blank reporting manager. Expect an `ItHead` row only.
3. Map the manager in the employee master. Open the ticket. Expect the card with the manager and IT Head under "A restart would send it to".
4. Restart with a reason. Expect the old row `Superseded`, new Manager and IT Head rows `Pending`, a `WorkflowRestart` audit row, and new `ApprovalRequested` rows in the mail queue.
5. Re-route the pending Manager step to another active employee. Expect `Superseded`, a new `Pending` row, and an `ApproverReroute` audit row. The superseded approver must get "not found" on the ticket.
6. Negative checks: no card after any approval, in In Progress/Resolved/Closed, or without the permission.

## 7. Known limitations and open items

- **Mail can be skipped silently.** `ItsmNotification.EnqueueForEmployee` queues nothing when the `ApprovalRequested` event is switched off in the notification matrix, when `ItsmPublicBaseUrl` is missing, or in Test mode with no test mailbox. The restart still commits. The admin should confirm the mail in the Mail tab.
- **Mail already sent is not recalled.** Earlier approval mail stays in the queue.
- **Approved tickets are out of scope.** Once any step is approved the card is hidden. Reopening those or terminal tickets is a larger design question and is not decided.
- **Routing is not re-run.** Only approvals restart. A changed category or branch mapping does not move the ticket.
- **No automated database test** exists for the two service methods. The UAT steps in section 6 stand in for it.
- **Rollback.** Revert the code. Superseded rows then show as an unknown status (pending style) in the old build and are ignored by the queue, so remove or re-label them first if rolling back after use. The permission can be removed from `dbo.RolePermission` and `dbo.Permission` by key.

## 8. LIVE deployment

Not approved or executed. Apply the permission script to LIVE (`AnmolDristi`) with the LIVE build, only after the UAT steps pass and the result is recorded.
