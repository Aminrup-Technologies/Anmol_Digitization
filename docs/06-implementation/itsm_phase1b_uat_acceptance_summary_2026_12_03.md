# ITSM Phase 1B – UAT Acceptance Summary (360°)

**Date:** 03–04 December 2026  
**Environment:** UAT `ailqaqc.aminruptechnologies.co.in`  
**Expected candidate:** `783846816e7c4b8617c743f97be82e576ab73843`  
**Expected deployed DLL SHA-256:** `004675DDBEF1C76EF84C95CFA8B80EBF8019958251BBFFB7698EDF683D8C74F7`  
**Deployed SHA established:** **No** → BUILD_IDENTITY **BLOCKED**  
**Live hosting-admin DLL SHA-256:** **MISSING EVIDENCE** (post-deploy session 03-Dec-2026 ~23:39–23:44 IST)  
**Operator:** AHO445 (Switch User controlled testing)  

## Recommendation

**Conditional UAT / Phase 1B remains OPEN.**

Do **not** close Phase 1B UAT until exit criteria in the execution brief §24 are met. Mandatory R1 and R6 configuration paths remain **BLOCKED** (IIS 403). Deployed build SHA is unverified. Several R7/R9/security matrix cells remain **NOT TESTED**.

### Additive — post-deploy verification (03-Dec-2026 late)

Controlled post-deploy smoke recorded separately in `itsm-phase1b-postdeploy-uat-verification-2026-12-03.md`. Login/logout, TicketList/Detail/CreateTicket, existing + new attachment integrity **PASS**. All four ITSM config pages still **403**. BUILD_IDENTITY still **BLOCKED** (no live DLL hash from hosting admin). No new DEF-P1B IDs. Earlier evidence preserved.

## Area roll-up

| Area | Roll-up | Notes |
|---|---|---|
| R1 Category management | **BLOCKED** | Config IIS 403; create-side inactive SAP/HR absent (Decision B pending) |
| R2 Ticket creation | **PASS** (observed) | IR/SR/CR synthetics persisted |
| R3 Attachments | **PASS** (core) | Upload/download on IR/CR; full invalid-file matrix NOT TESTED |
| R4 Agent queues | **BLOCKED** (Sales East) / partial PASS elsewhere | Corp East path worked; Sales East claim blocked |
| R5 Actions | **PASS** on Corp East IR26120006 | Sales East Take Ownership blocked |
| R6 Support groups | **BLOCKED** | Config 403; Network Manage not creatable; Sales East claim blocked |
| R7 SLA/TAT | **PASS** (display + response stop + reopen cycle + closure start) | Approval pause/reject clock proofs NOT TESTED |
| R8 Resolution/closure | **PASS** | IR26120006 resolve + close audited |
| R9 Reopen | **PASS** within 72h / **NOT TESTED** after 72h | |
| R10 Approvals | **PASS** negatives + CR IT Head approve | SR Manager positive BLOCKED |
| AUTH-1 | **PASS** (mapped visibility negatives/positives available) | Pure non-agent persona BLOCKED |
| Mobile | **PASS** (360 + desktop evidence) | SHA caveat; full width matrix incomplete |
| Security cross-cut | **PASS** unauth redirect + logout | Concurrency NOT TESTED |

## Business decisions (pending owner)

### Decision A – Admin/Manager group assignment

Global ITSM Admin/Manager manual group-assignment authority was **not** fully exercised (config blocked). Existing group-membership-only behaviour must **not** be treated as silent acceptance.

- Owner: __________________  
- Decision / date: **PENDING**

### Decision B – Inactive categories

CreateTicket parent tiles **did not** offer **SAP** or **HR Application**. Confirm whether intentional.

- Owner: __________________  
- Decision / date: **PENDING**

## Exit criteria checklist (§24)

| # | Criterion | Met? |
|---|---|---|
| 1 | All mandatory R1–R10 accepted | **No** (R1/R6 blocked) |
| 2 | AUTH-1 passes | **Mostly** (inventory gap remains) |
| 3 | Mobile passes | **Yes** with SHA caveat |
| 4 | R6 validated or dispositioned | **No** — blocked; disposition pending |
| 5 | R7 reconciles with audit | **Partial** — core cycle yes; pause/reject no |
| 6 | Critical/high defects closed | **No** (001, 002 open) |
| 7 | IIS 403 resolved or dispositioned | **No** |
| 8 | Admin/Manager authority documented | **Pending Decision A** |
| 9 | Inactive-category visibility documented | **Observed; Decision B pending** |
| 10 | Formal tester acceptance | **Not signed** — conditional report only |
| 11 | Exact deployed SHA recorded | **No** (live DLL SHA still missing after post-deploy request) |
| 12 | Rollback/deploy evidence retained | **Not linked this run** |

## Statistics (test register)

| State | Count |
|---|---|
| Total cases | 61 *(prior matrix)* + 17 *(PD-* post-deploy additive rows)* = **78** |
| PASS | 41 + 12 = **53** *(additive; prior rows unchanged)* |
| FAIL | **0** |
| BLOCKED | 12 + 5 = **17** *(includes PD-ENV-02 BUILD_IDENTITY + four PD-R1 config)* |
| NOT TESTED | **8** *(unchanged prior cells)* |

## Linked artefacts

- Execution report: `itsm_phase1b_uat_360_execution_report_2026_12_03.md`
- Test register: `itsm_phase1b_uat_360_test_register_2026_12_03.csv`
- Defect register: `itsm_phase1b_uat_defect_register_2026_12_03.md`
- Screenshots: `evidence-360-2026-12-03/`
- Post-deploy verification: `itsm-phase1b-postdeploy-uat-verification-2026-12-03.md`
- Post-deploy screenshots: `evidence-postdeploy-2026-12-03/`
- Prior session evidence: `itsm-phase1b-controlled-uat-results-2026-12-03.md`, scenario execution/retest/late session docs
