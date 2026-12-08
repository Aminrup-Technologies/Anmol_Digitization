# ITSM Phase 1B — UAT Blocker Assessment (Appsuat)

**Assessment date:** 08-Dec-2026  
**Mode:** Read-only (no DB writes, no config/code/ticket/Git mutations)  
**Primary evidence:**  
- `UAT-REPORT-pending-retest-20261208.md`  
- `uat-results-20261208.csv`  
**Supporting quoted records:** `itsm_phase1b_complete_uat_*_2026_12_04.*`, `itsm_phase1b_uat_acceptance_summary_2026_12_03.md`, `evidence-appsuat-2026-12-04/appsuat-r6-pan-india-infra-group-configuration.md`, phase-e OD prep snapshots (Group 2 state)  

**Reported session tally (08-Dec pending retest):** 10 PASS · 1 PARTIAL (R7-05) · ~21 BLOCKED/DEFERRED · 0 FAIL  

---

## 0. Switch User qualification and synthetic mutations (08-Dec)

### Switch User identities used (qualified this session)

| Code | Observed identity | Role in session | Qualification note |
|---|---|---|---|
| AHO445 | Kaushik Kumar Majhi — Corporate East | Operator / admin | Session owner; Switch User available |
| AHO523 | Dinabandhu Adhikary — Corporate East | Agent / TL | Impersonation banner verified; agent actions on SR26120018 |
| AHS1312 | Pralay Kumar Bhowmick — Sales East | Requester | Impersonation verified; Create Ticket + own-SR negative |
| AHO450 | Ram Kumar Sinha — Manager | Mapped SR approver | Impersonation verified; Reject on SR26120006 |

Passwords were not captured. Browser unlocked after session; operator returned toward AHO445 (report limitation: confirm Return if any residual impersonation).

### Synthetic ticket mutations this session

| Ticket | Id | Actor | Transition | End state |
|---|---|---|---|---|
| SR26120018 | 116 | AHO523 | In Progress → On Hold (Internal) → In Progress → Resolved (no attachment) | **Resolved** |
| SR26120006 | 85 | AHO450 | Pending Approval → Rejected (reason recorded); SLA Stopped | **Rejected** |

No other tickets were intentionally mutated for the pending pack.

---

## 1. Decision A — exact wording (do not infer)

Quoted from `docs/06-implementation/itsm_phase1b_uat_acceptance_summary_2026_12_03.md` § Business decisions:

> ### Decision A – Admin/Manager group assignment  
>  
> Global ITSM Admin/Manager manual group-assignment authority was **not** fully exercised (config blocked). Existing group-membership-only behaviour must **not** be treated as silent acceptance.  
>  
> - Owner: __________________  
> - Decision / date: **PENDING**

appsuat acceptance summary (`itsm_phase1b_complete_uat_acceptance_summary_2026_12_04.md`) restates only:

> ### Decision A – Admin/Manager group assignment  
> Still **PENDING**.

Register R6-05 expected result text: `Documented owner decision`.  
**No signed disposition, choice, owner name, or date exists in the repository.** This assessment does not invent one.

---

## 2. Sales East — exact required group / membership / routing

### Required fixture (from register + defect language)

| Item | Required (as stated in UAT artefacts) | Source |
|---|---|---|
| Group name | **Network Manage** | R6-03 expected: “Create TL B0704 member AHO085”; defect DEF-P1B-002 example |
| Branch scope | **Sales East** | R4-04 / R6-04 / DEF-P1B-002 (Sales East positive path) |
| Team Leader | **B0704** | R6-03 expected |
| Member (non-TL) | **AHO085** | R6-03 expected; R4-04 claim actor |
| Taxonomy / routing | Map to Sales East **Network** (and related claim path used by unassigned Sales East tickets such as CR26120005 / IR26120011 family) so eligible Sales East agents see Unassigned and can Take ownership / TL assign | R4-04, R6-04, DEF-P1B-002 |
| Outsider deny | Corp East agent (e.g. AHO523) must **not** Take ownership on Sales East unassigned (already PASS as negative on IR26120011) | R6-10 PASS 04-Dec |

### Observed identity / rule conflict (quoted; not resolved here)

From `appsuat-r6-pan-india-infra-group-configuration.md` (04-Dec):

| Code | Branch / zone observed | Eligible for Corporate East group dropdown? |
|---|---|---|
| B0704 Sachin Srivastava | North, **Corporate North** | **No** |
| AHO085 Swarup Ghosh | East, **Corporate East** | **Yes** (Corp East only) |

App rule recorded there: membership requires employee branch = group branch; cross-branch upsert rejected (`Employee is not in this group's branch.`).

DEF-P1B-002 also states: **Do not treat AHO085 Corporate East as a Sales East positive.**

**Implication for UAT prep (not a code change recommendation):** the register’s named TL/member pair cannot populate a **Sales East** group under the observed same-branch membership rule without either (a) owner-approved alternate Sales East–branch identities, or (b) an owner-approved master-data / product-capability change outside this UAT charter. Classify primary blocker as **missing group/member configuration + owner decision on eligible Sales East identities**, not as a demonstrated product FAIL on claim logic (negative isolation already PASS).

### Related Corp East fixture (R6-09 only)

| Item | Observed (quoted) | Gap for R6-09 |
|---|---|---|
| Group | **Local UAT Gap R6 Group** (Corp East), Active, TL **AHO523** | Reassign To list only AHO523 |
| Peer member | None | Need ≥1 additional **same-branch** Active member for peer reassign |

This is **not** the Sales East DEF-P1B-002 fixture; it is a separate one-member-group gap.

---

## 3. Pan India — existing mappings and membership state (unchanged)

Quoted from 04-Dec config report + later phase-e prep snapshot (Group Id 2). **No live DB refresh performed this assessment.**

| Field | Recorded state |
|---|---|
| Group name | **Pan India Infra Team** |
| Group Id (phase-e prep) | **2** |
| Branch scope in UI | **Corporate East only** (admin session branch) — **not** PAN India |
| Active | **No** |
| Team Leader | **None** |
| Members | **AHO085** only (Active Member, not TL) |
| Taxonomy mappings | **None** |
| Catalog parent “Infrastructure” | **Not present**; CreateTicket parents observed: Non-SAP Apps, Network, Software, Server, Punch, Storage |
| B0704 / B0718 / S522 | Active employees but **other branches** — not addable to Corp East group |
| READY FOR R6 TICKET UAT | **NO** (config report verdict) |

R6-CFG-01/02/04/05 remain blocked on **UI branch-scope + cross-branch membership + missing TL + no infra mappings**, not on a new 08-Dec regression.

---

## 4. R7-05 — evidence needed to close pause-hour math

Lifecycle on SR26120018 was observed (On Hold → resume → later Resolved), but UI TAT cards did not yield a measurable pause-hour reconciliation. Product UI already supports pause display (`TicketDetail.aspx.cs` FormatSlaClock: state **Paused** + line `Paused {dd-MMM-yyyy HH:mm}` when `PausedAt` set; list shows `…/Paused`).

**Evidence set required to promote R7-05 PARTIAL → PASS (insufficient evidence today):**

1. Fresh **In Progress** ticket assigned to a qualifying agent (prefer new synthetic; SR26120018 is now **Resolved**).  
2. Screenshot **before** On Hold: RESOLUTION (and CLOSURE if applicable) SLA panel with Due / Remaining business hours / no Paused line.  
3. Screenshot **while** On Hold: SLA state **Paused** and `Paused {timestamp}`; wall-clock hold start recorded.  
4. Hold for a known interval (recommend ≥15 minutes business time, or document exact minutes).  
5. Screenshot **after** resume to In Progress: `PausedAt` cleared; Due / Remaining shifted consistent with pause rules; no unexplained stop.  
6. Audit/StatusChange rows for On Hold and resume (actor, timestamps).  
7. Optional arithmetic worksheet: `paused_minutes` vs change in remaining business hours / TargetDue (label as derived).

Until items 2–6 exist, classify R7-05 as **Insufficient evidence**, not product defect.

---

## 5. Classification key

| Code | Meaning |
|---|---|
| PD | Product defect (demonstrated FAIL behaviour) |
| TD | Missing UAT test data / aged ticket |
| GM | Missing group/member configuration |
| OD | Owner decision |
| OPS | Operational / security test dependency |
| IE | Insufficient evidence |
| CHARTER | Deferred by UAT safety charter (no mutate / no lockout / no dual session) |

**None of the outstanding 08-Dec pending cases are classified PD on current evidence (0 FAIL).**

---

## 6. Case-by-case table

| Test ID | Status | Classification | Precise missing prerequisite | Evidence required | Owner / action | Recommended next step |
|---|---|---|---|---|---|---|
| R7-05 | PARTIAL | IE | Timed On Hold capture with PausedAt + due/remaining before/after; ticket still In Progress during capture | §4 evidence set on a fresh In Progress ticket | UAT tester | Schedule short hold window; do not reuse Resolved SR26120018 without reopen path |
| R7-02 | PARTIAL | IE | Numeric Response-clock stop stamp vs first qualifying In Progress | Detail + audit timestamps for Response stop | UAT tester | Capture Response SLA panel at stop on next agent progress |
| R7-03 | PARTIAL | IE | Pending Approval pause hours vs resume after final approve | Before/during/after SLA panels + approval history times | UAT tester | Use a new Pending SR; measure pause interval |
| R4-03 | PARTIAL | GM / TD | Complete Sales East vs Corp East visibility matrix with legitimate Sales East agent | Screenshots both branches / actors | Fixture owner + tester | After Sales East GM ready, re-run matrix |
| R4-04 | BLOCKED | GM / OD | Sales East **Network Manage** (or equivalent) with eligible Sales East member for claim on unassigned (CR26120005 path); AHO085 Corp East alone is insufficient per DEF-P1B-002 | Claim/Take ownership PASS as Sales East–eligible actor | Fixture owner | Owner names Sales East–branch TL/member; then UI create+map; then claim |
| R6-03 | NOT TESTED | GM / OD / CHARTER | Create Sales East group **Network Manage**, TL **B0704**, member **AHO085** as register states — **blocked by same-branch rule** vs observed employee branches | SupportGroupConfig screenshots: group Active, TL, members, branch=Sales East | Fixture owner + Decision if identities change | Do not force cross-branch membership; decide alternate Sales East roster or disposition |
| R6-04 | BLOCKED | GM | Depends on R6-03 / Sales East fixture; then eligible claim / TL assign / outsider deny | Full matrix evidence (eligible PASS, outsider deny) | Fixture owner + tester | Run only after Sales East group Active+mapped |
| R6-05 | BLOCKED | OD | Written Decision A disposition (exact question in §1) | Signed owner/date/choice in acceptance pack | Business owner | Complete Decision A form; then optional Admin/Manager assign UAT if choice requires it |
| R6-09 | BLOCKED | GM | Second Active **Corporate East** member on **Local UAT Gap R6 Group** (peer of AHO523) | Reassign To list shows peer; successful reassign screenshot | Fixture owner (AHO445 UI) | Smallest UI-only add-member; no taxonomy change |
| R6-CFG-01 | BLOCKED | OD / GM | PAN India / all-branch group scope not available in UI; Corp East shell only | Owner model for multi-branch groups | Business + product owner | Disposition PAN India model before further CFG UAT |
| R6-CFG-02 | BLOCKED | GM / OD | B0704 Corporate North cannot be TL of Corp East group under current rules | Eligible TL on group branch **or** owner-approved rule change | Owner | Do not force B0704 into Corp East dropdown |
| R6-CFG-04 | BLOCKED | GM / OD | B0718 / S522 other branches; absent from dropdown | Eligible same-branch members **or** owner model change | Owner | Stop membership attempts that require master-data edits |
| R6-CFG-05 | BLOCKED | GM | No TL → cannot Activate; no Infrastructure parent; mappings not applied | Active group + named taxonomy set + mappings | Owner names taxonomy; then activate | Hold until CFG-01/02 membership solvable |
| R9-02 | NOT TESTED | TD / OPS | Resolved synthetic aged **>72h** (timestamps not altered) | Deny reopen outside window screenshot | UAT scheduler | Prefer wait on a dedicated Resolved synthetic; do not backdate |
| AUTH-04 | NOT TESTED | OPS / CHARTER | Controlled invalid-login attempt without account lockout abuse | Reject response evidence; no lock | Security ops | Separate throwaway / approved credential test window |
| AUTH-05 | NOT TESTED | OPS | Full idle wait until Autologout expires session | Pre/post authenticated URL behaviour | UAT ops | Dedicated long-idle slot (timer alone insufficient) |
| AUTH-06 | NOT TESTED | OPS / CHARTER | Logout then Browser Back | No authenticated content after back | UAT ops | End-of-day session only (ends operator Switch User) |
| R1-06 | NOT TESTED | CHARTER / TD | Synthetic catalog create/edit/order/save without harming shared catalog | Approved sandbox categories or owner waiver | Owner + tester | Prefer throwaway category row with cleanup plan |
| R3-04 | NOT TESTED | CHARTER / OPS | Invalid / unauthorised attachment matrix without malicious payload abuse | Reject/deny evidence for each case | Security + tester | Approved file types / size / auth matrix only |
| SEC-01 | NOT TESTED | TD / OPS | Cross-company / cross-branch deny actors and tickets | Deny matrix screenshots | Fixture + security | Use known CompanyId 1094 vs outsider identities from prior packs |
| SEC-02 | NOT TESTED | OPS | Two concurrent sessions on same ticket (stale RowVersion) | Both-session outcome evidence | UAT ops | Dual browser/profile window |
| AUTH1-03 | PARTIAL | TD / IE | Pure non-agent approver persona inventory | Documented persona + Pending Approvals behaviour | UAT lead | Inventory Switch User candidates; one positive/negative |

---

## 7. Priority assessment (validated)

| Priority | Theme | Cases | Assessment |
|---|---|---|---|
| 1 | Sales East group fixtures | R4-04, R6-04, R6-09*, R6-03, R4-03 | *R6-09 is Corp East peer gap — split from Sales East but same priority band for R6 closure. Sales East still owns DEF-P1B-002. |
| 2 | Decision A | R6-05 | Exact wording pending; no inference |
| 3 | Pan India CFG | R6-CFG-* | Shell exists inactive; not ticket-UAT ready |
| 4 | R9-02 after 72h | R9-02 | Timing / test-data only |
| 5 | AUTH-04/06, SEC-02 (+ AUTH-05) | AUTH-*, SEC-02 | Separate operational sessions |

R7-05 sits outside that priority list as **evidence completion** (IE), executable without fixture politics once a fresh In Progress ticket exists.

---

## 8. Smallest safe UAT preparation batch

Ordered for least risk; **UI / owner paperwork only**; no code changes; no master-data edits; no taxonomy remaps that disturb Corp East Server routing unless owner explicitly authorises.

1. **Decision A (paper):** Owner fills Decision A (quoted §1) with name, date, and acceptance/deferral of Admin/Manager manual group-assignment authority. Unblocks R6-05 documentation gate.  
2. **R6-09 peer member (Corp East UI):** On SupportGroupConfig, add one additional **Active Corporate East** agent as non-TL member of **Local UAT Gap R6 Group**. Do not change Active flag, TL AHO523, or Server mappings. Then re-run R6-09 reassign.  
3. **Sales East roster decision (paper before UI):** Owner either (a) names Sales East–branch TL + member who satisfy same-branch rules for a **Network Manage** Sales East group, or (b) formally dispositions the register’s B0704/AHO085 pairing as infeasible under current rules. Do **not** create Sales East fixtures until (a) or (b) is written.  
4. **R7-05 evidence slot:** Create or select In Progress Corp East ticket; execute timed On Hold with §4 screenshots; keep ticket In Progress until evidence saved (resolve later if needed).  
5. **R9-02 timer:** Designate one Resolved synthetic and calendar the >72h reopen denial attempt (or wait on a ticket already aging).  
6. **Ops window (separate):** AUTH-04 (approved), AUTH-05 idle, AUTH-06 back-after-logout, SEC-02 dual session — after Switch User work is finished for the day.

**Explicitly out of this batch:** Pan India activate/map; cross-branch membership forcing; catalog Infrastructure invent; shared Category mutate (R1-06); malicious uploads (R3-04); any application code change (no PD demonstrated).

---

## 9. Limitations

- No live Appsuat DB query this assessment; Pan India / group membership state is **quoted** from 04-Dec UI report and phase-e prep docs (Group 2). Re-verify on SupportGroupConfig before executing batch step 2–3.  
- Working tree left untouched aside from adding this assessment file under the evidence folder.  
- Pre-existing dirty files outside this folder were not modified.
