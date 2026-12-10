# A5 — Defects, gaps and open items

No code was changed during A5. Items are **reported only**. "Basis" says how each item was established:
- **Live** — observed on Appsuat or in UAT data during this session.
- **Source** — read in committed source at `1b577ef`. Not executed at runtime.
- **Process** — documentation, evidence or test-method gap.

Severity is the reviewer's proposed rating. It is not a runtime-confirmed severity unless basis is Live.

## Summary

| ID | Severity (proposed) | Basis | Title |
|---|---|---|---|
| G-01 | Medium | Process | Server-side rejection of ineligible targets/claimants not exercised (joint workstream with G-02) |
| G-02 | Medium | Source | P-1 pure helpers are not the production path and omit `SupportGroup.IsActive` / `CompanyId` (divergence claim 2 withdrawn) |
| G-03 | Low | Live (reproduced) | Pending Approval: reassign UI still offers self-assign path; service blocks it |
| G-04 | Low | Source | `LoadMutableTicket` does not check actor is Active |
| G-05 | Low | Source | `EmployeeCode` lookups use `FirstOrDefault`; uniqueness not verified at DB level |
| G-06 | Info | Live | Claim leaves ticket in status `New` (ownership ≠ workflow state) |
| G-07 | Info (owner decision) | Source | Reopen may leave `In Progress` with no assignee |
| G-08 | Info (owner decision) | Source | No notice to group when reopen clears the assignee |
| G-09 | Low (owner decision) | Source | Default-group fallback does not check the group is staffed |
| G-10 | — | — | Moved to separately tracked security action SEC-A5-01 (see reconciliation document) |
| G-11 | Info | Source | `GetActiveAgents` loads all company employees, then filters in memory |
| G-12 | Info | Source | Reassign target code not trimmed before lookup |
| G-13 | Process | Live | No cross-company test identity exists in UAT data |
| G-14 | Process | Live | No Group 3 Pending Approval, no requester identity for Resolved reopen |
| G-15 | Process | Process | Build identity requires loaded-module evidence; package and deployed-file hashes are not sufficient |
| G-16 | Process | Process | Earlier remediation record is stale (points at `c61f1e8`, "uncommitted") |
| G-17 | Info | Live | Tooling incident: stale reference on first Reassign click (no duplicate written) |
| G-18 | Medium | Live | Unhandled ASP.NET exception page with full exception details shown to the user (event-validation replay, N1) |
| G-19 | Info | Live | Auto-dispatch assignment at ticket creation writes no separate audit row (creation row records status and ticket number only) |
| N-1 | Low–Medium (proposed) | Source | Unguarded SLA exception handling in `RejectTicket` and `AddComment` |
| N-3 | Low | Live + Source | Pending Approval peer-assignment audit does not retain status context |
| R-P2-1 | Low (residual risk) | Source | P-2: `ResolveCompanyId` relies on an `EmployeeCode` lookup whose uniqueness is not established |

---

## G-01 — Server-side rejection not exercised (Medium, Process)

- **Impact:** A5-01 (ineligible assignee) and A5-02 (non-member claim, service path) rely on UI hiding of controls. The UI does not offer ineligible targets, so the EF6 service's own rejection (`"Target must be an active member of the support group."`, and the claim denial in `TakeOwnership`) is **not** observed live. A regression that removes the service check would not be caught by this session.
- **Observed:** Non-member claim on IR26120009 shows no claim control; no mutation occurred.
- **Live attempt (authorized replay N1):** stopped by ASP.NET event validation before the service ran (see G-18). Not bypassed.
- **Quoted original recommendation (superseded 2026-12-06):** "owner-authorized negative test through a supported path (for example a controlled API or form-replay test under a named test ticket and identity)". The report also suggested "a code-level unit/integration test of `TicketUpdateService.ReassignTicket`". That suggestion is withdrawn; see the joint workstream below.
- **Status:** A5-01b **NOT TESTED**; A5-02b **PARTIAL** (UI denial live; service denial NOT TESTED).

## G-02 — P-1 pure helpers are not the production path (Medium, Source)

- **Basis:** Source at `1b577ef`, re-verified line by line on 2026-12-06.
- **Finding:** `TicketUpdateService.ReassignTicket` re-implements group-member eligibility inline (comment at line 434 cites `SupportGroupRules.CanGroupMemberReassignMember`). `TakeOwnership` uses `SupportGroupRules.AllowTakeOwnership` with an EF membership flag. The pure `CanGroupMemberAssignMember`, `CanGroupMemberReassignMember`, `CanClaimAsGroupMember` and pure `IsActiveGroupMember` have no production caller.
- **Retained divergence (independently supported):** pure `SupportGroupRules.IsActiveGroupMember` (`SupportGroupRules.cs` lines 306–324) checks membership `IsActive`, employee `EmployeeStatus` and employee `CompanyId`. It does **not** check `SupportGroup.IsActive` or `SupportGroup.CompanyId`; `GroupMemberRow` has no fields for them (lines 102–110). The production EF `ItsmTicketAccess.IsActiveGroupMember` (`ItsmTicketAccess.cs` lines 107–128) checks both.
- **Withdrawn claim (quoted original record):** "The unit test 'P1 peer group member reassign to member still allowed' expects `true`. Production rejects 'already assigned to that employee' in the same case."
  - Test reviewed: `tests/ITSM.SupportGroupTests/Program.cs` line 646, `CanGroupMemberReassignMember(members, 9, "M2", "M2", 1, "TL1")`, label "11 active member can reassign an already-assigned ticket to self". The actor is M2, the target is M2, and the current assignee is TL1.
  - Production (`TicketUpdateService.cs` line 522) rejects only when `TicketActionPolicy.SameCode(ticket.AssigneeCode, newAssigneeCode)`, i.e. current assignee TL1 against target M2. Those differ, so production does not reject. `DenySelfAssign` applies only during Pending Approval and the pure helper has no status input.
  - No independent source or test evidence supports the divergence. **Withdrawn.** It came from an unverified subagent read in the first pass.
- **Impact:** a unit-test PASS for the pure helpers does not prove the production branch, because production does not call them and they omit the group-level checks.

## G-01 + G-02 — joint remediation workstream (not implemented in A5)

G-01 and G-02 are one workstream with separate acceptance criteria for reassignment and claim.

**Constraint on the test approach.** `tests/ITSM.SupportGroupTests/ItsmSupportGroupTests.csproj` and `tests/ITSM.ReopenTests/ItsmReopenTests.csproj` are console projects. They compile pure rule files from `AnmolDristi/ITSM/BLL/` with `<Compile Include=…>` and reference only `System` and `System.Core`. They have no reference to the application project or EF6. A direct test of `TicketUpdateService.ReassignTicket` or `TakeOwnership` therefore cannot be added without architectural changes or a database integration environment.

**Recommended approach.**
1. Extract shared pure authorization predicates (membership including group active and group company, actor eligibility, target eligibility).
2. Make production `ReassignTicket` and `TakeOwnership` call those predicates, supplying EF-loaded rows.
3. Make the existing tests call the same predicates.
4. Add test cases:
   - same-company Active **non-member** target → denied;
   - **Inactive** group member (employee or membership) target → denied;
   - valid active group member target → allowed;
   - **non-member claim** on a group-owned unassigned ticket → denied.

**Acceptance criteria — reassignment:** production `ReassignTicket` calls the shared predicate for actor and target; the tests above pass against the same predicate; inactive group and cross-company group are denied; A5-01a behaviour unchanged.

**Acceptance criteria — claim:** production `TakeOwnership` calls the shared predicate for the claimant; non-member claim on a group-owned unassigned ticket denied in tests; mapped-agent-only claim on a group-owned ticket denied; A5-02a behaviour unchanged.

Live re-verification of A5-01b/A5-02b remains separate. Event validation blocks the UI replay route by design.

## G-03 — Pending Approval reassign UI offers self-assign path (Low, Live reproduced)

- **Finding:** The reassign panel is shown for group-owned tickets and lists every active group member, including the actor. The PA block for self-assign is enforced only in the service (`DenySelfAssign`). For an already-assigned **Pending Approval** group ticket, the panel also appears while the service returns "Cannot reassign this ticket." (`!isGroupMemberAssign && currentStatus.Name == "Pending Approval"`). This refusal is specific to Pending Approval; it does not mean other already-assigned group tickets cannot be reassigned. The UI picker displaying an option and the service enforcing authorization are separate: the service is the authority.
- **Live status:** Reproduced on SR26120023 (`TicketId` 125, Pending Approval, Group 3). AHO445 (a Group 3 member) was listed in the picker. Selecting self and submitting returned "Cannot self-assign a ticket while it is Pending Approval." with no mutation and no audit row (evidence §2 A5-06). The service control works; the UI still offers the path.
- **Recommended corrective action:** hide the reassign panel and self option during Pending Approval in the UI, keep the service check as authority.

## G-04 — Actor Active status not checked in `LoadMutableTicket` (Low, Source)

- **Finding:** `LoadMutableTicket` does not check the actor's `EmployeeStatus`. The assignee-reassign path and `ChangeStatus` rely on login/session gating. `TakeOwnership` and the group paths do check Active.
- **Note:** Pre-existing; outside P-1 to PA.
- **Recommended corrective action:** add an Active check for the actor in `LoadMutableTicket`, or document the session gate as the control.

## G-05 — `EmployeeCode` uniqueness assumed (Low, Source)

- **Finding:** `LoadMutableTicket`, `ResolveCompanyId`, and `ApplyReopenOwnership` use `FirstOrDefault` on `EmployeeCode` with no ordering. EF maps `EmployeeCode` as a key, but the database constraint was **not** verified in this session.
- **Recommended corrective action:** confirm a PK/unique constraint on `dbo.MST_UserMaster.EmployeeCode` (read-only metadata check) and record it.
- **2026-12-06 note:** a read-only aggregate on Appsuat found 0 duplicate `EmployeeCode` values at that moment. That is a point-in-time data observation, not a constraint. The constraint metadata query was not run (outside the authorized read scope for this task). Uniqueness remains **not established**. See R-P2-1.

## G-06 — Claim leaves ticket in status New (Info, Live)

- **Observed:** After S2 (AHO445 claims IR26120016), the ticket is `Assignee AHO445`, status `New`. Source confirms take-ownership changes only `AssigneeCode` and audit.
- **Impact:** Not a defect in itself. A group claim can therefore appear as "owned but New" in queues. Workflow expectations for claim vs. In Progress must come from the owner.
- **Owner decision needed:** whether a claim should move to In Progress.

## G-07 — Reopen may leave In Progress with no assignee (Info, owner decision, Source)

- **Finding:** After an ineligible assignee is cleared on reopen, the ticket can be In Progress with `AssigneeCode` NULL. The header comment for R6 says group queues must not land in In Progress with no assignee — that sentence was written for final approval, not reopen.
- **Owner decision needed:** whether this state is acceptable on reopen.

## G-08 — No notice when reopen clears assignee (Info, owner decision, Source)

- **Finding:** No notification goes to the group or default-group members when the assignee is cleared on reopen. The assignee notification is skipped, as the task requires. Whether group members should be notified is not specified in source.

## G-09 — Default-group fallback does not check staffing (Low, owner decision, Source)

- **Finding:** `LoadCompanyDefaultGroupId` checks active, same company, `IsCompanyDefault`, lowest Id. It does not check the group has active members or a Team Leader. The "one active default per company" claim relies on a DB index that was not verified.
- **Recommended corrective action:** owner to decide whether an unstaffed default group should fail closed. Verify the unique index on `IsCompanyDefault` (read-only metadata).

## G-10 — moved to security action SEC-A5-01

Moved out of this defect register on 2026-12-06 to a separately tracked security action, SEC-A5-01, recorded in `A5-FREEBUFF-REVIEW-RECONCILIATION.md`. The observation concerned operator-workstation hygiene, not the application. No content of the observed material is recorded anywhere in this pack.

## G-11 — `GetActiveAgents` filters in memory (Info, Source)

- **Finding:** The query loads all employees in the company (filtered by `CompanyId` in SQL), then applies `ActiveAgentLookupRules.IncludeEmployee` in memory. Tenant scoping is correct; performance on a 2,600-row company is the only concern.

## G-12 — Reassign target code not trimmed before lookup (Info, Source)

- **Finding:** The target `UserMasters` query uses the raw `newAssigneeCode`. Membership checks and the persisted value use the trimmed code. Dropdown values come from the database, so the risk is low.

## G-13 — No cross-company identity in UAT data (Process, Live)

- **Observed:** `dbo.MST_UserMaster` has 2,601 active employees in CompanyId 1094, 196 active with CompanyId NULL, and **0** active employees with any other non-NULL CompanyId.
- **Impact:** A5-08b cross-company denial cannot be exercised as specified. NULL-company accounts (196) may be a fail-closed test candidate, but they have not been used because they are not a designated cross-company fixture and would need owner approval.

## G-14 — Missing test preconditions for PA, reopen and peer cases (Process, Live) — resolved for A5-04, A5-06, A5-07

- **Original observation:** no Group 3 Pending Approval ticket; no Resolved ticket with AHO445 as requester; Group 1 has one active member.
- **Resolution in this session (owner-authorized `authorize_create` and `authorize_switch`):**
  - SR26120023 (`TicketId` 125) created as a Group 3 Pending Approval fixture: A5-06 and A5-07 run as AHO445.
  - IR26120027 (`TicketId` 126) created by AHO445, resolved as the named assignee AHO523 through Switch User, then reopened by AHO445: A5-04 run (group-less variant).
- **Still open:** A5-05 (ineligible assignee on reopen) and A5-08 (cross-company identity). Group 1's single member (`AHO523`) was not needed for the peer case.

## G-18 — Unhandled ASP.NET exception page discloses details (Medium, Live — confirmed disclosure, retained after FreeBuff review)

- **Observed:** On the authorized negative replay (N1) on IR26120020, the request with an option not rendered by the server was rejected with "Invalid postback or callback argument" (ASP.NET event validation). The response was the full ASP.NET exception page with exception details, not a controlled validation message.
- **Impact:** A user who tampers with a form sees internal exception text. This can reveal framework version, code path and configuration. It does not change ticket data (DB unchanged, no audit row).
- **Basis:** Live observation; the exception text itself is not copied into this pack.
- **Recommended corrective action:** owner to confirm the `customErrors` / error-page configuration for `qaqcuat` without reading `Web.config` values in this pack. Add a controlled error page for postback validation failures.

## G-19 — Auto-dispatch assignment at creation not audited separately (Info, Live)

- **Observed:** IR26120027 (`TicketId` 126) was created by AHO445 with no group and was assigned to `AHO523` automatically. The audit trail shows one `Created` row (`NewValue` New) and no separate assignment row. The first status change (337) is by AHO523.
- **Impact:** The assignment-at-creation is not visible as an audit transition. The ticket's history begins with an assignee that was not chosen by a person.
- **Owner decision needed:** whether dispatch at creation should write a separate Reassignment (or Dispatch) audit row.

## N-1 — Unguarded SLA exception handling in `RejectTicket` and `AddComment` (Low–Medium proposed, Source)

- **Source at `1b577ef`, `AnmolDristi/ITSM/BLL/TicketUpdateService.cs`:**
  - `ChangeStatus` (lines 260–274) wraps `SlaClockService.OnStatusChanged` in `try { … } catch (InvalidOperationException ex) { transaction.Rollback(); return TicketUpdateResult.Fail(ex.Message); }`.
  - `ApproveTicket` (lines 775–788) wraps `OnApprovalCompleted` in the same guard.
  - `RejectTicket` (line 939) calls `new SlaClockService().OnTicketRejected(…)` with no such guard.
  - `AddComment` (line 1036) calls `new SlaClockService().OnCommentAdded(…)` with no such guard.
- **Effect:** any exception from the SLA layer on those two paths reaches the outer `catch (Exception) { transaction.Rollback(); throw; }`. The transaction rolls back (no partial write), but the exception propagates to the page instead of returning a controlled `Fail` message. With the error-page behaviour seen in G-18, the user may see an unhandled exception page.
- **Not established:** whether an `InvalidOperationException` is reachable on these paths in practice. `OnTicketRejected` and `OnCommentAdded` do not call `LoadValidatedPauseNamesByPolicy` or `RequireResumeClock`, the two explicit throw sites in `SlaClockService.cs` (lines 632, 672). The remaining SLA-layer calls reachable from the unguarded methods have **not** been fully traced. Untraced calls include `ResumeOrFinalizePauseForStop` (from `OnTicketRejected`), `StopResponseClock` (from `OnCommentAdded`), `SlaMonitorService.EvaluateTicketClocks` (from both) and the business-time calculator. This list is not claimed to be complete, and none of these calls is claimed to throw. Not observed live; Reject and Comment were not executed in A5.
- **Recommended corrective action (not implemented):** apply the same guard and controlled failure message used by `ChangeStatus` and `ApproveTicket`, or document why these paths are exempt.

## N-3 — Pending Approval peer-assignment audit lacks status context (Low, Live + Source)

- **Observed:** audit row 335 (SR26120023, A5-07) records `ActionType` Reassignment, `OldValue` Unassigned, `NewValue` AHO523, actor AHO445, and the free-text reason. The row does not record that the ticket was in **Pending Approval** when the assignment happened. No `StatusChange` row accompanies it, because status did not change.
- **Source:** `ReassignTicket` writes `AddAudit(context, ticket, "Reassignment", old, new, reassignReason, actorCode, now)` (lines 533–541) with no status field. Status at the time can only be reconstructed from the surrounding audit history.
- **Impact:** an auditor reviewing a single Reassignment row cannot see that the PA peer-assignment exception was used.
- **Owner decision needed:** whether PA assignments should record status context (for example in `Detail`) or use a distinct action type.

## R-P2-1 — P-2 residual risk: `ResolveCompanyId` depends on `EmployeeCode` uniqueness (Low, Source)

- **Source:** `AnmolDristi/ITSM/BLL/ItsmTenantContext.cs` lines 22–39: `context.UserMasters.Where(u => u.EmployeeCode == employeeCode).Select(u => u.CompanyId).FirstOrDefault()` with no ordering. `TicketListService.GetActiveAgents` scopes the picker to this resolved company.
- **Risk:** if two `MST_UserMaster` rows shared an `EmployeeCode` across companies, the resolved tenant would be non-deterministic and the picker could be scoped to the wrong company.
- **Status:** uniqueness **not established** at constraint level (see G-05; point-in-time duplicate count 0). Residual risk for P-2 until the constraint is confirmed.

## G-15 — Deployment evidence is owner-provided (Process)

- **Facts:** The A3 package DLL (`D:\DeployPackages\PhaseE-1b577ef-a3-clean-publish-20261205-230136\bin\AnmolDristi.dll`) hashes to `1B4A968CE507D373F5BA9272F8AFC8A5358CBC734634272AD19A15B9382B9307` (verified locally this session), matching the owner's statement.
- **Not verified:** that the `qaqcuat` deployment folder contains this file, and that the application pool loaded it. No IIS or worker-process check was possible from this session. The pool recycle is owner-provided.
- **Note:** An earlier Phase E record cites a different "clean publish" SHA (`343BDBC4…`). That record is for an earlier package. It does not contradict the A3 hash, but the owner should confirm which build the Appsuat pool is serving.
- **Requirement (added 2026-12-06):** build identity requires **loaded-module identity**: evidence of the `AnmolDristi.dll` actually loaded by the `qaqcuat` worker process (module path plus hash or assembly version, captured from the running process). A package hash or a deployed-file hash alone does not establish it.
- **U5 relationship:** Created audit rows 334 and 336 match `TicketService.cs` at `1b577ef`. That is consistent with the expected build but does not prove it, because the same code may exist in other builds. A3 build identity is **not** claimed.

## G-16 — Stale remediation record (Process)

- **Finding:** `evidence-phase-e-remediation-20261205/REMEDIATION-VERIFICATION.md` (untracked) records HEAD `c61f1e8` and calls the remediation uncommitted. The remediation is now at `1b577ef`. The tracked acceptance report still scopes P-1/P-2/P-3/PA out of UAT (C4). The A5 evidence supersedes the scope for these items, but only for the cases listed in the regression report.

## G-17 — Tooling incident: stale reference on first Reassign click (Info, Live)

- **Observed:** A UI click on the Reassign control returned a stale-element error, and the page had not been changed by the application. The database was read before any retry (no change). The Reassign action was then submitted once through the page's own button handler.
- **Result:** Exactly one Reassignment audit row (Id 332) was written. No duplicate.
- **Recommended corrective action:** none for the application. Record that any retried state change must be checked against the audit before retrying.
