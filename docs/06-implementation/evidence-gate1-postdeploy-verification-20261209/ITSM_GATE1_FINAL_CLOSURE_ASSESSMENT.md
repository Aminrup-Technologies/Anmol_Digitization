# ITSM Gate 1 — Final Evidence Consolidation and Closure Assessment

**Assessment date:** 2026-12-09  
**Mode:** Read-only evidence review. No source, database, ticket, role, membership, register, commit, or cleanup actions.  
**Branch:** `cursor/itsm-phase1b-controlled-uat-consolidated`  
**HEAD (before and after):** `de8de545571e9fee990ce987ce51723b2514adfc`  
**Approved Gate 1 implementation commit:** `6d764b7c6bfa0bd9f9a9c58c9be295080cc2601f` (ancestor of HEAD)

**Environment pairing (owner-confirmed for controlled retests):**  
AppSuat UAT `https://appsuat.anmolindustries.com` + SQL `MUMANMOAPP01\SQLEXPRESS` / `AnmolDristiDev` / CompanyId **1094**.

---

## Executive recommendation

| Scope | Recommendation |
|---|---|
| **Gate 1 controlled agent-eligibility UAT (G1-SR25 + G1-IR29 synthetic)** | **ACCEPT WITH CONDITIONS** |
| Phase 1B complete / UAT complete / production Go-Live | **Not declared** |
| Master UAT register auto-closed | **Not declared** — proposed updates listed in §8 only |

**Conditions (must remain visible):**

1. Rejected ineligible assignment attempts are **not** written to `TicketAuditLog` (documented limitation).  
2. Forged ineligible postbacks fail with ASP.NET **“Request not accepted / page data was not valid”**, not the BLL toast `Target must be an eligible ITSM Agent.` Primary UX control observed is **picker exclusion**.  
3. G1-SMK-05 (All Open without `ITSM.Queue.View`) remains **BLOCKED** (no suitable fixture).  
4. AppSuat IIS / Event Viewer log review remains **BLOCKED** from Cursor.  
5. Phase 1B items **R6-05**, **DEF-P1B-002**, **R6-09**, and related config/security blockers remain **open** and are **out of Gate 1 agent-eligibility scope**.

---

## 1. Implementation acceptance evidence

Inspected: `AnmolDristi/ITSM/BLL/ItsmAgentEligibilityRules.cs`, `ItsmAgentRoleLookup.cs`, `SupportGroupRules.cs`, FreeBuff Gate 1 packs under `docs/06-implementation/evidence-gate1-freebuff-review-20261208/`, and live controlled retests.

| Gate 1 rule | Implementation evidence | Live UAT evidence | Assessment |
|---|---|---|---|
| Agent-path assignment = Active + same-company + RoleKey `ITSM_Agent` | `IsEligibleAgentPathAssignee`; `LoadActiveItsmAgentEmployeeCodes` filters `EmployeeStatus = N'Active'` and company | Eligible AHO489 assigned/routed; inventory/picker limited to agents | **Met** |
| `ITSMAdmin` alone does not qualify | `RoleKeyGrantsAgentAssignment` only `ITSM_Agent` | AHO445 Admin-only excluded from reassign picker; forged assign rejected | **Met** |
| My Queue for assigned employee | Decision B / TicketList My Queue behaviour | AHO489 sees SR26120025 and IR26120032 in My Queue | **Met** |
| All Open remains permission-gated | Smoke G1-SMK-05/06 design | Positive All Open observed; **negative** (no Queue.View) fixture missing | **Partially verified** — negative **BLOCKED** |
| Group-routed assignment remains membership-based | SupportGroupRules membership predicates unchanged by Gate 1 agent path | Not re-fire-tested in G1-SR25/IR29 (group-less fixtures) | **Not re-proven in this Gate 1 UAT pair** — prior R6 evidence still separate |
| Group-less tickets: Group Lead cannot claim via agent path | Lead membership does not grant agent-path assign | AHO523 on SR26120025 and IR26120032: no Take ownership / Reassign / Actions | **Met** |

---

## 2. Deployment verification

Source: `ITSM_GATE1_POST_DEPLOYMENT_VERIFICATION.md`

| Item | Recorded result | Classification retained |
|---|---|---|
| Approved commit `6d764b7…` | Message `feat(itsm): enforce agent eligibility and queue access rules`; ancestor of HEAD | Observed |
| AppSuat DLL SHA-256 | Operator-stated match to `2DB7A23F…E9E0` at `D:\anmolapps\qaqcuat\bin\AnmolDristi.dll` | **PASS (operator evidence)** — Cursor did not independently hash |
| Local HEAD at smoke / retests | `de8de545571e9fee990ce987ce51723b2514adfc` | Observed |
| Cursor IIS path / Event Viewer access | Not available | **BLOCKED** (unchanged) |

---

## 3. Smoke-test summary

Source: `ITSM_GATE1_POST_DEPLOYMENT_VERIFICATION.md` §11. **No silent conversion of BLOCKED / NOT TESTED.**

| Status | Count (smoke matrix) | Notes |
|---|---|---|
| PASS | 17 | Availability, auth session, Switch User UI, Ticket List/Detail smoke, My Queue positive paths, All Open with permission |
| FAIL | 0 | — |
| BLOCKED | 4 | SMK-07 server logs; G1-SMK-05 no-Queue.View fixture; out-of-scope requester denial fixture; (logs counted in matrix) |
| NOT TESTED | 3 at smoke time | Support Group field on sampled details; **G1-SR25**; **G1-IR29** |

**Post-smoke update (this consolidation):** G1-SR25 and G1-IR29 (synthetic) are no longer NOT TESTED — see §4–§5. Smoke BLOCKED items **remain BLOCKED**.

Smoke screenshots (retained):  
`screenshots/SMK-01-02-home-AHO445.png`, `SMK-03-04-G1-ticketlist-myqueue-AHO445.png`, `SMK-05-ticketdetail-IR26120016-AHO445.png`, plus `DOM-EVIDENCE-NOTES.md`.

---

## 4. G1-SR25 results (SR26120025)

Source: `ITSM_GATE1_SR26120025_RETEST_RESULTS.md`, `g1-sr25-preexecution-verification.md`, `screenshots-g1-sr25/`.

| Test | Result | Key evidence |
|---|---|---|
| G1-SR25-01 Eligible assignment AHO489 | **PASS** | UI reassign AHO456→AHO489; audit **417**; group-less preserved |
| G1-SR25-02 Ineligible AHO445 rejection | **PASS** | Picker exclusion + forged postback “Request not accepted / No changes were made” |
| G1-SR25-03 Assignee unchanged | **PASS** | Remains AHO489; audit count 6 |
| G1-SR25-04 My Queue | **PASS** | Screenshot `06-AHO489-MyQueue-SR26120025.png` (inspected) |
| G1-SR25-05 Detail + Actions | **PASS** | Status / Reassign / Override as AHO489 |
| G1-SR25-06 Group Lead restriction | **PASS** | AHO523: no Actions / Take ownership / Reassign (`08-…`) |
| G1-SR25-07 Audit | **PASS** (limitation) | Success audited; rejection **not** audited |

**Final ticket state:** In Progress, Assignee **AHO489**, SupportGroupId NULL, CompanyId 1094.

---

## 5. G1-IR29 results (synthetic IR26120032)

Source: `ITSM_GATE1_IR26120029_SYNTHETIC_RETEST_RESULTS.md`, `screenshots-g1-ir29/`.

Historical **IR26120029** (Id 136): **Resolved**, Assignee AHS1767, SupportGroupId NULL — **untouched**.

| Test | Result | Key evidence |
|---|---|---|
| G1-IR29-01 Initial routing | **PASS** | Create-time assign **AHO489**, group-less, Status New |
| G1-IR29-02 Eligible agent access | **PASS** | My Queue + Detail + Actions as AHO489 |
| G1-IR29-03 Ineligible rejection | **PASS** | AHO445 absent from picker |
| G1-IR29-04 Forged postback | **PASS** | Request not accepted; assignee unchanged; AuditCount 1 |
| G1-IR29-05 Group Lead boundary | **PASS** | AHO523 no claim/reassign (`05-AHO523-Lead-IR26120032.png`, inspected create shot `01-…`) |
| G1-IR29-06 Audit | **PASS** (limitation) | Created audit **418** only; rejection not audited |

**Final fixture state (left controlled):** **IR26120032** / Id **140** / New / AHO489 / group-less. Cleanup requires separate authorization.

---

## 6. Evidence catalogue

Base folder: `docs/06-implementation/evidence-gate1-postdeploy-verification-20261209/`

| Artefact | Role |
|---|---|
| `ITSM_GATE1_POST_DEPLOYMENT_VERIFICATION.md` | Smoke + DLL operator evidence |
| `ITSM_GATE1_RETEST_PREFLIGHT.md` | Pre-execution ticket/identity readiness |
| `ITSM_GATE1_IDENTITY_VERIFICATION_HANDOFF.md` | Schema + DBA Steps A–E |
| `ITSM_GATE1_IDENTITY_SQLEXPRESS_DEV_RESULTS.md` + `sqlexpress-dev-identity-*` | Owner-authorized identity SELECTs |
| `ITSM_GATE1_SR26120025_RETEST_RESULTS.md` | G1-SR25 formal results |
| `ITSM_GATE1_IR26120029_SYNTHETIC_RETEST_RESULTS.md` | G1-IR29 formal results (fixture IR26120032) |
| `screenshots-g1-sr25/` (8 files) | SR controlled retest PNGs |
| `screenshots-g1-ir29/` (5 files) | IR synthetic retest PNGs |
| `screenshots/SMK-*.png` | Smoke PNGs |
| `DOM-EVIDENCE-NOTES.md` | Smoke DOM extracts |
| FreeBuff packs `../evidence-gate1-freebuff-review-20261208/` | Implementation review / readiness context |

---

## 7. Auditability limitations (retained)

| Limitation | Observation | Impact on closure |
|---|---|---|
| Rejected assignment not audited | Confirmed on SR26120025 and IR26120032 | Documented condition; not treated as FAIL of success-path audit |
| BLL rejection toast not shown on forged postback | ASP.NET invalid-page path instead | Picker exclusion remains primary UX control |
| Server log absence | IIS/Event Viewer not reviewed | Smoke SMK-07 server-side stays BLOCKED |

---

## 8. Master UAT register mapping (no register edits)

Register: `docs/06-implementation/itsm_phase1b_complete_uat_test_register_2026_12_04.csv`  
**This assessment did not modify the register.**

| Register case | Current register status | Gate 1 evidence relevance | Proposed update (future, owner-approved) |
|---|---|---|---|
| R4-01 Agent TicketList tabs | PASS | Compatible with My Queue / All Open presence | None required for Gate 1 |
| R5-04 Reassignment controls present | PASS (UI only; “not fire-tested”) | Fire-tested on SR26120025 / IR26120032 | Additive remark: Gate 1 fire-tested 2026-12-09; **do not** rewrite expected result |
| R6-05 Decision A Admin/Manager assign authority | BLOCKED | **Different** Decision A (Admin/Manager **group** authority). Gate 1 agent RoleKey eligibility does **not** close R6-05 | Keep BLOCKED pending owner paper |
| R6-09 Same-group peer reassign | BLOCKED | Fixture gap; unchanged by Gate 1 | Keep BLOCKED |
| R4-04 / R6-04 / DEF-P1B-002 Sales East | BLOCKED | Unrelated Sales East roster | Keep BLOCKED |
| SEC-01 Cross-company deny | NOT TESTED | Not executed in Gate 1 pair | Keep NOT TESTED |
| AUTH1-03 Pure non-agent persona | PARTIAL | AHO445 Admin-alone used as Gate 1 negative reassignment target | Optional additive remark only |
| **No rows** for SR26120025 / IR26120029 / IR26120032 / G1-SR25 / G1-IR29 | Absent | Controlled retests exist only in evidence folder | **Propose** additive register rows G1-SR25-01…07 and G1-IR29-01…06 (or one Gate 1 suite section) citing this evidence pack — **no duplicates of R6-05** |

**Do not:** change expected results to match implementation; mark unrelated cases PASS; close R6-05 / DEF-P1B-002 / R6-09 via Gate 1.

---

## 9. Outstanding blockers and deferred decisions

| ID | Item | Status after Gate 1 UAT |
|---|---|---|
| R6-05 | Owner Decision A — Admin/Manager **group** assignment authority | **Still BLOCKED** — not Gate 1 agent eligibility |
| DEF-P1B-002 | Sales East roster / legitimate fixtures | **Still open** |
| R6-09 | Same-group peer reassign fixture | **Still BLOCKED** |
| G1-SMK-05 | Identity without `ITSM.Queue.View` for All Open negative | **Still BLOCKED** |
| SMK-07 logs | AppSuat IIS / Event Viewer | **Still BLOCKED** |
| SEC-01 / related config | Cross-company / Pan India CFG series | **Still open / NOT TESTED** as previously recorded |
| Audit rejected attempts | No TicketAuditLog row | **Accepted limitation** for Gate 1 controlled scope |
| IR26120032 cleanup | Synthetic left New / AHO489 | **Pending separate authorization** |
| FreeBuff prior “not accepted” paper | Cumulative FreeBuff packs predate controlled AppSuat retests | Superseded **only** for controlled G1-SR25/IR29 evidence; not a Phase 1B complete certificate |

---

## 10. Proposed next UAT execution sequence

1. **Owner paper:** Dispose R6-05 (Admin/Manager group authority) independently of Gate 1.  
2. **Fixture work:** Provide no-`ITSM.Queue.View` identity → clear G1-SMK-05; Sales East fixtures → DEF-P1B-002 / R6-04; peer member → R6-09.  
3. **Ops:** Capture AppSuat IIS/Event log excerpt for SMK-07 server-side.  
4. **Register hygiene (authorized edit):** Add Gate 1 suite rows; additive remarks on R5-04 / AUTH1-03; **do not** close R6-05.  
5. **Optional:** Authorize cleanup or retention of IR26120032; leave SR26120025 as post-retest In Progress / AHO489 unless further steps authorized.  
6. **Only then** consider Phase 1B acceptance criteria beyond Gate 1 agent eligibility.

---

## 11. Explicit Gate 1 closure recommendation

**Recommend: ACCEPT Gate 1 controlled agent-eligibility UAT WITH CONDITIONS.**

Justification:

- Approved implementation commit is present and operator DLL hash was recorded PASS.  
- AppSuat smoke readiness was established with residual BLOCKED/NOT TESTED items retained honestly.  
- G1-SR25 (7/7) and G1-IR29 synthetic IR26120032 (6/6) executed under owner authorization with PASS outcomes and preserved historical audit on successful paths.  
- Ineligible Admin-alone (AHO445) exclusion and Group Lead non-claim on group-less tickets were demonstrated on both fixtures.  
- Conditions and Phase 1B blockers in §7 and §9 remain open and are **not** waived.

**Do not recommend:** Phase 1B complete, UAT complete, production Go-Live, or silent register closure of R6-05 / DEF-P1B-002 / R6-09 / G1-SMK-05.

---

## 12. Change-control confirmation (this assessment)

| Check | Result |
|---|---|
| Source / DB / tickets / roles / memberships | Unchanged by this review |
| Synthetic cleanup | Not performed |
| Master register | Not modified |
| Commit / push | No |
| Pre-existing dirty/untracked | Preserved |
| File added | `ITSM_GATE1_FINAL_CLOSURE_ASSESSMENT.md` only |

### Git status

| | Before | After |
|---|---|---|
| Branch | `cursor/itsm-phase1b-controlled-uat-consolidated` | same |
| HEAD | `de8de545571e9fee990ce987ce51723b2514adfc` | same |
| Working tree | Pre-existing M/?? + evidence folder untracked | Same + this assessment file under the evidence folder |

---

*End of Gate 1 final closure assessment.*
