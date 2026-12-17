# ITSM R8 / R9 / R10 — Owner Decision Register

| | |
| :--- | :--- |
| **Compiled** | 27 November 2026 |
| **Authoritative source** | `docs/itsm-r8-r10-freebuff-second-review.md` (FreeBuff, 2026-11-27), §7 inventory, §8 blockers, §9 sequencing |
| **Context** | `docs/itsm-r8-r10-freebuff-review.md`; `docs/itsm-r8-resolution-attachment-plan.md`; `docs/itsm-r9-reopen-auto-close-plan.md`; `docs/itsm-r10-configurable-approval-plan.md` |
| **Review basis stated by that review** | Branch `cursor/itsm-category-order-filters` @ `fdb3cf64` |
| **This document** | Planning record only. It extracts decisions. It does not answer them, authorize implementation, or edit the reviews or the plans. |

## What this register is

The second review’s inventory is the list. It reports **22 decisions**, plus recommended **RUNREC-1**, plus conditional **R10-7**. This file records those 24 entries and no others.

**Baseline (compiled 2026-11-27):** every entry was **Pending**, with blank owner response and decision date. Nothing in the then-current workflow, and nothing in the plans’ description of option A, was treated as an owner approval.

**Additive update 2026-11-30:** selected entries below now record **confirmed** owner/business clarifications. Unlisted entries remain **Pending**. Confirmed routing/decision text does **not** by itself mark UAT tests PASS.

Where a plan and the second review use the same words, both are cited. Where the second review does not give an option, a recommendation, or a consequence, the gap is stated. It is not filled.

Technical notes N1–N5, N7, N8, and N11 in the second review are coding corrections. They are not decision IDs and they are not given entries. N6 is the reason RUNREC-1 exists. N9 and N10 are consequences of WHO-1, AUTH-1, and UI-1, and they are recorded on those entries.

## Inventory

| # | Decision ID | Requirement | In the 22? | Blocks implementation (second review §8) | Resolve with |
| ---: | :--- | :--- | :--- | :--- | :--- |
| 1 | R8-1-RULE | R8 | Yes | Yes | R8-6, LATE-1 |
| 2 | R8-3 choice | R8 | Yes | Yes | — |
| 3 | R8-4 | R8 | Yes | Yes | — |
| 4 | R8-6 | R8 | Yes | Yes | R8-1-RULE, LATE-1 |
| 5 | Switch User | R8 | Yes | Yes | — |
| 6 | SCHED-1 | R9 | Yes | Yes | RUNREC-1 (storage); before scheduler work |
| 7 | ACTOR-1 | R9 | Yes | Yes | Before scheduler work |
| 8 | BACKFILL-1 | R9 | Yes | Yes | LATE-1 must agree on null; before scheduler work |
| 9 | LATE-1 | R9 | Yes | Yes | R8-1-RULE, R8-6; also EQ-1 at the equal instant |
| 10 | EQ-1 | R9 | Yes | Yes | LATE-1 at the equal instant; before scheduler work |
| 11 | MANUAL-1 | R9 | Yes | Yes | Before scheduler work. Separate from R9-8 |
| 12 | R9-8 | R9 | Yes | Yes | Separate from MANUAL-1 |
| 13 | NOTE-1 | R9 | Yes | Yes | — |
| 14 | WHO-1 | R10 | Yes | Yes | Before every other R10 decision |
| 15 | KEY-1 | R10 | Yes | Yes | After WHO-1 |
| 16 | R10-6 | R10 | Yes | Yes | After WHO-1 |
| 17 | UI-1 | R10 | Yes | Yes | AUTH-1; after WHO-1 |
| 18 | AUTH-1 | R10 | Yes | Yes | UI-1; after WHO-1 |
| 19 | QUEUE-1 | R10 | Yes | Yes | After WHO-1 |
| 20 | R10-SCOPE | R10 | Yes | Yes | After WHO-1 |
| 21 | HEAD-1 | R10 | Yes | Qualified — see entry | After WHO-1 |
| 22 | IMP-1 | R10 | Yes | Qualified — see entry | After WHO-1 |
| — | RUNREC-1 | R9 | No. Recommended | Yes for R9 observability (N6 / §8) | SCHED-1 |
| — | R10-7 | R10 | No. Conditional | Only if the condition is taken up | After WHO-1 |

Count check: R8 5 + R9 8 + R10 9 = **22**. RUNREC-1 and R10-7 are additional and are not part of that 22.

## Grouped dependencies

These three rules are copied from the second review §9. They are instructions to the owner about order. They are not answers.

1. **Resolve together:** `R8-1-RULE`, `R8-6`, and `LATE-1`. The second review calls this one lifecycle. R8 upload eligibility while Resolved waits on the R9 deadline. The fate of the existing resolution file on reopen and on the next resolve waits on R8-1-RULE. N3: a hard unique index plus insert-new, with no delete column, makes the re-resolution UAT row unsatisfiable.
2. **Resolve together:** `AUTH-1` and `UI-1`. The second review calls this one capability set (N10). Denying both leaves the new role with `ITSM.Ticket.View` plus module and list navigation. A holder who is not a reporting manager can see tickets and do nothing else. A holder who is a reporting manager can approve, and could already do so without the role. The requirement sentence “The manager approves Service Requests and Change Requests” is then carried entirely by pre-existing behaviour. That outcome has to be chosen on purpose.
3. **Resolve `WHO-1` before any other R10 decision.** The other R10 entries are KEY-1, R10-6, UI-1, AUTH-1, QUEUE-1, R10-SCOPE, HEAD-1, IMP-1, and conditional R10-7. Option B (role holders approve) is not designed. The second review §9 says option B makes R10 a different plan and makes plan §§4–7 void. Plan §13 says option B blocks that document entirely. The second review N9 says the approved sentence must not be read as option A merely because `ReportingManagerCode` already approves. This register does not select option A.

Second review §9 also says to decide, before any scheduler work: SCHED-1 (with RUNREC-1), ACTOR-1, BACKFILL-1, EQ-1, and MANUAL-1. R9-8 is on the §8 blocker list and is not named in that “before scheduler work” sentence. Both statements are kept.

## Entries

### R8-1-RULE

| Field | Record |
| :--- | :--- |
| Decision ID | `R8-1-RULE` |
| Requirement | R8 |
| Status | **Confirmed** (decision confirmed; further matrix UAT rows may still be open) |
| Owner response | **One active resolution attachment per ticket** (hard single-file rule). **Replacement** of that file on a later eligible upload/resolve keeps a single active resolution attachment (recorded replacement behaviour). |
| Decision date | 2026-11-30 |
| Decision statement | Hard filtered unique index versus advisory. If the rule is hard: update-in-place versus insert plus soft-delete. Insert-new with no delete makes re-resolution impossible (second review N3). |
| Options | **Enforcement, plan §4.1.** Hard rule: filtered unique index on `(TicketId)` where `AttachmentPurpose = 'Resolution'` and the row is not in a deleted state. The same paragraph says this plan has no delete or soft-delete column today, and the index can be `WHERE AttachmentPurpose = N'Resolution'` only if rows are never soft-deleted. A violation is the message “a resolution file is already stored”, not a raw SQL error. Advisory: say so in the requirement; two resolution rows are an accepted race outcome; do not describe the rule as hard. **Replace, same section, also undecided.** Update the existing row in place (same `Id`), or insert a new row and soft-delete the old. |
| FreeBuff recommendation | None on which option to pick. Sequencing: resolve together with R8-6 and LATE-1. N3 is a consistency constraint, not a selection: either update-in-place is part of this decision and the panel condition becomes “no current resolution file”, or a supersede or soft-delete marker is added. |
| Consequences and affected plan sections | Blocks finding R8-1. Single-file behaviour does not start until this is set. The `AttachmentPurpose` column and its check constraint do not depend on it (plan §4.1, §7). The filtered unique index stays out of the migration until the hard rule is chosen (§7, §11 step 1). Plan §4.3 step 2: enforce the chosen rule inside the insert transaction; a check-then-act is banned as the only guard if the rule is hard. §5 step 7: unique-index violation text applies only if the hard rule is chosen. §8 concurrent-upload and second-upload rows change meaning under advisory. §12: deleting a resolution file is out of scope except compensation and except whatever this decision says about replace. N5: the hard-rule sentence mentions a deleted state that the plan says does not exist. |
| Dependencies | Resolve with R8-6 and LATE-1. R8 plan §10 also lists LATE-1 as bounding how long a Resolved ticket can still receive a file. R9 plan §4.2 step 5: reopen keeps the R8 file; replacement on the next resolve is this decision. |
| Blocks implementation | **Cleared for the one-active + replace rule** by the 2026-11-30 confirmation. LATE-1 / remaining R8-6 window questions may still block related eligibility work. |
| **2026-11-30 confirmation** | Source: business/UAT closure documentation instruction (2026-11-30) stating this rule is already confirmed. Chosen enforcement: **hard one-active resolution attachment**; **replacement** recorded (single active file after replace). Does **not** alone close LATE-1 or mark every R8 UAT matrix row PASS. |
| **Additive owner direction (2026-12-17)** | Source: owner chat request (2026-12-17): while the ticket is Resolved and until it is Closed, the assignee may attach **one or more** resolution files, including a **`.zip`**. Prior resolution files are kept (no in-place replace). The 2026-11-30 one-active + replace confirmation above is **preserved as history** and is **superseded for product behaviour** by this direction. Companion deploy script (not auto-run): `Database/Deployments/ITSM_AllowMultipleResolutionAttachments_20261217.sql`. Does **not** authorize UAT/LIVE execution by itself. Does **not** alone close LATE-1. |

### R8-3 choice

| Field | Record |
| :--- | :--- |
| Decision ID | `R8-3 choice` |
| Requirement | R8 |
| Status | Pending |
| Owner response | |
| Decision date | |
| Decision statement | Choose the order of resolve and the optional file: (b) resolve, then optional upload, or (c) one server operation. (a) requires changing the approved “optional” wording. This ID is not FreeBuff UI-1. |
| Options | Plan §4.4. **(a)** File required before resolve. Block `ChangeStatus` to Resolved without a stored resolution file. Compensation owner: `ChangeStatus`. Conflicts with “optional”. **(b)** Resolve, then optional follow-up. Status commits with no file. A later `SaveResolutionFile` may add one. A submitted file that fails is visible. A ticket that never receives a file stays valid. Compensation: `SaveResolutionFile` deletes its own file if metadata or audit rolls back, and does not roll back the earlier resolve. **(c)** One server operation. The resolve post carries the file. If the status change fails after the bytes were written, that operation deletes the file. If the file fails, the status change is not committed. Compensation: one BLL operation around both, with file compensation outside the SQL transaction. |
| FreeBuff recommendation | None. The first draft recommended (b). Plan §4.4 withdraws that recommendation as a decision. The second review §2 records the withdrawal. (b) remains the option that matches “optional” and avoids editing the prompt. That description is not a selection. |
| Consequences and affected plan sections | Not implementable until one option is chosen (second review §2, finding R8-3). Plan §1: a Resolved ticket with no file is valid while the file stays optional. §5 step 1: the file is outside the resolve transaction unless (c) is approved. §9: `ChangeStatus` text rules must not wait on the file unless (c) is approved. §11: sequence starts only after this choice is recorded. §4.4 control list (“visible only when…”) is written for (b). Multipart postback behaviour is required either way and is not this decision. |
| Dependencies | None of the three grouped sets. Distinct from UI-1. |
| Blocks implementation | Yes. Second review §8. Plan §13: “R8-3 choice (b or c)”. |

### R8-4

| Field | Record |
| :--- | :--- |
| Decision ID | `R8-4` |
| Requirement | R8 |
| Status | Pending |
| Owner response | |
| Decision date | |
| Decision statement | Is downloading a resolution file stricter than `CanViewTicket`? |
| Options | The sources state the question. They do not name a stricter gate. Plan §6: today’s download uses `CanViewTicket`, so a user who can open the ticket can download. The resolution file is not exempt from the company match inside that gate. Whether resolution files are more restricted than creation files is not decided. |
| FreeBuff recommendation | None. The second review §2 leaves the residual question open and treats the split between list and download as already addressed. |
| Consequences and affected plan sections | Plan §2.2 and §6: list and download are separate surfaces. List shows names to a caller who can open the ticket. Do not implement a stricter download rule until this is decided, and do not treat list and download as one control. §8 download row: a stricter rule is not tested until it is decided. Cross-company download returning 404 is the company gate, which the plan already requires and which is not this open question. |
| Dependencies | None of the three grouped sets. |
| Blocks implementation | Yes. Second review §8. Plan §13: “R8-4 download restriction, if any”. The “if any” is the plan’s wording. The decision is still unrecorded, so it still blocks. |
| Gap | What “stricter” would check, beyond `CanViewTicket` plus the company match, is not specified. |

### R8-6

| Field | Record |
| :--- | :--- |
| Decision ID | `R8-6` |
| Requirement | R8 |
| Status | **Partially confirmed** — next-resolve **replacement** follows confirmed `R8-1-RULE`; reopen keep-file / LATE-1 window still **Pending** |
| Owner response | Replacement behaviour on next eligible resolve/upload: single active resolution file (per R8-1-RULE 2026-11-30). Reopen/file-eligibility vs LATE-1 **not** newly decided here. |
| Decision date | 2026-11-30 (replacement portion only) |
| Decision statement | What happens to the existing resolution file on reopen and on the next resolve. Coupled to R8-1-RULE and LATE-1. |
| Options | Plan §4.4: the previous resolution file remains, is replaced, or blocks the new file. That choice is R8-1-RULE. §8 re-resolution row: old file kept, replaced in place, or second file refused. Already specified, and not the open choice: upload is refused after status leaves Resolved (Closed, or In Progress on reopen); a later resolve opens a new eligibility interval; reopen does not delete the file inside R9’s status change unless R8-1-RULE says so. |
| FreeBuff recommendation | None on the file’s fate. Sequencing: resolve together with R8-1-RULE and LATE-1. Second review §2: the content of “replace vs keep vs block” stays deferred to R8-1-RULE. N3: under the hard rule plus insert-new and no delete, §8’s row “the old file’s fate is visible in the list” cannot be satisfied, and the panel stays hidden because `HasResolutionAttachment` stays true. |
| Consequences and affected plan sections | Plan §2.3, §4.4, §8 (reopen-then-resolve; upload after Closed or while In Progress), §10, §13. R9 plan §2.1 finding R9-10 and §4.2 step 5: reopen keeps the file. Upload eligibility during Resolved is bounded by LATE-1, not by “for as long as the row says Resolved”. |
| Dependencies | Resolve with R8-1-RULE and LATE-1. |
| Blocks implementation | Yes. Second review §8 lists “R8-6 + LATE-1”. Plan §13: file fate across reopen and re-resolve, together with LATE-1. |

### Switch User

| Field | Record |
| :--- | :--- |
| Decision ID | `Switch User` |
| Requirement | R8 |
| Status | Pending |
| Owner response | |
| Decision date | |
| Decision statement | May an impersonated session upload the resolution file? This is not AUTH-1. |
| Options | The sources state the question. They do not list further options. Plan §6: Switch User replaces `Session["WORKMAN"]` and sets `IsImpersonating`. ITSM does not read that marker today (second review §1.1). The approved R8 text does not mention impersonation. If the owner later refuses impersonated upload, pass a BLL boolean. Do not reference `System.Web` in the BLL. |
| FreeBuff recommendation | None. The second review §2.1 records the separation from AUTH-1 and leaves the question open. |
| Consequences and affected plan sections | Plan §6 Switch User row, §10, §13. An impersonated assignee would otherwise pass the assignee check, because the session’s `WORKMAN` is the impersonated user. |
| Dependencies | None of the three grouped sets. Distinct from R10 AUTH-1 (approval-tab grant) and from R10 IMP-1 (may Switch User approve). The second review inventories this row under the literal ID `Switch User`. No shorter ID is assigned. |
| Blocks implementation | Yes. Second review §8. Plan §13. |
| Gap | No coded decision ID. No yes/no option table. |

### SCHED-1

| Field | Record |
| :--- | :--- |
| Decision ID | `SCHED-1` |
| Requirement | R9 |
| Status | Pending |
| Owner response | |
| Decision date | |
| Decision statement | Host, cadence, cap, drain (loop versus next run), and run record. |
| Options | Plan §4.4 host: SQL Server Agent (cited there as the guidelines’ preference for the SLA poller), a Windows Service, or another external scheduler the owner names. Drain, plan §4.3: loop until a run finds no eligible row, or stop at the cap and continue next run. Run-record content, same sections: rows closed, rows skipped for concurrency, rows failed, and whether the cap stopped the run early. Page-load is rejected and is not an option (§4.4, four reasons). `Global.asax` is not the host. |
| FreeBuff recommendation | None on host, cadence, or cap. Sequencing: decide before any scheduler work, together with the storage question in RUNREC-1. The guidelines’ preference for SQL Server Agent is the plan’s citation. It is not a FreeBuff selection. The plan says “a timer somewhere” is not an answer. |
| Consequences and affected plan sections | Blocks findings R9-4 and R9-5. Plan §4.3: do not copy 200 as a reasoned volume. A capped run must record that more rows may remain and must not report the backlog as drained. §7: scheduler deployment waits on this decision. §11 step 5: the scheduler step is separate from `SlaMonitorService`. R7’s SLA poller, if it gets a host, should be a second step on that same host, not a second product. The plan does not create the host. |
| Dependencies | Run-record content is inside this decision. Where that record lives is RUNREC-1 (or, in the second review’s words, an explicit clause inside SCHED-1). This register keeps RUNREC-1 as its own entry. Also in the “before scheduler work” set with ACTOR-1, BACKFILL-1, EQ-1, and MANUAL-1. |
| Blocks implementation | Yes. Second review §8. Plan §13. |
| Gap | No cadence value and no cap number are proposed. “Another external scheduler the owner names” has no candidate list. |

### ACTOR-1

| Field | Record |
| :--- | :--- |
| Decision ID | `ACTOR-1` |
| Requirement | R9 |
| Status | Pending |
| Owner response | |
| Decision date | |
| Decision statement | Sentinel value at most 50 characters; whether a user row is seeded; `ModifiedByCode` carries the same value; no `TicketActionPolicy` bypass; grid mask versus raw display. Finding R9-1 is the finding this decision blocks. They are not one identifier. |
| Options | Plan §4.3 requires the answer to include all five points above. It does not offer a closed list of sentinel strings. A sentinel such as `SYSTEM` is an illustration of raw display, not a proposed value. Seed versus no seed, and raw `ActorCode` versus a mask, are the documented forks. The audit column has no foreign key today; a later foreign key would reject a sentinel with no user row. |
| FreeBuff recommendation | None on the value, the seed, or the mask. Sequencing: decide before any scheduler work. The second review §3 says refusing to write the requester’s code is called out with the reason. That is a constraint on the answer, not a chosen sentinel. |
| Consequences and affected plan sections | Blocks finding R9-1. Plan §2.2, §4.3 success and audit bullets, §5, §6, §8 audit-grid row, §9, §10, §11 step 3, §13. `AddAudit` refuses an actor code longer than 50 and the close rolls back. `ModifiedByCode` stores the same value, not a second unnamed value. The job does not call `AllowedTargetNames`. Do not insert the audit with the requester’s code unless this decision says that, because the grid would show the requester as the person who closed the ticket. A raw sentinel is visible because the name join falls back to `ActorCode`. |
| Dependencies | Before scheduler work, with SCHED-1, RUNREC-1, BACKFILL-1, EQ-1, and MANUAL-1. R9 plan §10: if this decision uses a sentinel and R10’s audit stores an employee code, the grid shows both kinds of actor. R10-7 does not add a role name. The first review §6.5 asked the display rules to agree; the revised R9 plan records the difference and does not merge the decisions. |
| Blocks implementation | Yes. Second review §8. Plan §13. |
| Gap | No candidate `ActorCode` is chosen or shortlisted. |

### BACKFILL-1

| Field | Record |
| :--- | :--- |
| Decision ID | `BACKFILL-1` |
| Requirement | R9 |
| Status | Pending |
| Owner response | |
| Decision date | |
| Decision statement | Existing Resolved rows: close on the first run, use a grace window, or leave null. |
| Options | Plan §4.1. Tickets already Resolved at deployment have `ResolvedOn` and no `AutoCloseDue`. **Close on first run:** backfill `AutoCloseDue = ResolvedOn + 72 hours`. Many become immediately eligible, and the first successful job closes that backlog. **Grace window:** backfill `max(ResolvedOn + 72 hours, deployment time + 72 hours)`. **Leave null:** leave the column null and let LATE-1’s null rule cover them. |
| FreeBuff recommendation | None as a selection. The second review §3.1 records the plan’s statement that an unfilled column plus a job that skips null closes nothing, and that this is the safe default until BACKFILL-1 and LATE-1 are both set. That default is not an owner choice. Sequencing: decide before any scheduler work. |
| Consequences and affected plan sections | Plan §4.1, §7 (“No backfill until BACKFILL-1 is decided”), §10, §11 step 1, §13 limitation: null `AutoCloseDue` closes nothing until LATE-1 and BACKFILL-1 say otherwise. Choosing the first option closes the existing Resolved backlog on the first successful run. |
| Dependencies | LATE-1’s null rule has to cover the leave-null option. Before scheduler work. Not in the R8-1-RULE / R8-6 / LATE-1 lifecycle trio, though LATE-1 is shared. |
| Blocks implementation | Yes. Second review §8. Plan §13. |

### LATE-1

| Field | Record |
| :--- | :--- |
| Decision ID | `LATE-1` |
| Requirement | R9 |
| Status | Pending |
| Owner response | |
| Decision date | |
| Decision statement | The one deadline expression, including null and a never-started clock. |
| Options | The expression is unset. Plan §4.1 requires one expression, written once, used by both reopen and the job, stating: the value written when status becomes Resolved; the value when status leaves Resolved (the proposed clear-to-null stays only if this decision agrees); what reopen does when the column is null; what the job does when the column is null. Skip-on-null is acceptable only if this decision also names a sweep or an alert for Resolved rows whose deadline is null. The withdrawn first-draft pair (reopen falls back to `ResolvedOn + 72 hours` when null; the job skips null) is not an option that remains available as two rules. |
| FreeBuff recommendation | None on the expression. Sequencing: resolve together with R8-1-RULE and R8-6. The equal instant is EQ-1, not a silent part of this decision (plan §4.2 step 3). |
| Consequences and affected plan sections | Blocks finding R9-2. Until the sentence exists, the job must not be coded with a private fallback (plan §4.1). Affected: R9 §4.1, §4.2 steps 3 and 5, §4.3 selection predicate, §5, §6, §8 null-deadline and reopen rows, §10, §11 step 2, §13. R8 plan §4.4 and §10: the same expression bounds how long a Resolved ticket can still receive a resolution file. Second review N8: §4.2 step 5 can leave `AutoCloseDue` set on a ticket that is not Resolved, unless the expression clears it off Resolved. N8 is a technical correction, not a separate decision ID. |
| Dependencies | Resolve with R8-1-RULE and R8-6. Must agree with EQ-1 at the equal instant. Must agree with BACKFILL-1 on null. |
| Blocks implementation | Yes. Second review §8, on both the R8 list (“R8-6 + LATE-1”) and the R9 list. R9 plan §13. R8 plan §13 includes it with R8-6. |
| Gap | “Never-started clock” is the second review’s inventory phrase and matches the first review’s required clause (“what the deadline is when the clock was never started”). The revised R9 plan’s four clauses do not use that phrase and do not state a separate case for a clock that never started. No expression text is supplied. |

### EQ-1

| Field | Record |
| :--- | :--- |
| Decision ID | `EQ-1` |
| Requirement | R9 |
| Status | Pending |
| Owner response | |
| Decision date | |
| Decision statement | Who wins the equal instant: the reopen boundary or the job boundary. |
| Options | Plan §4.2 step 3: the first draft’s “strictly before” for reopen and “job at or after” remains this decision. The plan does not pick it. At the equal instant the two boundaries must agree. The second review inventory names the two sides: reopen boundary versus job boundary. 71:59 does not close. 72:01 closes. The equal instant is the open case (§8). |
| FreeBuff recommendation | None. Sequencing: decide before any scheduler work. |
| Consequences and affected plan sections | Plan §4.2, §5, §8 injected-clock row, §10. A ticket at exactly the deadline cannot be both reopenable and eligible for the job. |
| Dependencies | Must agree with LATE-1 at the equal instant. Before scheduler work. Not business hours (plan §10). |
| Blocks implementation | Yes. Second review §8. Plan §13. |

### MANUAL-1

| Field | Record |
| :--- | :--- |
| Decision ID | `MANUAL-1` |
| Requirement | R9 |
| Status | Pending |
| Owner response | |
| Decision date | |
| Decision statement | May the requester still close after the deadline, before the job? |
| Options | The sources state the question. Plan §4.2: whether the requester still sees Close. Hiding Close would decide this. The control stays as it is until the decision is recorded. The server still refuses reopen once LATE-1 says the window has ended. |
| FreeBuff recommendation | None. Sequencing: decide before any scheduler work. |
| Consequences and affected plan sections | Plan §4.2, §5 (“Requester close, inside the window (MANUAL-1 may remove this after the window)”), §6 manual-close row, §8, §10. This is not finding R9-8. Requester close before the deadline stays the current path and clears `AutoCloseDue`. The plan’s impersonation refusal on requester close is marked proposed, not approved, and is not this decision. |
| Dependencies | Before scheduler work. Paired in the plan’s prose with R9-8 as both open, and kept as a different decision. |
| Blocks implementation | Yes. Second review §8. Plan §13. |

### R9-8

| Field | Record |
| :--- | :--- |
| Decision ID | `R9-8` |
| Requirement | R9 |
| Status | Pending |
| Owner response | |
| Decision date | |
| Decision statement | Badge or text for “past the window, waiting”; whether reassign and priority stay available after the deadline. The second review inventories this as “R9-8 (no ID)”. The R9 plan §10 says no separate decision ID was assigned. The finding ID is the register ID. No new ID is created here. |
| Options | Plan §4.2, explicit and not chosen. Badge or text meaning “past the window, waiting for auto-close” — no wording is proposed. Reassign and priority override, which work today because Resolved is not terminal: stay available, are blocked, or stay available with a warning. Close-after-deadline is MANUAL-1, not this entry. |
| FreeBuff recommendation | None. The second review §3 says the plan correctly refuses to hide controls by accident. |
| Consequences and affected plan sections | Plan §4.2, §5, §8 (“Until then, the server refusal is the test, not a new badge”), §9 (making Resolved terminal would change reassignment and priority override; those stay until this decision says otherwise), §10, §11 step 4 (deadline label on the shared DTO; no new badge until this is decided), §13. |
| Dependencies | Distinct from MANUAL-1. Not named in the second review’s “before any scheduler work” sentence. It is named in §8 as a blocker. Both facts are kept. |
| Blocks implementation | Yes. Second review §8. Plan §13. |
| Gap | No badge text is proposed. The ID is the finding ID because the sources assigned no other one. |

### NOTE-1

| Field | Record |
| :--- | :--- |
| Decision ID | `NOTE-1` |
| Requirement | R9 |
| Status | Pending |
| Owner response | |
| Decision date | |
| Decision statement | Does auto-close send a notification? |
| Options | The sources state the question. Plan §3: call `ItsmNotification.EnqueueForEmployee` only if the owner wants a message. The helper builds `TicketDetail.aspx?id=` only when an absolute http(s) origin is configured; otherwise it skips the notice and still allows the caller’s transaction to commit. Do not invent body text. |
| FreeBuff recommendation | None. |
| Consequences and affected plan sections | Plan §3, §10, §13. A missing origin skips the notice and does not roll back the close. No message body is in the plan. |
| Dependencies | None of the three grouped sets. Not in the “before scheduler work” sentence. It is on the §8 blocker list. |
| Blocks implementation | Yes. Second review §8. Plan §13. |
| Gap | No recipient, no body, and no yes/no option table beyond the question. |

### WHO-1

| Field | Record |
| :--- | :--- |
| Decision ID | `WHO-1` |
| Requirement | R10 |
| Status | **Confirmed** (decision confirmed; **implementation / UAT verification pending**) |
| Owner response | See **2026-11-30 business-owner clarification** below. Role membership alone still does **not** grant approval authority. |
| Decision date | 2026-11-30 |
| Decision statement | Option A: the role is RBAC only, and `ReportingManagerCode` approves. Option B: role holders approve. B is not designed. |
| Options | **A.** Role is RBAC only. A person approves because `TicketApprovals.ApproverCode` is their employee code, not because they hold the new role. No C# role check replaces `CanApproveTicket`. **B.** Role holders become approvers. Not designed. No UAT script. A later choice of B needs a backfill of pending rows whose approver is a reporting manager, and that backfill is not in the plan (§7). |
| FreeBuff recommendation | No option is recommended. Sequencing: decide this before any other R10 decision. If B, R10 is a different plan and plan §§4–7 are void (second review §9). N9: do not treat option A as the confirmed reading because the approved sentence “The manager approves Service Requests and Change Requests” is already true in code via `ReportingManagerCode`. The plan’s §1 argument that the sentence is already true is not an owner decision. |
| Consequences and affected plan sections | Option B blocks the R10 plan entirely (plan §13) and voids §§4–7 (second review §9). Option A, if it were later chosen, is the basis for §1, §4.1 (no role check on `CanApproveTicket`), §4.2 (do not edit precedence), §5, §6, §7 rollback item 6, §8 “option A” row, and §11. Plan §11’s wait list names KEY-1, R10-6, and a database where `usp_CreateRole` exists, and says “Do not start option B”. It does not list WHO-1. Plan §13 does list WHO-1. N9 records that contradiction. This register does not close it by following §11. |
| Dependencies | Before KEY-1, R10-6, UI-1, AUTH-1, QUEUE-1, R10-SCOPE, HEAD-1, IMP-1, and conditional R10-7. |
| Blocks implementation | **Routing decision confirmed** 2026-11-30. Remaining R10 IDs (KEY-1, UI-1, AUTH-1, …) stay as sequenced. Option B remains undesigned and is **not** selected. |

#### WHO-1 — dated decision entry (2026-11-30)

| Field | Record |
| :--- | :--- |
| **Decision** | **SR:** Approval Manager = requester’s **Reporting Manager**. **CR:** Approval authority = **IT Head / HOD**. Do **not** introduce a separate **ITSM Manager** approval authority for these two paths on this clarification. Preserve: role membership alone does not grant approval; existing approver validation controls remain. |
| **Requirement affected** | R10 / `WHO-1` |
| **Source** | Business-owner clarification received on **2026-11-30** |
| **Required validation** | SR → Reporting Manager route; CR → IT Head / HOD route (UAT evidence required; **do not mark PASS without evidence**) |
| **Status** | Decision confirmed; **implementation / UAT verification pending** |
| **Conflict notice (additive)** | Earlier WHO-1 / plan wording that effectively routes **both** SR and CR Manager-level approval to `ReportingManagerCode` is **superseded** for CR by this clarification. Prior register Options A/B text above is retained for history; the **binding** routing rule is this dated entry. Baseline Local UAT `SR26110016` evidenced SR Manager pending via reporting manager only — **not** CR IT Head/HOD routing verification under this decision. |

### KEY-1

| Field | Record |
| :--- | :--- |
| Decision ID | `KEY-1` |
| Requirement | R10 |
| Status | Pending |
| Owner response | |
| Decision date | |
| Decision statement | The `RoleKey` string. `ITSM_Manager` is only a proposal, and its length is unverified. |
| Options | One proposal is written: `ITSM_Manager`. No alternative keys are listed. Plan §4.1: `@RoleName` is “the owner’s display name”, with no proposed display name. Length is not in Git. The procedure’s success is the length check, not a length guessed in the plan. |
| FreeBuff recommendation | None. Decide only after WHO-1. |
| Consequences and affected plan sections | Plan §2.1, §4.1 steps 2–3, §7, §8 (including “key longer than the live column”), §10, §11 step 1, §13. Agent and Admin spellings already differ (`ITSM_Agent` versus `ITSMAdmin`). A guessed `INSERT` is withdrawn (finding R10-1, addressed as a fail-closed procedure step, not as this decision). |
| Dependencies | After WHO-1. Used with R10-6 in the `usp_CreateRole` call. |
| Blocks implementation | Yes. Second review §8. Plan §11 and §13. |
| Gap | Display name is not proposed. Live `RoleKey` length is unknown. The second review did not inspect a database. |

### R10-6

| Field | Record |
| :--- | :--- |
| Decision ID | `R10-6` |
| Requirement | R10 |
| Status | Pending |
| Owner response | |
| Decision date | |
| Decision statement | `IsSystem` 0 or 1, with the delete consequences. |
| Options | **1.** Role List hides the Delete button and refuses a posted delete with “Cannot delete system roles!”. **0.** Role List does not hide the button. The delete that runs is `DELETE FROM dbo.Role WHERE RoleId = @r`. A foreign key from `RolePermission` or `UserRole` makes that statement throw, and the page shows the exception text. The procedure body that might also block delete is not in Git. |
| FreeBuff recommendation | None. Decide only after WHO-1. |
| Consequences and affected plan sections | Plan §2.1, §4.1, §7 rollback (do not use the Role List button; `IsSystem = 1` does not by itself remove grants; delete the role row only when no `RolePermission` and no `UserRole` remain), §8, §10, §11, §13. |
| Dependencies | After WHO-1. Supplied with KEY-1 to `usp_CreateRole`. |
| Blocks implementation | Yes. Second review §8. Plan §11 and §13. |

### UI-1

| Field | Record |
| :--- | :--- |
| Decision ID | `UI-1` |
| Requirement | R10 |
| Status | Pending |
| Owner response | |
| Decision date | |
| Decision statement | Grant `UI.ITSM_CreateTicket.View`? |
| Options | Grant the key, or leave it ungranted. An ungranted key means the create-ticket surface is absent, not an error page (plan §4.1, §8). There is no inherited bundle. The unassigned tab is not this decision: it is already visible to every authenticated user, UI-1 cannot hide it, and its contents stay BLL-filtered (second review §4 finding R10-3 and §6 correction 2). |
| FreeBuff recommendation | None on grant or withhold. Sequencing: resolve together with AUTH-1, and only after WHO-1. N10: withholding this key and withholding `ITSM.Approval.View` makes the new role decorative. Record that consequence in the owner’s answer. |
| Consequences and affected plan sections | Blocks finding R10-3. Plan §4.1, §6, §7 (grants that do not wait on UI-1 omit this key), §8, §10, §11 step 3 (“may be left ungranted” only as a recorded decision; the script must omit the key rather than guess it), §13. The first review’s UI-1 also asked about unassigned tickets and approval-queue scope. The second review moves those: unassigned is answered, and approval-queue visibility is AUTH-1. |
| Dependencies | Together with AUTH-1. After WHO-1. |
| Blocks implementation | Yes. Second review §8. Plan §13. Plan §11 allows the script to omit the key after the decision is recorded as ungranted. It does not allow omission by assumption. |

### AUTH-1

| Field | Record |
| :--- | :--- |
| Decision ID | `AUTH-1` |
| Requirement | R10 |
| Status | Pending |
| Owner response | |
| Decision date | |
| Decision statement | Grant `ITSM.Approval.View`? The Admin grant stays either way. |
| Options | Grant the key to the new role, or leave it ungranted. Either way, ITSM Admin keeps `ITSM.Approval.View`. If granted, `GetApprovalQueue` shows the holder’s own pending rows, filtered by `ApproverCode` and company. It does not show every approval. Without the grant, the new role has no approvals tab. A reporting manager can still open a ticket from the notification link or a known id (plan §2.3). That path is not a substitute for this decision. |
| FreeBuff recommendation | None on grant or withhold. Sequencing: resolve together with UI-1, and only after WHO-1. N10, same decorative-role consequence as UI-1. The second review §6 withdraws the first review’s claim that widening the tab “exposes the approval queue”. The permission question remains. |
| Consequences and affected plan sections | Blocks finding R10-2. Plan §2.1, §2.3, §4.1, §6, §8, §10, §11 step 3, §13. This ID is not the R8 Switch User upload question and not IMP-1. |
| Dependencies | Together with UI-1. After WHO-1. |
| Blocks implementation | Yes. Second review §8. Plan §13. Same “omit only after a recorded decision” rule as UI-1. |

### QUEUE-1

| Field | Record |
| :--- | :--- |
| Decision ID | `QUEUE-1` |
| Requirement | R10 |
| Status | Pending |
| Owner response | |
| Decision date | |
| Decision statement | Coverage when the approver is absent. |
| Options | Plan §2.5: more than one eligible approver, a delegate, an admin override with an audit shape, or an explicit wait. No coverage is invented. Plan §4.3: no escalation timer, no delegate, and no pool of “any Manager in the company” unless this decision asks for them. |
| FreeBuff recommendation | None. Decide only after WHO-1. |
| Consequences and affected plan sections | Blocks finding R10-4. R9 does not close a Pending Approval ticket, so an absent approver has no automatic escape (second review §4; plan §2.5, §8, §12). Plan §5: an admin override added later needs its own audit sentence, which this plan does not write. §11: this decision stops the implementation sequence. |
| Dependencies | After WHO-1. Not an R9 close. |
| Blocks implementation | Yes. Second review §8. Plan §11 and §13. |

### R10-SCOPE

| Field | Record |
| :--- | :--- |
| Decision ID | `R10-SCOPE` |
| Requirement | R10 |
| Status | Pending |
| Owner response | |
| Decision date | |
| Decision statement | Stay on the single global row and two flags, or design per-company or per-category routing later. |
| Options | Plan §4.2. **(a)** Admin-editable single global IT Head row, plus the two request-type flags. That is the current code. Precedence: a pending Manager row blocks IT Head; the last approval sets `In Progress`; flags are global across companies. **(b)** Per-company or per-category routing. Not in the schema or in `ApproveTicket`. Not designed. No UAT script. Out of scope until this decision selects it and a later plan names keys and precedence. |
| FreeBuff recommendation | None. The second review §4 says the delivered scope is unambiguous as RBAC only under WHO-1 option A, and that (b) is explicitly not designed. That description is the plan’s scope fence. It is not an approval of option A or of (a). Decide only after WHO-1. |
| Consequences and affected plan sections | Blocks finding R10-5. Plan §1, §4.2, §8, §10, §11 (“R10-SCOPE option (b) stop this sequence”), §13. Plan §13 also says option (a) is the current code and does not by itself block a role-only script. The second review §8 still lists R10-SCOPE on the blocker list. Both sentences are kept. (a) is not selected here. |
| Dependencies | After WHO-1. Option (b) is a later plan, not a change inside the current §§4–7. |
| Blocks implementation | Yes, on the second review §8 list. Plan qualification, unselected: option (b) blocks any routing change; option (a) would not by itself block a role-only script. |
| Gap | No keys or precedence are specified for (b). |

### HEAD-1

| Field | Record |
| :--- | :--- |
| Decision ID | `HEAD-1` |
| Requirement | R10 |
| Status | Pending |
| Owner response | |
| Decision date | |
| Decision statement | Schema says branch or plant IT Head. Code is one global row. Unresolved. Blocks branch IT Head work. |
| Options | The conflict is the decision. Plan §2.2 and §4.2: `phase-1-schema.md` §5.3 describes branch-level or plant-level IT Head configuration. The code’s IT Head is one active `MST_ApprovalConfiguration` row. The plan does not invent branch rows. No designed alternative is written. |
| FreeBuff recommendation | None. Decide only after WHO-1. Second review §4.1: unchanged and fenced; no branch rows; no precedence edit under option A. That fence is not a resolution of the schema-versus-code conflict. |
| Consequences and affected plan sections | Plan §2.2, §4.2, §4.3 (“No branch-level IT Head”), §10, §12, §13. Any branch or plant IT Head work waits on this decision. |
| Dependencies | After WHO-1. |
| Blocks implementation | Qualified, and still Pending. Plan §13: unresolved, and blocks any branch IT Head work. Second review §8: HEAD-1 blocks anything beyond option A. Option A is not approved, so this qualification is not a permission to implement the role script. |
| Gap | No resolution options are designed. |

### IMP-1

| Field | Record |
| :--- | :--- |
| Decision ID | `IMP-1` |
| Requirement | R10 |
| Status | Pending |
| Owner response | |
| Decision date | |
| Decision statement | May Switch User approve? |
| Options | The sources state the question. Plan §6: Approve uses `WORKMAN`. Switch User can already act as the approver. The approved R10 text does not mention impersonation. The plan says not to add a ban inside this plan. That is a limit on the plan, not an owner answer. |
| FreeBuff recommendation | None. Decide only after WHO-1. |
| Consequences and affected plan sections | Plan §6, §10, §13. Distinct from R8 `Switch User` (resolution-file upload) and from AUTH-1 (the approval-tab grant). |
| Dependencies | After WHO-1. |
| Blocks implementation | Qualified, and still Pending. Plan §13 lists IMP-1 among blocking owner decisions, with no narrower qualifier in that bullet. Second review §8: IMP-1 blocks anything beyond option A. Option A is not approved. |
| Gap | No option table. |

### RUNREC-1

| Field | Record |
| :--- | :--- |
| Decision ID | `RUNREC-1` |
| Requirement | R9 |
| Status | Pending |
| Owner response | |
| Decision date | |
| Decision statement | Recommended. Where the run record lives, and how per-ticket failures are retained. The second review allows this as its own decision or as an explicit clause inside SCHED-1 that names the storage. This register keeps it as its own entry, as requested, and does not fold it. |
| Options | Not designed. Second review N6: if SCHED-1 chooses SQL Server Agent, `msdb` job history is a partial record and does not hold per-ticket failures. If SCHED-1 chooses a Windows Service, the record must be a table or a structured log. No table, column, or log schema is proposed. R9 plan §7 creates no place to put the record. |
| FreeBuff recommendation | Make the storage an explicit decision, or fold the storage into SCHED-1 and name it. No storage medium is recommended. Sequencing: decide with SCHED-1, before any scheduler work. |
| Consequences and affected plan sections | Plan §4.3 requires the run to record rows closed, rows skipped for concurrency, rows failed, and whether the cap stopped the run early, and to list poison-row id and exception type. §8 tests depend on that record. §4.4 assigns the record’s content to SCHED-1 and does not assign storage. Without storage, poison-row and cap observability are unimplementable, and finding R9-4’s “signal” is not delivered (second review §8). |
| Dependencies | SCHED-1 chooses the host, which changes which storage can exist. Content stays on SCHED-1. Storage is this entry. |
| Blocks implementation | Yes for R9 observability. Second review §8 item 2. It is not one of the 22. |
| Gap | No schema. The second review did not choose between a separate ID and a SCHED-1 clause. This file follows the request to keep the ID. |

### R10-7

| Field | Record |
| :--- | :--- |
| Decision ID | `R10-7` |
| Requirement | R10 |
| Status | Pending |
| Owner response | |
| Decision date | |
| Decision statement | Conditional. Open only if the owner wants the role name stored on the audit row. |
| Condition | The decision is taken up only when the owner wants the role name stored. If the owner does not want that, the entry stays conditional and unanswered. It is not converted into an approval of the current shape. |
| Options | **Current shape, which the plan keeps and which the second review calls a documented limitation.** `ActorCode` is the employee code. The role is not stored. A manager and an admin are distinguishable only by which employee code acted. Adding the role name into `Detail` would be a new audit shape and is not designed. Preserving the current shape does not require a code change on option A. Option A is not approved. |
| FreeBuff recommendation | The second review §4 dispositions finding R10-7 as **Addressed**: current shape kept, trade-off named (role not derivable historically), a documented limitation rather than a gap. The same review’s §7 still lists `R10-7` as conditional in the decision inventory. Both are recorded. “Addressed” is the finding disposition. It is not an owner response, and it is not a reason to mark this entry decided. |
| Consequences and affected plan sections | Plan §2.4, §5, §8 reject row, §10, §13 (“R10-7 only if the owner wants the role name stored on the audit row”). §13 technical corrections say audit continues to store the employee code. That line describes the plan’s current shape. It does not close the conditional decision. R9 plan §10: R10-7 does not add a role name; a sentinel from ACTOR-1 and an employee-code audit would both appear on the grid. |
| Dependencies | After WHO-1. Related display question with ACTOR-1, not merged with it. |
| Blocks implementation | Only if the condition is taken up. Plan §13. It does not block the current employee-code audit. It is not one of the 22. |
| Gap | The new audit shape (role name in `Detail`, or elsewhere) is not specified. |

## Source ambiguities kept open

These are disagreements or thin spots in the sources. This register does not pick a side.

| Topic | What the sources say | What this register does |
| :--- | :--- | :--- |
| WHO-1 versus plan §11 | Plan §13 and second review §8 and §9 treat WHO-1 as blocking, and option B as voiding §§4–7. Plan §11’s wait list omits WHO-1 and says only “Do not start option B”. N9 says following §11 would build option A without a decision. | WHO-1 stays Pending and comes before every other R10 decision. Option A is not selected. |
| R10-SCOPE blocking | Second review §8 lists it with the R10 blockers. Plan §13 says option (b) blocks routing changes and option (a) does not by itself block a role-only script. | Both sentences are on the R10-SCOPE entry. (a) is not selected. |
| HEAD-1 and IMP-1 blocking | Plan §13 lists both as blocking. HEAD-1’s own words limit that block to branch IT Head work. Second review §8 limits both to “anything beyond option A”. | Qualified on the entries. Option A is not approved, so the qualifier is not an implementation go-ahead. |
| R9-8 versus the scheduler sequence | §8 lists R9-8 as a blocker. §9’s “before any scheduler work” list names MANUAL-1 and does not name R9-8. | Both facts stay on the R9-8 entry. |
| LATE-1 “never-started clock” | Second review §7 uses the phrase. The revised plan’s four clauses do not. The phrase comes from the first review’s required correction. | The statement keeps the second-review words. The gap is on the LATE-1 entry. |
| R8-3 (b) | First draft recommended (b). The revised plan withdraws that recommendation. The second review accepts the withdrawal. | No recommendation is recorded. |
| BACKFILL-1 safe default | The plan, noted by the second review, calls “leave null and skip” the safe default until BACKFILL-1 and LATE-1 are set. | Noted as a safe default, not as the decision. |
| RUNREC-1 identity | Second review: own ID, or a clause inside SCHED-1. | Kept as its own Pending entry. |
| R10-7 status | Finding disposition “Addressed” versus inventory status “conditional”. | Entry stays Pending and conditional. |
| R9-8 identifier | “R9-8 (no ID)” in the second review; “no separate decision ID” in the R9 plan. | ID used is `R9-8`. No new ID. |
| Switch User identifier | Inventory ID is the words `Switch User`. | No coded alias. |
| First-review UI-1 scope | First review bundled create-ticket, unassigned, and approval visibility. Second review splits them. | UI-1 is only `UI.ITSM_CreateTicket.View`. |
| N3 under-specification | R8-1-RULE’s replace choice is open in a way that can make the re-resolution UAT row impossible. | Recorded on R8-1-RULE and R8-6. Not resolved. |

## Not decision IDs

The second review’s coding corrections stay outside the inventory: N1 (audit shortening arithmetic), N2 (`AddAudit` is private to another class), N3’s required plan consistency once R8-1-RULE is chosen, N4 (status-guard mechanism unnamed), N5 (deleted-state wording), N7 (poison-row starvation), N8 (`AutoCloseDue` off Resolved), N9 (reconcile plan §11 and §13), N11 (grant script must not copy the existing no-op convention). N6 is RUNREC-1. N9 and N10 are cited on WHO-1, AUTH-1, and UI-1.

R1–R7 tester acceptance is an unaccepted baseline in the second review §8. It is not one of the 22, and it is not given an ID here.

## Trace

| Decision ID | Second review | Plan |
| :--- | :--- | :--- |
| R8-1-RULE | §2 finding R8-1; §2.1; §7; §8; §9; N3; N5 | R8 §4.1, §4.3, §5, §7, §8, §10, §11, §12, §13 |
| R8-3 choice | §2 finding R8-3; §7; §8 | R8 §1, §4.4, §5, §9, §10, §11, §13 |
| R8-4 | §2 finding R8-4; §2.1; §7; §8 | R8 §2.2, §6, §8, §10, §13 |
| R8-6 | §2 finding R8-6; §7; §8; §9; N3 | R8 §2.3, §4.4, §8, §10, §13; R9 §2.1, §4.2 |
| Switch User | §2.1; §7; §8 | R8 §6, §10, §13 |
| SCHED-1 | §3 finding R9-4; §3.1; §7; §8; §9; N6 | R9 §4.3, §4.4, §7, §10, §11, §13 |
| ACTOR-1 | §3 finding R9-1; §3.1; §7; §8; §9 | R9 §2.2, §4.3, §5, §6, §8, §9, §10, §11, §13 |
| BACKFILL-1 | §3.1; §7; §8; §9 | R9 §4.1, §7, §10, §11, §13 |
| LATE-1 | §3 finding R9-2; §3.1; §7; §8; §9; N8 | R9 §4.1, §4.2, §4.3, §5, §6, §8, §10, §11, §13; R8 §4.4, §10, §13 |
| EQ-1 | §7; §8; §9 | R9 §4.2, §5, §8, §10, §13 |
| MANUAL-1 | §3 finding R9-8 note; §7; §8; §9 | R9 §4.2, §5, §6, §8, §10, §13 |
| R9-8 | §3 finding R9-8; §7; §8 | R9 §4.2, §5, §8, §9, §10, §11, §13 |
| NOTE-1 | §7; §8 | R9 §3, §10, §13 |
| WHO-1 | §4 finding R10-5 note; §4.1; §7; §8; §9; N9 | R10 §1, §4.1, §4.2, §5, §7, §8, §10, §11, §13 |
| KEY-1 | §7; §8 | R10 §2.1, §4.1, §7, §8, §10, §11, §13 |
| R10-6 | §4 finding R10-6; §7; §8 | R10 §2.1, §4.1, §7, §8, §10, §11, §13 |
| UI-1 | §4 finding R10-3; §6; §7; §8; §9; N10 | R10 §4.1, §6, §7, §8, §10, §11, §13 |
| AUTH-1 | §4 finding R10-2; §6; §7; §8; §9; N10 | R10 §2.1, §2.3, §4.1, §6, §8, §10, §11, §13 |
| QUEUE-1 | §4 finding R10-4; §7; §8 | R10 §2.5, §4.3, §5, §8, §10, §11, §13 |
| R10-SCOPE | §4 finding R10-5; §7; §8 | R10 §1, §4.2, §8, §10, §11, §13 |
| HEAD-1 | §4.1; §7; §8 | R10 §2.2, §4.2, §4.3, §10, §12, §13 |
| IMP-1 | §7; §8 | R10 §6, §10, §13 |
| RUNREC-1 | §5 N6; §7; §8; §9 | R9 §4.3, §4.4, §7, §8 — storage absent |
| R10-7 | §4 finding R10-7; §7 | R10 §2.4, §5, §8, §10, §13 |

## Completion check

- The 22 inventory IDs are each an entry: five R8, eight R9, nine R10.
- RUNREC-1 is a separate recommended entry. R10-7 is a separate conditional entry. Neither is counted in the 22.
- `R8-1-RULE`, `R8-6`, and `LATE-1` are marked resolve-together.
- `AUTH-1` and `UI-1` are marked resolve-together, including the N10 decorative-role consequence.
- `WHO-1` is marked before every other R10 decision, with option B voiding R10 plan §§4–7.
- **As of 2026-11-27 compile:** Owner response and decision date were blank on every entry; Status was Pending on every entry.
- **As of 2026-11-30 additive update:** `R8-1-RULE` Confirmed; `R8-6` Partially confirmed (replacement); `WHO-1` Confirmed for SR Reporting Manager / CR IT Head-HOD routing (implementation/UAT verification pending). All other inventory IDs remain Pending.
- No implementation is authorized solely by this file; UAT PASS still requires execution evidence.
