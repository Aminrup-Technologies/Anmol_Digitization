# Evidence → Formal Test-Case Traceability

| Field | Value |
| --- | --- |
| Checklist | `evidence-phase-e-formal-ir-sr-uat-prep-20261204-191813/TESTER-CHECKLIST-IR-SR.md` |
| Decision source | `OWNER-DECISION-RECORD-D2-D3-D5.md` |
| Live session pack | `../evidence-phase-e-appsuat-uat-session-20261205-043851/` |
| Rule | Do **not** invent PASS. Accepted prior evidence ≠ Appsuat live PASS. Independent review is complete only when a retained review artifact exists. |
| Stage 1 reconciliation | 2026-12-05 — checklist Actuals populated; this register updated to match execution evidence. Owner acceptance of PARTIAL / privileged-identity items remains **pending**. |

## Owner decision status

| ID | Status | Notes |
| --- | --- | --- |
| D1 | **OPEN** | Doc hygiene (post-migration checklist vs Group 3 default) |
| D2 | **ADOPTED** | UAT-06 superseded by UAT-05; Group 3 company default retained |
| D3 | **ADOPTED** | UAT-04 live dual-map not required |
| D4 | **OPEN** | Residual BranchId=6 observation |
| D5 Option C | **ADOPTED** | UAT-12 live UI waived; FreeBuff pack prepared |
| D6 | **OPEN** | Six historical SupportGroupId=1 tickets (preserve) |

Pending owner acceptance (not decisions adopted here): UAT-14 PARTIAL; UAT-15 PARTIAL; UAT-16 privileged SQL identity exception.

## Decision-linked cases

| Case | Owner decision | Checklist disposition | Supporting evidence (paths relative to `phase-e-company-wide-routing-uat/`) | Gap |
| --- | --- | --- | --- | --- |
| **UAT-05** | D2 (active path for unmapped leaves) | **PASS — UI evidence qualification** (executed) | Live: `evidence-phase-e-appsuat-uat-session-20261205-043851/UAT-05-company-default-fallback-group3.md` + `UAT-05-evidence-closure-group3-unassigned.md` + screenshots; baseline Group 3: `…formal…/uat-db-baseline-snapshot.md`; prior: `…od05-option-a-execution…/company_default_fallback_verification.md`; `SupportGroupRules.ResolveDispatch` | SupportGroupId **3** not shown on Ticket Detail (UI qualification) |
| **UAT-06** | D2 Option B | **NOT TESTED — D2 adopted; superseded** | Same decision record; Group 3 `IsCompanyDefault=true` retained | True Fail Create with default cleared remains **out of scope** |
| **UAT-04** | D3 | **NOT TESTED — D3 adopted** | Option A: `…od05-option-a-execution…/od05_execution_report.md` (IR26120014 PASS, localhost); Option B: `…post-commit-build…/support-group-summary.txt` (88 PASS); `ParentCategoryAgentBeatsAllGroupMappings` | Option A host was **localhost**, not Appsuat; suite not re-run in blocker-closure pack |
| **UAT-12** | D5 Option C | **NOT TESTED — D5 Option C adopted** | `FREEBUFF-CROSS-COMPANY-ENFORCEMENT-REVIEW.md`; `TicketUpdateService.ReassignTicket`; `CrossCompanyAndCrossGroupReassignDenied`; quoted `support-group-summary.txt` | Live UI denial **not** executed; FreeBuff **pack** present — independent **sign-off not recorded as complete** in repo; no Active `CompanyId ≠ 1094` fixture |

## Live execution cases (Appsuat session 20261205-043851)

| Case | Checklist disposition | Ticket(s) | Execution evidence | Independent review | Gap / qualification |
| --- | --- | --- | --- | --- | --- |
| UAT-01 | **PASS** | IR26120018 | `…session…/UAT-01-item-level-agent-routing.md`; `screenshots/UAT-01-*.png` | Not filed in repo | — |
| UAT-02 | **PASS** | IR26120019 | `…session…/UAT-02-parent-category-agent-routing.md`; `screenshots/UAT-02-*.png` | Not filed in repo | — |
| UAT-03 | **PASS — UI evidence qualification** | SR26120014 | `…session…/UAT-03-group-routing-server-group1.md`; `UAT-03-evidence-closure-group1-unassigned.md`; related screenshots | Not filed in repo | SupportGroupId not on Ticket Detail |
| UAT-07 | **PASS** | SR26120015 | `…session…/UAT-07-sr-approval-fulfilment.md` + `UAT-07-step*.md` + screenshots | Not filed in repo | SG label UI-hidden |
| UAT-08 | **PASS — execution; independent review artifact absent** | SR26120016 | `…session…/UAT-08-rejection-with-reason.md`; `UAT-08-09-shared-sr-create.md`; `screenshots/UAT-08-*.png` | **No retained FreeBuff artifact** | Do not claim independent review complete |
| UAT-09 | **PASS — execution; independent review artifact absent** | SR26120016 | `…session…/UAT-09-empty-rejection.md`; `screenshots/UAT-09-*.png` | **No retained FreeBuff artifact** | Do not claim independent review complete |
| UAT-10 | **PASS — stopped at In Progress** | SR26120017 | `…session…/UAT-10-agent-claim-processing.md` + step files + screenshots | Not filed in repo | Resolve/Close out of case scope |
| UAT-11 | **PASS — reassignment completed; ticket remains New** | IR26120021 | `…session…/UAT-11-step1-ir-create.md`; `UAT-11-step2-switch-reassign-S522.md` + screenshots | Not filed in repo | BranchId difference not proven |
| UAT-13 | **PASS** | IR26120022 | `…session…/UAT-13-fulfilment.md` + step files + screenshots | Not filed in repo | — |
| UAT-14 | **PARTIAL — owner acceptance pending** | IR26120018–20, SR26120014 (dedicated set) | `screenshots/UAT-14-IR26120018-audit.png`; `UAT-14-IR26120019-audit.png`; `UAT-14-IR26120020-audit.png`; `UAT-14-SR26120014-audit.png` | Not filed | Dedicated UAT-14 set incomplete vs all session tickets; no UAT-14 markdown write-up |
| UAT-15 | **PARTIAL — owner acceptance pending** | Session queues / detail banners | `screenshots/UAT-15-ticket-queue-AllOpen.png`; `UAT-15-ticket-queue-PendingApprovals.png` | Not filed | UI-only; no conclusive other-tenant negative proof; no UAT-15 markdown write-up |
| UAT-16 | **PASS — count 32; privileged identity qualification** | n/a (count) | Baseline: `…formal…/uat-db-baseline-snapshot.md`. After-count: **Execution result reported in conversation; no repository evidence artifact located.** | Not filed | Server `MUMANMOAPP01\SQLEXPRESS`; DB `AnmolDristiDev`; SQL **sa/dbo**; label `ANMOLDRISTI_UAT_SQL_USER`; SELECT only; **not** least-privilege; owner exception acceptance **pending** |

## Older register cross-walk

| Older ID (`04-uat-test-register.md`) | Formal case | Note after D2/D3/D5 + Stage 1 |
| --- | --- | --- |
| IR-01…IR-05 | UAT-01, UAT-13, UAT-15 | Live evidence present for UAT-01/13; UAT-15 PARTIAL |
| SR-01…SR-06 | UAT-03, UAT-07, UAT-10, UAT-16 | Live evidence present; UAT-16 conversation after-count |
| ROUTE-01 Fail Create | UAT-06 | **Superseded** by UAT-05 per D2 — additive notice on register |
| HOD-DEFAULT blocked | UAT-05 | Unblocked by OD-04 + D2 retention of Group 3; **executed** Appsuat |
| PEER-REASSIGN-LIVE | — | Still out of scope (single Group 1 member) |
| CR-FUNC | — | Still out of scope |

## Supplementary observations (out of UAT-01–16)

Tester report `4-12-26UATITSM.docx` (SR26120011, SR26120012, SR26120013, IR26120015, IR26120017) remains **supplementary**. Not merged into formal UAT-01–16. Separate owner scope decision required.

## Status vocabulary used on the checklist

| Status | Meaning here |
| --- | --- |
| (blank) | Not yet executed by formal Appsuat tester |
| **NOT TESTED** | Waived or superseded by owner decision; rationale mandatory |
| **PASS** / **FAIL** / **BLOCKED** | Only after observed live execution (or explicit blocker still open) |
| **PARTIAL** | Observed evidence incomplete vs checklist expectation; owner acceptance pending |
| Independent review complete | Requires a **retained** review artifact in the repository — conversation claims alone are insufficient |
