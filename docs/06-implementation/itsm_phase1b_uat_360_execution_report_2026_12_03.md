# ITSM Phase 1B – 360° Final UAT Execution Report

**Execution window:** 03–04 December 2026 (IST)  
**Mode:** Controlled authenticated browser testing (administrator Switch User)  
**Charter restrictions observed:** No features, source edits, config/DB/SQL/migrations, role changes, deploy, or Git operations; UAT host only; synthetic tickets only  

---

## 1. Environment

| Item | Value |
|---|---|
| UAT URL | `https://ailqaqc.aminruptechnologies.co.in` |
| Hostname check | **PASS** — exact `ailqaqc.aminruptechnologies.co.in` |
| Production | Untouched (all sessions remained on ailqaqc) |
| Expected candidate SHA | `783846816e7c4b8617c743f97be82e576ab73843` |
| Expected deployed DLL SHA-256 | `004675DDBEF1C76EF84C95CFA8B80EBF8019958251BBFFB7698EDF683D8C74F7` |
| Repo candidate branch | `cursor/itsm-phase1b-controlled-uat-consolidated` (tip matches expected SHA in Git) |
| Deployed build SHA in UI | **Not available** (no footer/HTML SHA marker) |
| Live hosting-admin DLL SHA-256 | **MISSING EVIDENCE** (post-deploy request 03-Dec-2026 ~23:39–23:44 IST) |
| BUILD_IDENTITY | **BLOCKED** — cannot assert deployed bits == candidate / expected DLL without hosting-admin live hash or approved deployment record |
| DB environment identity | **BLOCKED** this charter (no SQL; Web.config not read) |

Application responded throughout (login, home, TicketList/Detail/Create). Transient EF failure DEF-P1B-004 occurred once and cleared on re-test.

---

## 2. Administrator and effective identities

| Code | Role in test | Observed |
|---|---|---|
| AHO445 | Operator / admin / Corporate East requester for CorpEast path | Kaushik Kumar Majhi; Switch User available |
| AHS1312 | Requester (Sales East) | Pralay Kumar Bhowmick |
| AHO540 | IT Head / mapped CR-SR IT approver | Subrat Kumar Patra |
| AHO085 | Agent (Corporate East) | Swarup Ghosh |
| AHO523 | Negative approver / non-mapped | Dinabandhu Adhikary |
| B0704 | Proposed Support Group TL | Sachin Srivastava — **Active** in Switch User search; group not created (config 403) |

Passwords were never requested, copied, or logged. Owner login handoff used.

---

## 3. Dedicated synthetic tickets

| Ticket | Id | Purpose | End state (latest observed) |
|---|---|---|---|
| IR26120004 | 83 | R2/R3/R7 baseline | New / Unassigned (Sales East) |
| IR26120005 | 84 | R4/R5 Sales East claim | New / Unassigned (Sales East) |
| SR26120006 | 85 | R10/AUTH-1; left Pending | Pending Approval |
| CR26120004 | 86 | SC-A–C approve; Sales East claim | New / Unassigned after IT Head approve |
| IR26120006 | 87 | Corp East R4–R5 / R7–R9 / R8 | **Closed** (resolve/reopen/resolve/close cycle) |

Business tickets were viewed in queues only; no approve/reject/close on business tickets.

---

## 4. Results by requirement area

### R1 – Category management — BLOCKED

All ITSM config pages return IIS **403 Forbidden** for AHO445. Category create/edit/order/save **not executable**. CreateTicket parents: Non-SAP Apps, Network, Software, Server, Punch, Storage — **SAP** and **HR Application** absent (Decision B pending). Defect **DEF-P1B-001**.

### R2 – Ticket creation — PASS (observed)

IR/SR/CR creation with title auto-population/edit, requester/branch, initial status, and routing verified on dedicated tickets (see register R2-*).

### R3 – Attachments — PASS (core)

Upload at create and download from detail verified for IR26120004 and CR26120004. Invalid-file / unauthorised-retrieval matrix **NOT TESTED**.

### R4 – Agent queues — BLOCKED (Sales East mapping)

Filters/tabs usable. AHO085 Corp East path succeeded on IR26120006 (auto-assign). Sales East synthetics not claimable — **DEF-P1B-002**.

### R5 – Ticket actions — PASS on Corp East; Sales East claim BLOCKED

IR26120006: In Progress → Resolved → Reopen → Resolved → Closed with audit. CR26120004: no Take Ownership for AHO085.

### R6 – Support groups — BLOCKED

SupportGroupConfig 403 prevents “Network Manage” (B0704 TL / AHO085 member). Manual group claim/reassign/cross-deny matrix not executable. Decision A pending.

### R7 – SLA/TAT — PASS for executed clocks; gaps NOT TESTED

Observed: TAT panels; Response stop on IR26120006 agent path; reopen starts new resolution cycle (prior resolution Superseded); Closure TAT started at first assignment timestamp. Approval pause remaining-hours math and rejection clock stop **NOT TESTED** (SR preserved Pending; no destructive reject).

### R8 – Resolution and closure — PASS

Mandatory resolution summary retained; requester Close audited (Resolved→Closed, AHO445, 03-Dec-2026 23:22).

### R9 – Reopen — PASS within 72h; after 72h NOT TESTED

Case A PASS on IR26120006. Case B requires aged Resolved ticket — none available; timestamps not altered.

### R10 – Approval SoD — PASS negatives + CR positive; SR Manager BLOCKED

Requester/unmapped negatives PASS. CR IT Head approve PASS. SR Manager positive **BLOCKED** (**DEF-P1B-003**).

### AUTH-1 — PASS (with inventory gap)

AHO540 Pending Approvals includes SR26120006; AHO523 lacks tab. Pure non-agent approver persona **BLOCKED** (inventory).

### Mobile — PASS (with BUILD caveat)

360px TicketList: no horizontal overflow (`scrollWidth=clientWidth=360`); usable filters/hamburger. Desktop evidence captured. Full 375/390/768 matrix not fully re-shot. Screenshots under `evidence-360-2026-12-03/`. Because BUILD_IDENTITY is BLOCKED, mobile PASS must not be treated as certified for an unverified SHA without owner approval.

### Security / integrity — PASS for executed cells

Unauthenticated TicketList and TicketDetail redirect to `login.aspx`. Logout cleared session. Concurrency stale-update **NOT TESTED**.

---

## 5. Blockers and defects

See `itsm_phase1b_uat_defect_register_2026_12_03.md`.

| ID | Open? |
|---|---|
| DEF-P1B-001 IIS 403 config | Yes |
| DEF-P1B-002 Sales East claim | Yes |
| DEF-P1B-003 SR Manager identity | Yes |
| DEF-P1B-004 EF transient | Cleared on re-test; root cause open |

---

## 6. Business decisions pending

- **Decision A** — Admin/Manager group assignment authority  
- **Decision B** — Inactive SAP / HR Application visibility  

Details: `itsm_phase1b_uat_acceptance_summary_2026_12_03.md`.

---

## 7. Statistics

| State | Count |
|---|---|
| Total cases | **61** |
| PASS | **41** |
| FAIL | **0** |
| BLOCKED | **12** |
| NOT TESTED | **8** |

Source: `itsm_phase1b_uat_360_test_register_2026_12_03.csv`.

---

## 8. Restoration / session closure

| Step | Result |
|---|---|
| Exit Switch User | PASS during sessions |
| Final logout | PASS — session ended; ITSM URLs redirect to login |
| Credentials | Never captured |
| Source/config/SQL/deploy/Git | Unchanged by this UAT |

---

## 9. Overall UAT recommendation

**Conditional UAT report — Phase 1B remains OPEN.**

Executable workflow paths (create, attach, CR approve, Corp East agent actions, resolve/reopen/close, AUTH-1 visibility, mobile usability, unauth redirect) show **PASS** evidence. Mandatory configuration (R1/R6), Sales East claim, SR Manager positive path, deployed SHA proof, and several R7/R9 cells prevent closure under §24 exit criteria.

---

## 10. Evidence locations

| Artefact | Path |
|---|---|
| This report | `docs/06-implementation/itsm_phase1b_uat_360_execution_report_2026_12_03.md` |
| Test register | `docs/06-implementation/itsm_phase1b_uat_360_test_register_2026_12_03.csv` |
| Defect register | `docs/06-implementation/itsm_phase1b_uat_defect_register_2026_12_03.md` |
| Acceptance summary | `docs/06-implementation/itsm_phase1b_uat_acceptance_summary_2026_12_03.md` |
| Screenshots | `docs/06-implementation/evidence-360-2026-12-03/` |
| Prior controlled results | `docs/06-implementation/itsm-phase1b-controlled-uat-results-2026-12-03.md` |
| Scenario execution | `docs/06-implementation/itsm-phase1b-uat-scenario-execution-2026-12-03.md` |
| Retest / late sessions | `itsm-phase1b-controlled-uat-session-2026-12-03-retest.md`, `…-late.md` |
| Post-deploy verification (additive) | `itsm-phase1b-postdeploy-uat-verification-2026-12-03.md` |
| Post-deploy screenshots | `evidence-postdeploy-2026-12-03/` |

---

## 11. Additive post-deploy verification (03-Dec-2026 ~23:39–23:44 IST)

Charter: controlled UAT only — no source/SQL/permission/deploy changes. Operator AHO445.

| Area | Result |
|---|---|
| Live DLL SHA-256 | **MISSING EVIDENCE** → BUILD_IDENTITY remains **BLOCKED** |
| Config pages | All four still HTTP **403** (DEF-P1B-001 Open) |
| Attachments | Prior ids 32/33 intact; new id 34 on IR26120007 upload+download **PASS** |
| Smoke | Login, TicketList, TicketDetail, CreateTicket, logout **PASS**; no unexpected app errors; DEF-P1B-004 not reproduced |
| New defects | **None** |

Earlier rows and screenshots were **not** overwritten. Detail: `itsm-phase1b-postdeploy-uat-verification-2026-12-03.md`.
