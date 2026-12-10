# ITSM Gate 1 — AppSuat Post-Deployment Verification and UAT Smoke Test

**Report date:** 2026-12-09  
**Execution window (IST):** ~00:44–00:50  
**Environment:** AppSuat UAT — `https://appsuat.anmolindustries.com`  
**Mode:** Verification only (read-only). No source, config, DB, deploy, role, assignment, or ticket-state changes by this task.  
**Phase 1B master register:** Not modified.  
**G1-SR25 / G1-IR29 full workflow retests:** Not executed (scope boundary).

---

## 1. Executive result

AppSuat is **reachable and authenticated**; ITSM Ticket List / Detail, Switch User (authorized identities), My Queue discovery for assignees with existing assignments, and All Open for identities that present `ITSM.Queue.View` all **smoke-passed** in live browser testing.

**DLL binary verification** is recorded as **PASS — independently verified by the deployment operator** (not by Cursor).

**Outstanding gaps:** AppSuat IIS/Event logs were **not** inspectable from Cursor; no Switch User identity among those tried lacked the All Open tab (G1-SMK-05 Decision B negative All Open remains **BLOCKED** on fixture); IR26120029 is **Resolved** (may need synthetic for full G1-IR29 workflow).

**Recommendation:** AppSuat is **ready to proceed with controlled G1-SR25 and G1-IR29 workflow retests**, subject to the blockers/caveats in §13–§14. This report does **not** declare Phase 1B accepted, UAT complete, production-ready, or Go-Live approved.

---

## 2. Environment and deployment baseline

| Item | Value |
|---|---|
| Environment | AppSuat UAT |
| Application URL | `https://appsuat.anmolindustries.com` |
| IIS path (operator-stated; not accessed by Cursor) | `D:\anmolapps\qaqcuat` |
| Approved Gate 1 commit | `6d764b7c6bfa0bd9f9a9c58c9be295080cc2601f` |
| Local repo branch at verification | `cursor/itsm-phase1b-controlled-uat-consolidated` |
| Local repo HEAD at verification | `de8de545571e9fee990ce987ce51723b2514adfc` |
| Gate 1 commit ancestor of HEAD? | **Yes** (`git merge-base --is-ancestor` exit 0) |
| Database target | Operator-confirmed resolved; **not** reconfigured by this task |
| Pre-existing dirty/untracked work | **Preserved** (not staged/committed/stashed) |

---

## 3. Approved commit reference

| Commit | Message (from local history) |
|---|---|
| `6d764b7c6bfa0bd9f9a9c58c9be295080cc2601f` | `feat(itsm): enforce agent eligibility and queue access rules` |

Local HEAD `de8de54…` is a later docs commit on the same branch and **contains** the Gate 1 commit as an ancestor. Local Git ancestry is **not** proof that IIS is running that build; binary identity for AppSuat is the operator DLL hash in §4.

---

## 4. DLL hash verification (deployment-operator evidence)

| Item | Value |
|---|---|
| Evidence class | **Deployment-operator-provided** |
| File (operator path; not accessed by Cursor) | `D:\anmolapps\qaqcuat\bin\AnmolDristi.dll` |
| Expected SHA-256 | `2DB7A23F75D67EC9D38FD263CBBBB3BE468B82B6EB86249C29BD9154CE2DE9E0` |
| Actual SHA-256 | Matches expected (per deployment operator) |
| Cursor filesystem / hash attempt | **Not performed** (prohibited) |
| Result | **PASS — independently verified by deployment operator** |

Cursor did **not** independently verify the binary.

---

## 5. Application availability results

| ID | Test | Identity | Expected | Actual | Status | Evidence |
|---|---|---|---|---|---|---|
| SMK-01 | Open application URL | — | Responds successfully | `https://appsuat.anmolindustries.com` served `home.aspx` / portal session | **PASS** | `screenshots/SMK-01-02-home-AHO445.png`; live browser |
| SMK-03 | Navigate to ITSM | AHO445 | ITSM navigation loads | ITSM menu + `ITSM/UI/TicketList.aspx` title `ITSM \| Ticket Queue` | **PASS** | `screenshots/SMK-03-04-G1-ticketlist-myqueue-AHO445.png` |
| SMK-06 | Navigate between ITSM pages | AHO445 / AHO539 / AHO523 | No unexpected session loss | Ticket List ↔ Detail ↔ Switch User ↔ Return succeeded; impersonation banners consistent | **PASS** | DOM-EVIDENCE-NOTES.md |

---

## 6. Authentication results

| ID | Test | Identity | Expected | Actual | Status | Evidence |
|---|---|---|---|---|---|---|
| SMK-02 | Login using authorized UAT account | AHO445 | Login succeeds | Existing authorized session: Employee Code **AHO445**, Kaushik Kumar Majhi, Corporate East; footer time observed ~12:45 AM IST | **PASS** | `screenshots/SMK-01-02-home-AHO445.png` |

Notes:

- No password was captured, typed, or recorded by Cursor.
- No lockout / privilege-escalation tests were performed.

---

## 7. Switch User results

| Check | Identity | Actual | Status | Evidence |
|---|---|---|---|---|
| Authorized selectable | AHO445 (host) | Session owner; Switch User page available | **PASS** | live browser |
| Authorized selectable | AHO539 | Search → Ayushi Jaiswal Active; Switch succeeded; banner `Impersonating: Ayushi Jaiswal (AHO539) \| Original User: … (AHO445)` | **PASS** | DOM-EVIDENCE-NOTES.md |
| Authorized selectable | AHO523 | Search → Dinabandhu Adhikary Active; Switch succeeded; banner confirmed | **PASS** | DOM-EVIDENCE-NOTES.md |
| Effective identity reflected | AHO539 / AHO523 | Home / Ticket Queue header names matched switched identity | **PASS** | DOM extracts |
| Session consistent on ITSM pages | AHO539 / AHO523 | Ticket List and Detail retained impersonation banner | **PASS** | DOM extracts |
| Unauthorized not selectable (UI) | `ZZZ99999` | Search returned **No active employees found**; no Switch control | **PASS (UI only)** | DOM extract |
| Return to host | AHO445 | `SwitchUser.aspx?action=return` restored AHO445; impersonation banner cleared | **PASS** | live browser |

**Limitation:** UI Switch User behaviour does **not** establish server-side authorization security.

Additional authorized Switch User probes (not Gate 1 named identities): AHO450 (Ram Kumar Sinha), AHS1312 (Pralay Kumar Bhowmick) — both selectable; used only for All Open / scope probes.

---

## 8. Ticket List and Ticket Detail results

| ID / check | Identity | Expected | Actual | Status | Evidence |
|---|---|---|---|---|---|
| SMK-04 Ticket List | AHO445 | Renders without app error | My Queue 2 tickets; filters present; no yellow screen | **PASS** | `screenshots/SMK-03-04-G1-ticketlist-myqueue-AHO445.png` |
| SMK-05 Ticket Detail | AHO445 | Details render | IR26120016 (`id=105`) New / P1 / Assignee Kaushik Kumar Majhi | **PASS** | `screenshots/SMK-05-ticketdetail-IR26120016-AHO445.png` |
| Filtering | AHO445 | Filter works | All Open → Pending Approval → **16 ticket(s)** | **PASS** | DOM-EVIDENCE-NOTES.md |
| Pagination | AHO523 | Page navigation works | My Queue 29 tickets; page 2 showed distinct set (IR26120007, …) | **PASS** | DOM-EVIDENCE-NOTES.md |
| Status / priority display | AHO445 / AHO539 | Visible | Badges observed (e.: New/P1, Resolved/P2) | **PASS** | screenshots + DOM |
| Assigned employee display | AHO445 / AHO539 | Visible | Assignee names on list and detail | **PASS** | screenshots + DOM |
| Support Group display | AHO445 | Visible when applicable | No discrete “Support Group” label extracted on IR26120016 / SR26120022 detail text in this pass | **NOT TESTED** (field not observed on sampled tickets) | DOM extracts |
| Audit history | AHO445 / AHO539 | Visible | Audit Trail present on IR26120016 and SR26120022; SR26120025 audit also present | **PASS** | DOM extracts |
| Out-of-scope ticket denial | Requester-only | Denied outside scope | **Not established** — tried identities retained All Open / could open IR26120016 as AHS1312 | **BLOCKED** | Missing requester-only / no-Queue.View fixture |

SMK-07 (application errors in UI): No ASP.NET yellow screen, missing-assembly page, or ITSM crash observed during this smoke. **Not** a substitute for server log review (§10).

---

## 9. My Queue and All Open results (Gate 1)

Authoritative decisions applied as expected criteria (not re-decided here):

- **Decision A:** Agent-path eligibility = Active + same company + `ITSM_Agent` (Admin alone insufficient).  
- **Decision B:** Assigned employee can use My Queue without general `ITSM.Queue.View`; All Open still requires Queue.View.

| ID | Test | Identity | Expected | Actual | Status | Evidence |
|---|---|---|---|---|---|---|
| G1-SMK-01 | Login / effective session as agent-capable assignee | AHO523 | Succeeds | Impersonation session active; ITSM Ticket Queue loads | **PASS** | DOM-EVIDENCE-NOTES.md |
| G1-SMK-02 | Open My Queue | AHO523 / AHO445 / AHO539 | Page loads | My Queue tab active; counts 29 / 2 / 1 respectively | **PASS** | screenshots + DOM |
| G1-SMK-03 | Inspect own assigned tickets | AHO523 / AHO445 / AHO539 | Own assignments visible | Observed assigned rows (e.g. AHO539 → SR26120022) | **PASS** | DOM |
| G1-SMK-04 | Open an assigned ticket | AHO539 | Detail opens | SR26120022 `id=120` rendered with assignee Ayushi Jaiswal | **PASS** | DOM |
| G1-SMK-05 | All Open without queue permission | Needs identity **without** `ITSM.Queue.View` | All Open restricted | Among AHO445, AHO539, AHO523, AHO450, AHS1312 — **All Open tab remained visible** for each; no suitable no-Queue.View Switch User fixture found | **BLOCKED** | Missing prerequisite identity |
| G1-SMK-06 | All Open with permission | AHO445 / AHO539 / AHO523 | Access per existing rules | All Open showed **111 ticket(s)** | **PASS** | DOM |

**Role inventory caveat:** Live confirmation that AHO523 / AHO539 / Nabarun Basu / Ajay Kumar hold RoleKey `ITSM_Agent` was **not** completed via AppSuat-confirmed DB read in this task (UAT Reader MCP target was not treated as AppSuat evidence). Decision A agent eligibility is therefore **not** PASS-claimed here beyond smoke navigation.

---

## 10. Application / log errors

| Source | Result | Status |
|---|---|---|
| Live UI during smoke | No new yellow screen / parser / assembly failure pages observed | **PASS (UI observation only)** |
| AppSuat IIS logs | Not accessible from Cursor (server filesystem access prohibited / unavailable) | **BLOCKED** |
| Windows Event Viewer on AppSuat host | Not accessible from Cursor | **BLOCKED** |
| Inference that logs are clean | **Not made** | — |

---

## 11. PASS / FAIL / BLOCKED / NOT TESTED matrix

| ID | Status |
|---|---|
| DLL hash (operator) | **PASS** (operator evidence) |
| SMK-01 | **PASS** |
| SMK-02 | **PASS** |
| SMK-03 | **PASS** |
| SMK-04 | **PASS** |
| SMK-05 | **PASS** |
| SMK-06 | **PASS** |
| SMK-07 UI crash smoke | **PASS** |
| SMK-07 server logs | **BLOCKED** |
| Switch User authorized AHO445/AHO539/AHO523 | **PASS** |
| Switch User unauthorized UI | **PASS (UI only)** |
| G1-SMK-01 | **PASS** |
| G1-SMK-02 | **PASS** |
| G1-SMK-03 | **PASS** |
| G1-SMK-04 | **PASS** |
| G1-SMK-05 | **BLOCKED** |
| G1-SMK-06 | **PASS** |
| List filtering | **PASS** |
| List pagination | **PASS** |
| Support Group field on sampled details | **NOT TESTED** |
| Strict out-of-scope denial (requester-only) | **BLOCKED** |
| G1-SR25 full workflow | **NOT TESTED** (out of scope) |
| G1-IR29 full workflow | **NOT TESTED** (out of scope) |

### Counts (this report’s matrix rows)

| Status | Count |
|---|---|
| PASS | 17 |
| FAIL | 0 |
| BLOCKED | 4 |
| NOT TESTED | 3 |

---

## 12. Evidence references

| Artefact | Path / class |
|---|---|
| This report | `docs/06-implementation/evidence-gate1-postdeploy-verification-20261209/ITSM_GATE1_POST_DEPLOYMENT_VERIFICATION.md` |
| DOM / session notes | `…/DOM-EVIDENCE-NOTES.md` |
| Screenshots (early session) | `…/screenshots/SMK-01-02-home-AHO445.png` |
| | `…/screenshots/SMK-03-04-G1-ticketlist-myqueue-AHO445.png` |
| | `…/screenshots/SMK-05-ticketdetail-IR26120016-AHO445.png` |
| DLL hash | Deployment-operator statement (not Cursor-measured) |
| Source inspection | Used only to understand tab postback / Gate 1 tab rules; **no PASS based solely on source** |
| Server logs | Not obtained |

**Screenshot limitation:** After the Cursor browser window became hidden, further PNG capture failed. Later results are recorded as DOM/text evidence, not fabricated screenshots.

---

## 13. Outstanding blockers

1. **AppSuat IIS / Event Viewer logs** inaccessible to Cursor → SMK-07 server-side remains BLOCKED.  
2. **G1-SMK-05 fixture:** authorized Switch User identity that **lacks** `ITSM.Queue.View` (ideally with at least one assigned open ticket) was not found among AHO445 / AHO539 / AHO523 / AHO450 / AHS1312.  
3. **Live `ITSM_Agent` role inventory** for priority retest assignees (e.g. Nabarun Basu on SR26120025; Ajay Kumar on IR26120029) not confirmed against AppSuat DB in this task.  
4. **IR26120029** currently **Resolved** — full G1-IR29 workflow may require a synthetic open IR if Resolved blocks required steps.  
5. **SR26120025** is **In Progress** with assignee Nabarun Basu; audit still shows earlier AHO489→AHO456 path — tester must re-baseline current assignee/eligibility before claiming G1-SR25 PASS.  
6. Late-session PNG evidence incomplete (window hidden) — optional operator/tester re-capture if PNG-only evidence packs are required.

---

## 14. Recommendation for G1-SR25 and G1-IR29 workflow retests

**Proceed with controlled G1-SR25 / G1-IR29 retests on AppSuat**, because:

- Operator DLL hash for Gate 1 is recorded PASS.  
- AppSuat application auth + ITSM list/detail + Switch User + My Queue/All Open smoke are green for available fixtures.  
- Both priority tickets are discoverable: **SR26120025** (`id=133`, In Progress) and **IR26120029** (`id=136`, Resolved).

**Do not** treat this smoke as G1-SR25/G1-IR29 PASS. Before those PASS claims:

1. Confirm live `ITSM_Agent` + Active + company match for intended assignees.  
2. Execute assignment rejection / My Queue / audit steps with dedicated tester evidence (mutations only if explicitly authorized).  
3. For IR26120029, decide whether Resolved state is acceptable for the remaining steps or create an authorized synthetic.  
4. Optionally close G1-SMK-05 with a no-Queue.View fixture if Decision B negative coverage is required in the same cycle.

**Explicit non-declarations:** Phase 1B not accepted; UAT not complete; not production-ready; Go-Live not approved.

---

## 15. Change-control confirmation

| Check | Result |
|---|---|
| Source / config / SQL / deploy / IIS / roles / tickets modified by this task? | **No** |
| Phase 1B UAT master register modified? | **No** |
| Commit / push / PR created? | **No** |
| Files created by this task | Evidence folder under `docs/06-implementation/evidence-gate1-postdeploy-verification-20261209/` only |
| Pre-existing dirty/untracked work | Preserved |

---

*End of report.*
