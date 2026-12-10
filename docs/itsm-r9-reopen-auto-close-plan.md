# ITSM R9 — Requester Re-Open / 72-Hour Auto-Close Plan

| | |
| :--- | :--- |
| **When** | 27 November 2026. Corrected the same day against `docs/itsm-r8-r10-freebuff-review.md`. |
| **Branch observed** | `cursor/itsm-category-order-filters` @ `fdb3cf64a07ce7256b96def765d2e81a4e357d5d` |
| **Tree** | Working tree, including uncommitted R1–R7 files. This plan does not treat that work as tester-accepted. |
| **Review** | FreeBuff, 27 November 2026. Verdict: **PASS WITH CONDITIONS**. Not ready to implement as first written. Finding IDs and decision IDs are different. Finding R9-1 is blocked by decision ACTOR-1. They are not one identifier. |
| **This document** | Planning only. No source, schema, or data change is authorized by it. |

## Labels

| Kind | Meaning |
| :--- | :--- |
| **Inspected** | Present in the working tree cited below |
| **Approved** | Stated in the R9 planning request |
| **Specified** | Written in `docs/05-data-architecture/phase-1-schema.md` §5.5 or `docs/06-implementation/technical-guidelines.md`. May differ from code |
| **Proposed** | Design in this plan. Not implemented |
| **Open** | Not settled by the approved text, the repository, or the FreeBuff review |

The first draft used one deadline rule on reopen (`ResolvedOn + 72 hours` when `AutoCloseDue` is null) and a different rule in the job (skip null). That disagreement is finding R9-2. It is withdrawn. One expression, still unset, is decision LATE-1.

## 1. Requirement and scope

**Approved.**

- The requester may reopen a resolved ticket within 72 hours.
- Otherwise the ticket automatically closes after 72 hours in the Resolved state.
- The 72 hours are elapsed hours. This plan does not convert them to business hours.

In scope later: a persisted window, a requester-only reopen into the state the code already uses, a reliable closer that does not depend on someone opening a page, and separation from R7 SLA monitoring.

CSAT capture is not in the approved R9 text. It is out of scope (section 12) even though the schema describes it.

Page-load monitoring is not this closer. Section 4.4 states the limitation. It is not a delivery option.

## 2. Current repository findings

### 2.1 State machine

**Inspected.** `TicketWorkflow` map:

| From | To |
| :--- | :--- |
| New | In Progress, On Hold, Cancelled |
| In Progress | Resolved, On Hold, Cancelled |
| On Hold | In Progress, Cancelled |
| Resolved | Closed, In Progress |
| Pending Approval | Cancelled |

`Closed`, `Cancelled`, and `Rejected` are seeded with `IsTerminal = true`. `Resolved` is seeded with `IsTerminal = false` (`Migrations/Configuration.cs`). There is no `Reopened` status. There is no edge from Closed back to In Progress. A ticket the job has closed is not reopened by this requirement.

**Inspected.** `TicketActionPolicy.AllowedTargetNames` is the actor rule. `ChangeStatus` uses it, not the map alone. There is no system-actor branch (finding R9-1).

- Assignee on Resolved: no targets.
- Requester on Resolved: `Closed` and `In Progress`.
- Anyone else, including a user who only has `ITSM.Ticket.View`: no targets.
- Reopen (`Resolved` → `In Progress`) requires a non-empty reason of at most 1000 characters.
- The code comment in that branch says `ResolutionText` and `ResolvedOn` stay, and that there is no stored SLA to restart.

**Inspected.** There is no 72-hour comparison anywhere in `TicketUpdateService` or `TicketActionPolicy`. A requester can move Resolved → In Progress or Closed on day 30. `TicketActionPolicy`'s own header says "no invented reopen day count".

**Inspected.** `ChangeStatus` sets `ResolvedOn = DateTime.Now` on each transition to Resolved, and `ClosedOn = DateTime.Now` on a transition to Closed. `Ticket.ClosedOn`'s comment says the column is "after CSAT or 72-hour auto-close", but no method assigns `CsatScore` or `CsatFeedback`. The detail page only displays them when a value is already present (`pnlCsat`).

**Finding R9-10.** Keeping `ResolutionText` and `ResolvedOn` on reopen is the current code and stays the proposed intent: those fields describe the last resolution while the ticket is back in progress. R8’s resolution file is tied to that history. Reopen does not delete the file. What a later resolve does to that file is R8 decision R8-1-RULE.

**Specified, not implemented.** `phase-1-schema.md` §5.5 says a job `TicketClosureService` closes the ticket when the requester does not respond within 72 hours of `ResolvedOn`, sets `ClosedOn = ResolvedOn + 72 hours`, and leaves CSAT null. `TicketClosureService` has no type in this tree. The R7 review (`docs/itsm-r7-independent-review.md`) already records that absence.

### 2.2 Identity

**Inspected.** `TicketDetail.GetActorCode` returns `Session["WORKMAN"]`. Requester match is `TicketActionPolicy.SameCode` against `Tickets.RequesterCode` (trim, ordinal ignore case).

**Inspected.** Switch User copies the real user to `Session["Original_WORKMAN"]` and sets `Session["IsImpersonating"] = "true"`, then overwrites `WORKMAN` (`docs/security/SWITCH_USER_ARCHITECTURE.md`, `SwitchUserHelper`). ITSM never reads that marker. An allowlisted admin who switches into the requester passes the requester check today.

**Inspected.** `RequesterCode` is the employee code stored at create. It is not `Session["USERID"]`. A user whose `WORKMAN` equals `RequesterCode` is the requester even if they are also the assignee. That is identity equality, not impersonation.

**Inspected. Finding R9-1.** `TicketAuditLog.ActorCode` is required, `varchar(50)`, and the audit migration creates no foreign key. `AddAudit` refuses an actor code longer than 50. `Tickets.ModifiedByCode` is nullable and also has no foreign key, so the ticket row can store a non-user while the audit row cannot be inserted with a null actor. The detail audit grid resolves `ActorName` by a left join and falls back to the raw `ActorCode`. A sentinel such as `SYSTEM` would appear on screen as that text unless a later display rule masks it. This plan does not choose the sentinel. Decision ACTOR-1 does.

### 2.3 R7 SLA, and why it is not this timer

**Inspected.** `SlaClockService.OnStatusChanged`:

- Clocks with `StoppedAt` set are left stopped, including on a later status change. Reopen does not clear `StoppedAt` and does not start a new clock.
- Transition to `Resolved` stops the resolution clock with `StopReasonResolved`. That stop does not depend on the actor.
- Transition to `In Progress` stops the response clock only when `SlaPolicyRules.IsQualifyingSupportResponse` is true. That method returns false when the actor equals the requester, and false for an internal comment. A requester who is also the assignee does not, by that rule, stop the response clock merely by moving the ticket.
- Pause is data, not a fixed list. For clocks that are not already stopped, the service pauses when the new status name is in that policy’s `SlaPolicyPauseStatus` rows, and resumes when leaving a pause name. A stopped clock is skipped before the pause check.
- `SlaBusinessTimeCalculator` advances SLA due dates in business time. It is not used for ticket closure.
- `SlaMonitorService.EvaluateOpenClocks` / `RunMonitorPass` selects clocks where `StoppedAt` is null and `PausedAt` is null. A resolved ticket’s resolution clock is already stopped, so the monitor will not see it. `RunMonitorPass(int companyId, DateTime? now = null)` takes 200 clocks. The `now` argument is the injectable-clock precedent for finding R9-6.

**Finding R9-9.** `Closed` is not hard-coded as a pause status. Whether a given policy lists `Closed` is R7 configuration, and that configuration is still in the uncommitted working tree. This plan does not assume either answer. Required preservation:

- Do not add or remove pause names.
- Do not clear `StoppedAt` on reopen or on auto-close.
- Auto-close calls `OnStatusChanged` with the previous name `Resolved` and the new name `Closed`, and with the actor from ACTOR-1. Because the new status is not `In Progress`, the qualifying-response stop does not run. Because the resolution clock is already stopped, the pause loop does not move it.
- A response clock that is **still running** (never stopped, which includes the requester-as-assignee case above) will be paused if that policy lists `Closed`. There is no transition out of Closed, so that pause is not resumed. That is existing `OnStatusChanged` behaviour, not a new R9 rule. A test must show it. Changing it would change R7.

**Inspected.** `RunMonitorPass` is called from `TicketListService.GetOpenQueue` and `TicketDetail.BindSlaClocks`. The comment on the detail page is "Page-load monitor pass (background scheduler still deferred)." The pass is limited to the viewer’s company and to 200 clocks. `Global.asax` `Application_Start` runs a five-minute timer for `SessionHelper.CleanupStaleSessions` only. No SQL Agent job, Windows Service, Hangfire, or Quartz registration exists for ITSM closure.

**Specified.** `technical-guidelines.md` §1 prefers a SQL Server Agent job for SLA polling every 15 minutes, and names `TicketClosureService` as a long-running job that should use one context per batch. The scheduler owner is still an environment decision. This plan does not pick a host.

### 2.4 Concurrency and audit

**Inspected.** `Tickets.RowVersion` is an EF `[Timestamp]`. `LoadMutableTicket` sets the original value and requires `Ticket.CompanyId` equal to the actor’s `UserMaster.CompanyId`. Conflict text is `TicketUpdateService.ConcurrencyMessage`. Status and `TicketAuditLog` commit in one transaction.

**Inspected. Finding R9-7.** `Tickets` has an index on `StatusId` only (`InitialItsmSchema`). There is no index that seeks “Resolved and due”. A job that scans that predicate on every run has no supporting index until this requirement adds one.

## 3. Existing components to reuse

- `TicketWorkflow` edge Resolved → In Progress (reopen) and Resolved → Closed (close). Do not add a status. Do not add Closed → In Progress.
- `TicketActionPolicy` requester-only list for those two targets. Add the time check beside it; do not give the assignee those targets. Do not teach the policy a system actor. The job does not call `AllowedTargetNames`.
- `ChangeStatus` for the human reopen and the human close, including the existing reason, audit `StatusChange`, `RowVersion`, and `OnStatusChanged` call.
- `ItsmTenantContext` / `LoadMutableTicket` company match for the human path.
- `DateTime.Now`, which is what writes `ResolvedOn`. The comparison has to use that same clock. Do not mix in UTC. Tests pass an injected `now` instead of reading the clock inside the service (finding R9-6).
- Notification helper `ItsmNotification.EnqueueForEmployee` only if the owner wants a message (Open NOTE-1). The helper builds `TicketDetail.aspx?id=` only when an absolute http(s) origin is configured; otherwise it skips the notice and still allows the caller’s transaction to commit. Do not invent body text.

Do not reuse:

- `SlaMonitorService.RunMonitorPass` as the closer. It queries clocks, not tickets, and it does not run unless a person opens a queue or a ticket in that company. Its `now` parameter is the pattern to copy, not the method to call.
- `SlaBusinessTimeCalculator`, `MST_Calendar`, or `SlaBusinessHours` for the 72 hours.
- `Global.asax` session cleanup timer.

## 4. Proposed UI, BLL, DAL, and database changes

### 4.1 Window — one expression, not yet chosen

| Point | Rule | Kind |
| :--- | :--- | :--- |
| Start | `Tickets.ResolvedOn`, set in `ChangeStatus` when the new status is Resolved | Inspected column |
| Length | 72 elapsed hours. Not business hours, not SLA calendar hours, not a paused SLA clock | Approved |
| Stored deadline | New nullable `Tickets.AutoCloseDue` | Proposed. Absent today |
| The expression | **Decision LATE-1. Not chosen.** | Finding R9-2 |

**Withdrawn.** The first draft said reopen compares `now` with `AutoCloseDue`, and if that column is null falls back to `ResolvedOn.AddHours(72)`, while the job selects only non-null `AutoCloseDue`. Those are two rules. A Resolved row with a null deadline can be reopened under the fallback and never selected by the job, or the opposite, depending on which side is coded. That draft is not the design.

**Single invariant, to be filled by LATE-1 and then used by both reopen and the job.** One expression, written once. Both callers use it. It must state:

- the value written when status becomes Resolved;
- the value when status leaves Resolved (the proposed clear-to-null stays only if LATE-1 agrees);
- what reopen does when the column is null;
- what the job does when the column is null.

Null is not a “close me later” signal from the SLA clock. `OnStatusChanged` does not compute this deadline. Skip-on-null is acceptable only if LATE-1 also names a sweep or an alert for Resolved rows whose deadline is null. Until that sentence exists, the job must not be coded with a private fallback.

SLA pause and resume do not move `AutoCloseDue`. A clock that was paused and later resumed still has whatever deadline the resolve transaction wrote. The 72 hours are not re-derived from business time.

**Proposed write, subject to LATE-1.** In the resolve branch of `ChangeStatus`, after `ResolvedOn = now`, set `AutoCloseDue` from that one expression. On reopen, set the column from that same expression (clear it only if the expression says the deadline does not apply off Resolved).

**Open BACKFILL-1.** Tickets already in Resolved when this ships have a `ResolvedOn` and no `AutoCloseDue`. Backfill `AutoCloseDue = ResolvedOn + 72 hours` makes many of them immediately eligible. The first successful job would close that backlog. Alternative: backfill `max(ResolvedOn + 72 hours, deployment time + 72 hours)`, or leave the column null and let LATE-1’s null rule cover them. The owner has to choose. This plan does not close that backlog by assumption. An unfilled column plus a job that skips null closes nothing, which is the safe default until BACKFILL-1 and LATE-1 are both set.

### 4.2 Human reopen — proposed

Keep the target state **In Progress**. That is the only non-close edge from Resolved. Do not add `Reopened`. Do not reopen from Closed.

`ChangeStatus`, when `Resolved` → `In Progress`, takes `DateTime now` from the caller (the page passes `DateTime.Now`; tests pass a fixed value):

1. Actor `SameCode` as `RequesterCode`. Assignee, admin, and `ITSM.Ticket.View` stay refused.
2. `isImpersonating == false`. The UI passes this from `Session["IsImpersonating"]`. The BLL takes a boolean and does not reference `System.Web`.
3. `now` is before the deadline from the LATE-1 expression. The first draft’s “strictly before, job at or after” remains decision EQ-1, not a silent part of LATE-1. At the equal instant the two decisions must agree. This plan does not pick the equal instant.
4. Reason still required, still at most 1000 characters.
5. Set status to In Progress. Apply the LATE-1 expression to `AutoCloseDue`. Keep `ResolutionText` and `ResolvedOn` (finding R9-10). Keep any R8 resolution file (R8-1-RULE decides replacement on the next resolve, not on this reopen).
6. Existing `StatusChange` audit in the same transaction. Call `OnStatusChanged` as today. Do not clear `TicketSlaClock.StoppedAt`.

The dropdown already offers In Progress and Closed only to the requester. No new control id is required for the action. **Proposed display:** a read-only label near `pnlResolution` with the deadline, fed by `TicketDetailService` (shared with R8). Do not rename `ddlTargetStatus`, `txtResolution`, `hfStatusName`, or `hfRowVersion`.

Requester close before the deadline stays the current path (`ClosedOn = now`, and `AutoCloseDue` cleared so the job will not select the row). **Proposed, not approved:** the same impersonation refusal applies to requester close. The approved sentence is about reopen.

**Finding R9-8 and decision MANUAL-1, both open.** After the deadline and before the job, the ticket is still Resolved. The UI does not yet say that. Undefined, and not chosen:

- the badge or text that means “past the window, waiting for auto-close”;
- whether the requester still sees Close (MANUAL-1);
- whether reassign and priority override, which work today because Resolved is not terminal, stay available, are blocked, or stay available with a warning.

Hiding those controls in this plan would decide MANUAL-1 and the assign/edit question. They stay as they are until those decisions are recorded. The server still refuses reopen once the LATE-1 expression says the window has ended, even if the dropdown was rendered earlier.

### 4.3 Auto-close — proposed mechanics, actor still open

New BLL type `TicketClosureService`. No `System.Web`.

`CloseExpired(DateTime now, int take)`:

- `now` is an argument. Production passes the host’s local `DateTime.Now`, the same convention as `ChangeStatus`. Tests pass 71:59, 72:00, and 72:01 from a fixed `ResolvedOn`. The service does not read the clock itself (finding R9-6).
- `take` is the per-run cap from decision SCHED-1. The number 200 is the SLA monitor’s cap. **Finding R9-5.** Nothing in the repository shows that 200 is enough for every tenant’s due Resolved rows. Do not copy 200 as a reasoned volume. SCHED-1 sets the cap and the drain: either loop until a run finds no eligible row, or stop at the cap and continue next run. A run that stops at the cap must record that more rows may remain. It must not report the backlog as drained.
- One transaction per ticket.
- Select only rows the LATE-1 expression marks eligible. The predicate includes status `Resolved`, a non-null deadline only if LATE-1 says null is ineligible, and `CompanyId` not null. Order by `AutoCloseDue`, then `Id`.
- **Finding R9-3. Concurrency.** Do not update by id alone. Inside the transaction, conditional update: status is still the Resolved id, `RowVersion` matches the value just read, and the deadline predicate still holds. Zero rows, or `DbUpdateConcurrencyException`: roll back that ticket only, do not retry it inside this run, leave it for the next run. Do not overwrite a reopen or a new resolve that won the row version. The human path keeps using `LoadMutableTicket` and `ConcurrencyMessage`.
- On success: status = active `Closed`, `ClosedOn` = the deadline instant (so a late job does not move the recorded close time past the window; this matches §5.5 when the deadline is `ResolvedOn + 72 hours`), `AutoCloseDue` = null, `ModifiedOn` = `now`, `ModifiedByCode` = the same actor value ACTOR-1 assigns to the audit (not a second, unnamed value).
- Audit in that same transaction: `ActionType` `AutoClose`, `OldValue` `Resolved`, `NewValue` `Closed`, `Detail` stating the 72-hour elapsed rule, `CompanyId` from the ticket, `ActorCode` from ACTOR-1. If the actor value is longer than 50, `AddAudit` refuses and the close rolls back. Do not insert the audit with the requester’s code unless ACTOR-1 says that, because the grid would show the requester as the person who closed it.
- Call `OnStatusChanged` as in finding R9-9. Do not bind a new clock. Leave `CsatScore` and `CsatFeedback` null.
- A second run does not select a row that is Closed or whose deadline was cleared.

**Poison rows.** A ticket that throws for a data reason (missing `Closed` status, actor rejected by `AddAudit`, null company that slipped the predicate) must not abort the rest of the batch and must not sit at the head of every later batch with no signal. Per ticket: catch, roll back that ticket, record ticket id and exception type on the run record, continue. Do not auto-close a poison row by skipping its checks. If every row in the cap fails, the run record says the cap was consumed by failures and does not say the backlog is empty. The next run may see the same rows; the run record is how an operator sees that. No silent drop.

**Decision ACTOR-1, blocking finding R9-1.** The plan does not name the actor. The owner’s answer must include all of:

- the exact `ActorCode` stored, at most 50 characters;
- whether a real `MST_UserMaster` row is seeded (the audit column has no foreign key today; a later foreign key would reject a sentinel);
- that `ModifiedByCode` stores that same value;
- that `TicketActionPolicy` is not given a bypass for this value;
- how the audit grid shows it (raw `ActorCode`, or a mask). A raw sentinel is visible to users because the join falls back to `ActorCode`.

The human `ChangeStatus` path is not the job entry.

### 4.4 What page-load cannot be

**Limitation, inspected. Finding R9-4.** A close that runs only inside `TicketDetail.Page_Load` or `GetOpenQueue`:

- never runs if nobody opens ITSM;
- runs only for the company of the person who opened the page;
- stops after 200 rows when wired like `RunMonitorPass`, with no “more work” signal;
- does not run while the app pool is idle.

That is not a reliable auto-close, and it is not the design. `Global.asax` does not become the host. Its timer expires idle sessions.

**Decision SCHED-1, still open.** The host is one of: SQL Server Agent (the guidelines’ preference for the SLA poller), a Windows Service, or another external scheduler the owner names. The decision also sets cadence, the cap, loop-until-drained versus next-run continuation, and the run record (rows closed, rows skipped for concurrency, rows failed, whether the cap stopped the run early). “A timer somewhere” is not an answer. R7’s SLA poller, if it gets a host, should be a second step on that same host, not a second product. This plan does not create the host.

A page may show Closed after the job has run. That refresh is not a substitute for the job.

## 5. Proposed workflow and transaction / audit behaviour

```
In Progress --(assignee, resolution text)--> Resolved
        AutoCloseDue set by the LATE-1 expression
        R7 resolution clock stops (existing)
        Response clock stops only if the actor is not the requester

Requester, inside the window, not impersonating, reason
        --> In Progress
            AutoCloseDue set by the same expression
            ResolutionText, ResolvedOn, and any R8 file stay
            Stopped SLA clocks stay stopped

Requester close, inside the window (MANUAL-1 may remove this after the window)
        --> Closed, ClosedOn = now

Job, LATE-1 says due, status still Resolved, row version matches
        --> Closed, ClosedOn = deadline
            ActorCode and ModifiedByCode = ACTOR-1
```

After reopen, the next resolve writes a new `ResolvedOn` and a new deadline from the same expression. That is a new window.

Near the deadline, the requester post and the job both need the row version. One commits. The other gets the concurrency failure or sees a status that is no longer Resolved. Neither writes a second close.

After the deadline, reopen is refused even if the job has not run yet. The ticket stays Resolved until the job, and the UI treatment of that wait is R9-8 / MANUAL-1.

Idempotency is the conditional update plus clearing the deadline. Audit is inserted only in the transaction that changes the status.

## 6. Tenant and authorization controls

| Action | Who |
| :--- | :--- |
| Reopen | `WORKMAN` equals `RequesterCode`, `IsImpersonating` is not true, company on the ticket equals the actor company, status is Resolved, `now` is inside the LATE-1 window. |
| Manual close | Same person and company rules as today, plus the proposed impersonation refusal. After the deadline, MANUAL-1. |
| Auto-close | No session. The job loads by ticket id, writes `Ticket.CompanyId` on the audit, and does not accept a company id from a page. It must not be a public WebMethod. Two tenants due in one run each close under that ticket’s own `CompanyId`. The job does not close a row in company B because a user in company A opened a page. |
| Agent / admin | Cannot reopen by permission. `ITSM.Ticket.View` stays view-only. Switch User cannot satisfy the requester check. |
| Assignee who is also the requester | Allowed to reopen inside the window. Their resolve does not count as a qualifying support response for the R7 response clock (finding R9-9). |

`LoadMutableTicket` already blocks a null `CompanyId`. The job uses the same block: no company, no close, and the row is a recorded skip, not a poison retry loop that aborts the batch.

## 7. Migration considerations

- Add nullable `AutoCloseDue`. No backfill until BACKFILL-1 is decided.
- **Finding R9-7.** The index is part of this requirement, not a later optional tuning change. Proposed: nonclustered `(AutoCloseDue, StatusId)` filtered to `AutoCloseDue IS NOT NULL`, with `CompanyId` and `Id` included. There is no measured row count to justify deferring it. Selectivity still has to be confirmed by the DBA when the script is reviewed. This plan does not create the index.
- Down migration drops the index and the column. Do not delete audit rows. Do not rewrite historical `ClosedOn`.
- Do not mark Resolved as terminal.
- **Order with R8.** R8’s `AttachmentPurpose` EF migration is applied first. R9’s migration is second. Neither script contains `USE`. `TicketDetailService` and `TicketDetailDto` are edited once, for the deadline label and for R8’s `HasResolutionAttachment`.
- Scheduler deployment is an environment change. It waits on SCHED-1.
- R7 pause-status rows are not migrated by R9.

## 8. UAT scenarios

| Case | Expected | Finding |
| :--- | :--- | :--- |
| Requester reopens inside the window with a reason | In Progress. Deadline follows LATE-1. Audit `StatusChange`. `ResolutionText` and `ResolvedOn` still present. R8 file still listed. Resolution clock still stopped. | R9-10, R8-6 |
| Injected clock at 71:59, at the equal instant, and at 72:01 | 71:59 does not close. The equal instant matches EQ-1. 72:01 closes. Same expression on reopen and on the job. | R9-6, R9-2, EQ-1 |
| Resolved row with null `AutoCloseDue` | Matches LATE-1: selected, or reported as excluded by the named sweep or alert. Not an accidental disagreement between reopen and the job. | R9-2 |
| Agent edit or requester reopen in the same instant as the job | One commit. The loser keeps its row version failure or sees the winner’s status. No second close. | R9-3 |
| Backlog larger than the cap | Every eligible row is eventually closed, and a capped run records that it stopped early. | R9-4, R9-5 |
| One ticket throws (bad actor, missing Closed status) | That ticket rolls back and is listed on the run record. Later tickets in the batch still run. The run does not claim an empty backlog. | Poison row |
| Two tenants due together | Each row’s audit `CompanyId` is that ticket’s company. No cross-tenant close. | |
| Audit grid for a job close | Actor matches ACTOR-1, including mask versus raw sentinel. | R9-1 |
| No browser opened for a day | The scheduled host still closed due tickets. A page-load pass is not this test. | R9-4 |
| Reopen a ticket the job already Closed | Refused. Closed is terminal. The review’s “reopen after auto-close” case is this negative test, not a new transition. | Approved scope |
| Requester reopens at or after the deadline, job not yet run | Reopen refused. UI matches R9-8 / MANUAL-1 once those are decided. Until then, the server refusal is the test, not a new badge. | R9-8 |
| Assignee, admin, Ticket.View, or Switch User reopens | Refused. | |
| Requester is also the assignee, then the ticket is resolved and later auto-closed | Response clock was not stopped merely because the requester moved the work. Auto-close does not restart it. If the policy lists Closed as a pause name, a still-running response clock pauses and stays paused. | R9-9 |
| Reopen, then agent resolves again | New `ResolvedOn`, new deadline from the same expression. Previous resolution clock stays stopped. | |
| Requester closes inside the window | Closed, `ClosedOn` is now, job will not select the row. | |
| Null `CompanyId` | Not closed. Listed as a skip if the selector ever sees it. | |
| Weekend inside the 72 hours | Close still falls at elapsed `ResolvedOn + 72` clock hours. | |
| Page left closed for a week | Job still closes the ticket. | R9-4 |

## 9. Regression risks

- Clearing `StoppedAt` on reopen or on auto-close would restart R7.
- Using `SlaBusinessTimeCalculator` would extend the window across nights and holidays.
- Two deadline expressions (reopen fallback versus job skip) leave rows open forever or close them on reopen.
- Treating page-load `RunMonitorPass` as the closer misses idle companies and stops at 200 clocks.
- Making Resolved terminal changes reassignment and priority override. Those stay until R9-8 says otherwise.
- A system `ActorCode` shown raw, or written only on the audit row and not on `ModifiedByCode`, disagrees with ACTOR-1.
- A job host in another time zone from the app server shifts the window. Both must use the same local-clock convention.
- Editing `TicketActionPolicy` or `ChangeStatus` while R1–R7 validation is in progress changes the screen under test.
- Copying the SLA cap of 200 without a drain record drops the rest of the backlog silently.

## 10. Dependencies and unresolved decisions

| Id | Kind | Item |
| :--- | :--- | :--- |
| **SCHED-1** | Open decision | Host, cadence, cap, drain, run record. Blocks findings R9-4 and R9-5. |
| **ACTOR-1** | Open decision | Blocks finding R9-1. Value, seed, `ModifiedByCode`, policy non-use, grid mask. |
| **BACKFILL-1** | Open decision | Existing Resolved rows: close on first run, grace window, or leave null. |
| **LATE-1** | Open decision | The one deadline expression, including null. Blocks finding R9-2 and bounds R8 upload eligibility (R8-6). |
| **EQ-1** | Open decision | Who wins the equal instant. Not business hours. |
| **MANUAL-1** | Open decision | Requester Close after the deadline, before the job. This is not finding R9-8. |
| **Finding R9-8** | Open, no separate decision ID | Badge or text for “past the window, waiting for auto-close”, and whether reassign and priority override remain. Not chosen. Not the same ID as MANUAL-1. |
| **NOTE-1** | Open decision | Whether auto-close calls `ItsmNotification`. |
| **Dependency R7** | Preservation | `OnStatusChanged` behaviour in finding R9-9, including pause data and requester-as-assignee. Pause rows are uncommitted R7 work. |
| **Dependency R8** | Shared edit | `TicketDetail`, `TicketDetail.aspx.cs`, `TicketDetailService`, `TicketDetailDto`. R8 migration first. File fate on re-resolve is R8-1-RULE. |
| **Dependency R10** | Display only | If ACTOR-1 is a sentinel and R10’s audit stores an employee code, the grid shows both kinds of actor. R10-7 does not add a role name. R9 does not let the ITSM Manager role pass the requester check. |
| **Non-goal** | CSAT | Columns and a display panel exist. No writer exists. |

## 11. Implementation sequence

After R1–R7 tester acceptance, and after SCHED-1, ACTOR-1, BACKFILL-1, LATE-1, EQ-1, and MANUAL-1 / R9-8 are answered. Review order: R10, then R8, then R9. EF order: R8 migration, then this one.

1. Column and filtered index in an unexecuted EF migration and DBA script. Backfill only as BACKFILL-1 decided.
2. Resolve and reopen call the one LATE-1 expression. Manual close clears the deadline. `now` is a parameter.
3. `TicketClosureService`: conditional row-version update, per-ticket transaction, poison-row run record, ACTOR-1 on both audit and `ModifiedByCode`. No page call.
4. Deadline label on the shared detail DTO. No new badge until R9-8 is decided.
5. Scheduler step from SCHED-1, separate from `SlaMonitorService`. Prove a ticket closes while no browser is open.
6. Tests in section 8, including the injected boundary and the still-running response clock, without a live database unless a later task authorizes one.

## 12. Explicit out of scope

- Business-hour or calendar 72 hours.
- A new status, a reopen of Closed / Cancelled / Rejected, or an assignee reopen.
- Restarting R7 clocks, editing pause-status rows, or treating `Closed` as a hard-coded pause.
- CSAT entry.
- Page-load as the production closer.
- Editing `Global.asax` session cleanup.
- Choosing the scheduler host inside this plan.
- Running SQL or closing any real ticket.

## 13. Implementation readiness

**Not ready.**

### Blocking owner decisions

- SCHED-1, ACTOR-1, BACKFILL-1, LATE-1, EQ-1, MANUAL-1, NOTE-1
- Finding R9-8 (badge, and reassign / priority override after the deadline). No decision ID was assigned to it.

### Blocking technical corrections

Specified above. An implementation that omits them is not acceptable.

- One deadline expression shared by reopen and the job (the text of it waits on LATE-1; two expressions do not ship)
- Conditional update on status plus `RowVersion`; no inline retry; next run picks the loser up
- Injectable `now` on `CloseExpired` and on the human boundary check
- Index in this requirement’s migration
- `ModifiedByCode` and `ActorCode` both carry ACTOR-1
- Poison row isolated, recorded, and not described as a drained backlog
- `OnStatusChanged` preservation in finding R9-9
- `ResolutionText`, `ResolvedOn`, and the R8 file retained on reopen
- No page-load closer

### Accepted documented limitations

- Page-load SLA monitoring remains company-scoped, capped, and idle when nobody opens a page. It is not auto-close.
- `Global.asax` remains session cleanup.
- R7 pause membership for the name `Closed` is data, and that data is not an accepted R7 baseline.
- Null `AutoCloseDue` closes nothing until LATE-1 and BACKFILL-1 say otherwise.
- A sentinel actor with no user row will display as raw text unless ACTOR-1 requires a mask. The audit column has no foreign key today.

### Required tests before implementation approval

Section 8, especially the injected 71:59 / equal / 72:01 cases, the null-deadline case, the concurrency case, the over-cap drain, the poison row, the no-browser run, the requester-as-assignee clock, and the refused reopen from Closed.

### R1–R7 tester acceptance

Required before editing `ChangeStatus`, `TicketActionPolicy`, `TicketDetail`, or `TicketDetailService`, and before treating R7 pause rows as final for finding R9-9.
