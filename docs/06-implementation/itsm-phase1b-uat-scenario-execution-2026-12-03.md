# ITSM Phase 1B – Scenario Pack Execution Results

**Executed:** 03-Dec-2026 ~22:45–22:47 IST  
**Scenario pack:** `docs/06-implementation/itsm-phase1b-uat-scenario-pack-2026-12-03.md`  
**Environment:** `ailqaqc.aminruptechnologies.co.in`  
**Administrator:** AHO445  
**Primary ticket:** **CR26120004** (id **86**)

## Scenario outcomes

| Scenario | Status | Ticket | Effective user | Actual |
|---|---|---|---|---|
| **SC-A** CR create + attachment | **PASS** | CR26120004 | AHS1312 | Pending Approval; ItHead only = Subrat Kumar Patra Pending; attachment download id **33**; branch Sales East |
| **SC-B** requester no approve | **PASS** | CR26120004 | AHS1312 | Actions = Cancelled only; no Approve/Reject |
| **SC-B** AHO523 no approve | **PASS** | CR26120004 | AHO523 | Can view; no Approve/Reject controls |
| **SC-B** AHO085 no approve | **PASS** | CR26120004 | AHO085 | Can view post-approve as New; no Approve/Reject |
| **SC-C** IT Head approve + audit | **PASS** | CR26120004 | AHO540 | UI “Ticket approved successfully.”; ItHead **Approved** 03-Dec-2026 22:46; audit Approval Pending→Approved; StatusChange Pending Approval→**New** |
| **SC-D** agent claim / action | **BLOCKED** | CR26120004 | AHO085 | Status New Unassigned; **no Take ownership / Actions**; Sales East vs agent Corporate East mapping (same as prior IR findings) |
| **SC-E** resolve + reopen | **NOT TESTED** | — | — | Depends on SC-D assignee path |
| **SC-F** MOBILE 360px | **PASS** | prior session evidence | AHO445 | TicketList / TicketDetail / CreateTicket usable at 360px (executed in earlier Phase 1B run same evening); desktop restored |
| **SC-G** deferred | **DEFERRED** | — | — | Config 403; SR Manager Ram Kumar Sinha not approved; R9 72h denial |

## Evidence references (observed, not fabricated)

- Create: TicketDetail `?id=86`, title `CR / Software / Password Reset - Phase1B UAT SC-A`
- Approval History after create: `ItHead — Subrat Kumar Patra — Pending`
- After SC-C: `ItHead — Subrat Kumar Patra — Approved on 03-Dec-2026 22:46`
- Audit: `Approval` Subrat Pending→Approved; `StatusChange` Pending Approval→New
- Attachment: `/ITSM/UI/DownloadAttachment.ashx?id=33`

## Restoration

| Step | Result |
|---|---|
| Exit Switch User | **PASS** — return to AHO445 |
| Business tickets | Untouched (no approve/reject on non-synthetic) |
| Source/config/SQL/deploy | Unchanged |

## Late session addendum (03-Dec-2026 ~23:13 IST)

Attempted to resume SC-D on CR26120004 as AHO085. **Stopped:** TicketDetail / TicketList / CreateTicket all fail with ItsmDbContext model mismatch (**DEF-P1B-004**). Config pages still IIS 403. Session restored to AHO445. Evidence: `itsm-phase1b-controlled-uat-session-2026-12-03-late.md`.

## Re-test + SC-D/E addendum (~23:15–23:18 IST)

| Scenario | Status | Ticket | Notes |
|---|---|---|---|
| DEF-P1B-004 re-test | **CLEARED** | — | TicketList / Detail / Create load |
| SC-D on CR26120004 | **BLOCKED** | CR26120004 | Sales East; no Take Ownership for AHO085 |
| SC-D CorpEast path | **PASS** | **IR26120006** | AHO445 create → auto-assign AHO085 → In Progress |
| SC-E resolve + reopen | **PASS** | IR26120006 | Resolve by AHO085; reopen by AHO445 within 72h → In Progress |

Evidence: `itsm-phase1b-controlled-uat-session-2026-12-03-retest.md`.

## Remaining owner actions

1. Fix IIS **403** on ITSM `*Config.aspx` for R1/R6 admin.
2. Optionally provide Sales East–mapped agent if Sales East claim must be proven (Corp East path already PASS).
3. Optionally authorise Manager identity for SR-positive path on `SR26120006`.
4. Optionally investigate transient DEF-P1B-004 (cleared on re-test; root cause still open).
