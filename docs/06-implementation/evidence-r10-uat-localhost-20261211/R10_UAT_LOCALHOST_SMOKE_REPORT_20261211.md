# ITSM R10 — Authorized UAT Localhost Smoke Report

**Date:** 2026-12-11  
**Mode:** Localhost IIS Express against UAT only  
**Verdict:** Core SR/CR/IR/auth/rejection paths **PASS**. Three scenarios **BLOCKED** by approved-data limits.

## Environment

| Item | Value |
|---|---|
| Repo | `D:\PersonalRnD\AminrupWorks\Anmol_Digitization` |
| Branch | `Aug26_AILWorks_AmimnrupSupport` |
| HEAD | `4bc1456dfed32d486522131d8d0c517b2ebcdf4b` |
| URL | `http://localhost:53713/` |
| IIS physical path | `...\Anmol_Digitization\AnmolDristi` (via `.vs\config\applicationhost.config`) |
| DbConn server | `115.112.186.71` |
| DbConn database | `AnmolDristiDev` (UAT) |
| CompanyId | **1094** |
| Auth mode | SQL Authentication (credentials not recorded) |
| Host login | AHO445 (Switch User for role actors) |
| IT Head config | AHO540 |

## Tickets created / used

| Ticket | Id | Purpose | Final status |
|---|---|---|---|
| SR26120030 | 142 | Same-employee dual role (AHO445 → RM=IT Head AHO540) | New (both Approved) |
| SR26120031 | 143 | Distinct RM AHO450 + ItHead AHO540 | New (both Approved) |
| IR26120033 | 144 | IR flag-driven (no approvals) | New; 0 approval rows |
| SR26120032 | 145 | Rejection reason + audit | Rejected |
| CR26120010 | 146 | CR ItHead-only | New (ItHead Approved) |
| SR26120029 | 141 | Pre-existing Batch-A fixture for auth negatives (inspect) | Pending Approval (unchanged) |

CR create required a temporary ApprovalConfig **Visible on Create** enable for CR; restored to hidden after the CR smoke.

## Results by test case

| # | Case | Result | Evidence |
|---|---|---|---|
| — | ApprovalConfig mandatory UI | **PASS** | SR both Mandatory (disabled); CR Manager “Not used”, IT Head Mandatory (disabled); IR flag-driven |
| — | CreateTicket visibility | **PASS** | Default: IR+SR only; CR hidden. After temp enable: CR appears |
| 1 | SR distinct RM + IT Head | **PASS** | SR26120031: Manager AHO450 + ItHead AHO540; sequential approve → New |
| 2 | SR same employee both roles | **PASS** | SR26120030: two distinct AHO540 rows; Manager first then ItHead; stayed Pending after first |
| 3 | CR ItHead only | **PASS** | CR26120010: exactly one ItHead row; approve → New |
| 4 | Missing Reporting Manager fail-safe | **BLOCKED** | No CompanyId 1094 Active user with empty ReportingManagerCode; master data not altered |
| 5 | Missing active IT Head fail-safe | **BLOCKED** | Would require deactivating IT Head config; not authorized |
| 6 | IR flag-driven | **PASS** | IR26120033: Status New; ApprovalCount 0 |
| 7 | Requester cannot approve | **PASS** | AHS1312 on SR26120029: Actions = Cancelled only; no Approve |
| 8 | Unmapped cannot approve | **PASS** | AHO523 on SR26120029: Reassign/Override only; no Approve |
| 9 | Assignee without ApproverCode | **PARTIAL** | Covered directionally by unmapped agent surface (AHO523); dedicated assignee fixture not exercised |
| 10 | IT Head before Manager | **PASS** | AHO540 on SR26120029: **no Approve** while Manager AHO450 Pending. Note: Reject control was visible (Approve correctly suppressed) |
| 11 | Cross-company deny | **BLOCKED** | No Active MST_UserMaster row with CompanyId ≠ 1094; LocalDB suite covers isolation |
| 12 | Rejection reason + audit | **PASS** | Empty reject refused (“mandatory…”); with reason → Rejected; Manager Rejected + sibling ItHead closed; audit Rejection row |
| 13 | Detail Approve visibility vs execution | **PASS** | AHO450 saw Approve on 143 and successfully approved Manager; AHO540 saw Approve after Manager cleared |

## Observations

1. Final approval without assignee transitions to **New** (not In Progress) — consistent with R6/`FinalApprovalStatusRules` for unassigned group-queue tickets (`SupportGroupId=3`, null `AssigneeCode`). Detail: `R10_STATUS_TRANSITION_NOTE_20261211.md`.
2. On SR26120029, IT Head (AHO540) had **Reject** visible while Manager pending and **Approve** hidden. Approve gate matches R10; Reject visibility is noted for owner review.
3. No schema/migrations/LIVE connections/commits/pushes in this smoke.

## Incomplete UAT coverage (explicit)

| Scenario | Status | Reason |
|---|---|---|
| Missing Reporting Manager | **BLOCKED** | No Active CompanyId 1094 user with empty `ReportingManagerCode`; master data not altered |
| Missing active IT Head | **BLOCKED** | Would require deactivating IT Head config; not authorized |
| Cross-company authorization | **BLOCKED** | No Active `MST_UserMaster` with CompanyId ≠ 1094 in UAT sample; LocalDB isolation covered separately |
| Full assignee-without-ApproverCode | **PARTIAL** | Directional unmapped-agent surface (AHO523) only; dedicated assignee fixture not exercised |

## Build and automated tests (observed this R10 session)

| Check | Result |
|---|---|
| `AnmolDristi` Release (MSBuild 14) | PASS (exit 0) |
| `AnmolDristi` Debug (IIS Express bin) | PASS (exit 0) |
| `ITSM.ApprovalRulesTests` | PASS |
| `ITSM.SlaTests` | PASS |
| `ITSM.ApprovalSeedingIntegrationTests` (LocalDB) | PASS (13 cases) |

## Independent review disposition

| Review | Disposition | Artifact |
|---|---|---|
| FreeBuff plan second review (2026-11-27) | PASS WITH CONDITIONS | `docs/itsm-r8-r10-freebuff-second-review.md` |
| FreeBuff independent review of R10 corrective implementation | **ACCEPT** (owner consolidation brief 2026-12-11) | No dedicated ACCEPT file found in-repo at pack time |

## Additive consolidation note (2026-12-11)

Pack index and readiness summary: `INDEX.md`, `R10_RELEASE_READINESS_20261211.md`. Outstanding owner decisions remain **Pending** in `docs/itsm-r8-r10-owner-decision-register.md` except WHO-1 (Confirmed) and R8-1-RULE / R8-6 as already dated there.

## Working tree

HEAD unchanged. Pre-existing R10 dirty/untracked files preserved. Owner-managed `Web.config` remains on UAT `AnmolDristiDev`. This folder added for evidence only. No commit/push/deploy.
