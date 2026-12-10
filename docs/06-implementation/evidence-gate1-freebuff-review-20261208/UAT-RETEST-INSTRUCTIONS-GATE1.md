# ITSM Phase 1B — Gate 1 Controlled UAT Retest Instructions

**Prepared:** 08-Dec-2026  
**Mode:** Tester instruction pack only — does **not** replace the master UAT register  
**Master register (authoritative case list / expected results):**  
`docs/06-implementation/itsm_phase1b_complete_uat_test_register_2026_12_04.csv`  

**Do not:**
- Change expected results in the master register to match implementation
- Record PASS without new evidence for this cycle
- Mutate production data
- Declare Phase 1B UAT passed or Go-Live approved

**Gate 1 code baseline (repo):**  
- Branch: `cursor/itsm-phase1b-controlled-uat-consolidated`  
- Commit: `6d764b7c6bfa0bd9f9a9c58c9be295080cc2601f`  
- Message: `feat(itsm): enforce agent eligibility and queue access rules`  

**Critical environment dependency:** Gate 1 is committed locally and has **not** been pushed/deployed by the Gate 1 commit task. Before recording PASS against Gate 1 behaviour, the authorized tester (or hosting operator) must confirm Appsuat is running a build that includes commit `6d764b7…`. If Appsuat is still on the prior DLL (register BUILD SHA `25EF438C…`), Gate 1 expectations **will not** be observable — record **BLOCKED / environment**, not product FAIL against Gate 1.

---

## 1. Naming clarity (do not confuse two “Decision A” items)

| Name in artefacts | Meaning | Register link |
|---|---|---|
| **Gate 1 / Agent eligibility Decision A** | Agent-path assign only to Active same-company **`ITSM_Agent`** (not `ITSMAdmin` alone) | New retest cases G1-SR25 / G1-IR29 below (additive to master) |
| **Register Decision A (R6-05)** | Owner disposition of **Admin/Manager group-assignment** authority | `R6-05` still **BLOCKED** pending owner paper — **unchanged by Gate 1** |

Gate 1 does **not** close R6-05. Owner Decision pack remains:  
`docs/06-implementation/evidence-appsuat-phase1b-pending-20261208/OWNER-DECISIONS-PHASE1B.md`

---

## 2. Existing evidence reviewed (quoted status only)

| Source | Relevance to Gate 1 priority tickets |
|---|---|
| Master register `itsm_phase1b_complete_uat_test_register_2026_12_04.csv` | No dedicated rows for ticket IDs **SR26120025** / **IR26120029**. Related themes: `R4-01` (queue tabs) **PASS**; `R5-04` (reassign UI present) **PASS** — reassignment not fire-tested; `R6-05` **BLOCKED** |
| `evidence-appsuat-phase1b-pending-20261208/UAT-REPORT-pending-retest-20261208.md` | 08-Dec pending retest; did **not** retest SR26120025 / IR26120029 |
| Tester observation pack `ITSM_UAT_8-12-26.docx` (08-Dec) | Trigger for investigation: **SR26120025** (AHO489 → AHO456 reassignment / visibility); **IR26120029** (agent-mapped path / My Queue). Docx not currently present under Downloads at verification time; prior investigation quoted audit path AHO489→AHO456 |
| Phase E IR mapping evidence (AHS1767 Storage/NAS item maps) | Historical routing to item agent; reuse as **mapping identity pattern** for IR26120029-style retest only if live Appsuat mapping still points to an Active same-company `ITSM_Agent` |

**No prior PASS for Gate 1 behaviour on SR26120025 / IR26120029 is claimed.**

---

## 3. Priority retest cases (additive — record against Gate 1 commit)

Use the master register process for Actual / Evidence / Date / Environment / User / Remarks.  
Suggested Test IDs for the new cycle (do **not** overwrite master CSV expected results):

### G1-SR25 — SR26120025 (or authorized synthetic replacement)

**Intent:** Confirm agent-path eligibility + visibility after Gate 1.

| Step | Who | Boundary | Action |
|---:|---|---|---|
| 0 | Hosting / Admin | **DB / deploy evidence** | Confirm Appsuat DLL / package includes Gate 1 commit `6d764b7…` (or equivalent charter SHA). Record SHA in Remarks. |
| 1 | Operator (e.g. AHO445) | Browser | Open SR26120025 detail. Record current `Assignee`, status, `SupportGroup` (expect agent-path: assignee set, group empty/null if still group-less). |
| 2 | Assigned Agent (must hold **`ITSM_Agent`**) | Browser + Switch User | Confirm ticket appears in **My Queue** without requiring general discovery as All Open. Open detail. Record available actions. |
| 3 | Group Lead (same company; **not** required to be assignee) | Browser + Switch User | Open detail by id. Record whether Group Lead can claim / group-assign. **Expected under Phase E + Gate 1:** no group claim on group-less agent-routed ticket (unchanged group semantics). |
| 4 | Current assignee (eligible Agent) | Browser | Attempt **Reassign** to an Active same-company employee who does **not** hold `ITSM_Agent` (e.g. Admin-only or non-agent). |
| 5 | — | Browser evidence | Capture rejection message (eligible ITSM Agent required). Confirm assignee **unchanged** after failed attempt. |
| 6 | Current assignee | Browser | Reassign (or confirm already assigned) to an Active same-company **`ITSM_Agent`**. Confirm success. |
| 7 | — | Browser + audit panel | Capture **complete audit** (status + reassignment rows). |
| 8 | Optional Admin | **DB evidence** (read-only if authorized) | Confirm `AssigneeCode`, `SupportGroupId` null/group-less, RoleKey presence for assignee = `ITSM_Agent`, company match. Do **not** mutate. |

**PASS evidence minimum:** Steps 0, 2, 4–7 screenshots + timestamps + users; rejection text; audit history; confirmation assignment unchanged after reject.

**If ticket state is no longer suitable (Closed / wrong assignee):** create an authorized **synthetic** agent-routed SR under Appsuat UAT rules; record new ticket number in Remarks; do not invent PASS on the old ID without evidence.

---

### G1-IR29 — IR26120029 (or authorized synthetic replacement)

**Intent:** Automatic agent mapping → eligible Agent → My Queue discovery.

| Step | Who | Boundary | Action |
|---:|---|---|---|
| 0 | Hosting / Admin | Deploy evidence | Same Gate 1 build confirmation as G1-SR25. |
| 1 | Admin / Config (if needed) | Browser (config) | Confirm taxonomy mapping for the IR path still targets an Active same-company employee who holds **`ITSM_Agent`**. Do not change mappings unless owner-authorized. |
| 2 | Requester | Browser | Create IR on the mapped taxonomy **or** open existing IR26120029. Record assignee + group. |
| 3 | Mapped Agent (`ITSM_Agent`) | Browser + Switch User | **My Queue** shows ticket; open detail; process one allowed non-destructive action if authorized (e.g. In Progress) **or** stop at visibility if mutation not approved. |
| 4 | Operator | Browser | Attempt agent-path reassignment / picker selection of an **ineligible** employee (no `ITSM_Agent`). Confirm not selectable or rejected. |
| 5 | — | Browser | Capture audit / create routing evidence. |
| 6 | Optional | **DB evidence** | Read-only: mapping row agent code; ticket `AssigneeCode`; `SupportGroupId` null; role = `ITSM_Agent`; `CompanyId` match. |

**PASS evidence minimum:** Mapping → assignee is `ITSM_Agent`; My Queue discovery by that agent; ineligible target cannot receive agent-path assignment; audit/create trail.

---

## 4. Test identity / participation matrix

| Role needed | Example identities from prior Appsuat packs (verify still Active) | Required for |
|---|---|---|
| Operator / Switch User host | AHO445 | All cases |
| Eligible ITSM Agent | Prior agents used in packs (e.g. AHO523, AHS1767) — **must verify RoleKey `ITSM_Agent`** live | G1-SR25 / G1-IR29 happy path |
| Ineligible target | Active same-company user **without** `ITSM_Agent` (Admin-only or non-agent) | Negative reassignment / picker |
| Group Lead | TL of a Corp East group if testing Lead deny on agent-path | G1-SR25 step 3 |
| Requester | Authorized requester for create | G1-IR29 create path |
| Hosting verifier | Whoever can cite live DLL / package SHA | Step 0 both cases |

Passwords must not be written into evidence packs.

---

## 5. What requires which evidence type

| Evidence type | Cases / steps |
|---|---|
| **Browser session** | Almost all G1-SR25 / G1-IR29 steps |
| **Multiple identities (Switch User)** | Assigned Agent, ineligible target attempt, Group Lead, requester |
| **Administrator / Group Lead** | Mapping confirmation; Group Lead deny; optional role confirmation UI |
| **Database / hosting evidence** | Build SHA includes Gate 1; optional read-only role/assignee/company checks |

---

## 6. Related master-register cases (do not re-PASS without new evidence)

Retest only if the Gate 1 cycle also intends to refresh these themes; keep expected results from the master CSV:

| Test ID | Prior status (04-Dec register) | Gate 1 relevance |
|---|---|---|
| R4-01 | PASS | My Queue / tabs — reconfirm My Queue without treating as All Open |
| R5-04 | PASS (UI only) | Fire-test agent-path reassignment under Gate 1 |
| R6-05 | BLOCKED | **Unrelated** owner Decision A (Admin/Manager group) — still pending paper |
| R6-09 | BLOCKED | Group peer reassign fixture — **unchanged** by Gate 1 |
| R6-10 | PASS | Sales East negative isolation — unchanged group semantics |

---

## 7. Tester recording checklist (every executed case)

For each Test ID (G1-SR25 / G1-IR29 or master ID):

1. Actual result  
2. Evidence / screenshot path  
3. Test date (IST)  
4. Environment (`appsuat.anmolindustries.com` + confirmed build SHA)  
5. Test user(s) / Switch User chain  
6. Remarks or blocker (especially if Gate 1 build not live)

---

## 8. Known blockers / dependencies (pre-execution)

1. **Deploy / push of Gate 1 commit to Appsuat** — required before Gate 1 PASS.  
2. **Live role inventory** — confirm which UAT users hold `ITSM_Agent` vs `ITSMAdmin` only.  
3. **Ticket currency** — SR26120025 / IR26120029 may have moved state since 08-Dec observation; use synthetic replacements if needed.  
4. **R6-05 / Sales East / Pan India CFG** — remain separate Phase 1B blockers; Gate 1 does not clear them.  
5. **Destructive cross-company tests** — not authorized in this pack.

---

**End of instruction pack.** Tester executes; this document does not execute UAT and does not declare UAT passed.
