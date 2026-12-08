# Final Phase E UAT Status Register

Statuses: **PASS** | **OPEN** | **BLOCKED** | **DEFERRED**.  
Evidence packs cited by short stamp. No prior pack rewritten.

## A. Localhost functional / routing

| ID | Item | Status | Evidence | Notes |
| --- | --- | --- | --- | --- |
| L-IR | IR create→route→process→reassign→resolve→close | **PASS** | `…153930/` IR26120013 | Lifecycle complete |
| L-SR-REJ | SR create→route→reject | **PASS** | `…153930/` SR26120009 | Approve path was BLOCKED then; reject PASS |
| L-SR-FUL | SR create→approve→claim→fulfil→close | **PASS** | `…160908/` SR26120010 | OD-03/OD-08 |
| L-FC | Fail Create (no route) | **PASS** | `…160908/` OD-07 | Software path; CT-6B82C82C |
| L-SMOKE | DEF-001 smoke IR/SR create | **PASS** | `…134859/` IR26120012 / SR26120008 | Hash discrepancy disclosed |
| L-ITEM | Item-level agent map | **PASS** | IR26120012 → AHS1767 | Storage Item 18 |
| L-PARENT | Parent-category agent map | **PASS** | IR26120013 + map Id 6 | Reclassified from NOT PERFORMED |
| L-GROUP | Group map when no agent | **PASS** | SR26120009 / SR26120010 → Group 1 | Server |
| L-BRANCH | BranchId reporting-only | **PASS** | Tickets BranchId 6 | Company-wide route |
| L-G2 | Group 2 untouched | **PASS** | Observation | Inactive; not assigned |
| L-HOD | Company default / HOD fallback | **OPEN** | `…160545/` ROUTING-GAP | Needs OD-04 |
| L-PREC | Agent>group same leaf UI | **OPEN** | Config has no dual leaf | OD-05 UI **or** rules accept → else **DEFERRED** |
| L-XCO | Cross-company assign denial UI | **BLOCKED** | No other-co user | OD-06 A/B/C |
| L-SUBONLY | Category sub-only map shape | **DEFERRED** | No active map shape | Would invent config |

## B. Release / environment gates

| ID | Item | Status | Evidence | Notes |
| --- | --- | --- | --- | --- |
| R-LOC-SHA | Localhost DLL identity for gap-closure | **PASS** (localhost) | `…160908/DLL-IDENTITY.txt` | ABFFCFBB approved for that pack only |
| R-CAND | DEF-001 candidate SHA recorded | **PASS** (artifact) | DeployPackages = 5576B73C | Not interchangeable with ABFFCFBB |
| R-APPSUAT-SHA | Live appsuat DLL = approved remediation | **BLOCKED** | `…153412/` | Last proven 6D91AA3F; live hash not observed |
| R-OD02 | Appsuat deploy of approved SHA | **BLOCKED** / **OPEN** | OD-02 | Owner action |
| R-APPSUAT-E2E | Formal appsuat IR/SR E2E | **BLOCKED** | `…153412/` GATE-U01 | Depends on OD-02 |
| R-ORPHAN | Orphan-unassigned count | **PASS** (preserved) | 32 throughout | Not modified |

## C. Owner decisions (see OWNER-DECISIONS-REQUIRED.md)

| OD | Topic | Status after gap-closure |
| --- | --- | --- |
| OD-01 | Localhost SHA | **PASS** for localhost gap-closure; appsuat still separate |
| OD-02 | Appsuat deploy SHA | **OPEN** / **BLOCKED** E2E |
| OD-03 | SR approver access | **PASS** via Option B (AHO540) |
| OD-04 | IsCompanyDefault / HOD | **OPEN** |
| OD-05 | Dual-leaf precedence | **OPEN** |
| OD-06 | Cross-company standard | **OPEN** |
| OD-07 | Fail Create authorize+run | **PASS** |
| OD-08 | New SR authorize+run | **PASS** |

## D. Phase E closure

| ID | Item | Status |
| --- | --- | --- |
| PE-CLOSE | Phase E company-wide routing UAT closed | **OPEN** — do **not** close |

## Count discipline

When summarizing localhost E2E `…153930/`, cite Layer A (scenario) vs Layer B (atomic) per `…160545/UAT-COUNT-RECONCILIATION.md`. Do not inflate BLOCKED/NOT PERFORMED to PASS from reconciliation alone; parent-map reclassification is an evidence correction only for that one routing row.
