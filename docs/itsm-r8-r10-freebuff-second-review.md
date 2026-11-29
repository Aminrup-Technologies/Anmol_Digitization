# ITSM R8 / R9 / R10 — Second Review (Post-Revision)

**Reviewer:** FreeBuff (independent, read-only)
**Review date:** 2026-11-27
**Branch / HEAD:** `cursor/itsm-category-order-filters` @ `fdb3cf64`
**Basis:** `docs/itsm-r8-r10-freebuff-review.md` (first review) against the three revised plans, read in full.

**Scope of this review.** Disposition of every first-review finding against the revised text, new risks introduced by the revisions, remaining owner decisions, and a readiness recommendation. No implementation, no SQL, no edits to the plans or to source.

---

## 1. Overall verdicts

| Ref | Revised plan | Verdict | Change since first review |
| --- | --- | --- | --- |
| R8 | `docs/itsm-r8-resolution-attachment-plan.md` | **PASS WITH CONDITIONS** | Materially improved. The audit defect is genuinely fixed. Blocked on 5 decisions and 3 technical gaps it does not name. |
| R9 | `docs/itsm-r9-reopen-auto-close-plan.md` | **PASS WITH CONDITIONS** | Substantially improved. The contradictory deadline rule is withdrawn and concurrency is now specified. Blocked on 8 decisions and the run-record design. |
| R10 | `docs/itsm-r10-configurable-approval-plan.md` | **PASS WITH CONDITIONS** | Scope is now honestly narrow (RBAC only). The irreproducible `INSERT` is replaced by a fail-closed procedure step. Blocked on 9 decisions and one internal contradiction. |

None of the three is ready for coding. All three are now suitable for an owner decision register — which is a real change: the first drafts named the gaps, these name the choices and their consequences.

**Tally:** 25 findings. Addressed 11, Partially addressed 6, Owner decision pending 8, Accepted limitation 0 (limitations are folded into the dispositions below), Not addressed 0.

That "not addressed: 0" is earned, not generous — each finding has either a stated control or a recorded decision with its consequences. The problems that remain are of a different kind: places where a stated control cannot be implemented as written (R8), where a control depends on an artefact nobody has designed (R9), and where the plan contradicts itself about what blocks it (R10).

### 1.1 Code claims spot-checked

The revisions assert more specific code facts than the first drafts, so these were re-verified rather than trusted:

| Claim | Result |
| --- | --- |
| `AuditDetailMax = 1000`, `AddAudit` returns "Audit new value is too long." above 200 | Confirmed — `AnmolDristi/ITSM/BLL/TicketUpdateService.cs` L45, L1055, L1058 |
| `RemoveTicketDirectoryIfEmpty` exists in `AttachmentUploadService` | Confirmed — L89, L275 |
| `UIX_MST_ApprovalConfiguration_IsActive` filtered unique index | Confirmed — `Migrations/202608240451107_AddApprovalConfiguration.cs` L25 |
| `skipDuplicateItHead` in `TicketService.CreateTicket` | Confirmed |
| `IsImpersonating` marker, never read by ITSM | Confirmed — `SwitchUserHelper.cs` L30; `docs/security/SWITCH_USER_ARCHITECTURE.md` |
| `dbo.usp_UpdateRole` / `usp_CreateRole` are the only role-write calls | Confirmed — `RoleList.aspx.cs` L46, L119 |
| `itsm.TicketAttachments` has only `TicketId` and `UploadedByCode` indexes, no unique index | Confirmed — `Migrations/202608120550515_InitialItsmSchema.cs` L300–301 |
| `Tickets.RowVersion` is `[Timestamp]`; `TicketAttachmentDto` is `Id`, `FileName`, `UploadedOn` | Confirmed — `Ticket.cs` L152; `TicketDetailService.cs` L70 |
| `AutoCloseDue`, `AttachmentPurpose`, `HasResolutionAttachment`, `TicketClosureService` | Absent from source (docs only) — consistent with "Proposed" |

---

## 2. R8 — finding-by-finding disposition

| ID | Severity | Disposition | Cited revised section | Note |
| --- | --- | --- | --- | --- |
| R8-1 | Critical | **Owner decision pending** | §4.1 "Finding R8-1. Decision R8-1-RULE, still open"; §4.3 step 2; §7 bullet 2 | The race is now correctly described and the check-then-act is explicitly banned *if* the rule is hard. The column and constraint are deliberately decoupled from the decision. Nothing is invented. See N3 for a coupling the revision misses. |
| R8-2 | High | **Addressed** | §5 step 4 "What the audit row stores"; §2.2 "Finding R8-2" | `NewValue` = attachment `Id`, `Detail` = display name, `FilePath` never stored. The first draft's false claim is retracted in the header and in §2.2. See N1 for an arithmetic error in the fallback branch. |
| R8-3 | High | **Owner decision pending** | §4.4 table (a)/(b)/(c) with compensation owner; §1 | Correctly withdrawn as a "recommendation". All three orders are now costed, including that (a) changes the approved "optional" wording. Not implementable until one is chosen. |
| R8-4 | Medium | **Partially addressed** + decision | §2.2 "Finding R8-4"; §6 Download row | The conflation is fixed: list and download are named as separate surfaces, and the company gate is explicitly not exempted. The residual question ("should the resolution file be *stricter*?") is correctly left open. |
| R8-5 | Medium | **Addressed** | §4.3 actor table; §2.1; §6 tenant table | Actor classes enumerated, `CompanyId` predicate named for the new write, `Insert`/`SaveAfterCreate` left requester-only and documented as a limitation. This is an implementable control. |
| R8-6 | Medium | **Partially addressed** + decision | §4.4 "Finding R8-6 with R9"; §10 R8-6 row | Lifecycle is now specified (refuse after leaving `Resolved`, new interval on re-resolve, reopen does not delete). The content of "replace vs keep vs block" is correctly deferred to R8-1-RULE. See N3 for why that deferral may make a UAT row unsatisfiable. |
| R8-7 | Low | **Addressed** | §2.2 "Finding R8-7"; §3 reuse list | Same allowlist, same 20 MB, same 255-character cap; no second allowlist invented. |
| R8-8 | Low | **Addressed** | §2.2 "Finding R8-8"; §3; §5 step 2 | "Bytes only through `SaveFiles`/`WriteOne`; no path composition" is now a stated requirement and a regression risk. |

### 2.1 R8-specific requirements from the brief

- **Concurrent upload / `R8-1-RULE`:** recorded as open with two options and their migration consequences. The plan correctly notes there is no soft-delete column today and that a filtered index is only valid if rows are never soft-deleted. Adequate as a decision; not adequate as a control.
- **Purpose constraint / EF6:** `nvarchar(20)` NOT NULL default `'Create'` plus a check constraint for `Create`/`Resolution`, backfilled by the default, is EF6-compatible (default emitted with the column). Down migration drops constraint and column only. Sound.
- **Audit transaction consistency:** §5 step 3 states row + audit commit or roll back together, and the file is deleted on rollback. Correct in intent — but see N2: it names `AddAudit`, which is `private static` on a different class.
- **`NewValue` length:** resolved by never putting the name in it. Good.
- **FileUpload postback behaviour:** §4.4 "Multipart postback, required either way" plus the §8 UAT row and §9 regression bullet. This is the strongest new control in R8: the multipart hazard is named, scoped to one command, and tested.
- **`HasResolutionAttachment`:** projected from `TicketDetailService`, no second query, consistent with the existing `TicketDetailDto.Attachments`. Correct — but see N3.
- **Tenant isolation / creation behaviour preserved:** explicit table in §6, plus out-of-scope "Adding CompanyId to the creation Insert path". Good.
- **Download boundaries:** adequate (separate gate, not exempted from company match), with the residual policy question open.
- **Reopen / retention / late upload / Switch User:** retention and late-upload eligibility are specified; Switch User is correctly identified as a *different* decision from AUTH-1 and left open. Good hygiene on the ID collision.
- **Migration sequencing and rollback:** R8 before R9, no `USE`, deploy column before the writing build, down migration drops only what it added. Correct.

---

## 3. R9 — finding-by-finding disposition

| ID | Severity | Disposition | Cited revised section | Note |
| --- | --- | --- | --- | --- |
| R9-1 (ACTOR-1) | Critical | **Owner decision pending** | §4.3 "Decision ACTOR-1, blocking finding R9-1"; §2.2 | The control is now specified in full: exact `ActorCode` ≤ 50, whether a user row is seeded, `ModifiedByCode` carries the same value, no `TicketActionPolicy` bypass, and the grid mask question. This is exactly what the decision needs to be answerable. |
| R9-2 (SCHED-1/LATE-1 overload) | High | **Partially addressed** | §4.1 "Withdrawn"; "Single invariant, to be filled by LATE-1" | The two-rule defect is genuinely withdrawn, not reworded. Four clauses are enumerated for the single expression. The expression itself is unset, so implementability still depends on LATE-1. |
| R9-3 | High | **Addressed** | §4.3 concurrency bullet; §5; §8 concurrency row | Conditional update on status + `RowVersion`, zero-row/`DbUpdateConcurrencyException` → roll back that ticket, no inline retry, next run retries. The human path keeps `LoadMutableTicket`. This is a real mechanism, not an assertion. |
| R9-4 | High | **Owner decision pending** | §4.4 "Decision SCHED-1"; §4.3 | Page-load is now explicitly rejected as the design, with the four reasons. Host/cadence/cap/drain/run-record are pushed to SCHED-1 with the right content. See N6: the run record itself has no design. |
| R9-5 | Medium | **Partially addressed** | §4.3 `take` bullet; §8 over-cap row | "Do not copy 200 as a reasoned volume" plus "a capped run must record that more rows may remain" is the correct answer. The number stays with SCHED-1. |
| R9-6 | Medium | **Addressed** | §4.3 `CloseExpired(DateTime now, int take)`; §4.2 step 3 | Injectable `now` on both the job and the human boundary; tests pass 71:59 / equal / 72:01. Mirrors `RunMonitorPass`. Verified as the existing pattern. |
| R9-7 | Medium | **Addressed** | §7 bullet 2 | Index is now part of the requirement: `(AutoCloseDue, StatusId)` filtered `AutoCloseDue IS NOT NULL`, include `CompanyId`, `Id`, with DBA selectivity confirmation. Correct. |
| R9-8 | Medium | **Owner decision pending** | §4.2 "Finding R9-8 and decision MANUAL-1, both open" | Badge text, requester-Close-after-deadline, and reassign/priority availability after the deadline are all explicitly left open and the plan refuses to hide controls by accident. Correct handling. |
| R9-9 | Medium | **Partially addressed** | §2.3 "Finding R9-9"; §13 limitations | Behaviour is now specified and must be tested (requester-as-assignee keeps a running response clock; `Closed` as a pause name pauses it permanently; `StoppedAt` never cleared). The actual pause membership remains R7 data that is not an accepted baseline — correctly labelled. |
| R9-10 | Low | **Addressed** | §2.1 "Finding R9-10"; §4.2 step 5 | Retained `ResolutionText`/`ResolvedOn` declared as intent, with the R8 file retained and replacement deferred to R8-1-RULE. |

### 3.1 R9-specific requirements from the brief

- **Shared null `AutoCloseDue` semantics:** structure fixed, expression pending. Backfill options are three, stated, with "leave null and skip" named as the safe default. Good.
- **Conditional update / row-version:** specified at the right level of detail, including `ClosedOn = deadline` so a late run does not move the recorded close time.
- **Scheduler actor / audit identity / `ModifiedByCode`:** both carry ACTOR-1; refusing to write the requester's code is called out with the reason. Good.
- **Batch failure / poison rows:** per-ticket transaction, catch, roll back that ticket, record id and exception type, continue; a run that spent its cap on failures must not report an empty backlog. Correct in principle — see N6 and N7.
- **Injected clock and 72-hour tests:** addressed.
- **R7 pause interactions / requester-as-assignee:** addressed by preservation plus a required test.
- **Manual closure / backlog / post-deadline UI / reopen:** manual close clears the deadline; reopen is refused once past the deadline even if the job has not run; reopen from `Closed` is refused because `Closed` is terminal. Correct, and it fixes an error in the first review (see §6).
- **R8/R9 ordering and shared DTO:** now explicitly one change set, R8 migration first. This closes cross-requirement dependency 3 from the first review.

---

## 4. R10 — finding-by-finding disposition

| ID | Severity | Disposition | Cited revised section | Note |
| --- | --- | --- | --- | --- |
| R10-1 | High | **Addressed** (with a documented limitation) | §2.1 "Finding R10-1"; §4.1 numbered steps; §7 Create | The guessed `INSERT` is replaced by: prove `usp_CreateRole` exists, call it, capture `@OutRoleId`, verify with the RoleList projection, grant after. Fail-closed. The limitation — the DDL and key length are still not in Git — is recorded rather than papered over. |
| R10-2 | High | **Owner decision pending** | §2.3; §4.1 `ITSM.Approval.View` row; §10 AUTH-1 | Correctly separated from the R8 Switch User question. The exposure analysis is better than the first review's: `GetApprovalQueue` filters by `ApproverCode`, so granting the tab shows only the holder's own pending rows. My original "it exposes the approval queue" was imprecise; the revision is right. |
| R10-3 (UI-1) | Medium | **Partially addressed** | §4.1 `UI.ITSM_CreateTicket.View` row; §10 UI-1 | The actionable half (`UI.ITSM_CreateTicket.View`) is open and correctly described as "absent surface, not an error". The other half of my finding — "should the manager see unassigned?" — is answered: there is no such grant and visibility is universal. My premise was partly wrong; the revision corrects it. |
| R10-4 (QUEUE-1) | Medium | **Owner decision pending** | §2.5 "Finding R10-4. Decision QUEUE-1, open" | Correctly notes R9 does not close a Pending Approval ticket, so an absent approver has no automatic escape. No coverage invented. |
| R10-5 (R10-SCOPE) | Medium | **Addressed** as scope; decision open | §1 "What configurable means"; §4.2 table (a)/(b) | The delivered scope is now unambiguous: RBAC only under WHO-1 option A, no routing change. Option (b) is explicitly not designed. This is the right shape for a decision. |
| R10-6 | Low | **Owner decision pending** | §2.1 "Finding R10-6"; §7 Rollback | The `IsSystem` bit is left open with its delete consequences spelled out, including that the Role List delete is a raw `DELETE` that throws on an FK and that `IsSystem = 1` hides the button. Excellent consequence trace. |
| R10-7 | Low | **Addressed** | §2.4 "Finding R10-7"; §5 | Current shape kept: `ActorCode` is the employee code, role not stored, and the trade-off (role not derivable historically) is named. A deliberate, documented limitation rather than a gap. |

### 4.1 R10-specific requirements from the brief

- **Role creation via verified `usp_CreateRole`, no guessed DDL:** satisfied.
- **Fail-closed when evidence is missing:** satisfied — step 1 stops if the procedure is absent; the grant script must fail rather than no-op. See N11 for the copy-paste hazard.
- **Existing Agent/Admin permissions:** a full grant table is reproduced in §2.1 and preserved; the Agent exclusion of ApprovalConfig is quoted as an explicit comment. Rollback touches only keys this change added and stops on foreign references.
- **Role deletion/rollback safeguards:** §7 is the best part of the revision — delete only when no `RolePermission` and no `UserRole` remain, never via the Role List button.
- **Approval tab authorization and approver discovery:** correct, including that `CanViewTicket` lets a pending approver open the detail page without either permission, and that the notification link depends on an absolute origin.
- **`UI.ITSM_CreateTicket.View`:** open (UI-1), correctly not guessed.
- **Delivered scope RBAC vs approval behaviour:** stated as RBAC only. See N10 for the consequence.
- **Global IT Head configuration and preserved workflow:** unchanged and explicitly fenced (HEAD-1 stays open, no branch rows invented, no precedence edit under option A).

---

## 5. Newly discovered risks and contradictions

Severity is assessed against coding risk, not against requirement risk.

### N1 — High — R8's audit-shortening fallback exceeds the limit it is protecting

§5 step 4 says: "If a future name were longer than 1000, the writer shortens `Detail` to 997 characters plus `...` **before** calling `AddAudit`, and prefixes `Name shortened. `".

`"Name shortened. "` is 16 characters. 997 + 16 = **1013 > 1000**, so `AddAudit` returns "Audit detail must be 1000 characters or fewer." and the transaction rolls back — deleting the file. The fallback defeats itself in the exact case it exists for. The fix is arithmetic: reserve the prefix, e.g. truncate the name to `1000 - prefix.Length` before adding it.

This is currently unreachable (validation caps names at 255), which is why it is a coding defect rather than a live bug — but it is dead code that would fail the first time a longer cap is allowed, and the plan explicitly presents it as the safeguard.

### N2 — High — R8 names `AddAudit` as the integration point, but it is private to another class

§5 step 3 requires: "Insert the attachment row, obtain `Id`, then `AddAudit` in that same transaction. If `AddAudit` returns an error or `SaveChanges` fails, roll back…"

`AddAudit` is `private static` on `TicketUpdateService` (`AnmolDristi/ITSM/BLL/TicketUpdateService.cs` L1033), taking `(ItsmDbContext, Ticket, string, string, string, string, string, DateTime)` and reading `ticket.CompanyId.Value`. `TicketAttachmentService` is a separate class and cannot call it. `TicketService` does not call it either — it adds audit rows inline (L258, L360).

So the plan's "one transaction" is correct in intent and not implementable as written without a refactor the plan never mentions: extract the writer into a shared helper (e.g. a `TicketAuditWriter` taking context + ticket), or duplicate the validation, or make the method `internal static`. Each has a cost the owner should see — a shared helper also touches the R1–R7-adjacent `TicketUpdateService`, which the plan's own regression list says must not be edited under test. That is the sharpest contradiction in R8: the safest audit design requires an edit the plan forbids while the tester is on the tree.

### N3 — High — Under the hard rule, R8's own re-resolution UAT row cannot pass

Three stated elements collide:

1. §4.1 hard rule: filtered unique index on `(TicketId)` where `AttachmentPurpose = 'Resolution'`.
2. §4.4: the upload panel is visible "only when `HasResolutionAttachment` is false".
3. §12: deleting a resolution file is out of scope, and there is no soft-delete column.

`HasResolutionAttachment` is true forever after the first upload, so the panel never returns. With a unique index and no delete, a second resolution interval can only work by *updating the existing row in place*. But §4.1 leaves "update in place vs insert + soft-delete" open. Therefore, under hard rule + insert-new, §8's row "Reopen, then resolve again with a new file → the old file's fate is visible in the list" is unsatisfiable — there is no path that stores the new file, and the panel is hidden anyway.

The plan must either select update-in-place as part of R8-1-RULE (and say the panel condition becomes "no *current* resolution file", not "no row ever"), or add a supersede/soft-delete marker. As written, the decision is under-specified in a way that will surface only during UAT.

### N4 — Medium — R8's status race is asserted, not mechanised

§4.3 step 4 and §5 step 5 say: "if status is no longer `Resolved` at insert time, the insert does not commit and the new file is deleted."

No mechanism is named. Unlike R9 — which specifies a conditional update with `RowVersion` — R8 does not say whether this is a conditional insert (`INSERT … SELECT … WHERE status = Resolved`), a locked re-read, or a post-insert validation inside the same transaction. A plain `if (status != Resolved) return` before the insert reintroduces exactly the check-then-act the plan bans for uniqueness. The correction is one sentence, but it must be written, otherwise the most likely implementation is the racy one.

### N5 — Low — R8's option text refers to a state that does not exist

§4.1 hard-rule row: "where `AttachmentPurpose = 'Resolution'` and the row is not in a deleted state" — followed immediately by "This plan has no delete/soft-delete column today." The self-correction is there, but an implementer reading the option list first will look for a column that does not exist. State the predicate as `WHERE AttachmentPurpose = N'Resolution'` only.

### N6 — High — R9's run record has no storage design and no migration

§4.3 requires the run to record "rows closed, rows skipped for concurrency, rows failed, whether the cap stopped the run early", and poison rows to be "listed on the run record". §8 tests depend on it ("That ticket rolls back and is listed on the run record"; "a capped run records that it stopped early"). §4.4 assigns the record's *content* to SCHED-1.

But nothing in §7 (Migration) creates a place to put it. There is no proposed table, no column, no log schema, and no decision ID for "where does the run record live". If SCHED-1 chooses SQL Server Agent, `msdb` job history gives a partial record but not per-ticket failures; if it chooses a Windows Service, the record must be a table or structured log. The plan therefore specifies an observability control whose substrate is undecided — and R9-4 was precisely the finding about "no signal". This should become an explicit decision (call it RUNREC-1) or be folded into SCHED-1 with the storage named.

### N7 — Medium — R9's poison-row handling signals starvation but does not prevent it

Rows are selected `ORDER BY AutoCloseDue, Id` with a `take` cap, and a failing row is "left for the next run". A row that fails deterministically therefore reappears at the head of every batch until an operator intervenes, consuming one slot of every run forever — and if the cap is small, or several rows fail, later tickets may never be selected while the run record dutifully reports failures.

The plan is honest ("The next run may see the same rows; the run record is how an operator sees that"), which is why this is not a repeat of R9-4. But "visible" is not "bounded". Minimum correction: an attempt counter or a skip-until timestamp on the row, or excluding ids already failed in this run and ordering failures last. Otherwise a single malformed ticket quietly delays the whole backlog indefinitely.

### N8 — Low — `AutoCloseDue` may be written on a ticket that is not Resolved

§4.2 step 5 applies "the LATE-1 expression" to `AutoCloseDue` on reopen, and only clears it "if the expression says the deadline does not apply off Resolved". So an In Progress ticket can carry a due timestamp. That is harmless only because §4.3's predicate includes status `Resolved`. If a later change relaxes the predicate, stale deadlines become eligible. Either state the invariant "`AutoCloseDue` is only meaningful while status is Resolved" as a documented column contract, or always null it off-Resolved.

### N9 — Medium — R10 contradicts itself about whether WHO-1 blocks

§13 lists **WHO-1 (option B blocks this document entirely)** under "Blocking owner decisions". §11 says the sequence "still waits on KEY-1, R10-6, and a database where `usp_CreateRole` is known to exist" — WHO-1 is absent from the wait list, and step 1 says only "Do not start option B".

An implementer reading §11 will build the role script under option A without an owner decision on WHO-1. Given that the approved sentence is "The manager approves Service Requests and Change Requests", and §1 argues that sentence is already true via `ReportingManagerCode`, WHO-1 is exactly the kind of interpretation AGENTS.md §3.6 says must not be resolved by inference. Add WHO-1 to §11's wait list, or state that option A is the confirmed reading and WHO-1 is closed.

### N10 — Medium — If UI-1 and AUTH-1 are both denied, the delivered role has no approval surface

Under the plan's own tables: `ITSM.Approval.View` withheld (AUTH-1), `UI.ITSM_CreateTicket.View` withheld (UI-1), `ITSM.Queue.View` not granted, ApprovalConfig not granted, and approval identity unchanged (`CanApproveTicket` = pending row). The role's only effect is `ITSM.Ticket.View` plus module/list navigation. A holder who is not a reporting manager can see tickets and do nothing else; a holder who is a reporting manager can approve — but could already, without the role.

That is a legitimate outcome of "RBAC only", but it should be decided knowingly: the register entry for AUTH-1/UI-1 should state that denying both makes the new role decorative, and that the requirement's "manager approves" sentence is then satisfied entirely by pre-existing behaviour. Otherwise the owner is choosing invisible options.

### N11 — Low — R10's fail-loud grant requirement fights the existing file convention

§4.1: "The Manager script must fail if the key is absent after the procedure step." Existing scripts (`itsm_role_permissions.sql`, `itsm_phase1b_permissions.sql`) deliberately no-op when the role lookup is null. A new script that copies the surrounding structure will silently no-op and reintroduce R10-1. The revision names this hazard in §9 — the correction is to make the divergence explicit in the script header, so the next maintainer does not "restore consistency".

---

## 6. Corrections to the first review

Intellectual honesty requires recording where the revisions were right and the first review was not:

1. **R10-2 exposure claim.** I wrote that widening `tabApprovals` "exposes the approval queue". The revision shows `GetApprovalQueue` filters by the caller's own `ApproverCode` and company, so the tab shows only the holder's own pending rows. The permission question is real; the exposure claim was overstated.
2. **R10-3 unassigned question.** I asked whether the manager should "see unassigned" as a grant. There is no such grant: `tabUnassigned` visibility is universal and contents are BLL-filtered. Only the create-ticket half was actionable.
3. **R9 reopen-after-auto-close.** My UAT scenario 9 assumed a job-closed ticket could be reopened. `Closed` is terminal and there is no `Closed → In Progress` edge, so the correct test is a refusal. The revision states this correctly and the approved scope supports it.
4. **R8/R9 shared surface.** My dependency 3 said both plans under-list `TicketDetailService`/`TicketDetailDto`. Both revisions now list them and specify a single change set — resolved.

---

## 7. Remaining owner decisions

### R8 (5)

| ID | Decision |
| --- | --- |
| R8-1-RULE | Hard filtered unique index vs advisory. If hard: update-in-place vs insert + soft-delete (see N3 — insert-new + no delete makes re-resolution impossible). |
| R8-3 choice | (b) resolve-then-optional-upload, or (c) one server operation. (a) requires changing the approved "optional" wording. |
| R8-4 | Is downloading a resolution file stricter than `CanViewTicket`? |
| R8-6 | What happens to the existing resolution file on reopen and on the next resolve (coupled to R8-1-RULE and LATE-1). |
| Switch User | May an impersonated session upload the resolution file? (Not AUTH-1.) |

### R9 (8)

| ID | Decision |
| --- | --- |
| SCHED-1 | Host, cadence, cap, drain (loop vs next-run), run record. |
| ACTOR-1 | Sentinel value ≤ 50 chars, whether a user row is seeded, `ModifiedByCode` parity, no policy bypass, grid mask vs raw. |
| BACKFILL-1 | Existing Resolved rows: close on first run, grace window, or leave null. |
| LATE-1 | The one deadline expression, including null and never-started clock. |
| EQ-1 | Who wins the equal instant (reopen boundary vs job boundary). |
| MANUAL-1 | May the requester still close after the deadline, before the job? |
| R9-8 (no ID) | Badge/text for "past the window, waiting"; whether reassign/priority stay available after the deadline. |
| NOTE-1 | Does auto-close send a notification? |

**New, recommended:** RUNREC-1 (or an explicit clause inside SCHED-1) — where the run record lives and how per-ticket failures are retained (N6).

### R10 (9, plus 1 conditional)

| ID | Decision |
| --- | --- |
| WHO-1 | Option A (role is RBAC only; `ReportingManagerCode` approves) or B (role holders approve). B is not designed. |
| KEY-1 | The `RoleKey` string; `ITSM_Manager` is only a proposal and its length is unverified. |
| R10-6 | `IsSystem` 0 or 1, with the delete consequences. |
| UI-1 | Grant `UI.ITSM_CreateTicket.View`? |
| AUTH-1 | Grant `ITSM.Approval.View`? Admin grant stays either way. |
| QUEUE-1 | Coverage when the approver is absent. |
| R10-SCOPE | Stay on the single global row + two flags, or design per-company/per-category routing later. |
| HEAD-1 | Schema says branch/plant IT Head; code is one global row. Unresolved, blocks branch IT Head work. |
| IMP-1 | May Switch User approve? |
| R10-7 (conditional) | Only if the owner wants the role name stored on the audit row. |

**Register total: 22 decisions, plus 1 recommended (RUNREC-1) and 1 conditional (R10-7).**

---

## 8. Implementation blockers before coding

**R8**

1. R8-1-RULE, R8-3 choice, R8-4, R8-6 + LATE-1, Switch User — all owner decisions.
2. N2: name how the audit writer becomes callable from `TicketAttachmentService` (shared helper vs `internal` vs duplicate), and resolve the conflict with "do not edit `TicketUpdateService` while the tester is on the tree".
3. N4: state the status-guard mechanism (conditional insert or locked re-read), not just the outcome.
4. N3: make R8-1-RULE's replace semantics consistent with the `HasResolutionAttachment` panel condition and the re-resolution UAT row.
5. N1: fix the `997 + 16` arithmetic if the shortening branch is kept.

**R9**

1. SCHED-1, ACTOR-1, BACKFILL-1, LATE-1, EQ-1, MANUAL-1, R9-8, NOTE-1.
2. N6: name the run record's storage; without it, poison-row and cap observability are unimplementable and R9-4's "signal" is not delivered.
3. N7: bound the starvation case (attempt counter, skip-until, or failures ordered last).
4. N8: state the `AutoCloseDue` validity invariant.

**R10**

1. WHO-1, KEY-1, R10-6, UI-1, AUTH-1, QUEUE-1, R10-SCOPE; HEAD-1 and IMP-1 for anything beyond option A.
2. N9: reconcile §11 and §13 on WHO-1 before anyone follows §11.

**All three**

- R1–R7 tester acceptance is still an unaccepted baseline. R8 and R9 both edit shared ITSM files; R10 option A does not, but must not be executed against the tester's database.

---

## 9. Recommendation

**Yes — the plans are ready for an owner decision register. They are not ready for coding.**

The revisions did the work a decision register needs: every open question now has an ID, the options are costed, the consequences are stated (including rollback and delete behaviour), and nothing is resolved by inference. The remaining 22 decisions are answerable by an owner without further engineering analysis.

Recommended register sequencing:

1. **Decide together, they are coupled:** R8-1-RULE + R8-6 + LATE-1 (one lifecycle), and AUTH-1 + UI-1 (one capability set, see N10).
2. **Decide before any scheduler work:** SCHED-1 (+ RUNREC-1), ACTOR-1, BACKFILL-1, EQ-1, MANUAL-1.
3. **Decide WHO-1 first among R10 items** — if option B, R10 is a different plan and §4–§7 are void.
4. **Then record:** the four R8 technical corrections (N1–N4), R9's run record and starvation bound (N6, N7), R10's §11/§13 reconciliation (N9).

With those decisions and corrections recorded, R8 and R10 become implementable in a single pass; R9 remains the highest-risk item because it adds schema, a scheduler, an actor model and a destructive unattended path.

---

## 10. Verification limitations and read-only confirmation

**Limitations**

1. `AnmolDristi/Web.config` was not read (security boundary, AGENTS.md §3.4). The effective request-size limit and IIS deny for `~/UploadedFiles/ITSM/` remain unverified, as the revisions themselves state.
2. No database was inspected. `dbo.Role`, `usp_CreateRole`, `RoleKey` length, and any live `ITSM Manager` row remain unknown — which is R10-1's own accepted limitation.
3. No execution: no SQL, no build, no test run, no site launch. Dispositions are from reading the four documents and spot-checking the code claims listed in §1.1.
4. The working tree contains scratch copies (`_merge_tmp/`, `_agent_build_out*/`) of several BLL files. The spot-checks above were taken from `AnmolDristi/`, not those copies. Their presence is noted, not assessed.
5. R1–R7 work in the working tree was not treated as accepted; where a revision depends on it (R9-9 pause data), that dependency is recorded as unresolved rather than validated.

**Read-only confirmation**

- This review created exactly one file: `docs/itsm-r8-r10-freebuff-second-review.md`.
- The first review and the three plans were not modified.
- No source, SQL, migration, configuration, test or database object was created, changed or deleted; no SQL was executed.
- No staging, commit, push, deployment or branch change. Branch `cursor/itsm-category-order-filters` at `fdb3cf64`.
- All pre-existing dirty and untracked files were preserved.
