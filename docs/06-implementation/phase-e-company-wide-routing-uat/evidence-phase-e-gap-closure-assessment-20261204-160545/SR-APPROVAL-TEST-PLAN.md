# SR Approval & Fulfilment — Controlled Test Plan

## Current evidence (`SR26120009`)

| Fact | Source |
|---|---|
| Request type SR | `MST_RequestType` Id 2: `RequiresManagerApproval=true`, `RequiresItHeadApproval=true` |
| Requester | AHO526 |
| Manager row | **AHO420** — because `MST_UserMaster.ReportingManagerCode` for AHO526 = **AHO420** (`TicketService` seeds Manager from Reporting Manager) |
| IT Head row | **AHO540** — from active `MST_ApprovalConfiguration.ItHeadApproverCode` |
| Why ItHead could Reject but not Approve | `TicketDetailService`: `CanApprove` false when actor is ITHead **and** Manager still Pending; `TicketUpdateService.ApproveTicket` enforces “Manager approval must be completed before IT Head can approve.” Reject is allowed for any pending approver row. |
| Ticket terminal state | **Rejected** by AHO540 — **do not reuse for approve/fulfilment** |

## Expected sequence after Manager approval (code)

1. Manager approves → if IT Head still Pending → status remains **Pending Approval** (partial); audit `Approval` → `Approved (partial)`.
2. IT Head approves → no remaining Pending → status becomes **New** (unassigned) or **In Progress** (if assignee set) per `FinalApprovalStatusRules`; `SupportGroupId` retained; **no auto-assign**.
3. For Server route: `SupportGroupId=1`, assignee null → post-approval **New**.
4. Fulfilment: only active members of group 1 may claim/process. Observed membership: **AHO523 only** (`IsTeamLeader=true`).

## Dependency type

**Access / account coverage** (not a code defect). Manager AHO420 is outside the controlled UAT account list.

## Required owner authorization

Choose **one** of:

| Option | Authorization | What it proves |
|---|---|---|
| **A (recommended for 2-level)** | Add **AHO420** to controlled UAT credentials for Switch User / direct login | Full Manager → IT Head sequence with requester AHO526 (or any whose RM is AHO420) |
| **B (controlled-only, 1-level)** | No new accounts — use requester whose RM is **AHO540** (same as IT Head) | Manager-only path: `skipDuplicateItHead` collapses to single AHO540 Manager row (observed pattern for AHO445/AHO523/B0704) |
| **C** | Change HR Reporting Manager or IT Head config | **Not recommended** — permission/config mutation |

## New ticket required?

**Yes.** `SR26120009` is Rejected. Create a **new** SR under owner-authorized `AnmolDristiDev` test creation.

### Proposed Option B ticket (no AHO420)

| Step | Actor | Action | Expected |
|---|---|---|---|
| 1 | AHO445 (or AHO523) | Create SR Server > Windows > Server Provisioning | Pending Approval; SupportGroupId 1; Manager=AHO540; IT Head row **skipped** (duplicate) |
| 2 | AHO540 | Approve | Status → **New**; group 1 retained; audit Approval + StatusChange |
| 3 | AHO523 | Open ticket; claim/assign self or process as group TL | In Progress |
| 4 | AHO523 | Resolve with resolution text | Resolved |
| 5 | Original requester | Close | Closed |

### Proposed Option A ticket (full 2-level)

| Step | Actor | Action | Expected |
|---|---|---|---|
| 1 | AHO526 | Create same Server SR | Manager AHO420 + IT Head AHO540 Pending |
| 2 | AHO420 | Approve | Still Pending Approval; partial approval audit |
| 3 | AHO540 | Approve | New + group 1 |
| 4–6 | AHO523 → requester | Fulfil / resolve / close | Same as Option B |

## Risk / rollback

- Creates additional test tickets only; no schema/config change.
- Do not mutate `SR26120008` / `SR26120009` / smoke IR.
- If wrong Switch User identity selected, abandon ticket; do not SQL-fix status.

## Blocks Phase E closure?

**Yes for complete SR approval+fulfilment acceptance.** Rejection path already evidenced. Phase E routing for SR group path is evidenced; **lifecycle after approval is not**.
