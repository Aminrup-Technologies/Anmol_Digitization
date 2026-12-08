# ITSM Phase 1B – Post-deployment UAT Verification

**Date observed:** 03-Dec-2026 ~23:39–23:44 IST  
**Environment:** `https://ailqaqc.aminruptechnologies.co.in` (hostname verified; not production)  
**Expected source commit:** `783846816e7c4b8617c743f97be82e576ab73843`  
**Expected deployed DLL SHA-256:** `004675DDBEF1C76EF84C95CFA8B80EBF8019958251BBFFB7698EDF683D8C74F7`  
**Operator / Administrator:** AHO445 — Kaushik Kumar Majhi  
**Method:** Controlled browser UAT only; owner login handoff; no SQL; no source/config/permission/deploy changes; credentials not captured  

This session is **additive** to earlier 03–04 Dec 2026 UAT evidence. Prior PASS/BLOCKED rows are preserved.

---

## 1. BUILD_IDENTITY / live DLL SHA-256

| Item | Result |
|---|---|
| Live UAT `AnmolDristi.dll` SHA-256 from hosting administrator | **MISSING EVIDENCE** — not supplied this session |
| Match to expected `004675DD…8C74F7` | **NOT ESTABLISHED** |
| SHA marker in application UI/footer/HTML | **Not available** (unchanged) |
| Repo HEAD vs expected commit | Local Git tip observed as `783846816e7c4b8617c743f97be82e576ab73843` (repo identity only; not proof of IIS deploy) |
| BUILD_IDENTITY disposition | **Still BLOCKED** |

No hosting-admin hash was recorded. Login success is **not** treated as proof of the expected DLL.

---

## 2. Authentication smoke

| Check | HTTP / outcome | Evidence | Status |
|---|---|---|---|
| Hostname exact UAT | `ailqaqc.aminruptechnologies.co.in` | login + home | **PASS** |
| Login handoff AHO445 | Landing `home.aspx`; Employee Code AHO445; Kaushik Kumar Majhi; Corporate East | home session | **PASS** |
| Logout | Confirmed Yes → `login.aspx` | `pd-logout-login.png` | **PASS** |
| Unauthenticated TicketList | Redirect to `login.aspx` | post-logout navigate | **PASS** |

---

## 3. Config pages (AHO445) — DEF-P1B-001 recheck

| Page | HTTP | Title / body | Screenshot | Status |
|---|---|---|---|---|
| `ITSM/UI/CategoryConfig.aspx` | **403** | IIS `403 - Forbidden: Access is denied.` | `evidence-postdeploy-2026-12-03/pd-categoryconfig-403.png` | **BLOCKED** |
| `ITSM/UI/ApprovalConfig.aspx` | **403** | IIS classic 403 | `pd-approvalconfig-403.png` | **BLOCKED** |
| `ITSM/UI/SlaConfig.aspx` | **403** | IIS classic 403 | `pd-slaconfig-403.png` | **BLOCKED** |
| `ITSM/UI/SupportGroupConfig.aspx` | **403** | IIS classic 403 (snapshot title confirmed) | Dedicated PNG not retained (capture raced with TicketList); HTTP + snapshot stand | **BLOCKED** |

No access-control changes were made to force a pass. Defect **DEF-P1B-001** remains **Open**.

---

## 4. Attachment integrity

| Check | Result | Status |
|---|---|---|
| Existing `phase1b-uat-r3.txt` (attachment id **32**, IR26120004) | HTTP **200**; 48 bytes; filename preserved | **PASS** |
| Existing `phase1b-sca.txt` (attachment id **33**, CR26120004) | HTTP **200**; 15 bytes; content `SC-A attachment` | **PASS** |
| New harmless upload `phase1b-postdeploy-att.txt` on **IR26120007** (id **88**) | Uploaded at create; attachment id **34** | **PASS** |
| Download new attachment id **34** | HTTP **200**; 89 bytes; content matches upload text | **PASS** |
| Prior ticket IR26120004 still New with attachment listed | Intact | **PASS** |

Synthetic ticket created this session:

| Ticket | Id | Type | Branch | Attachment |
|---|---|---|---|---|
| IR26120007 | 88 | IR Network/VPN | Corporate East | id 34 `phase1b-postdeploy-att.txt` |

Assignee observed: Dinabandhu Adhikary (auto-assign). No business tickets modified.

---

## 5. Application smoke (AHO445)

| Page | HTTP | Application error? | Evidence | Status |
|---|---|---|---|---|
| `TicketList.aspx` | 200 | None (`ItsmDbContext` / yellow screen not observed) | `pd-ticketlist.png` | **PASS** |
| `TicketDetail.aspx?id=83` (IR26120004) | 200 | None | `pd-ticketdetail-ir26120004.png` | **PASS** |
| `TicketDetail.aspx?id=87` (IR26120006) | 200 | None (fetch) | — | **PASS** |
| `TicketDetail.aspx?id=88` (IR26120007) | 200 | None | `pd-ticketdetail-ir26120007-att.png` | **PASS** |
| `CreateTicket.aspx` | 200 | None; create succeeded | `pd-createticket.png` | **PASS** |

DEF-P1B-004 (transient EF mismatch) **not reproduced** this session.

---

## 6. Configuration / uploads intact?

| Observation | Result |
|---|---|
| Existing UAT tickets/attachments still downloadable | **Yes** (ids 32, 33) |
| CreateTicket parent categories still present | Non-SAP Apps, Network, Software, Server, Punch, Storage (SAP/HR still absent — Decision B unchanged) |
| ITSM config admin pages usable | **No** — still IIS 403 |
| Web.config / permissions / deploy altered by this run | **No** |

---

## 7. New defects

No **new** functional defect IDs opened this session.

| Item | Notes |
|---|---|
| DEF-P1B-001 | Rechecked; still Open (all four `*Config.aspx` → 403) |
| DEF-P1B-002 / 003 / 004 | Not re-exercised beyond smoke; prior dispositions unchanged |
| BUILD_IDENTITY | Still **BLOCKED** (missing live DLL SHA) — evidence gap, not a new DEF-P1B ID |

---

## 8. Restrictions observed

- No source changes  
- No SQL or migrations  
- No deployment or republishing  
- No permission / ACL changes  
- No production access  
- Credentials not exposed  
- Earlier evidence not overwritten  

---

## 9. Evidence paths

| Artefact | Path |
|---|---|
| This session record | `docs/06-implementation/itsm-phase1b-postdeploy-uat-verification-2026-12-03.md` |
| Screenshots / sample upload text | `docs/06-implementation/evidence-postdeploy-2026-12-03/` |
| Prior registers (updated additively) | `itsm_phase1b_uat_360_test_register_2026_12_03.csv`, `itsm_phase1b_uat_defect_register_2026_12_03.md` |
