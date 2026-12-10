# ITSM Phase 1B – Complete UAT Acceptance Summary (appsuat)

**Date:** 04 December 2026  
**Environment:** `appsuat.anmolindustries.com`  
**Expected commit:** `783846816e7c4b8617c743f97be82e576ab73843`  
**Live DLL SHA-256:** `25EF438CD602F8C5A69115F8FA2CDEDD67EAAC94AA1586AECA9081435E4B509A` (charter-verified)  
**BUILD_IDENTITY:** **PASS (quoted hosting verification)**  
**Operator:** AHO445 (Switch User controlled testing)  
**Effective identities used:** AHS1312, AHO523, AHO540, AHO450 (Manager discovered), AHO537 (Corp East **requester**)

## Recommendation

**CONDITIONAL GO** for Phase 1B on **appsuat**.

Core create / attach / approve / agent resolve-reopen-close paths have fresh appsuat PASS evidence against the charter-verified DLL. Configuration pages are reachable (ailqaqc IIS 403 does **not** apply here). Remaining gaps: Sales East R6 claim fixtures (**DEF-P1B-002**), R7 clock-math depth, R9 after-72h, concurrency, invalid-attachment/security matrix, and formal sign-off.

Do **not** inherit ailqaqc PASS rows as appsuat certification.

## Requirement roll-up (appsuat)

| Requirement | Result | Outstanding issue |
|---|---|---|
| R1 | **PASS** (access + observe) | Catalog mutate matrix NOT TESTED; Decision B pending |
| R2 | **PASS** | Invalid/duplicate matrix NOT TESTED |
| R3 | **PASS** (core) | Invalid/unauthorised matrix NOT TESTED |
| R4 | **PARTIAL / BLOCKED** | Sales East claim fixture (**DEF-P1B-002**) |
| R5 | **PASS** (executed) | On Hold / reassign fire-tests NOT TESTED |
| R6 | **PARTIAL / BLOCKED** | Corp East group OK; AHO537 requester + AHO523 claim PASS (04-Dec ~08:30); same-group peer reassign BLOCKED (one member); Sales East deny PASS; Pan India Infra Team UI config **NOT READY** (branch-scope + cross-branch TL/members; 04-Dec ~08:45); Sales East positive / multi-branch fixtures still incomplete (**DEF-P1B-002**) |
| R7 | **PARTIAL** | Display + reopen cycle PASS; pause/reject clock math incomplete |
| R8 | **PASS** | Resolution-attachment / closed-restriction matrix incomplete |
| R9 | **PASS** within 72h / **NOT TESTED** after 72h | Need aged Resolved ticket |
| R10 | **PASS** | Some negatives NOT TESTED this session |
| AUTH-1 | **PASS** (improved) | Pure non-agent inventory still partial |
| MOBILE | **PASS** at 360 / incomplete elsewhere | 375/390/768 NOT TESTED |
| SECURITY | **PARTIAL** | Logout/unauth PASS; concurrency / cross-company matrix NOT TESTED |

## Business decisions (pending)

### Decision A – Admin/Manager group assignment
Still **PENDING**.

### Decision B – Inactive categories
Observed: SAP and HR Application inactive in CategoryConfig; omitted from CreateTicket parents. Owner must confirm intent — **PENDING**.

## Exit criteria (§13) — appsuat

| # | Criterion | Met? |
|---|---|---|
| 1 | Mandatory R1–R10 evidence or approved exception | **Partial** |
| 2 | Critical/high defects closed | **No** — DEF-P1B-002 open |
| 3 | R6 legitimate fixtures | **No** |
| 4 | DEF-P1B-003 SR Manager positive | **Yes** (AHO450) |
| 5–7 | R7 clock reconciliation depth | **Partial** |
| 8 | R9 after-72h | **No** |
| 9 | R10/AUTH-1 complete | **Mostly** |
| 10 | Mobile accepted | **Partial** (360 only fully evidenced) |
| 11–12 | Cross-company/branch + attachment integrity | **Partial** / core PASS |
| 13 | No unexplained critical/high | **DEF-P1B-002 remains** |
| 14 | Tester/business sign-off | **Not signed** |

## Statistics (appsuat register)

| Metric | Count |
|---:|---:|
| Total test cases | 77 (+5 R6 requester follow-up) |
| PASS | 49 |
| PARTIAL | 5 |
| FAIL | 0 |
| BLOCKED | 4 |
| NOT TESTED | 19 |
| Defects Open | 2 (002 + R7 evidence gap; 002 not closed by Corp East claim) |
| Defects Closed on appsuat | DEF-P1B-001 N/A here; DEF-P1B-003 closed |

## Linked artefacts

- Execution report: `itsm_phase1b_complete_uat_execution_report_2026_12_04.md`
- Test register: `itsm_phase1b_complete_uat_test_register_2026_12_04.csv`
- Defect register: `itsm_phase1b_complete_uat_defect_register_2026_12_04.md`
- Evidence: `evidence-appsuat-2026-12-04/`
- Historical ailqaqc: `itsm_phase1b_uat_360_*_2026_12_03.*` (preserved)
