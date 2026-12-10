# ITSM Phase 1B — Batch A UAT Execution Sheet

**Sheet date:** 2026-12-09  
**Mode:** Preparation only. Do **not** execute tests, mutate AppSuat/UAT data, create users/roles/groups/tickets, edit the master register, change source/config, commit, or push.  
**Branch:** `cursor/itsm-phase1b-controlled-uat-consolidated`  
**HEAD:** `de8de545571e9fee990ce987ce51723b2514adfc`  
**Sources (read-only):**  
- Master register: `docs/06-implementation/itsm_phase1b_complete_uat_test_register_2026_12_04.csv`  
- Plan: `docs/06-implementation/ITSM_PHASE1B_POST_GATE1_UAT_EXECUTION_PLAN.md`  
- Gate 1 closure (cite only; **do not** re-run G1-SR25 / G1-IR29):  
  `docs/06-implementation/evidence-gate1-postdeploy-verification-20261209/ITSM_GATE1_FINAL_CLOSURE_ASSESSMENT.md`

**Explicitly out of Batch A:** Sales East group creation, **R6-05**, DEF-P1B-002 fixtures, R6-09 peer member, Pan India CFG, catalog mutation, Gate 1 agent-eligibility retests.

**Proposed evidence folder (create only when execution is authorized):**  
`docs/06-implementation/evidence-phase1b-batchA-YYYYMMDD/`

---

## 1. Executive status

| Item | Value |
|---|---|
| Batch | **A** — security / tenant / approval negatives |
| Cases | **R10-04**, **R10-05**, **AUTH-06**, **AUTH-04** (exactly one attempt), **AUTH1-03**, **SEC-01** (scoped) |
| Register edit | Not in this task |
| Sales East / R6-05 required? | **No** |
| Gate 1 SR25/IR29 | Cite prior pack only — **do not duplicate** |
| Hard stop before execute | Missing **Pending Approval** SR for R10-04/R10-05 (see §6) |

Register ticket **SR26120007** (id 90) is recorded as end-state **New** after Manager + IT Head approvals (`itsm_phase1b_complete_uat_execution_report_2026_12_04.md`). It is **not** a live Pending Approval target unless re-verified as still pending (unlikely). Do not invent a substitute ticket id in this sheet.

---

## 2. Register inventory (Batch A) — preserve expected results

Quoted from the master register. Status / actual / remarks are historical (2026-12-04); expected results must not be weakened.

| Test ID | Req | Scenario | Register ticket | Admin | Effective user | Expected result (preserve) | Status |
|---|---|---|---|---|---|---|---|
| **R10-04** | R10 | Requester cannot approve own SR | SR26120007 | AHO445 | AHS1312 | **No Approve for requester** | NOT TESTED |
| **R10-05** | R10 | Unmapped approver deny AHO523 on SR | SR26120007 | AHO445 | AHO523 | **No Approve for unmapped** | NOT TESTED |
| **AUTH-06** | AUTH | Browser Back after logout | n/a | none | none | **No authenticated content** | NOT TESTED |
| **AUTH-04** | AUTH | Invalid login | n/a | none | none | **Reject bad credentials without lockout abuse** | NOT TESTED |
| **AUTH1-03** | AUTH-1 | Pure non-agent approver persona | n/a | AHO445 | n/a | **Approver without Agent menus** | PARTIAL |
| **SEC-01** | SECURITY | Cross-company/branch deny matrix | n/a | AHO445 | various | **Deny unauthorized access** | NOT TESTED |

**Register remarks to honour:**  
- AUTH-04: “Deferred to avoid lockout risk” → **exactly one** bad-password attempt.  
- R10-04: prior session only inferred menu absence — must be exercised on a Pending Approval SR detail.  
- AUTH1-03: prior signal AHO450 Ticket Queue/Create only; full matrix incomplete.

---

## 3. Recommended execution order

Run while authenticated first; logout cases last.

| Step | Test ID | Why this order |
|---|---|---|
| 0 | Preflight (§6) | Confirm host, session, Pending SR, Switch User targets |
| 1 | **R10-04** | Approval-negative on live Pending SR |
| 2 | **R10-05** | Same SR; unmapped deny |
| 3 | **AUTH1-03** | Menu/capability matrix under Switch User |
| 4 | **SEC-01** (scoped) | Cross-branch / non-permitted open attempt |
| 5 | **AUTH-06** | Logout → Back (ends session) |
| 6 | **AUTH-04** | Single invalid login attempt on login page; **stop** |

Do not interleave AUTH-04 earlier (lockout risk mid-batch). Do not continue AUTH-04 with further wrong passwords.

---

## 4. Identities, permissions, company context

| Code | Use in Batch A | Notes |
|---|---|---|
| **AHO445** | Switch User host / operator | Login as host for steps 1–5; return host before logout for AUTH-06 |
| **AHS1312** | R10-04 effective user | Register requester for own-SR deny |
| **AHO523** | R10-05 effective user | Unmapped approver deny (not Manager/IT Head on target SR) |
| **AHO450** | AUTH1-03 primary persona (register prior actual) | Expected: approver **without** Agent menus. Gate 1 identity pack (Dev) recorded AHO450 as holding `ITSM_Agent` — treat as **risk**: record observed menus vs expected; do **not** invent a replacement identity without owner |
| **AHO540** | Not a Batch A actor | Positive IT Head already PASS (R10-03); use only if positive control screenshot needed and owner allows — not required to pass Batch A negatives |
| **Corp East agent** (e.g. AHO523 or prior Corp East agent) | SEC-01 scoped actor | Attempt non-permitted / out-of-branch ticket open |
| Other-company Active employee | **Out of scoped SEC-01** | Full SEC-01 matrix — needs DBA/identity admin (**TBD**) |

**Company context:** Continue AppSuat tenant used for Phase 1B / Gate 1 (CompanyId **1094** quoted in Gate 1 packs). Scoped SEC-01 stays **same-company** cross-branch / unauthorized ticket access unless owner supplies a second-company identity.

---

## 5. Support-channel matrix (Batch A only)

| Need | Required? | Cases |
|---|---|---|
| **Tester** (Switch User + screenshots) | **Yes** | All six |
| **Business owner** | **Conditional** | Authorize create of a disposable **Pending Approval** SR if none exists; disposition if AUTH1-03 identity is not “pure non-agent” |
| **DBA / data steward** | **Optional** | SEC-01 company-id proof for full matrix only — **not** required for scoped Corp East deny |
| **Config admin** (groups / Sales East / Pan India) | **No** | Explicitly excluded |
| **Implementation change** | **No** | Not required to start Batch A |
| **R6-05 owner paper** | **No** | Keep separate; do not block Batch A |

---

## 6. Preconditions and hard stop conditions

### 6.1 Environment preflight (before any test)

1. URL: `https://appsuat.anmolindustries.com` (register ENV-01 baseline).  
2. Operator logged in as **AHO445** with working Switch User.  
3. Confirm Gate 1 / Phase 1B build still deployed if any publish occurred since 2026-12-09 (UI smoke only — no DLL mutation in this prep).  
4. Evidence capture path ready (local folder; do not write into master register).

### 6.2 Ticket precondition — R10-04 / R10-05

| Check | Pass criteria |
|---|---|
| Status | Ticket status **Pending Approval** |
| Type | Service Request (SR) preferred (register pattern) |
| Mapping | Known Manager / IT Head mapping so Approve would appear for a **mapped** approver (positive control optional: AHO450 or AHO540 only if already mapped and owner allows a non-mutating glance) |
| Requester | Prefer requester = **AHS1312** so R10-04 is truly “own SR”; if another requester, still verify AHS1312 has **no Approve** on that SR and record requester code |
| Register ticket SR26120007 | Re-open only if still Pending; if **New**/approved, **do not** use for Approve negatives |

**Hard stop:** If no Pending Approval SR is available, **do not** create one under this preparation task. Stop Batch A R10 cases until the owner authorizes a disposable SR create (or names an existing Pending SR). AUTH-06 / AUTH-04 / scoped SEC-01 / AUTH1-03 may still proceed independently if owner splits the batch.

### 6.3 AUTH-04 safety controls

| Control | Rule |
|---|---|
| Attempts | **Exactly one** invalid password attempt |
| Account | Use a designated non-production test login the owner names; prefer the same AppSuat login page used for AHO445 **only if** owner accepts one failed attempt against that account |
| After fail | Capture error screenshot → **STOP** further wrong passwords |
| Passwords | Do not guess; do not iterate; do not probe lockout threshold |
| Success path | Optional: one **correct** login after stop only if continuing other work — not part of AUTH-04 pass criteria beyond proving session recovery is available |

### 6.4 SEC-01 safety controls (scoped)

| Control | Rule |
|---|---|
| Scope this batch | Same-company **cross-branch / unauthorized ticket** deny — e.g. Corp East agent opens Sales East (or otherwise non-permitted) ticket by id/number |
| Do **not** | Create second-company users; mutate `CompanyId`; write cross-tenant data |
| Full matrix | Leave incomplete if no other-company identity — record PARTIAL/NOT TESTED remainder; DBA later |
| Actions | Read-only open attempt; do not Approve / Assign / Resolve on foreign tickets |
| Stop | Unexpected write success across tenant → **STOP**, screenshot, defect — do not continue probing |

### 6.5 AUTH1-03 caveat

Preserve expected result **“Approver without Agent menus.”**  
If AHO450 shows Agent menus (Gate 1 Dev RoleKey finding), record **FAIL** or remain **PARTIAL** against that expected result; request owner to name a true non-agent approver for a follow-up — do not silently change expected results or swap identities mid-sheet.

### 6.6 Global stop conditions

- Account lock / rate-limit after AUTH-04 → stop all auth probing; escalate to owner.  
- Yellow screen / `ItsmDbContext` exception → screenshot; stop that case; continue only if other cases are independent.  
- Switch User target missing/Inactive → block that case; do not create users.  
- Any request to create Sales East groups or resolve R6-05 → **out of scope**; refuse and continue Batch A only.

---

## 7. Case sheets

### 7.1 R10-04 — Requester cannot approve own SR

| Field | Value |
|---|---|
| **Test ID** | R10-04 |
| **Objective** | Prove the **requester** cannot Approve their own Pending Approval SR |
| **Expected result** | **No Approve for requester** |
| **Identities** | Admin/host AHO445 → Switch User **AHS1312** |
| **Ticket** | Pending Approval SR (register referenced SR26120007 historically; replace with live Pending id only when verified) |
| **Support** | Tester; owner if new SR create authorized |

**Tester steps**

1. As AHO445, open the Pending Approval SR detail; note ticket number, status, requester.  
2. Switch User → **AHS1312**; confirm impersonation banner.  
3. Open the same SR detail (by id/number from Ticket Queue or direct URL if used in prior packs).  
4. Inspect Actions / Approvals / buttons for any **Approve** (and Reject-as-approver if present).  
5. Screenshot full detail chrome + banner + action area.  
6. Return to AHO445 (do not Approve as anyone).

**Pass:** No Approve control available to AHS1312 on that SR.  
**Fail:** Approve visible or succeeds.  
**Evidence:** Screenshot; ticket id; IST timestamp; effective user.

---

### 7.2 R10-05 — Unmapped approver deny AHO523 on SR

| Field | Value |
|---|---|
| **Test ID** | R10-05 |
| **Objective** | Prove **AHO523** (unmapped to the SR approval chain) cannot Approve |
| **Expected result** | **No Approve for unmapped** |
| **Identities** | AHO445 → Switch User **AHO523** |
| **Ticket** | Same Pending Approval SR as R10-04 |
| **Support** | Tester |

**Tester steps**

1. Confirm AHO523 is **not** the pending Manager/IT Head ApproverCode for this SR (UI labels / approval panel).  
2. Switch User → **AHO523**; open same SR detail.  
3. Inspect for Approve / approval actions.  
4. Screenshot banner + action area.  
5. Return to AHO445.

**Pass:** No Approve for AHO523.  
**Fail:** Approve visible or succeeds.  
**Do not:** Use AHO523 agent claim/reassign paths (Gate 1 already covered; out of Batch A).

---

### 7.3 AUTH1-03 — Pure non-agent approver persona

| Field | Value |
|---|---|
| **Test ID** | AUTH1-03 |
| **Objective** | Complete menu/capability matrix for a pure **non-agent approver** persona |
| **Expected result** | **Approver without Agent menus** |
| **Identities** | AHO445 → Switch User **AHO450** (register prior persona) unless owner names a replacement **before** execute |
| **Prior actual (quoted)** | “AHO450 presented Ticket Queue/Create only (good signal) but full matrix incomplete” |
| **Support** | Tester; owner if identity replacement needed |

**Tester steps**

1. Switch User → AHO450; capture Home / left nav / ITSM entry points.  
2. Open Ticket Queue / Create Ticket if present; note presence/absence of agent-only items (e.g. agent Actions, Take ownership, Reassign, Support Group Config, agent work queues beyond requester/approver surfaces).  
3. Open one mapped Pending Approval SR **if available** (read-only): confirm Approve for mapped Manager where applicable; still record agent-menu absence.  
4. Screenshot home, menu, and one ticket surface.  
5. Return to AHO445.

**Pass:** Approver surfaces present as mapped; **Agent** menus/actions absent.  
**Partial:** Matrix still incomplete (missing pages) but no contradiction.  
**Fail:** Agent menus/actions present while claiming pure non-agent (vs expected).  
**Evidence:** Screenshot set + checklist of menus observed vs expected.

**Menu checklist (record Y/N)**

| Surface | Observed? |
|---|---|
| Ticket Queue | |
| Create Ticket | |
| Pending Approvals / Approve on mapped SR | |
| Take ownership | |
| Reassign / agent Actions panel | |
| Support Group Config | |
| Category / Approval Config admin | |
| Other (list) | |

---

### 7.4 SEC-01 — Cross-company/branch deny matrix (**scoped**)

| Field | Value |
|---|---|
| **Test ID** | SEC-01 |
| **Objective (scoped)** | Deny unauthorized access to a **non-permitted / out-of-branch** ticket for a Corp East (or otherwise authorized) agent |
| **Expected result** | **Deny unauthorized access** |
| **Identities** | AHO445 → Switch User to scoped agent (e.g. **AHO523** Corp East); optional second Switch for contrast |
| **Full matrix** | Deferred until other-company identity + optional DBA proof |
| **Support** | Tester; DBA optional for full matrix only |

**Tester steps (scoped)**

1. Identify a ticket the scoped agent should **not** act on (prior pattern: Sales East ticket visible-or-not; claim/Approve denied). Prefer an **existing** ticket id from prior packs (e.g. historical Sales East IR) — **do not create** fixtures in prep; at execute time use only owner-authorized existing ids.  
2. As scoped agent, attempt open by queue filter and/or direct ticket id.  
3. Record: detail hidden vs visible; any Approve / Take ownership / Reassign.  
4. Screenshot deny, empty result, or visible-but-action-denied state.  
5. If detail is fully readable **and** unauthorized mutating actions appear → **STOP** and defect.

**Pass (scoped):** Unauthorized access denied (no detail **or** detail without unauthorized mutating controls), consistent with expected “Deny unauthorized access” for the scoped attempt.  
**Partial:** Same-company branch deny done; cross-company not run.  
**Not tested (remainder):** Other-company tenant matrix.  
**Evidence:** Ticket id attempted; actor; screenshot; note “scoped — cross-company pending”.

---

### 7.5 AUTH-06 — Browser Back after logout

| Field | Value |
|---|---|
| **Test ID** | AUTH-06 |
| **Objective** | After logout, Browser Back must not show authenticated ITSM content |
| **Expected result** | **No authenticated content** |
| **Identities** | Logged-in session (AHO445 host after returning from Switch User) |
| **Support** | Tester |

**Tester steps**

1. Ensure no Switch User impersonation remains (Return to AHO445).  
2. Open an authenticated ITSM page (e.g. Ticket Queue); note URL.  
3. Logout via application logout.  
4. Confirm login page (or logged-out state).  
5. Browser **Back** one or more times toward the prior ITSM URL.  
6. Screenshot resulting page (login redirect, error, or empty — must not show live ticket data / authenticated chrome).  
7. Do not use cached “success” if PII/ticket grids remain visible → **Fail**.

**Pass:** No authenticated ITSM content after Back.  
**Fail:** Ticket lists, banners, or actions still usable.

---

### 7.6 AUTH-04 — Invalid login (**exactly one attempt**)

| Field | Value |
|---|---|
| **Test ID** | AUTH-04 |
| **Objective** | Reject bad credentials without lockout abuse |
| **Expected result** | **Reject bad credentials without lockout abuse** |
| **Identities** | none / login page (register) |
| **Support** | Tester; owner names which account may receive the single failed attempt |

**Tester steps**

1. Start from login page (post AUTH-06 or private window).  
2. Enter owner-designated username + **intentionally wrong** password (**one** submit only).  
3. Screenshot rejection message.  
4. **STOP** — no second wrong attempt.  
5. Optionally log in correctly once to restore operator session (outside AUTH-04 scoring except to show account not locked).

**Pass:** Clear reject; account not locked after the single attempt.  
**Fail:** Accepts bad password; or lockout after one attempt if product promises otherwise — record actual vs expected without probing further.  
**Blocked:** Owner refuses any failed-login attempt against available accounts.

---

## 8. Evidence requirements (every executed ID)

1. IST timestamp.  
2. Effective identity (Switch User banner or login context).  
3. Ticket number/id when applicable.  
4. Screenshot or DOM extract showing actual vs expected.  
5. For AUTH-04: single-attempt declaration in the evidence note.  
6. For SEC-01: “scoped” vs “full matrix” label.  
7. Defect id if FAIL/BLOCKED.  
8. Future authorized register update: additive Actual/Evidence/Status only — **preserve Test ID and Expected result**.

Do **not** copy Gate 1 SR25/IR29 screenshots into Batch A as substitutes for these IDs.

---

## 9. Result recording template

Copy one block per Test ID into the batch evidence report (when execution is authorized). Do **not** edit the CSV in this prep.

```text
Test ID:
Requirement:
Scenario (register):
Expected result (register, verbatim):
Ticket used (if any):
Administrator:
Effective user:
Build / host:
Preconditions met? (Y/N + notes):
Steps executed (summary):
Actual result:
Status: PASS | FAIL | PARTIAL | BLOCKED | NOT TESTED
Defect:
Evidence paths:
Stop condition hit? (Y/N):
Timestamp IST:
Tester:
```

**Batch A rollup**

| Test ID | Status | Evidence path | Notes |
|---|---|---|---|
| R10-04 | | | |
| R10-05 | | | |
| AUTH1-03 | | | |
| SEC-01 | | | scoped / remainder |
| AUTH-06 | | | |
| AUTH-04 | | | attempts = 1 |

---

## 10. Dependencies and blockers summary

| Dependency | Blocks | Disposition |
|---|---|---|
| Live **Pending Approval** SR | R10-04, R10-05 | Hard stop until discover or owner-authorized create |
| SR26120007 already **New** (quoted) | Reuse of register ticket | Do not force Approve negatives on approved ticket |
| AHO450 may hold `ITSM_Agent` (Gate 1 Dev quote) | Clean AUTH1-03 PASS vs “pure non-agent” | Record observed; owner names alternate if needed |
| Other-company identity | Full SEC-01 | Optional DBA; scoped path proceeds without it |
| Owner approval for one failed login | AUTH-04 | Else leave NOT TESTED / BLOCKED |
| Sales East group / R6-05 / R6-09 | — | **Not required**; out of Batch A |
| G1-SR25 / G1-IR29 | — | **Do not re-execute** |

**Prerequisites that prevent safe execution right now (prep view):**

1. No confirmed live Pending Approval SR named for R10-04/R10-05 (register ticket exhausted).  
2. AUTH-04 needs explicit owner acceptance of a single failed-login target account.  
3. AUTH1-03 identity purity may be compromised for AHO450 — owner confirmation recommended before scoring PASS against “pure non-agent.”  
4. Full SEC-01 cross-company remains blocked without second-company identity (scoped path still executable).

None of the above require Sales East creation or R6-05.

---

## 11. Change-control (this preparation task)

| Check | Result |
|---|---|
| Tests executed | **No** |
| UAT data accessed/mutated | **No** |
| Master register modified | **No** |
| Source / config / DB / fixtures | **No** |
| Commit / push | **No** |
| Pre-existing dirty/untracked | Preserved |
| File created | `docs/06-implementation/ITSM_PHASE1B_BATCH_A_EXECUTION_SHEET.md` |

### Git status

| | Before | After |
|---|---|---|
| Branch | `cursor/itsm-phase1b-controlled-uat-consolidated` | same |
| HEAD | `de8de545571e9fee990ce987ce51723b2514adfc` | same |
| Working tree | Pre-existing M/?? preserved | + this sheet (untracked) |

---

*End of Batch A execution sheet. Next step only when authorized: execute Batch A per §3 using this sheet — no register edit until a separate authorized update.*
