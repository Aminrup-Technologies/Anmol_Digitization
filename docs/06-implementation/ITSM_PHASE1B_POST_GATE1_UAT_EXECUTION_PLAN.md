# ITSM Phase 1B — Post Gate 1 UAT Execution Plan

**Plan date:** 2026-12-09  
**Mode:** Read-only planning. No register edits, source/DB changes, ticket transitions, fixture creation, commit, or push.  
**Branch:** `cursor/itsm-phase1b-controlled-uat-consolidated`  
**HEAD:** `de8de545571e9fee990ce987ce51723b2514adfc`  
**Inputs:**  
- `docs/06-implementation/itsm_phase1b_complete_uat_test_register_2026_12_04.csv` (82 cases)  
- `docs/06-implementation/evidence-gate1-postdeploy-verification-20261209/ITSM_GATE1_FINAL_CLOSURE_ASSESSMENT.md`

**Gate 1 stance (quoted):** Controlled agent-eligibility UAT **ACCEPT WITH CONDITIONS**. Phase 1B complete / Go-Live **not** declared. G1-SR25 / G1-IR29 evidence is **not** re-executed or duplicated here.

---

## 1. Executive status

| Metric | Count / note |
|---|---|
| Register cases total | **82** |
| PASS | **50** |
| PARTIAL | **5** |
| FAIL | **0** |
| BLOCKED | **8** |
| NOT TESTED | **19** |
| Explicit DEFERRED status value | **0** (several NOT TESTED rows remark “deferred”) |
| Gate 1 controlled suite (SR25 / IR29 synthetic) | Conditionally accepted outside register; propose additive register rows later — **do not re-run** |

**Phase 1B is not complete.** Remaining work is dominated by security negatives, approval negatives, SLA clock math, group-routing fixtures (Sales East / Pan India / peer member), and owner Decision A (**R6-05** — Admin/Manager **group** authority, distinct from Gate 1 agent RoleKey eligibility).

**Recommended next action:** Execute **Batch A** (§6) — smallest security / tenancy / approval-negative batch that needs no Sales East group creation and no R6-05 paper.

---

## 2. Outstanding test inventory

Expected results below are **unchanged** from the register. Status values are as recorded 2026-12-04 (plus Gate 1 residual notes where register has no row).

### 2.1 BLOCKED (8) — keep separate where named

| Test ID | Scenario | Defect / note | Needs |
|---|---|---|---|
| **R6-05** | Decision A Admin/Manager assign authority | Owner paper pending | **Business owner decision only** |
| **R4-04** | Sales East unassigned claim visibility AHO085 | **DEF-P1B-002** | Sales East group fixture + tester |
| **R6-04** | Eligible claim / TL assign / outsider deny matrix | **DEF-P1B-002** | Sales East fixtures + mapping |
| **R6-09** | Same-group reassign to peer member | One-member Local UAT Gap R6 Group | Add peer member (config change) or alternate group — **fixture**, not DEF-P1B-002 |
| **R6-CFG-01** | Create Pan India Infra Team | DEF-P1B-002 / UI branch-scoped | Product/owner decision + possible implementation |
| **R6-CFG-02** | B0704 TL eligibility for Pan India | Cross-branch membership rules | Owner/master-data or product decision |
| **R6-CFG-04** | B0718 / S522 members | Cross-branch | Same |
| **R6-CFG-05** | Activate Pan India + map Infrastructure | Blocked by no TL / no infra parent | Depends on CFG-01…04 |

### 2.2 PARTIAL (5)

| Test ID | Scenario | Gap to close |
|---|---|---|
| R4-03 | Cross-branch visibility | Complete Sales East positive path (ties to DEF-P1B-002); Corp East already partial |
| R7-02 | Response clock stop on first agent progress | Capture numeric response-clock reconciliation evidence |
| R7-03 | Approval pause/resume clock math | Measure pause hours with screenshots/DB timestamps |
| AUTH1-03 | Pure non-agent approver persona | Full menu/capability matrix for approver-without-agent |
| MOBILE-03 | TicketDetail/CreateTicket mobile | Re-shot Detail/Create at mobile widths |

### 2.3 NOT TESTED (19)

| Test ID | Scenario | Primary dependency |
|---|---|---|
| AUTH-04 | Invalid login | Careful single-attempt protocol (lockout risk) — remarked deferred |
| AUTH-05 | Session idle expiry | Long wait / timer observation |
| AUTH-06 | Browser Back after logout | Post-logout navigation |
| R1-06 | Category create/edit/order synthetic | Authorization to mutate shared catalog |
| R2-05 | Invalid field / duplicate submit | Controlled validation matrix |
| R3-04 | Invalid/unauthorised attachment | Safe invalid-file protocol |
| R4-02 | Pagination/sorting exhaustive | Denser queue or multi-page fixture |
| R5-03 | On Hold mandatory reason | Open ticket + agent actions |
| R6-03 | Create Network Manage Sales East group | Config mutation auth + DEF-P1B-002 path |
| R7-04 | Rejection stops clocks | Approval rejection on disposable SR/CR |
| R7-05 | On Hold pause/resume clocks | After R5-03 |
| R8-02 | Resolution attachment optional | Resolve path |
| R8-03 | Closed ticket action restrictions | Closed ticket (reuse or new) |
| R9-02 | Reopen after 72h denial | Aged Resolved ticket (>72h) or owner-approved clock wait |
| R10-04 | Requester cannot approve own SR | Switch User requester on Pending SR |
| R10-05 | Unmapped approver deny AHO523 on SR | Switch User AHO523 on mapped SR |
| MOBILE-02 | 375/390/768 matrix | Browser width matrix |
| SEC-01 | Cross-company/branch deny matrix | Second-company identity and/or DBA tenant proof |
| SEC-02 | Concurrency stale update | Dual browser sessions |

### 2.4 Gate 1 residuals (not register rows — do not duplicate SR25/IR29)

| Item | Status | Action |
|---|---|---|
| G1-SR25 / G1-IR29 controlled suites | Conditionally accepted | **Cite evidence pack; do not re-execute** |
| G1-SMK-05 All Open without `ITSM.Queue.View` | BLOCKED | Need identity lacking Queue.View |
| SMK-07 AppSuat IIS/Event logs | BLOCKED | Ops / host access |
| Rejected-assignment audit gap | Documented limitation | Optional enhancement backlog — not a retest of SR25/IR29 |

### 2.5 PASS (50) — regression candidates only

All other register IDs are PASS. Re-run only if a later build changes routing, RBAC, approvals, or SLA. Do not expand this plan into a full PASS re-execution unless the owner requests regression.

---

## 3. Priority and execution sequence

Grouped per owner priority. Within each group: executable soonest first; fixture-/decision-blocked last.

### Batch A — Security / tenant / approval negatives (smallest next)
**Goal:** Close high-value NOT TESTED security and approval-deny cases without Sales East group creation.  
**IDs:** SEC-01 (scoped Corp East first), R10-04, R10-05, AUTH-06, AUTH-04 (single controlled attempt), optional AUTH1-03 completion.  
**See §6.**

### Batch B — Assignment / reassignment / hold (Corp East)
**IDs:** R5-03 → R7-05; fire-test remark path for R5-04 (register remark only — Gate 1 already fire-tested); R8-02; R8-03 on a Closed ticket; R2-05 validation matrix.  
**Avoid** re-running Gate 1 eligible/ineligible agent matrix.

### Batch C — Routing / configuration (fixture-heavy)
**IDs:** R6-09 (add peer to Local UAT Gap R6 Group **or** alternate multi-member group); R6-03 / R4-04 / R6-04 / R4-03 (Sales East — **DEF-P1B-002**); R6-CFG-01…05 (Pan India — separate decision track); **R6-05** owner paper (no UI until disposition).

### Batch D — Approval / rejection / SLA clocks
**IDs:** R7-04 (reject path); complete R7-02 / R7-03 numeric evidence; R7-05 after hold; R9-02 when aged Resolved exists.

### Batch E — Notifications / audit / attachments / catalog
**IDs:** R3-04; R1-06 (if catalog mutation authorized); optional audit enhancement for rejected assigns (implementation change — not UAT-only); notification cases if/when register gains explicit notification IDs (none outstanding by ID today beyond audit trails already observed).

### Batch F — Regression / mobile / session
**IDs:** MOBILE-02, MOBILE-03; AUTH-05; R4-02; SEC-02; selective PASS smoke after next deploy.

---

## 4. Dependencies and prerequisites

| Dependency | Blocks | Owner / role |
|---|---|---|
| Owner Decision A paper (**R6-05**) — Admin/Manager **group** assign authority | R6-05 and any Admin-as-group-assign tests | Business owner |
| **DEF-P1B-002** Sales East legitimate group + members | R4-04, R6-04, R4-03 completion, R6-03 usefulness | Config + HR/branch data + tester |
| Second active member in claim group | **R6-09** | Config admin (Support Group Config) |
| Pan India / cross-branch product decision | R6-CFG-01…05 | Product + owner (+ possible code) |
| Identity **without** `ITSM.Queue.View` | G1-SMK-05 residual | Security / RBAC admin |
| AppSuat host log access | SMK-07 residual | Ops / DBA or infra |
| Dual browser sessions | SEC-02 | Tester |
| >72h aged Resolved ticket | R9-02 | Time wait or authorized aged fixture |
| Authorization to mutate shared category catalog | R1-06 | Owner |
| Authorization for rejection / hold on disposable tickets | R7-04, R5-03, R7-05 | Owner / tester |
| Second company / out-of-tenant identity | Full SEC-01 | DBA + identity admin |

**Environment:** Continue AppSuat + owner-confirmed DB pairing unless owner renames target. Confirm Gate 1 DLL still deployed before Batch A if any publish occurred since 2026-12-09.

---

## 5. Test identity requirements

| Identity | Role in next batches |
|---|---|
| AHO445 | Switch User host / admin operator |
| AHS1312 | Requester (R10-04, create paths) |
| AHO450 | Manager approver; AUTH1-03 matrix |
| AHO540 | IT Head |
| AHO523 | Agent / TL; R10-05 unmapped deny; R6-09 after peer exists |
| AHO489 | Eligible agent (Gate 1 proven — use for Batch B hold/resolve only if needed) |
| AHO085 | Sales East member candidate (after DEF-P1B-002 fixture) |
| B0704 / B0718 / S522 | Pan India CFG track only |
| AHO537 | Requester (already PASS for R6-06/07) |
| **TBD** identity without `ITSM.Queue.View` | G1-SMK-05 |
| **TBD** other-company Active employee | SEC-01 full matrix |

Do **not** treat AHO450 as Gate 1 ineligible agent (holds `ITSM_Agent` on confirmed DB). Gate 1 negative remains AHO445 / AHO364 — **already evidenced**.

---

## 6. Recommended next smallest executable UAT batch (Batch A)

### Scope
| Test ID | Action | Evidence expected |
|---|---|---|
| R10-04 | As AHS1312 on Pending-Approval SR (new or existing mapped SR): confirm **no Approve** | Screenshot detail Actions/approvals as requester |
| R10-05 | As AHO523 on same SR: confirm **no Approve** (unmapped) | Screenshot |
| AUTH-06 | Logout → Back → no authenticated ITSM content | Screenshot login or deny |
| AUTH-04 | One invalid password attempt only | Screenshot error; stop (lockout safety) |
| AUTH1-03 | As AHO450: document menus vs agent (Ticket Queue/Create vs agent Actions) | Screenshot home/menu + ticket |
| SEC-01 (scoped) | Attempt open out-of-branch or non-permitted ticket as Corp East agent; record deny/absence | Screenshot + ticket id attempted |
| G1-SMK-05 | **Only if** no-Queue.View identity ready; else leave BLOCKED | All Open absent/denied |

### Explicitly out of Batch A
- R6-05, DEF-P1B-002 cases (R4-04, R6-04, R6-03), R6-09, R6-CFG-*  
- Any re-run of G1-SR25 / G1-IR29  
- Catalog mutation (R1-06), Pan India, 72h reopen, dual-session concurrency  

### Batch A prerequisites
- AppSuat session as AHO445  
- At least one **Pending Approval** SR with known Manager/IT Head mapping (create one authorized SR if none)  
- Switch User to AHS1312, AHO523, AHO450  
- No DBA required for Batch A core; DBA optional only if SEC-01 needs company-id proof  

### Batch A exit criteria
- Each ID updated (in a **future** authorized register edit) to PASS/FAIL/PARTIAL with evidence paths  
- No change to expected results  
- Failures open defects; do not weaken expected results  

---

## 7. Expected evidence (all future batches)

For every executed ID:
1. Timestamp IST + effective identity (Switch User banner).  
2. Ticket number/id when applicable.  
3. Screenshot or DOM extract of actual vs expected.  
4. Audit trail screenshot when status/assignment changes.  
5. Defect id if FAIL/BLOCKED.  
6. Additive register remark only — **preserve Test ID and Expected result**.

Gate 1 evidence remains under:  
`docs/06-implementation/evidence-gate1-postdeploy-verification-20261209/`

Propose future batch evidence under a new dated folder, e.g.  
`docs/06-implementation/evidence-phase1b-batchA-YYYYMMDD/` — create only when execution is authorized.

---

## 8. Blockers and deferred decisions (summary)

| Item | Type | Blocks |
|---|---|---|
| **R6-05** | Business owner decision | Admin/Manager group-assign disposition |
| **DEF-P1B-002** | Fixture / roster / product | Sales East positive claim matrix, Pan India CFG coupling |
| **R6-09** | Fixture (peer member) | Same-group reassign |
| Pan India CFG (R6-CFG-01…05) | Product + data | Cross-branch group model |
| G1-SMK-05 identity | RBAC fixture | All Open negative |
| AppSuat logs | Ops access | Server-side smoke closeout |
| Rejected-assign audit | Optional implementation | Audit completeness enhancement |
| AUTH-04/05/ R9-02 | Timing / lockout / age | Session and reopen edge cases |

---

## 9. Support-channel matrix

| Need | Tests |
|---|---|
| **Business owner decision** | R6-05; R1-05 intent note; Pan India scope; catalog mutation auth (R1-06) |
| **DBA / data steward** | SEC-01 tenant proof; optional log/DB timestamp for R7-02/03; aged ticket discovery for R9-02 |
| **Tester / Switch User host** | Batch A–F execution |
| **Config admin (Support Group / Category)** | R6-09 peer; R6-03; DEF-P1B-002 Sales East group; CFG track |
| **Implementation change** | Only if owner accepts Pan India cross-branch, rejected-assign audit, or product gaps from CFG — **not** required to start Batch A |

---

## 10. Change-control (this planning task)

| Check | Result |
|---|---|
| Master register modified | No |
| Source / DB / tickets / fixtures | No |
| Commit / push | No |
| Pre-existing dirty/untracked | Preserved |
| File created | `docs/06-implementation/ITSM_PHASE1B_POST_GATE1_UAT_EXECUTION_PLAN.md` |

### Git status

| | Before | After |
|---|---|---|
| Branch | `cursor/itsm-phase1b-controlled-uat-consolidated` | same |
| HEAD | `de8de545571e9fee990ce987ce51723b2514adfc` | same |
| Working tree | Pre-existing M/?? preserved | + this plan file (untracked) |

---

*End of post–Gate 1 UAT execution plan. Next authorized step: execute Batch A only.*
