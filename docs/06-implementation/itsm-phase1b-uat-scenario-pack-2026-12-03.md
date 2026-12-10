# ITSM Phase 1B – Executable UAT Scenario Pack

**Prepared:** 03-Dec-2026  
**Environment:** `https://ailqaqc.aminruptechnologies.co.in` (UAT only)  
**Operator:** AHO445  
**Approved Switch User identities:** AHS1312 (Requestor), AHO523 (stated Mapped Approver), AHO085 (Agent), AHO540 (ADMIN / IT Head for SR & CR)  
**Safety:** Synthetic tickets only; no business approve/reject; no SQL/config/source/deploy; exit Switch User between identities.

## Known environment constraints (do not ignore)

1. ITSM `*Config.aspx` pages return **IIS 403** → R1 create-category and config admin surfaces stay **BLOCKED** unless infra is fixed.
2. AHS1312 tickets land on **Sales East**; AHO085 Unassigned previously showed **Corporate East** → agent claim may stay blocked.
3. For AHS1312 SR, Manager was **Ram Kumar Sinha** (not AHO523). AHO523 used for **negative** approver tests only unless owner remaps.
4. Prior local UAT policy: **CR = IT Head only**; **SR = Manager + IT Head**; **IR = no approval**. This pack prefers **CR** for a positive approve path with approved identity **AHO540**.

## Existing synthetic tickets (reuse where useful)

| Ticket | Use in this pack |
|---|---|
| IR26120004 | R3 re-check / R7 baseline display / MOBILE |
| IR26120005 | R4 negative (agent cannot claim Sales East) |
| SR26120006 | AUTH-1 / R10 negative (leave Pending; do **not** reject unless owner asks) |

## Scenario set (executable now)

### SC-A — CR create + title/attachment (R2/R3)

1. Switch User → **AHS1312**.
2. Create **CR** under Software → Other Applications → Password Reset, Low/Low.
3. Title: `CR / Software / Password Reset - Phase1B UAT SC-A`.
4. Description: mark synthetic Phase1B; optional small `.txt` attachment.
5. Expect: ticket **Pending Approval**; Approval History shows **ItHead = Subrat Kumar Patra (AHO540)** and **no Manager step** (if policy still IT Head only).
6. Exit Switch User.

### SC-B — AUTH / R10 negatives before approve

1. As **AHS1312** on the new CR: confirm **no Approve/Reject** (requester self).
2. Switch → **AHO523**: open CR; confirm **no Approve** (not IT Head for this CR).
3. Switch → **AHO085**: open CR; confirm **no Approve** (agent ≠ approver).
4. Exit to AHO445 between each.

### SC-C — Mapped IT Head approve (R10 positive) + TAT pause/resume (R7)

1. Switch → **AHO540**.
2. Pending Approvals: find SC-A CR.
3. Open detail: confirm **Approve** available (Manager not required for CR).
4. **Approve** with comment `Phase1B UAT SC-C approve`.
5. Expect: status leaves Pending Approval; Approval History IT Head Approved; audit entry; TAT resumes / Response clocks reflect approval (record displayed SLA vs audit timestamps).
6. Exit Switch User.

### SC-D — Agent queue / claim / action (R4/R5)

1. Switch → **AHO085**.
2. Search Unassigned / All Open for SC-A CR (post-approve).
3. If **Take ownership** present: claim; then execute authorised status action (e.g. In Progress) with confirmation; verify audit.
4. If absent: record **BLOCKED** with branch/mapping evidence (do not use business tickets).

### SC-E — Resolution + reopen path (R8/R9) — only if SC-D yields assignee AHO085

1. As assignee AHO085: resolve with mandatory summary; optional resolution attachment.
2. Exit; Switch → **AHS1312**: reopen within 72h; verify status/TAT cycle.
3. If SC-D blocked: SC-E stays **NOT TESTED**.

### SC-F — MOBILE regression

1. As AHO445 (or AHS1312): TicketList / TicketDetail / CreateTicket at **360px**; then desktop restore.

### SC-G — intentionally deferred (owner/infra)

| Scenario | Why deferred |
|---|---|
| R1 category create/order/inactive admin | Config IIS 403 |
| R6 group claim / cross-group assign | Config 403 + no mapped group path on Sales East synthetics |
| SR Manager approve (positive) | Needs Ram Kumar Sinha (or remapped requester) — **not on approved list** |
| R9 denial after 72h | Needs aged Resolved ticket or time travel — not available |

## Evidence rules

- Record Test ID, Admin, Effective user, Ticket, Expected, Actual, Evidence, Status.
- Do not mark PASS from page visibility alone; verify persisted status/audit after actions.
- Stop if host leaves `ailqaqc.aminruptechnologies.co.in`.
