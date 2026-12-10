# ITSM Phase 1B – Pending-case UAT retest (appsuat) — 08-Dec-2026

**Execution window:** 08-Dec-2026 ~12:16–12:25 IST  
**Environment:** `https://appsuat.anmolindustries.com`  
**Operator session:** AHO445 (Kaushik Kumar Majhi) via Cursor browser; Switch User used for AHO523 / AHS1312 / AHO450  
**Scope:** Cases left `NOT TESTED` / `PARTIAL` / `BLOCKED` from `itsm_phase1b_complete_uat_test_register_2026_12_04.csv`  
**Constraints observed:** No Web.config / queue / IIS / shared catalog mutation / dual-session concurrency; no malicious uploads; no invalid-login lockout; no >72h wait  

**Evidence folder:** `docs/06-implementation/evidence-appsuat-phase1b-pending-20261208/`  

---

## 1. Session smoke (reconfirm)

| ID | Role | Expected | Actual | Status | Evidence |
|---|---|---|---|---|---|
| SMOKE-01 | AHO445 | Home + ITSM + Switch User | Confirmed AHO445 / Corporate East; ITSM menu present | PASS | browser home |
| SMOKE-02 | AHO445 | Ticket Queue loads | TicketList OK; My Queue + All Open (105); filters OK | PASS | `01-ticket-list-all-open.png` |

---

## 2. Newly executed results (prior pending only)

| Test ID | Ticket / fixture | Effective user | Expected | Actual | Status | Evidence |
|---|---|---|---|---|---|---|
| R4-02 | All Open queue | AHO445 | Pagination works | 105 tickets; pages 1–5; page 2 showed distinct set (IR26120023…) | PASS | `03-r4-02-pagination-page2.png`, `02-pending-approval-filter.png` |
| R5-03 | SR26120018 (`id=116`) | AHO523 | On Hold requires reason | Empty hold reason → alert `Enter exactly Requester, Vendor, or Internal.`; with `Internal` → On Hold + “Status updated successfully.” | PASS | `06-r5-03-r7-05-onhold-SR26120018.png` |
| R7-05 | SR26120018 | AHO523 | On Hold pause / resume | On Hold applied; resume to In Progress succeeded (“Status updated successfully.”). Numeric pause-hour reconciliation not fully evidenced on UI TAT cards | PARTIAL | `06-…png`, post-resume CDP header `#SR26120018 In Progress` |
| R8-02 | SR26120018 | AHO523 | Resolve without attachment | Resolved with summary only; “Status updated successfully.”; status Resolved | PASS | `07-r8-02-resolved-no-attach-SR26120018.png` |
| R8-03 | IR26120008 (`id=89`) | AHO445 | Closed restricts actions | Closed; no On Hold / Resolve / Approve; Conversation + Download only | PASS | `04-r8-03-closed-IR26120008.png` |
| R10-04 | SR26120006 (`id=85`) | AHS1312 (requester) | No Approve for own SR | Pending Approval; actions = Cancelled only; no Approve | PASS | `09-r10-04-requester-no-approve-SR26120006.png` |
| R10-05 | SR26120002 (`id=77`) | AHO523 | Unmapped approver deny | Pending Approval; no Approve / Reject | PASS | `08-r10-05-AHO523-no-approve-SR26120002.png` |
| R7-04 | SR26120006 (`id=85`) | AHO450 | Rejection stops clocks | Rejected; “Ticket rejected.”; CLOSURE/RESOLUTION TAT **SLA Stopped** · `Stopped 08-Dec-2026 12:23 · Rejected` | PASS | `11-r7-04-reject-stops-clocks-SR26120006.png` |
| R2-05 | CreateTicket | AHS1312 | Invalid / empty submit blocked | Empty submit stayed on Create; client error `Please select a request type.` | PASS | `10-r2-05-create-validation.png` |
| MOBILE-02 | TicketList | AHO450 (impersonation) | 375/390/768 matrix | 375 TicketList + 390 CreateTicket + 768 TicketDetail captured; usable but dense table needs horizontal scroll at 375 | PASS | `12-…`, `13-…`, `14-…` |
| MOBILE-03 | Create / Detail | AHO450 | Mobile Create/Detail | CreateTicket and TicketDetail render at 390/768 | PASS | `13-…`, `14-…` |
| AUTH-05 | footer timer | AHO445 / others | Idle expiry | Autologout countdown observed (~09:xx); full expiry wait **not** executed | NOT TESTED | footer on all screenshots |

**Mutating outcomes this session (synthetic UAT only):**  
- SR26120018 → On Hold → In Progress → **Resolved** (AHO523)  
- SR26120006 → **Rejected** (AHO450) with SLA Stopped  

---

## 3. Still BLOCKED / deferred (unchanged blockers)

| Test ID | Status | Blocker (observed / prior) |
|---|---|---|
| AUTH-04 | NOT TESTED | Deferred — invalid login lockout risk |
| AUTH-06 | NOT TESTED | Requires logout; would end operator session mid-pack |
| R1-06 | NOT TESTED | Avoided mutating shared Category catalog |
| R3-04 | NOT TESTED | Avoided destructive / malicious upload matrix |
| R4-03 / R4-04 / R6-03 / R6-04 / R6-09 | BLOCKED / PARTIAL | Sales East legitimate group-member fixtures |
| R6-05 | BLOCKED | Decision A pending |
| R6-CFG-01/02/04/05 | BLOCKED | Pan India Infra Team config / membership rules |
| R7-02 / R7-03 | PARTIAL | Lifecycle observed earlier; numeric clock math incomplete |
| R9-02 | NOT TESTED | Requires wait >72h after Resolved synthetic |
| SEC-01 | NOT TESTED | Cross-company/branch deny matrix not fully run this session |
| SEC-02 | NOT TESTED | Requires dual concurrent sessions |
| AUTH1-03 | PARTIAL | Pure non-agent approver persona inventory incomplete |

---

## 4. Defect prioritization input

No new FAIL recorded this session. Prioritization focus remains **fixture / decision blockers**, not functional regressions:

1. **P1 (fixture):** Sales East support-group membership for R4-04 / R6-04 / R6-09  
2. **P1 (decision):** Decision A — Admin/Manager assign authority (R6-05)  
3. **P2 (config):** Pan India Infra Team CFG pack (R6-CFG-*) — membership/branch rules  
4. **P2 (timing):** R9-02 >72h reopen denial when a Resolved synthetic ages past window  
5. **P3 (ops):** AUTH-04/06, SEC-02 dual session, AUTH-05 full idle wait — schedule separately  

---

## 5. Count delta (pending register only)

| Bucket | Before (04-Dec pending set) | After this session (observed) |
|---|---:|---:|
| Newly PASS among prior pending | — | **10** (R4-02, R5-03, R7-04, R8-02, R8-03, R10-04, R10-05, R2-05, MOBILE-02, MOBILE-03) |
| Newly PARTIAL | — | **1** (R7-05) |
| Remains NOT TESTED / BLOCKED / PARTIAL | 32 | ~21 |

Baseline 04-Dec full register (50 PASS / 8 BLOCKED / 19 NOT TESTED / 5 PARTIAL) is **not** rewritten here; this pack is additive evidence for the pending subset.

---

## 6. Limitations

- Live Appsuat DLL SHA not re-hashed this session (hosting check out of browser scope).  
- UAT Reader MCP `AnmolDristi` DB has no ITSM ticket tables; ticket ids taken from UI hrefs / prior register.  
- AUTH-06 / AUTH-04 / SEC-02 / R9-02 / catalog & malicious-upload matrices intentionally not forced.  
- Session left impersonating AHO450 briefly at end of mobile shots; operator should confirm Return to AHO445 if still impersonating.
