# UAT Count Reconciliation — Localhost E2E Pack `evidence-localhost-ir-sr-e2e-20261204-153930`

**Rule:** Existing evidence files are **not modified**. This document proposes corrections only.

## Source statements (quoted)

| Source | Claim |
|---|---|
| `LOCALHOST-UAT-EXECUTION-REPORT.md` IR | PASS **6** (IR-01…IR-05, IR-07); NOT PERFORMED **1** (IR-06) |
| `IR-TEST-REGISTER.md` totals | PASS **7** (incl. IR-05a/b); NOT PERFORMED **1** |
| `LOCALHOST-UAT-EXECUTION-REPORT.md` SR | PASS **4**; BLOCKED **1**; NOT PERFORMED **2** |
| `SR-TEST-REGISTER.md` totals | PASS **5**; BLOCKED **1**; NOT PERFORMED **2** |
| `ROUTING-EDGE-CASES.md` | Mixed PASS / BLOCKED / NOT PERFORMED (12 rows) |

## Root cause of mismatch

The execution report counted **scenario IDs** (IR-05, SR-04 as one each).  
The registers counted **subtests** (IR-05a/b, SR-03a/b, SR-04a/b).

| Scenario | Register rows | Exec report treatment |
|---|---|---|
| IR-05 | IR-05a + IR-05b → 2 PASS | Collapsed to 1 PASS (“IR-05 reassign”) |
| SR-03 | SR-03a PASS + SR-03b BLOCKED | Only BLOCKED called out; SR-03a omitted from PASS list |
| SR-04 | SR-04a + SR-04b → 2 PASS | Collapsed to 1 PASS line (“SR-04 reject empty + with reason”) |

## Proposed canonical counting (do not rewrite prior pack)

### Layer A — Scenario IDs (owner dashboard)

| Area | PASS | FAIL | BLOCKED | NOT PERFORMED |
|---|---|---|---|---|
| IR scenarios IR-01…IR-07 | **6** | 0 | 0 | **1** (IR-06) |
| SR scenarios SR-01…SR-06 | **3** (SR-01, SR-02, SR-04) | 0 | **1** (SR-03) | **2** (SR-05, SR-06) |

*Note:* Under Layer A, SR-03a’s PASS is absorbed into scenario SR-03 overall **BLOCKED** (approve path incomplete). That matches the execution report’s “SR-03 full sequential Approve … BLOCKED” intent more than the register’s split.

### Layer B — Atomic rows (evidence audit)

| Area | PASS | FAIL | BLOCKED | NOT PERFORMED |
|---|---|---|---|---|
| IR register rows | **7** | 0 | 0 | **1** |
| SR register rows | **5** | 0 | **1** | **2** |

### Proposed correction text for a future executive summary

> IR: 6/7 scenarios PASS (7 atomic PASS rows if IR-05a/b split). SR: 3/6 scenarios PASS at scenario layer; 5 atomic PASS rows; SR-03 BLOCKED; SR-05/06 NOT PERFORMED. Always cite Layer A or Layer B explicitly.

## Routing matrix proposed correction (evidence, not code)

| Case | Register said | Assessment |
|---|---|---|
| Parent-category mapping | NOT PERFORMED | **Misclassified.** Map Id 6 (Network) is Parent-level (`CategoryId=3`, `SubCategoryId` null, `ItemId` null). `IR26120013` already exercised that level → should be **PASS** in a future routing addendum. |
| Agent precedence over group | NOT PERFORMED | **Correct** — no active taxonomy node has both agent and group maps. |
| Fail Create | NOT PERFORMED | **Feasible next stage** — Software / Non-SAP Apps have catalog items and zero agent/group maps and no company default (see `ROUTING-GAP-TEST-PLAN.md`). |

## No PASS inflation

Do not re-mark BLOCKED/NOT PERFORMED scenarios as PASS based on this reconciliation alone.
