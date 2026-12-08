# Phase 1B UAT — Owner Decision Pack

**Prepared:** 08-Dec-2026  
**Environment:** Appsuat (`https://appsuat.anmolindustries.com`)  
**Mode:** Read-only decision pack — no code, database, configuration, group, membership, ticket, or Git changes  
**Evidence location:** `docs/06-implementation/evidence-appsuat-phase1b-pending-20261208/`  

**Inputs (quoted / cited only):**  
- `UAT-BLOCKER-ASSESSMENT.md` (this folder)  
- `docs/06-implementation/itsm_phase1b_uat_acceptance_summary_2026_12_03.md`  
- `docs/06-implementation/itsm_phase1b_complete_uat_defect_register_2026_12_04.md` (DEF-P1B-002)  
- `docs/06-implementation/itsm_phase1b_complete_uat_test_register_2026_12_04.csv` (R6-03)  
- `docs/06-implementation/evidence-appsuat-2026-12-04/appsuat-r6-pan-india-infra-group-configuration.md`  

**No owner name, decision, date, or approval is recorded below.** Fields are blank for owner completion.

---

## Task A — Decision A (Admin/Manager group assignment)

### A.1 Exact pending wording

Source: `docs/06-implementation/itsm_phase1b_uat_acceptance_summary_2026_12_03.md`, section **Business decisions (pending owner)**. Reproduced exactly:

### Decision A – Admin/Manager group assignment

Global ITSM Admin/Manager manual group-assignment authority was **not** fully exercised (config blocked). Existing group-membership-only behaviour must **not** be treated as silent acceptance.

- Owner: __________________  
- Decision / date: **PENDING**

### A.2 Decision required from the owner

Per the pending Decision A text in A.1, the owner must record a disposition for **Admin/Manager group assignment**, filling the blank Owner and Decision / date fields. The same source states that existing group-membership-only behaviour must **not** be treated as silent acceptance.

Related register row (expected result text only): R6-05 expects `Documented owner decision` (`itsm_phase1b_complete_uat_test_register_2026_12_04.csv`).

### A.3 Implications of disposition (source-supported only)

| If the owner… | Source-supported implication |
|---|---|
| Leaves Decision A **PENDING** (no documented disposition) | Exit criterion §24 item **8** remains unmet: “Admin/Manager authority documented” = **Pending Decision A** (`itsm_phase1b_uat_acceptance_summary_2026_12_03.md`). R6-05 remains BLOCKED awaiting a documented owner decision (`UAT-BLOCKER-ASSESSMENT.md`; register R6-05). The acceptance text forbids treating existing group-membership-only behaviour as silent acceptance. |
| Documents a disposition (any explicit recorded decision) | Satisfies the documentation expectation of Decision A / R6-05 (“Documented owner decision”) and exit criterion 8’s requirement that Admin/Manager authority be **documented**. The acceptance summary does **not** prescribe which operational behaviour must follow; this pack does not invent post-decision UAT steps beyond documentation. |

No other disposition outcomes are stated in the cited sources. This pack does not preselect Accept, Defer, or Reject.

### A.4 Owner completion fields (blank)

| Field | Value |
|---|---|
| Owner name | |
| Decision (owner’s wording) | |
| Date | |
| Approval evidence (document / email / meeting reference) | |
| Signature / acknowledgement | |

---

## Task B — Sales East roster

### B.1 DEF-P1B-002 preservation (mandatory)

Quoted from `itsm_phase1b_complete_uat_defect_register_2026_12_04.md`:

> Do not treat AHO085 Corporate East as a Sales East positive.

DEF-P1B-002 remains **Open** until a legitimate **Sales East** support-group positive claim/assign path is evidenced. Corp East claim success and Sales East negative isolation do **not** close it (same defect register, additive note 04-Dec-2026 ~08:31 IST).

**This pack does not propose changing any employee’s branch to satisfy UAT.**

### B.2 Observed facts (repository evidence)

#### B.2.1 Register intent for Sales East fixture (not yet created)

From `itsm_phase1b_complete_uat_test_register_2026_12_04.csv`, R6-03:

| Field | Register text |
|---|---|
| Scenario | Create Network Manage Sales East group |
| Expected result | Create TL B0704 member AHO085 |
| Status (04-Dec) | NOT TESTED — fixture creation deferred |

DEF-P1B-002 example language: Sales East support-group fixture (e.g. Network Manage with eligible TL/member).

#### B.2.2 Named employees — observed branch / zone (Switch User)

From `appsuat-r6-pan-india-infra-group-configuration.md` (04-Dec Appsuat UI):

| Code | Name | Status | Zone / Sub-Zone (observed) |
|---|---|---|---|
| B0704 | Sachin Srivastava | Active | North, **Corporate North** |
| AHO085 | Swarup Ghosh | Active | East, **Corporate East** |

Same source — membership rule recorded on Appsuat:

> member dropdown lists only Active employees in the **group branch**; UpsertMember rejects cross-branch employees (“Employee is not in this group's branch.”).

#### B.2.3 Groups observed (not Sales East Network Manage)

| Group | Branch scope (observed) | Active | Team Lead | Members | Source |
|---|---|---|---|---|---|
| Local UAT Gap R6 Group | Corporate East | Yes | AHO523 (Dinabandhu Adhikary) | AHO523 only (peer reassign BLOCKED) | DEF-P1B-002 / R6-09 notes; `UAT-BLOCKER-ASSESSMENT.md` |
| Pan India Infra Team | Corporate East only (UI) | No | None | AHO085 only (Active Member, not TL) | `appsuat-r6-pan-india-infra-group-configuration.md` |
| Network Manage (Sales East) | — | — | — | — | **Not created** (R6-03 NOT TESTED) |

AHO085’s membership on **Pan India Infra Team** (Corporate East, inactive) and eligibility for Corporate East dropdowns is **Corporate East** evidence only. Per DEF-P1B-002 it must **not** be treated as proof of Sales East membership or Sales East claim eligibility.

#### B.2.4 Sales East claim path evidence already on record

| Observation | Result | Source |
|---|---|---|
| Corp East agent AHO523 on Sales East unassigned IR26120011 | Detail visible; **Take ownership absent** (negative isolation PASS) | DEF-P1B-002 additive note |
| Sales East **positive** claim / group fixture | **Not evidenced** — DEF-P1B-002 Open | Defect register |

### B.3 Decision required from the owner

Confirm the **intended Sales East support group** and its **authorized Team Lead / member roster** for Phase 1B UAT (cases R4-04, R6-03, R6-04 and related DEF-P1B-002 closure), given:

1. Register R6-03 names group **Network Manage**, TL **B0704**, member **AHO085**.  
2. Observed branches place B0704 on **Corporate North** and AHO085 on **Corporate East**.  
3. Appsuat membership is same-branch as the group.  
4. DEF-P1B-002 forbids treating AHO085 Corporate East as a Sales East positive.  
5. Employee branches must **not** be changed to satisfy the test (this pack).

The owner may confirm the register roster, name an alternate Sales East–authorized roster, or formally disposition the fixture — in the owner’s own words below. **No option is preselected.**

### B.4 Owner completion fields (blank)

| Field | Value |
|---|---|
| Owner name | |
| Intended Sales East group name | |
| Intended branch scope | |
| Authorized Team Lead (emp code + name) | |
| Authorized member(s) (emp code + name) | |
| Confirm: AHO085 Corp East is **not** accepted as Sales East positive? (Yes / No + comment) | |
| Disposition vs register R6-03 (B0704 TL / AHO085 member) — owner’s wording | |
| Date | |
| Approval evidence (document / email / meeting reference) | |
| Signature / acknowledgement | |

---

## Pack status

| Item | Status |
|---|---|
| Task A Decision A | **Awaiting owner** — wording extracted; fields blank |
| Task B Sales East roster | **Awaiting owner** — observed facts presented; fields blank |
| Invented names / decisions / approvals | **None** |
