# ITSM Phase 1B – Controlled UAT Re-test + SC-D/E (03-Dec-2026 late)

**Date observed:** 03-Dec-2026 ~23:15–23:18 IST  
**Environment:** `https://ailqaqc.aminruptechnologies.co.in`  
**Operator:** AHO445  
**Candidate branch (repo):** `cursor/itsm-phase1b-controlled-uat-consolidated` @ `7838468…`  
**Method:** Switch User; synthetic tickets only; no SQL writes; no deploy  

## DEF-P1B-004 re-test

| Page | Result |
|---|---|
| TicketList.aspx | **PASS** — queue loads as AHO445 |
| TicketDetail.aspx?id=86 | **PASS** — CR26120004 detail loads |
| CreateTicket.aspx | **PASS** — create form loads |

**Verdict:** DEF-P1B-004 **cleared on re-test** (earlier hard fail not reproduced). Additive note vs prior late-session failure remains in results doc; owner still owns root-cause of the transient mismatch.

## SC-D / SC-E path (Corporate East synthetic)

Sales East CR26120004 still had **no Take Ownership** for AHO085 (DEF-P1B-002 unchanged). Executable alternative per pack owner note: Corporate East requester.

| Step | Effective user | Ticket | Result |
|---|---|---|---|
| Create IR Software/Password Reset | AHO445 | **IR26120006** (id **87**) | **PASS** — Branch **Corporate East**; status New; **auto-assigned** to Swarup Ghosh (AHO085) |
| Agent status → In Progress | AHO085 | IR26120006 | **PASS** — UI “Status updated successfully.” |
| Resolve + summary | AHO085 | IR26120006 | **PASS** — Resolved; resolution text persisted; RESPONSE TAT stopped; RESOLUTION TAT Resolved |
| Reopen within 72h | AHO445 (requester) | IR26120006 | **PASS** — StatusChange Resolved→**In Progress**; reason recorded |

### Audit trail (observed on detail)

| When | Action | Actor | From → To |
|---|---|---|---|
| 03-Dec-2026 23:18 | StatusChange | Kaushik Kumar Majhi | Resolved → In Progress (reopen reason) |
| 03-Dec-2026 23:17 | StatusChange | Swarup Ghosh | In Progress → Resolved |
| 03-Dec-2026 23:17 | StatusChange | Swarup Ghosh | New → In Progress |
| 03-Dec-2026 23:17 | Created | Kaushik Kumar Majhi | → New |

## Still blocked / deferred

| Item | Status |
|---|---|
| DEF-P1B-001 IIS 403 `*Config.aspx` | **Still present** (CategoryConfig re-checked 403) |
| DEF-P1B-002 Sales East claim for AHO085 | **Still present** on CR26120004 |
| DEF-P1B-003 SR Manager positive path | Deferred (identity not approved) |
| R1 / R6 config admin | Blocked by 403 |
| R9 after-72h denial | Deferred (no aged ticket) |

## Restoration

Returned to AHO445 on `home.aspx`. No business tickets actioned.
