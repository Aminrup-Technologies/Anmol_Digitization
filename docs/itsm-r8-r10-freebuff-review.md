# ITSM R8 / R9 / R10 — Independent Review

**Reviewer:** FreeBuff (independent, read-only)
**Review date:** 2026-11-27
**Repository:** `Anmol_Digitization`
**Branch:** `cursor/itsm-category-order-filters`
**HEAD:** `fdb3cf64`
**Documents reviewed:**

| Ref | Document |
| --- | --- |
| R8 | `docs/itsm-r8-resolution-attachment-plan.md` |
| R9 | `docs/itsm-r9-reopen-auto-close-plan.md` |
| R10 | `docs/itsm-r10-configurable-approval-plan.md` |
| Governance | `docs/INDEX.md` (§8 conflicts, §9 not-in-git convention, §10 baselines) |

**Status of this artifact:** authoritative review record. It states findings, verdicts, required plan corrections, and the decisions only the product/technical owner can make. It contains **no** implementation.

---

## 1. Verdict summary

| Ref | Requirement | Verdict | Ready to implement as written? |
| --- | --- | --- | --- |
| R8 | Resolution attachment on ticket resolution | **PASS WITH CONDITIONS** | No |
| R9 | Ticket reopen + 72-hour auto-close | **PASS WITH CONDITIONS** | No |
| R10 | Manager / configurable approval routing | **PASS WITH CONDITIONS** | No |

No plan failed outright: each is grounded in the real codebase and each "Inspected" claim sampled during review was accurate with two exceptions (R8's audit-column length argument, R10's role-creation script — see R8-2 and R10-1). None is ready to implement, because each contains at least one unresolved owner decision and at least one correctness gap that would produce a defect if implemented literally.

---

## 2. Method and evidence base

The review was verification-driven, not document-driven. For every behavioural claim in the three plans, the corresponding source was read and the claim was checked against it. Two constraints applied:

1. `AnmolDristi/Web.config` was **not** read (security boundary per `AGENTS.md`), so request-size limits and the IIS deny rules are unverified here (see §10).
2. Uncommitted R1–R7 work in the working tree was treated as **neither accepted nor rejected**. Plans that build on R1–R7 are assessed against the *committed* baseline plus an explicit dependency flag, never against work-in-progress as if it were shipped.

All sampled `Inspected:` claims matched the code. The two exceptions are recorded as findings (R8-2, R10-1) rather than silently corrected, because both change what the implementer must do.

---

## 3. R8 — Resolution attachment

### 3.1 Verdict

**PASS WITH CONDITIONS.** The plan correctly identifies the attachment pipeline to reuse and correctly identifies that `Resolved` is not a terminal state. It is not implementable as written: the single-resolution-file guarantee has no enforcement, and the audit-write path cannot store a permitted filename.

### 3.2 Findings

#### R8-1 — Critical — Single-resolution-file rule is enforced only by a read-then-write race

The plan requires "at most one resolution attachment per ticket" and proposes to enforce it in application logic only: check for an existing row, then insert. There is no unique constraint and no transaction boundary that makes the check and the insert atomic.

Evidence:

- `AnmolDristi/ITSM/BLL/TicketAttachmentService.cs` → `Insert` performs the row insert directly; there is no uniqueness guard, no `UPDLOCK`/serializable hint, and no unique index behind it.
- `AnmolDristi/ITSM/BLL/AttachmentUploadService.cs` → `TryInsert` is called per file from `WriteOne`; each file is an independent check-and-insert, so two concurrent requests (two tabs, a double submit, or a retried post) both pass the "no existing resolution file" check and both commit.
- `AnmolDristi/ITSM/BLL/AttachmentUploadService.cs` → the compensating `delete` in the failure path removes the physical file only; it does not and cannot remove a competing request's row.

The concurrency failure is silent and the result is a ticket with two resolution attachments — the exact state the rule exists to prevent. Also note the plan's own replacement semantics ("new file replaces old") are undefined for the concurrent case: replace = insert-then-delete-old, which under the current ordering can delete the winner's file.

**Required plan correction.** Either (a) add a filtered unique index that expresses the rule in the schema, e.g. unique on `(TicketId)` where the row is the resolution attachment and not deleted, and translate the resulting violation into a friendly message; or (b) declare that the rule is advisory and state the acceptable outcome on race. Do not leave a hard business rule enforced by a check-then-act in application code. The plan must also state explicitly whether "replace" is *update in place* (keeps the attachment id, safest) or *insert new + soft-delete old*.

#### R8-2 — High — The audit write cannot store a filename the upload path permits

The plan asserts the audit entry for the resolution attachment fits the existing audit columns. It does not always.

Evidence:

- `AnmolDristi/ITSM/DAL/Entities/TicketAuditLog.cs` → `NewValue` is `[StringLength(200)]`; `Detail` is likewise bounded (see `AddAudit`).
- `AnmolDristi/ITSM/BLL/AttachmentValidationService.cs` → filename limit is **255** characters; `MaxBytes = 20971520` (20 MB); extension allowlist is enforced here.
- `AnmolDristi/ITSM/BLL/TicketUpdateService.cs` → `AddAudit` writes `NewValue` within the 200-character contract.

A 201–255 character filename is accepted by validation and then rejected (or truncated, depending on the write path) by the audit column. The plan's argument that the audit record "fits" is therefore inaccurate: the *typical* case fits, the *permitted* case does not.

**Required plan correction.** Specify exactly what is written: e.g. `NewValue` = attachment id or a hashed/short reference, with the full filename in `Detail`, plus explicit truncation policy for `Detail`, or a documented maximum-length check before audit write. State the behaviour when truncation occurs (never silently corrupt; the audit row must still be written).

#### R8-3 — High — The resolution path is prompt-driven, so the attachment has no defined ordering point

Resolution is requested through a `confirm()`-style prompt in the UI, then committed in one call. The plan adds a file to that flow without defining whether the file is uploaded before, during, or after the status change, and what happens if the status change fails after the file is written.

Evidence:

- `AnmolDristi/ITSM/UI/TicketDetail.aspx.cs` → the resolve action is prompt-confirmed and then calls the status change; there is no server-side staging of the resolution file.
- `AnmolDristi/ITSM/BLL/TicketUpdateService.cs` → `ChangeStatus` sets `ResolvedOn = DateTime.Now` and calls `AddAudit`; it has no attachment parameter and no participation in a file transaction.
- `AnmolDristi/ITSM/BLL/AttachmentUploadService.cs` → `WriteOne` writes the physical file before/independently of the DB insert, with compensating delete only for *its own* failure.

If resolve succeeds and the upload fails, the ticket is Resolved with no resolution attachment, silently violating the requirement. If the upload succeeds and resolve fails, an orphaned resolution attachment exists on a non-Resolved ticket.

**Required plan correction.** Choose and document one of: (a) require the attachment before the status change and block resolve without it; (b) allow resolve, then treat the attachment as a follow-up obligation with a visible "missing resolution attachment" indicator; (c) make the whole thing one server-side operation with explicit compensation on both failure directions. The plan must name which component owns the compensation.

#### R8-4 — Medium — `CanViewTicket` governs download, not attachment visibility, and the plan conflates them

The plan treats download authorization as sufficient for attachment listing/visibility.

Evidence:

- `AnmolDristi/ITSM/BLL/ItsmTicketAccess.cs` → `CanViewTicket` is the ticket-level gate used by `DownloadAttachment`.
- `AnmolDristi/ITSM/UI/TicketDetail.aspx.cs` → `BindAttachments` populates the list, and its visibility is not conditioned on the same predicate.

A user who can view the ticket always sees the attachment *names* even where download is separately refused; the plan's threat model assumes list and download are the same surface.

**Required plan correction.** State the intended model explicitly (list ⇒ download, or list allowed while download is separately gated) and confirm that the resolution attachment is not exempted from the ticket-level gate. If resolution attachments should be more restricted than ordinary attachments, that rule must be named, because `Insert`'s requester-only behaviour will not express it.

#### R8-5 — Medium — `Insert` is requester-only and does not filter by `CompanyId`

Evidence:

- `AnmolDristi/ITSM/BLL/TicketAttachmentService.cs` → `Insert` establishes the attachment for the requesting user context and does not apply a `CompanyId` predicate.
- `AnmolDristi/ITSM/BLL/TicketAttachmentService.cs` → `SaveAfterCreate` is the post-create hook the plan intends to reuse.

The plan reuses `Insert`/`SaveAfterCreate` for a manager/agent-initiated resolution attachment. That is an actor class the method was not written for, so tenant isolation for the new path rests on whatever the caller already validated — which the plan does not state.

**Required plan correction.** Name the actor classes permitted to attach the resolution file (requester only? agent? manager?) and state which predicate supplies `CompanyId` for each. If the existing requester-only behaviour is to be retained, say so and define the agent-side flow as a separate, explicitly authorized call.

#### R8-6 — Medium — `Resolved` is not terminal, so "the resolution attachment" has no stable lifecycle

Evidence:

- `AnmolDristi/ITSM/BLL/TicketWorkflow.cs` → the transition map allows leaving `Resolved` (to `Closed` and, per `TicketActionPolicy`, reopen paths).
- `AnmolDristi/ITSM/BLL/TicketActionPolicy.cs` → requester-only transitions `Closed` and `In Progress` are permitted from `Resolved`.

Because the ticket can leave `Resolved` and come back, the single-resolution-file rule needs a defined policy on re-resolution: replace, append with history, or refuse. The plan is silent, and R9 (reopen) makes re-resolution a normal, expected path rather than an edge case.

**Required plan correction.** Define re-resolution behaviour, and define what happens to the prior resolution attachment on reopen (retain as history vs. delete). This interacts directly with R9 — see §6.

#### R8-7 — Low — Validation constants are quoted without their units or consequences

`AttachmentValidationService.MaxBytes = 20971520` and the 255-character name limit are stated as facts but the plan never states whether the resolution attachment is subject to the same limits or a tighter set.

**Required plan correction.** State that resolution attachments inherit `AttachmentValidationService` limits unchanged, or specify the delta.

#### R8-8 — Low — Path-jail behaviour is not restated for the new call site

`AttachmentUploadService.WriteOne` enforces a path jail and compensating delete. The plan relies on this but does not state that the new resolution path must route through `WriteOne` rather than constructing paths itself.

**Required plan correction.** One sentence: the resolution attachment must be written only via `AttachmentUploadService.WriteOne`, never with a directly composed path.

### 3.3 Missing UAT scenarios (R8)

1. Upload a 255-character filename and confirm the audit row is written and the download still works (proves R8-2 is fixed, not merely avoided).
2. Two concurrent resolve-with-attachment submissions on the same ticket → exactly one resolution attachment exists, and the user sees a clear message (proves R8-1).
3. Resolve with a 20 MB file (accepted) and 20 MB + 1 byte (rejected) with the rejection surfaced in the UI, not only the log.
4. Upload succeeds, status change fails → no orphan resolution attachment on a non-Resolved ticket, or the orphan is explicitly visible.
5. Reopen a Resolved ticket, re-resolve with a new file → defined outcome per R8-6, with the old file's fate visible.
6. Agent (non-requester) attempts to attach the resolution file → outcome matches the declared actor policy in R8-5.
7. Download the resolution attachment as a user who can view the ticket but lacks the download permission → matches the declared model (R8-4).
8. Attempt a path-traversal filename → rejected by the jail, no file written outside the attachment root.

---

## 4. R9 — Reopen + 72-hour auto-close

### 4.1 Verdict

**PASS WITH CONDITIONS.** The plan correctly found that **no** 72-hour logic exists anywhere, that the nearest hook (`Global.asax` timer) is unrelated, and that the monitoring pass is page-triggered with a 200-row cap. It is not implementable as written because the closing job has no defined actor, the "already past deadline" selection disagrees with the reopen fallback, and the concurrency mechanism is unstated.

### 4.2 Findings

#### R9-1 (ACTOR-1) — Critical — The auto-close job has no valid actor, and the audit schema requires one

The plan schedules a system-driven close but never says who closes the ticket. This is not cosmetic: `TicketAuditLog.ActorCode` is `[Required] varchar(50)` with no foreign key.

Evidence:

- `AnmolDristi/ITSM/DAL/Entities/TicketAuditLog.cs` → `ActorCode` is `[Required]`, `varchar(50)`, and has no FK to any user/actor table.
- `AnmolDristi/ITSM/BLL/TicketUpdateService.cs` → `ChangeStatus`, `ApproveTicket`, `RejectTicket` and `AddAudit` all assume a real, resolvable acting user.
- `AnmolDristi/ITSM/BLL/TicketActionPolicy.cs` → policy is expressed over the acting user's role; there is no system actor path.
- `AnmolDristi/ITSM/DAL/Entities/Ticket.cs` → `ModifiedByCode` is nullable and also has no FK, so the *ticket* can record a non-user, while the *audit* row is required.

Consequence: implementing the plan literally either (a) throws on audit insert because no actor was supplied, or (b) forces the implementer to invent a sentinel. The plan neither chooses nor constrains the sentinel. Related display consequence: `TicketAuditLog.ActorName` is resolved by a left join with a fallback to the raw `ActorCode`, so a sentinel such as `SYSTEM` will render **verbatim in the audit grid** to end users — a visible artifact that the plan should acknowledge and either accept or mask.

**Required plan correction.** Decide the actor model explicitly, e.g. a reserved `SYSTEM` actor: define the exact stored value (≤ 50 chars), whether a real actor row is seeded, how `AddAudit` is called for it, how `TicketActionPolicy` treats it, and how it is displayed (masked label vs. raw value). Also state whether `ModifiedByCode` gets the same value for consistency.

#### R9-2 (SCHED-1 / LATE-1) — High — The auto-close selection and the reopen fallback disagree about a null deadline

The plan defines a deadline fallback when a ticket is reopened, and separately defines the job's selection predicate. As written these two can disagree, so tickets can be permanently unreachable by the job.

Evidence:

- `AnmolDristi/ITSM/BLL/SlaClockService.cs` → `OnStatusChanged` skips stopped clocks, stops resolution only on `Resolved`, and pauses if the new status is a pause status. Its behaviour with a null/absent deadline is not a "close me later" signal.
- `AnmolDristi/ITSM/BLL/TicketWorkflow.cs` → allows re-entry to `Resolved` via reopen, which is where the fallback must apply.
- No existing code computes or stores a close-due timestamp; the plan introduces one.

The risk: reopen writes a fallback deadline under one rule (e.g. "if no resolution deadline, use now + 72h"), while the job selects under another (e.g. "where close-due ≤ now"), and tickets whose deadline stayed null are never selected. A ticket closed by reopen is then stuck open indefinitely with no alert.

**Required plan correction.** Write the deadline as a single derived invariant — one expression, stated once, used by both the reopen path and the job. Explicitly define: what the deadline is when the clock was never started, what it is when the clock was paused and re-resumed, and what the job does with rows where the deadline is `NULL` (skip is only acceptable if a separate sweep or alert covers them). Add the null case to the acceptance criteria.

#### R9-3 — High — The concurrency mechanism for auto-close is unstated

The job closes tickets that a human may be acting on at the same moment. The plan does not say how that is serialized.

Evidence:

- `AnmolDristi/ITSM/BLL/TicketUpdateService.cs` → `LoadMutableTicket` + the `ConcurrencyMessage` path exist, i.e. the codebase already has an optimistic-concurrency contract that the job must obey.

If the job bypasses `LoadMutableTicket` (likely, since it is designed for a UI round trip), it can overwrite an agent's concurrent change or close a ticket the agent just re-resolved. If it obeys it, the plan must state what the job does on a concurrency violation (retry? skip and re-select next pass? alert?).

**Required plan correction.** State the mechanism (row version / `LoadMutableTicket` / explicit status-guarded `UPDATE ... WHERE StatusId = <expected>`), the behaviour on violation, and the retry/backoff policy.

#### R9-4 — High — The scheduler does not exist, and the only debuggable precedent is page-triggered with a hard cap

The plan's auto-close depends on a recurring job. There is no scheduled job today.

Evidence:

- `AnmolDristi/Global.asax` → the existing timer is **session cleanup only**, not a work scheduler.
- `AnmolDristi/ITSM/UI/TicketDetail.aspx.cs` → `RunMonitorPass` is invoked from the page request path.
- `AnmolDristi/ITSM/BLL/SlaMonitorService.cs` → `RunMonitorPass(int companyId, DateTime? now = null)` with a `take = 200` batch cap.

Two consequences the plan must absorb: (a) 72-hour auto-close cannot be guaranteed by a page-triggered pass — if nobody opens a page, nothing closes, which defeats the requirement's purpose (SLA-style automatic closure); (b) the 200-row cap means a backlog silently truncates, with no "more work pending" signal.

**Required plan correction.** Name the execution host (Windows Scheduled Task / IIS hosted worker / external scheduler), the cadence, the per-run cap and the behaviour when the cap is hit (loop until drained vs. next-run continuation), and the observability signal (a run record, a log line, or a queue-depth metric). Do not leave "a timer somewhere" as the answer.

#### R9-5 — Medium — `take = 200` is inherited without an argument for why it is adequate

The plan's volume reasoning reuses the SLA monitor's cap. No evidence in the repository establishes that 200 is sufficient for the auto-close population (which includes *all* reopened-and-abandoned tickets across tenants, not just SLA-breaching ones).

**Required plan correction.** State the expected backlog and the drain behaviour, or justify 200 against a measured/estimated row count.

#### R9-6 — Medium — The clock is not injectable in the plan's proposed service, though a precedent exists

The plan's 72-hour boundary cannot be tested deterministically as specified. The correction is cheap and already has a pattern in the repository:

- `AnmolDristi/ITSM/BLL/SlaMonitorService.cs` → `RunMonitorPass(int companyId, DateTime? now = null)` is the existing injectable-clock precedent.

**Required plan correction.** Specify an injectable `now` on the auto-close entry point, mirroring `RunMonitorPass`, so the 71:59 / 72:00 / 72:01 boundaries are unit-testable.

#### R9-7 — Medium — Status-index coverage is unstated

Evidence:

- The `Tickets` table has an index on `StatusId` only (no composite covering the close-due predicate the plan introduces).

A job that scans by "due" predicate on every run will do so against a table without a supporting index.

**Required plan correction.** State the index that backs the job's selection (and whether it is added in this requirement or deferred with a measured justification).

#### R9-8 — Medium — Post-deadline UI behaviour is undefined

When a ticket passes its 72-hour window but has not yet been closed by the job, the UI says nothing different. Users and agents cannot tell the ticket is in an "awaiting auto-close" state.

**Required plan correction.** Define the indicator (badge/text/field) and whether assigning/editing during the window is allowed, blocked, or allowed with a warning.

#### R9-9 — Medium — Closed treated as a pause status creates a clock that never resumes

Evidence:

- `AnmolDristi/ITSM/BLL/SlaClockService.cs` → `OnStatusChanged` pauses when the new status is a pause status.
- `AnmolDristi/ITSM/BLL/TicketWorkflow.cs` → `Closed` is reachable and, via reopen, leavable.

If `Closed` is configured as a pause status, a ticket closed-by-job then reopened resumes a paused clock in an unexpected state, and the reopened ticket may inherit a stale or absent deadline. This is the same class of defect as R9-2 but through a different door.

**Required plan correction.** State whether `Closed` is a pause status under R7 configuration and what reopen does to a paused clock. Confirm this against the R7 pause-status list rather than assuming.

#### R9-10 — Low — Reopen keeps `ResolutionText` and `ResolvedOn`

Evidence:

- `AnmolDristi/ITSM/BLL/TicketUpdateService.cs` → `ChangeStatus` sets `ResolvedOn = DateTime.Now`; reopen does not clear `ResolutionText`/`ResolvedOn`; close sets `ClosedOn = now`.

This is defensible (history) but it means "resolution" fields describe a past resolution while the ticket is open. The plan should state that this is intentional, because R8's resolution attachment ties directly to it.

**Required plan correction.** One sentence declaring the retained-fields intent and its effect on the R8 resolution attachment.

### 4.3 Missing UAT scenarios (R9)

1. Reopen a Resolved ticket → status, actor, audit row, and deadline all as specified; `ResolutionText`/`ResolvedOn` behaviour matches the declared intent.
2. Auto-close exactly at the 72-hour boundary using an injected clock: 71:59 (no close), 72:00 (close), 72:01 (close) — proves R9-6 and R9-2 together.
3. A ticket whose resolution deadline is `NULL` at reopen → is selected by the job (or explicitly reported as excluded) — proves R9-2.
4. Agent edits a ticket in the same instant the job closes it → exactly one outcome, no lost update, a defined message — proves R9-3.
5. Backlog larger than the per-run cap (e.g. 201 rows) → all are eventually closed, with the drain behaviour as specified — proves R9-4/R9-5.
6. Two tenants with tickets due at once → each tenant's rows close under its own context, no cross-tenant close.
7. Audit grid display of a system-closed ticket → the actor renders as intended (masked or raw per decision), not as a confusing internal code.
8. No page is opened for 24 hours → the job still ran and closed due tickets (proves the job is truly scheduled, not page-triggered).
9. Reopen a ticket closed by the job → permitted per policy, with a fresh deadline and an audit trail that shows both events.

---

## 5. R10 — Manager / configurable approval

### 5.1 Verdict

**PASS WITH CONDITIONS.** The plan correctly reads the current approval precedence and correctly identifies that approval configuration is a single global row. It is not implementable as written because the role it depends on is created by a script that is not in the repository, and two access decisions are unresolved.

### 5.2 Findings

#### R10-1 — High — `dbo.Role` / `usp_CreateRole` DDL is not in Git, so "add the ITSM Manager role" cannot be reproduced

The plan asserts the manager role can be created via the standard role-creation path. The script that defines those objects is not in the repository.

Evidence:

- `AnmolDristi/RoleList.aspx.cs` → roles are read with `SELECT RoleId, RoleKey, RoleName, IsSystem`; creation happens **only** through `usp_CreateRole(@RoleKey, @RoleName, @IsSystem, @CreatedBy, @OutRoleId)`.
- No migration or `Database/*.sql` file in the repository defines `dbo.Role` or `usp_CreateRole` (the table/proc are provisioned outside source control).
- `AnmolDristi/Database/itsm_role_permissions.sql` and `AnmolDristi/Database/itsm_phase1b_permissions.sql` contain grants, not the role/proc DDL.
- The string `ITSM Manager` appears in the repository only inside a comment — there is no role row, no seeded key, and no grant.

Consequence: an implementer following the plan on a clean database cannot create the role. On a shared database the role may exist by accident of history, which makes the plan pass locally and fail on a fresh environment — the worst failure mode.

**Required plan correction.** State the exact role creation step: the `usp_CreateRole` call with its real `@RoleKey` (≤ the column's limit), `@RoleName`, `@IsSystem` value, and the resulting `RoleId` capture. State whether the role is seeded by migration (and therefore must be scripted into source control under the project's no-`USE` convention) or created by an operator runbook step. Add a verification query to the acceptance criteria.

#### R10-2 — High — `ITSM.Approval.View` is admin-only today, so the manager view is unreachable

Evidence:

- `AnmolDristi/ITSM/UI/TicketList.aspx.cs` → `tabApprovals` is visible only with `ITSM.Approval.View`; `IsTabAuthorized` is the server-side gate.
- `AnmolDristi/Database/itsm_role_permissions.sql` (and `itsm_phase1b_permissions.sql`) → the grant for `ITSM.Approval.View` is to the admin role only.
- `AnmolDristi/ITSM/UI/TicketList.aspx.cs` → `tabUnassigned` and `tabMyTickets` remain visible to all users regardless.

The plan introduces a manager who must see approvals but does not add the grant, so the manager sees no approvals tab. If instead the plan intends to widen the existing grant, that changes the admin-only guarantee and must be stated as such.

**Required plan correction.** Add the explicit grant row for the manager role, name the file it goes in, and state whether the admin grant is retained. Also state whether widening visibility to `tabApprovals` for managers is intentional (it exposes the approval queue, not just their own items).

#### R10-3 (UI-1) — Medium — Ticket creation permission for the manager is undecided

The manager role's intended capability set is not fully enumerated. Specifically, `UI.ITSM_CreateTicket.View` is not addressed.

Evidence:

- `AnmolDristi/Database/itsm_role_permissions.sql` → permission keys are granted per role; there is no inherited "manager" bundle.
- `AnmolDristi/ITSM/UI/TicketList.aspx.cs` → tabs are gated individually, so an ungranted key means an invisible surface, not an error.

**Required plan correction.** Decide and record: should the manager create tickets? Should the manager see unassigned? Each answer is a grant row; an unanswered question becomes an invisible-feature bug report.

#### R10-4 (QUEUE-1) — Medium — Operational gap: who works the approval queue when the manager is absent?

The plan routes approvals to a manager but does not define coverage. With a single manager role and no delegation, an absent manager stalls every approval indefinitely — and R9's 72-hour clock only starts after resolution, so a stalled approval has no automatic escape valve.

**Required plan correction.** State the coverage model: multiple managers, a delegate/escalation path, an admin override, or an explicit acceptance that approvals wait. If an admin override exists, say how it appears in the audit trail.

#### R10-5 — Medium — "Configurable" is scoped to a single global row

Evidence:

- `AnmolDristi/ITSM/BLL/TicketUpdateService.cs` → `ApproveTicket`/`RejectTicket` resolve approver precedence against one global `ApprovalConfiguration` row.
- `AnmolDristi/ITSM/BLL/TicketUpdateService.cs` → the precedence logic is in `ApproveTicket`, and there is no per-tenant/per-category override path.

The plan describes configurability but does not state whether it means (a) admin-editable single row, or (b) per-tenant/per-category routing. These are very different change sizes, and the schema and precedence code differ substantially.

**Required plan correction.** State the scope explicitly. If (a), say that tenant-specific routing is out of scope for R10 and name the follow-up requirement. If (b), the plan needs the key shape and the precedence order restated, because the current single-row lookup will not express it.

#### R10-6 — Low — Role-key length and system-role flag are unvalidated against the schema

The plan names a role but not its key length relative to the `RoleKey` column, nor whether it should be `IsSystem = 1` (protected from deletion) or `0`.

**Required plan correction.** State both, and verify the key length fits the column.

#### R10-7 — Low — Approval audit trail for the new role is not specified

If the manager approves, the audit shape should match what admins produce today. The plan does not state whether the manager's approval is distinguishable from an admin's after the fact.

**Required plan correction.** Confirm the audit writes the acting user's code/name (so role is derivable from grants at the time), or add the role to the audit detail if historical role is needed.

### 5.3 Missing UAT scenarios (R10)

1. Fresh database → run the documented role-creation step → `ITSM Manager` exists with the expected `RoleKey`, `IsSystem`, and grants (`RoleList.aspx` shows it).
2. Manager signs in → approvals tab is visible and its contents are correct; the server-side gate (`IsTabAuthorized`) agrees with the UI.
3. Non-manager, non-admin signs in → approvals tab remains hidden and a direct URL/request is refused server-side.
4. Manager approval produces an audit row that identifies the manager as the actor.
5. Manager absent / no manager exists → the defined coverage path (delegate, admin override, or explicit wait) behaves as specified.
6. Configuration change by an admin → takes effect on the next approval attempt, no restart, and an audit record of the configuration change exists.
7. Two managers approve simultaneously → exactly one approval commits, no duplicate audit rows.
8. Manager attempts an action outside its grants (e.g. create ticket if not granted) → the surface is absent, not erroring.

---

## 6. Cross-requirement dependencies the plans missed

These are the interactions that will cause rework if requirements are implemented in isolation.

1. **R8's LATE-1 is redefined by R9's 72-hour window.** R8 assumes the resolution attachment "arrives with resolution". R9 makes resolution reversible and adds an automatic, unattended close. After R9, the meaningful case is *re-resolve after reopen*, and the auto-close job can close a ticket whose resolution attachment is missing. R8-6 and R9-1 must be decided together.
2. **R8 and R9 both introduce EF migrations.** Order matters: whichever lands first owns the baseline. The plans do not state the order, and neither states compliance with the project's no-`USE` migration convention (note `AnmolDristi/Database/itsm_phase1b_permissions.sql` contains `USE AnmolDristiDev`, which is the anti-pattern to avoid in new scripts).
3. **The shared file surface is larger than the plans claim.** Both plans list `TicketDetail.aspx.cs` as the touched UI file. In practice they also touch `TicketDetailService.cs` and its DTO, because the resolution attachment and the closed/reopened state both flow through the detail projection. Neither plan lists these, so parallel implementation will collide.
4. **R9's `Closed`-as-pause-status question is an R7 configuration question.** Answering R9-9 requires the R7 pause-status list to be final. If R7 is still uncommitted (it is, in the current working tree), R9's clock behaviour is being specified against a moving target.
5. **R10's manager role affects R9's actor model.** If approvals are manager-routed and the auto-close actor is a `SYSTEM` sentinel, the audit trail mixes two non-standard actors; the display/derivation rules in R9-1 and R10-7 should agree.

---

## 7. Owner decisions register

These cannot be resolved from the repository; each blocks implementation of the named finding.

| ID | Decision needed | Blocks | Owner |
| --- | --- | --- | --- |
| SCHED-1 | Where the 72-hour job runs (scheduled task / hosted worker / external), its cadence, cap and drain behaviour | R9-4, R9-5 | Technical owner / ops |
| ACTOR-1 | The system actor model for auto-close: sentinel value, seeding, policy treatment, display masking | R9-1 | Product + technical |
| BACKFILL-1 | Whether stale Resolved tickets (already past 72h at deployment) are closed immediately, given a grace period, or left alone | R9-2, R9-4 | Product owner |
| LATE-1 | The single deadline invariant for reopened tickets, including the null-deadline case | R9-2, R8-6 | Product + technical |
| UI-1 | Manager capability set: create ticket? see unassigned? approve queue visibility scope | R10-3, R10-2 | Product owner |
| AUTH-1 | Whether widening `ITSM.Approval.View` to managers is intended, and whether the admin grant is retained | R10-2 | Product owner |
| QUEUE-1 | Approval coverage model when the manager is unavailable | R10-4 | Product owner |
| R8-1-RULE | Is single-resolution-file a hard rule (unique index) or advisory? Is "replace" update-in-place or soft-delete? | R8-1 | Product + technical |
| R10-SCOPE | Is "configurable" admin-editable-single-row, or per-tenant/per-category routing? | R10-5 | Product owner |

---

## 8. Required plan corrections (consolidated)

**R8**

- Add a schema-level guarantee for the single-resolution-file rule, or declare it advisory (§3.2 R8-1).
- Redefine what the audit row stores so a 255-character filename cannot break `NewValue` (§3.2 R8-2).
- Define the ordering and compensation between upload and status change (§3.2 R8-3).
- State the list-vs-download authorization model (§3.2 R8-4).
- Name the actor classes allowed to attach the resolution file and the `CompanyId` source for each (§3.2 R8-5).
- Define re-resolution and reopen behaviour for the resolution attachment (§3.2 R8-6).
- State that validation limits and `WriteOne` are inherited unchanged (§3.2 R8-7, R8-8).

**R9**

- Decide the system actor, including masked display (§4.2 R9-1).
- Write one deadline expression used by both reopen and the job, including the null case (§4.2 R9-2).
- State the concurrency mechanism and behaviour on violation (§4.2 R9-3).
- Name the execution host, cadence, cap and drain/observability behaviour (§4.2 R9-4, R9-5).
- Add an injectable `now`, mirroring `SlaMonitorService.RunMonitorPass` (§4.2 R9-6).
- State the supporting index for the job's selection (§4.2 R9-7).
- Define post-deadline UI state (§4.2 R9-8).
- Resolve `Closed`-as-pause-status against the R7 list (§4.2 R9-9).
- Declare the retained `ResolutionText`/`ResolvedOn` intent (§4.2 R9-10).

**R10**

- Provide the reproducible role-creation step (`usp_CreateRole` call or migration), including `RoleKey` and `IsSystem` (§5.2 R10-1, R10-6).
- Add the explicit grant for `ITSM.Approval.View` (and any others) and state whether the admin grant is retained (§5.2 R10-2).
- Record the manager capability set, including `UI.ITSM_CreateTicket.View` and unassigned visibility (§5.2 R10-3).
- State the approval coverage model (§5.2 R10-4).
- State the scope of "configurable" (§5.2 R10-5).
- Confirm the manager's approval audit shape (§5.2 R10-7).

---

## 9. Recommended implementation order

1. **Resolve owner decisions.** SCHED-1, ACTOR-1, BACKFILL-1, LATE-1, UI-1, AUTH-1, QUEUE-1, R8-1-RULE, R10-SCOPE. Nothing below should start while these are open, because each changes schema or actor semantics.
2. **Accept and land R1–R7.** R8/R9/R10 are specified against them; R9-9 specifically depends on the R7 pause-status list. Implementing on top of an unaccepted baseline guarantees rework.
3. **R10.** Lowest technical risk, no concurrency, and it establishes the role/grant vocabulary that R9's actor model references.
4. **R8.** Depends on R10's actor vocabulary for "who may attach" and on the resolution lifecycle that R9 will change — but the attachment store is self-contained enough to land first.
5. **R9.** Depends on R8 (resolution attachment lifecycle), R10 (manager/approval actor surface) and R7 (pause statuses). Highest risk: new schema, new scheduler, new actor.
6. **Scheduler bring-up and soak.** The job is the only component with unattended, destructive behaviour. Bring it up with the cap low, observe one full cadence with an injected clock in staging, then enable.

---

## 10. Verification limitations

Stated plainly so the review is not read as broader than it is:

1. **`AnmolDristi/Web.config` was not read** (security boundary per `AGENTS.md`). The effective request-size limit for attachment uploads and the IIS deny rules are **unverified**. R8's 20 MB figure comes from `AttachmentValidationService.MaxBytes`, not from the request pipeline, so the pipeline may reject earlier than validation does.
2. **Database objects were not inspected directly.** All schema statements are derived from EF entities, migrations, and SQL files in the repository. `dbo.Role` and `usp_CreateRole` are not in source control, so their actual DDL, constraints and column lengths are unknown — this is itself finding R10-1.
3. **No execution was performed.** No SQL, no build, no test run, no site launch. Findings are from reading code and plans.
4. **Uncommitted R1–R7 work** was not treated as accepted. Where a plan depends on it, the dependency is flagged rather than validated.
5. **`ITSM Manager` role presence in any live database is unknown.** The repository contains no evidence of the role; the plan's assumption that it can be created is what R10-1 challenges.
6. Two plan `Inspected` claims were found inaccurate (R8's audit-length argument; R10's role-creation path). All other sampled claims matched the code; this is a sample, not an exhaustive audit of every line of the three plans.

---

## 11. Read-only confirmation

- This review **created exactly one file**: `docs/itsm-r8-r10-freebuff-review.md`.
- The three planning documents (`docs/itsm-r8-resolution-attachment-plan.md`, `docs/itsm-r9-reopen-auto-close-plan.md`, `docs/itsm-r10-configurable-approval-plan.md`) were **not modified**.
- **No** source code, SQL script, migration, configuration file or database object was created, modified or deleted.
- **No** SQL was executed; no database object was created, altered or dropped.
- **No** staging, commit, push, deployment or branch change was performed. The branch remains `cursor/itsm-category-order-filters` at `fdb3cf64`.
- All pre-existing dirty and untracked files were preserved; the only delta in `git status` is this new review file.
