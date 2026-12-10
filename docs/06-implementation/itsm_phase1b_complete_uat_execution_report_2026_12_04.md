# ITSM Phase 1B – Complete End-to-End UAT Execution Report (appsuat)

**Execution window:** 04-Dec-2026 ~00:17–00:25 IST  
**Environment:** `https://appsuat.anmolindustries.com` (IIS site `qaqcuat` on `MUMANMOAPP01`, path `D:\anmolapps\qaqcuat`)  
**Mode:** Controlled browser UAT — no source/SQL/permission/deploy/Git changes  
**Prior environment (historical only):** `ailqaqc.aminruptechnologies.co.in` — evidence preserved; **not** reused as appsuat PASS  

---

## 0. Prior-environment baseline (ailqaqc)

| Metric | Count |
|---|---:|
| Total test cases | 78 |
| PASS | 53 |
| FAIL | 0 |
| BLOCKED | 17 |
| NOT TESTED | 8 |

Outstanding on ailqaqc at baseline: DEF-P1B-001/002/003 open; 004 cleared on re-test; Decisions A/B pending.

---

## 1. appsuat deployment identity

| Item | Value | Status |
|---|---|---|
| Application URL | `https://appsuat.anmolindustries.com/login.aspx` | Verified |
| IIS website / server | `qaqcuat` / `MUMANMOAPP01` | Charter |
| Physical path | `D:\anmolapps\qaqcuat` | Charter |
| Expected commit | `783846816e7c4b8617c743f97be82e576ab73843` | Local tip matches |
| Branch | `cursor/itsm-phase1b-controlled-uat-consolidated` | Observed |
| Live DLL SHA-256 | `25EF438CD602F8C5A69115F8FA2CDEDD67EAAC94AA1586AECA9081435E4B509A` | **PASS (quoted hosting verification)** |
| Hosting directory check | Web.config, UploadedFiles (152 files), bin, Global.asax, login.aspx | Quoted charter |
| BUILD_IDENTITY | Charter live DLL vs Release package | **PASS (quoted)** — UI has no SHA marker |

---

## 2. Identities used

| Code | Role in test | Observed |
|---|---|---|
| AHO445 | Operator / admin / Corp East requester | Kaushik Kumar Majhi; Switch User available |
| AHS1312 | Sales East requester | Pralay Kumar Bhowmick |
| AHO523 | Corp East agent / R6 TL | Dinabandhu Adhikary — TL of Local UAT Gap R6 Group |
| AHO540 | IT Head | Subrat Kumar Patra |
| AHO450 | SR Manager (discovered) | Ram Kumar Sinha — Active in Switch User |

Passwords never captured. AHO085 / B0704 not required for executed Corp East path; Sales East R6 still needs legitimate fixtures.

---

## 3. Synthetic tickets (appsuat)

| Ticket | Id | Purpose | End state |
|---|---|---|---|
| IR26120008 | 89 | Corp East R2/R3/R5/R7/R8/R9 | **Closed** (resolve → reopen → resolve → close) |
| SR26120007 | 90 | R10 Manager+IT Head | **New** after both approvals |
| CR26120005 | 91 | R10 IT Head approve | **New** Unassigned after approve |

---

## 4. Results by block

### BLOCK A — Auth / session — PASS (core)

Login AHO445, Switch User, logout, unauthenticated TicketList → login. Invalid login / full idle expiry / Back-after-logout **NOT TESTED**.

### BLOCK B — R1 — PASS (access)

All four config pages HTTP **200** (unlike ailqaqc 403). SAP/HR inactive observed (Decision B). Synthetic catalog mutation **NOT TESTED**.

### BLOCK C — R2 — PASS

IR/SR/CR created with routing and references above.

### BLOCK D — R3 — PASS (core)

Upload/download on IR (id 35); SR/CR attachments present. Invalid/unauth matrix **NOT TESTED**.

### BLOCK E/F — R4/R5 — PASS on Corp East; Sales East BLOCKED

AHO523 In Progress / Resolve / audit OK. Sales East claim fixture **BLOCKED** (DEF-P1B-002).

### BLOCK G — R6 — PARTIAL

Corp East group listing/membership PASS. Sales East Network Manage create/claim matrix **NOT TESTED / BLOCKED**.

#### Additive follow-up — 04-Dec-2026 ~08:24–08:31 IST (AHO537 clarified as **requester**)

Owner clarification: **AHO537 (Payal Gupta) is a Corp East requester**, not a Support Group agent. Do not treat Support Group membership absence as an agent fixture defect.

| Step | Observation | Result |
|---|---|---|
| Identity | Switch User: AHO537 Active; home: Manager [J3]; Zone East, Corporate East | PASS |
| Membership | SupportGroupConfig → Local UAT Gap R6 Group members = **AHO523 only** (AHO537 absent — expected for requester) | PASS (expected) |
| Fixture | AHO537 created **IR26120010** (`id=93`) Corp East Server > Windows Unassigned | PASS |
| Claim | AHO523 Take ownership on IR26120010 → Assignee Dinabandhu Adhikary; audit Reassignment Unassigned→AHO523 Accepted | **PASS** |
| Same-group reassign | Reassign To options = **AHO523 only** (single active member). No second group peer to reassign to | **BLOCKED** (fixture: one-member group) |
| Sales East negative | AHS1312 created **IR26120011** (`id=94`) Sales East Network > VPN. As AHO523: detail **visible**, **Take ownership absent** | **PASS** (claim isolation) |

Sales East **positive** claim/group fixture still outstanding → **DEF-P1B-002 remains Open**. Do not close from Corp East claim alone.

Evidence: `evidence-appsuat-2026-12-04/appsuat-r6-*`.

#### Additive configuration attempt — 04-Dec-2026 ~08:40–08:45 IST — Pan India Infra Team

Authorised UI-only attempt to create **Pan India Infra Team** (B0704 TL; AHO085 / B0718 / S522 members) for Infrastructure routing.

| Item | Result |
|---|---|
| Group create | Created under AHO445 session branch **Corporate East**; Active=No |
| PAN India / all-branch scope | **Not available** in SupportGroupConfig UI |
| TL B0704 | Corporate North — **not eligible** for Corporate East group; absent from member dropdown |
| AHO085 | Corporate East — saved Active Member (not TL) |
| B0718 / S522 | Other branches — **not eligible**; absent from dropdown |
| Activate | Blocked: `An active support group requires one active Team Leader.` |
| Infrastructure mappings | **Not applied** (incomplete group + no PAN India scope; no catalog parent named Infrastructure) |
| R6 ticket tests | **Not started** (stop condition) |

Full report: `evidence-appsuat-2026-12-04/appsuat-r6-pan-india-infra-group-configuration.md`  
**READY FOR R6 TICKET UAT: NO**

### BLOCK H — R7 — PARTIAL

TAT panels + Closure start + reopen resolution cycle PASS. Approval pause math / reject / On Hold clocks incomplete.

### BLOCK I — R8 — PASS

Resolve + close completed on IR26120008.

### BLOCK J — R9 — PASS within 72h; after-72h NOT TESTED

### BLOCK K — R10 / AUTH-1 — PASS

CR IT Head approve; SR Manager AHO450 + IT Head AHO540 complete. DEF-P1B-003 **closed on appsuat**.

### MOBILE — PASS at 360px; other widths NOT TESTED

### SECURITY — PARTIAL

Logout/unauth PASS; concurrency / full cross-company matrix NOT TESTED. No unexpected app exceptions on executed paths.

---

## 5. Defects

See `itsm_phase1b_complete_uat_defect_register_2026_12_04.md`.

| ID | appsuat |
|---|---|
| DEF-P1B-001 | Not reproduced (config 200) |
| DEF-P1B-002 | Open |
| DEF-P1B-003 | Closed (AHO450) |
| DEF-P1B-004 | Not reproduced |
| DEF-P1B-A01 | Open (R7 evidence depth) |

---

## 6. Statistics (appsuat register)

| Metric | Count |
|---|---:|
| Total test cases | **77** (was 72; +5 R6-06..R6-10 additive 04-Dec ~08:31) |
| PASS | **49** (was 45; +R6-06/07/08/10) |
| PARTIAL | **5** |
| FAIL | **0** |
| BLOCKED | **4** (was 3; +R6-09 same-group peer reassign) |
| NOT TESTED | **19** |
| Retested vs ailqaqc | Environment-fresh (not row-level retest IDs) |
| Defects Open | **2** (DEF-P1B-002 still Open) |
| Defects Closed on appsuat | DEF-P1B-003 |

Source: `itsm_phase1b_complete_uat_test_register_2026_12_04.csv`.

---

## 7. Overall recommendation

**CONDITIONAL GO** on appsuat for Phase 1B functional acceptance, pending:

1. Sales East R6 legitimate claim fixtures (DEF-P1B-002)  
2. Deeper R7 pause/reject clock reconciliation  
3. R9 after-72h aged ticket  
4. Concurrency dual-session test  
5. Remaining mobile widths + negative auth matrices  
6. Formal tester/business sign-off  
7. Owner Decisions A/B  

---

## 8. Evidence locations

| Artefact | Path |
|---|---|
| This report | `docs/06-implementation/itsm_phase1b_complete_uat_execution_report_2026_12_04.md` |
| Test register | `docs/06-implementation/itsm_phase1b_complete_uat_test_register_2026_12_04.csv` |
| Defect register | `docs/06-implementation/itsm_phase1b_complete_uat_defect_register_2026_12_04.md` |
| Acceptance summary | `docs/06-implementation/itsm_phase1b_complete_uat_acceptance_summary_2026_12_04.md` |
| Screenshots | `docs/06-implementation/evidence-appsuat-2026-12-04/` |
| Historical ailqaqc | `itsm_phase1b_uat_360_*_2026_12_03.*`, postdeploy verification |

### Key screenshots

- `appsuat-login.png`, `appsuat-home-aho445.png`
- `appsuat-categoryconfig.png`, `appsuat-approvalconfig.png`, `appsuat-slaconfig.png`, `appsuat-supportgroupconfig.png`
- `appsuat-ir26120008-detail.png`, `appsuat-ir26120008-resolved.png`
- `appsuat-ticketlist-360.png`
- R6 follow-up: `appsuat-r6-aho537-identity-home.png`, `appsuat-r6-corp-east-group-members-aho537-absent.png`, `appsuat-r6-ir26120010-aho523-claimed.png`, `appsuat-r6-ir26120010-reassign-only-aho523.png`, `appsuat-r6-aho523-saleseast-ir26120011-no-takeownership.png`

---

## 9. Restrictions observed

No source, SQL, EF migration, IIS ACL, permission, rebuild, republish, or Git mutations by this UAT agent. Synthetic tickets/attachments created only via normal UI.
