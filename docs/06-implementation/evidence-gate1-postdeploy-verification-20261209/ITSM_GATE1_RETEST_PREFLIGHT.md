# ITSM Gate 1 — G1-SR25 / G1-IR29 Retest Preflight

**Report date:** 2026-12-09  
**Execution window (IST):** ~00:52–01:02  
**Environment:** AppSuat UAT — `https://appsuat.anmolindustries.com`  
**Mode:** READ-ONLY preflight. No ticket transitions, assignments, role changes, register edits, DB writes, source/config changes, commits, or pushes.  
**Phase 1B acceptance / UAT complete:** Not declared.

Classification legend used below: **VERIFIED** | **NOT VERIFIED** | **BLOCKED** | **NOT APPLICABLE**.

---

## 1. Repository and baseline

| Item | Value | Classification |
|---|---|---|
| Branch | `cursor/itsm-phase1b-controlled-uat-consolidated` | **VERIFIED** (`git rev-parse`) |
| HEAD | `de8de545571e9fee990ce987ce51723b2514adfc` | **VERIFIED** |
| Approved Gate 1 commit | `6d764b7c6bfa0bd9f9a9c58c9be295080cc2601f` | **VERIFIED** ancestor of HEAD (`merge-base --is-ancestor` exit 0) |
| Post-deploy smoke evidence | `docs/06-implementation/evidence-gate1-postdeploy-verification-20261209/ITSM_GATE1_POST_DEPLOYMENT_VERIFICATION.md` | **VERIFIED** (file present; smoke already completed) |
| AppSuat DLL identity | Operator-recorded PASS in smoke report | **NOT VERIFIED** by this preflight (not re-hashed) |
| Pre-existing dirty/untracked work | Present and preserved | **VERIFIED** (`git status --short`) |

Local Git ancestry is not independent proof that IIS is running the Gate 1 binary; binary proof remains the smoke report’s deployment-operator evidence.

---

## 2. SR26120025 — current-state assessment

**URL inspected:** `https://appsuat.anmolindustries.com/ITSM/UI/TicketDetail.aspx?id=133`  
**Operator session:** AHO445 (Kaushik Kumar Majhi); Switch User used for AHO456 and AHO523 (read-only navigation only).

| Check | Observed | Classification |
|---|---|---|
| Ticket number / id | SR26120025 / `id=133` | **VERIFIED** |
| Status | **In Progress** | **VERIFIED** |
| Priority | P1 - Critical | **VERIFIED** |
| Assignee (UI name) | **Nabarun Basu** | **VERIFIED** |
| Assignee (employee code) | **AHO456** (Switch User search: `AHO456 Nabarun Basu`, Status Active) | **VERIFIED** |
| Support group on detail | No “Support Group” meta label/value on Ticket Detail | **VERIFIED** (UI absence); DB `SupportGroupId` **NOT VERIFIED** |
| Company / tenant ownership | Tenant banner **Anmol Industries Ltd**; Branch **Corporate East** | **VERIFIED** (UI); numeric `CompanyId` **NOT VERIFIED** |
| Category | Punch > Data In/Out > In | **VERIFIED** |
| Live category mapping | Active item mapping **Punch / Data In/Out / In → Anindita Dam (AHO489)** on Category Config | **VERIFIED** |
| Requester (UI name) | Jiten Das | **VERIFIED** |
| Requester code | Ambiguous: Switch User returns **AHO343** and **AHS1009** both Active “Jiten Das” | **NOT VERIFIED** (exact code) |
| Current assignee Active + Corp East | AHO456 Active; Zone/Sub-Zone East, Corporate East on home | **VERIFIED** |
| Audit history (UI) | Created → Manager approve → IT Head approve / StatusChange to In Progress → Reassignment **AHO489 → AHO456** by Anindita Dam (08-Dec-2026 14:47, Detail “Concerned Person”) | **VERIFIED** |
| Audit return / unassign event | No later reassignment or unassign row after AHO489→AHO456 | **VERIFIED** (absence of such row in UI audit) |
| Prior narrative “returned to Group Lead” | Not represented in current audit; current assignee remains AHO456 | **NOT VERIFIED** as historical fact; current state contradicts “unassigned to Group Lead” |

### Suitability for controlled G1-SR25 retesting

| Question | Result | Classification |
|---|---|---|
| Ticket still open / actionable? | Yes — **In Progress**, not Resolved/Closed/Cancelled | **VERIFIED** |
| Agent-path / group-less shape? | Assignee set; no Support Group label on detail; category still maps to AHO489 | **VERIFIED** (UI) |
| Suitable as-is for full G1-SR25-01…07 without first mutation? | **No — conditional only** | **BLOCKED** pending role inventory + authorized baseline reassignment |
| Why conditional | Current assignee is **AHO456**, the same code previously used as the ineligible reassignment target. G1-SR25-01 expects an **eligible** ITSM Agent assignment first. That requires a state-changing reassignment (or owner-approved alternate ticket) after RoleKey confirmation. | — |
| Interference risks | (1) Historical AHO489→AHO456 row will remain in audit and must not be misread as Gate 1 retest evidence. (2) AHO456 currently **can** open My Queue and Ticket Detail with Actions (observed under Switch User) — differs from the 08-Dec “could not view” observation. (3) Closure TAT already **At risk**. (4) Without RoleKey proof, AHO456 cannot be labelled eligible or ineligible. | **VERIFIED** observations; eligibility inference **BLOCKED** |

**Preflight verdict for SR26120025:** **conditionally suitable** for controlled retesting after (a) AppSuat RoleKey inventory unlocks Decision A identities and (b) explicit authorization to re-baseline assignee to a verified eligible `ITSM_Agent` before negative reassignment steps. Do not treat current AHO456 assignment as a Gate 1 PASS baseline.

---

## 3. Proposed test identity eligibility matrix

AppSuat **RoleKey `ITSM_Agent` inventory could not be inspected**.  
`user-AnmolDristi-UAT-Reader` / LIVE Reader MCP connect to `MUMANMOAPP01\\SQLEXPRESS` (`AnmolDristiDev` / `AnmolDristi`), which is **not** accepted as AppSuat evidence. Access Controls menu entry is `href="#"` and does not expose ITSM RoleKey inventory in this session. Therefore every Decision A eligibility cell is **BLOCKED** unless marked otherwise.

| Proposed role | Candidate | Employee code | Active | Same company / Corp East (UI) | `ITSM_Agent` | Group Lead authority | Overall |
|---|---|---|---|---|---|---|---|
| Operator / Switch host | Kaushik Kumar Majhi | AHO445 | Active (session) | East, Corporate East | **BLOCKED** | **NOT APPLICABLE** | Host usable for Switch User (**VERIFIED** session) |
| Mapped Punch agent (historical / picker) | Anindita Dam | AHO489 | Active | **NOT VERIFIED** (home not opened this pass) | **BLOCKED** | **NOT APPLICABLE** | Candidate for eligible agent **after** RoleKey proof |
| Current SR assignee / historical negative target | Nabarun Basu | AHO456 | Active | East, Corporate East | **BLOCKED** | **NOT APPLICABLE** | Cannot classify eligible vs ineligible |
| Group Lead (Local UAT Gap R6 Group) | Dinabandhu Adhikary | AHO523 | Active | **NOT VERIFIED** this pass (prior packs Corp East) | **BLOCKED** | **VERIFIED** TL of Active **Local UAT Gap R6 Group** (Support Group Config members table) | Group Lead identity available; Gate 1 RoleKey still **BLOCKED** |
| Alternate Group Lead (IT-HOD) | Subrat Kumar Patra | AHO540 | Active | **NOT VERIFIED** | **BLOCKED** | **VERIFIED** TL of Active **IT-HOD Group** (company default) | Available if owner selects IT-HOD as Lead fixture |
| Proposed ineligible (prior non-agent persona) | Ram Kumar Sinha | AHO450 | Active | **NOT VERIFIED** this pass | **BLOCKED** | **NOT APPLICABLE** | Candidate only after RoleKey proves **absence** of `ITSM_Agent` |
| IR mapped agent | Ajay Kumar | AHS1767 | Active | **NOT VERIFIED** this pass | **BLOCKED** | **NOT APPLICABLE** | Mapping target **VERIFIED**; RoleKey **BLOCKED** |
| SR requester | Jiten Das | AHO343 **or** AHS1009 | Both Active | **NOT VERIFIED** which owns ticket | **NOT APPLICABLE** | **NOT APPLICABLE** | Exact requester code **NOT VERIFIED** |
| IR requester | Ramesh Chandra Nayak | AHO364 | Active | **NOT VERIFIED** | **NOT APPLICABLE** | **NOT APPLICABLE** | Identity Active **VERIFIED** |

### Additional Switch User / UI notes (not RoleKey proof)

| Observation | Classification |
|---|---|
| AHO456 My Queue shows **1 ticket** = SR26120025; Ticket Detail opens; Actions include Status / Reassign / Override | **VERIFIED** |
| AHO456 Reassign picker currently lists: AHO489, AHO539, D002, AHO523, AHO456, AHS1312, AHO466, AHO450, B0704, AHO540, AHO085 | **VERIFIED** (UI list only; not eligibility proof) |
| AHO523 (Group Lead) can open SR26120025 by id; **no Actions panel** / no Take ownership observed on this group-less ticket | **VERIFIED** |
| Presence of All Open tab for AHO456 | **VERIFIED**; does **not** prove `ITSM.Queue.View` RoleKey |

**Identity matrix verdict:** Required personas are **partially available** (Active codes + one Group Lead TL confirmed). **All Decision A eligibility verdicts remain BLOCKED** until AppSuat RoleKey inventory is authorized and inspected.

---

## 4. G1-SR25 — detailed execution plan (DO NOT EXECUTE in this preflight)

Authoritative expected results follow Gate 1 Decision A / B and the owner test brief. Do **not** weaken expected results to match current implementation.

**Baseline prerequisite before step 01:** After RoleKey unlock, obtain explicit authorization to reassign SR26120025 from current AHO456 to a **verified eligible** Active same-company `ITSM_Agent` (proposed candidates pending RoleKey: AHO489 / AHO523 / other inventory-confirmed agent). Record that reassignment as setup evidence, distinct from G1-SR25-01…07 results if the owner so requires.

| Test ID | Actor | Initial state | Action | Expected state | Expected authorization | Required evidence |
|---|---|---|---|---|---|---|
| G1-SR25-01 | Operator or authorized assigner → Eligible `ITSM_Agent` | Ticket In Progress; assignee must be / become verified eligible Agent; Support Group empty/group-less | Perform or confirm agent-path assignment to eligible Agent | Assignee = eligible Agent; status remains valid open (In Progress unless process requires otherwise); group-less preserved | Assignment **succeeds** only because Active + same company + `ITSM_Agent` | Screenshot Ticket Detail assignee + Switch User identity of eligible Agent; RoleKey evidence; audit Reassignment/Created as applicable |
| G1-SR25-02 | Eligible assigned Agent (or authorized reassign actor) | Assignee = eligible Agent from 01 | Attempt reassignment to **ineligible** Active same-company employee **without** `ITSM_Agent` (Admin-only insufficient) | Assignment rejected; toast/alert or picker exclusion per implementation | Rejection **required**; `ITSMAdmin` alone must not qualify | Screenshot of rejection message **or** non-selectable picker state; identity RoleKey absence evidence |
| G1-SR25-03 | Same actor / Operator | Immediately after 02 | Inspect assignee | Original eligible assignee **unchanged** | No unauthorized assignee change | Screenshot Ticket Detail assignee; compare to 01 |
| G1-SR25-04 | Eligible assigned Agent via Switch User | Assignee = that Agent | Open Ticket List → **My Queue** | Own ticket **visible** in My Queue | Decision B: visibility without requiring general `ITSM.Queue.View` | Screenshot My Queue row for SR26120025 + impersonation banner |
| G1-SR25-05 | Eligible assigned Agent | From My Queue | Open Ticket Detail | Detail accessible; agent actions available per open status | Authorized for own assignment | Screenshot detail header + Actions |
| G1-SR25-06 | Group Lead of an Active Corp East group (proposed AHO523 Local UAT Gap R6 TL) | Ticket remains group-less agent-path | Open ticket by id; inspect claim / group actions | Per Phase E + Gate 1: **no group claim / group-assign** on group-less agent-routed ticket; detail may still be visible under existing queue rules | Lead must **not** gain agent-path assign authority merely by TL role | Screenshot detail as Lead showing absence of Take ownership / group assign; banner |
| G1-SR25-07 | Operator | After 01–06 | Inspect Audit Trail | All **successful** transitions represented; rejection outcomes represented **according to implementation** | N/A | Full audit screenshot/DOM extract |

### Audit limitation (separate from expected result)

If the application does **not** write an audit row for a rejected reassignment attempt, record that as an **implementation limitation** under G1-SR25-07 remarks. Do **not** invent an audit entry. Preflight observed that successful reassignment rows appear (AHO489→AHO456); rejected-attempt audit behaviour is **NOT VERIFIED**.

---

## 5. IR26120029 — current-state assessment

**URL inspected:** `https://appsuat.anmolindustries.com/ITSM/UI/TicketDetail.aspx?id=136`

| Check | Observed | Classification |
|---|---|---|
| Ticket / id | IR26120029 / `id=136` | **VERIFIED** |
| Status | **Resolved** | **VERIFIED** |
| Assignee (UI) | Ajay Kumar | **VERIFIED** |
| Assignee code (via live mapping + prior Phase E UI pattern) | **AHS1767** (Category Config Active mapping; Switch User shows AHS1767 Ajay Kumar Active) | **VERIFIED** mapping + Active code; ticket DB AssigneeCode **NOT VERIFIED** separately |
| Category | Storage > NAS > New Shared Storage | **VERIFIED** |
| Live mapping | Active item mapping → **Ajay Kumar (AHS1767)** | **VERIFIED** |
| Support group on detail | No Support Group meta label | **VERIFIED** (UI absence) |
| Branch / tenant | Corporate East / Anmol Industries Ltd | **VERIFIED** |
| Requester | Ramesh Chandra Nayak → Switch User **AHO364** Active | **VERIFIED** (name→code via Switch User) |
| Audit | Created (New) → Ajay Kumar StatusChange New→In Progress → Resolved (same minute 08-Dec-2026 18:27) | **VERIFIED** |

### Suitability

| Question | Result |
|---|---|
| Suitable for original Gate 1 visibility + assignment retest without mutation? | **No** — **Resolved** terminal-ish state blocks clean agent-path assign / negative reassign / open My Queue workflow without reopen or replacement |
| Reopen / reassign / status change in this preflight? | **Not performed** (prohibited) |
| Synthetic fixture required? | **Yes** — see §6 |

**Classification:** Existing ticket state **VERIFIED**; full G1-IR29 retest on this ticket **BLOCKED** without owner-approved synthetic (or separately authorized reopen, which this pack does not request).

---

## 6. G1-IR29 — fixture recommendation

Do **not** create the fixture until authorized.

### Minimum synthetic UAT fixture characteristics

| Characteristic | Requirement |
|---|---|
| Environment | AppSuat UAT only |
| Company | Same company as AppSuat ITSM tenant used for Gate 1 (Anmol Industries Ltd / matching `CompanyId`) |
| Type | IR — Incident Request |
| Taxonomy | Prefer existing Active mapping **Storage > NAS > New Shared Storage → AHS1767**, only after RoleKey proves AHS1767 is Active same-company `ITSM_Agent`; otherwise choose another Active mapped path with verified eligible agent |
| Routing | Agent-path (mapped individual), group-less |
| Positive assignee | Active eligible `ITSM_Agent` (RoleKey verified on AppSuat) |
| Negative target | Active same-company employee **without** `ITSM_Agent` |
| Business impact | Synthetic title/description clearly marked UAT; no production; avoid closing/altering IR26120029 |
| Evidence | New ticket number recorded in remarks; mapping screenshot; RoleKey evidence |

### Authorization / setup required before creation

1. Owner/admin authorization to **create** one synthetic IR on AppSuat.  
2. AppSuat **RoleKey inventory** confirming eligible + ineligible identities.  
3. Confirmation live Category Config mapping still Active for chosen taxonomy (Storage/NAS/New Shared Storage currently Active → AHS1767 — **VERIFIED** this preflight).  
4. Named Switch User host (AHO445) and requester identity (AHO364 or other authorized requester).  
5. Explicit statement that IR26120029 remains untouched.

Optional read-only residual check on IR26120029 (My Queue visibility of Resolved for AHS1767) may be run later if owner wants Decision B coverage on resolved tickets; it does **not** replace the synthetic for assignment rejection testing.

---

## 7. Existing UAT register mapping

**File inspected (read-only):** `docs/06-implementation/itsm_phase1b_complete_uat_test_register_2026_12_04.csv`  
**Row count:** 82 data rows.

| Check | Result | Classification |
|---|---|---|
| Dedicated `G1-SR25` row | **Absent** | **VERIFIED** |
| Dedicated `G1-IR29` row | **Absent** | **VERIFIED** |
| Rows naming tickets SR26120025 / IR26120029 | **Absent** | **VERIFIED** |

### Related existing cases (do not re-PASS from this preflight; do not edit statuses)

| Test ID | Prior status | Gate 1 relevance |
|---|---|---|
| R4-01 | PASS | My Queue / tabs theme |
| R5-04 | PASS (UI only; reassignment not fire-tested) | Reassign control presence — fire-test belongs to G1-SR25 |
| R6-05 | BLOCKED | Separate owner Decision A (Admin/Manager group) — **not** Gate 1 agent eligibility Decision A |
| R6-09 | BLOCKED | Group peer reassign fixture — unchanged by Gate 1 |
| R6-10 | PASS | Group isolation semantics — unchanged |
| AUTH1-03 | PARTIAL | Non-agent persona signal (AHO450) — candidate ineligible only after RoleKey proof |
| SU-02 | PASS | Switch User AHO523 Active |

### Register accommodation

The master register **can** accommodate retest results **without duplicate parallel PASS rows** by adding **new additive Test IDs** `G1-SR25` / `G1-IR29` (and step rows if needed) in a future authorized edit, keeping related R4/R5/R6 rows intact.  

**This preflight did not edit the register** and does not change PASS / FAIL / PARTIAL / BLOCKED / NOT TESTED.

Evidence fields to complete when execution is authorized (same columns as master): Actual result, Evidence, Status, Defect, Remarks, Timestamp IST, Effective user, Build SHA.

---

## 8. Missing access, identity, and fixture prerequisites

| ID | Prerequisite | Status |
|---|---|---|
| P-01 | AppSuat-authorized **RoleKey `ITSM_Agent` / `ITSMAdmin` inventory** for AHO456, AHO489, AHO523, AHO450, AHS1767, AHO540, AHO445 | **BLOCKED** |
| P-02 | Confirmed **ineligible** Active same-company employee (no `ITSM_Agent`) for negative assign | **BLOCKED** (depends on P-01) |
| P-03 | Confirmed **eligible** Active same-company `ITSM_Agent` for positive assign / My Queue | **BLOCKED** (depends on P-01) |
| P-04 | Explicit authorization to **re-baseline SR26120025 assignee** before G1-SR25-01…07 | **BLOCKED** (not granted in this task) |
| P-05 | Explicit authorization to **create synthetic IR** for G1-IR29 | **BLOCKED** (not granted) |
| P-06 | AppSuat DB read path (if RoleKey UI unavailable) targeting the **AppSuat** database — not SQLEXPRESS Dev readers | **BLOCKED** |
| P-07 | Optional: exact requester code for Jiten Das on SR26120025 | **NOT VERIFIED** |
| P-08 | Optional: PNG evidence pack discipline (smoke already noted late-session PNG limits) | **NOT VERIFIED** as required for preflight |

---

## 9. Evidence capture checklist (for authorized execution)

Capture for each executed Test ID:

1. Environment URL + date/time IST  
2. Build / DLL reference (quote operator smoke SHA; do not fabricate)  
3. Switch User chain (host → effective user) with banner screenshot  
4. Ticket number + numeric id  
5. Before/after assignee and status  
6. RoleKey evidence source (AppSuat DB or approved admin screen) for eligible and ineligible actors  
7. My Queue screenshot for Decision B steps  
8. Rejection UI for negative assignment  
9. Group Lead detail showing allowed/denied actions  
10. Full Audit Trail after successful transitions  
11. Explicit note if rejected attempts produce **no** audit row (limitation)  
12. Register fields Actual / Evidence / Status / Remarks / Timestamp — only when owner authorizes register update  

---

## 10. Explicit authorization required before state-changing tests

Do **not** proceed with mutations until the owner/admin authorizes, in writing or ticket, at least:

1. **Environment:** AppSuat UAT only.  
2. **SR26120025:** Permission to reassign / attempt rejected reassignment / leave ticket In Progress (or approved end state).  
3. **IR path:** Permission to create **one** synthetic IR (preferred) — **or** a separately scoped reopen of IR26120029 (not requested by this preflight).  
4. **Identities:** Named eligible Agent, ineligible employee, Group Lead, requester after RoleKey unlock.  
5. **Register:** Whether to append additive `G1-SR25` / `G1-IR29` rows (no silent overwrite of existing PASS/BLOCKED).  
6. **Non-goals:** No production changes; no role grants/revokes unless separately authorized; no master expected-result rewrites.

---

## 11. Preflight summary verdicts

| Item | Verdict |
|---|---|
| SR26120025 suitable for controlled retesting? | **Conditionally yes** after RoleKey unlock + authorized assignee re-baseline; **not** ready for PASS claims as currently assigned to AHO456 |
| All required identities verified for Decision A? | **No** — RoleKey inventory **BLOCKED** |
| Group Lead identity available? | **Yes** — AHO523 TL of Local UAT Gap R6 Group (**VERIFIED**); RoleKey still **BLOCKED** |
| Ineligible employee verified? | **No** — **BLOCKED** |
| IR26120029 requires synthetic fixture? | **Yes** |
| Exact blockers | P-01…P-06 in §8 |
| Recommended next action | (1) Authorize AppSuat RoleKey inventory read. (2) Lock eligible/ineligible/Lead identities. (3) Authorize SR26120025 re-baseline + G1-SR25 execution. (4) Authorize synthetic IR for G1-IR29. (5) Append additive register rows when recording results. |

---

## 12. Change-control confirmation

| Check | Result |
|---|---|
| Ticket transitions / assign / reject / status changes | **None** |
| Synthetic ticket created | **None** |
| Roles / groups / memberships changed | **None** |
| Database writes / migrations | **None** |
| Application source / config modified by this task | **None** |
| UAT master register modified | **None** |
| Commit / push / merge | **None** |
| Files created by this task | `docs/06-implementation/evidence-gate1-postdeploy-verification-20261209/ITSM_GATE1_RETEST_PREFLIGHT.md` |
| Pre-existing dirty/untracked work | **Preserved** |

Switch User impersonation (AHO456, AHO523) and return to AHO445 were used for read-only inspection only.

---

*End of preflight. This document does not declare Phase 1B accepted or UAT complete.*
