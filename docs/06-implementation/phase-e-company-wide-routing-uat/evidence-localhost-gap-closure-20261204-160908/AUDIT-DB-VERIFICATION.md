# Audit / DB Verification — Gap-Closure Localhost Pack

Environment: `AnmolDristiDev` @ `115.112.186.71` · CompanyId **1094** · Read-only MCP `user-AnmolDristi-UAT-Reader`.

## Identity baselines

| Item | Value |
| --- | --- |
| DLL SHA-256 | `ABFFCFBB926D571A4F7BD220BC15AFAD6BB35C2F84A6E3671BE910CF64D3CA6A` |
| DisableDatabaseInitializer | True |
| Pre MaxTicketId | 98 |
| Post MaxTicketId | 99 (SR26120010 only) |
| Orphan unassigned pre/post | **32 / 32** |

## OD-07 Fail Create

| Assertion | Result |
| --- | --- |
| No new ticket | PASS (Max Id stayed 98 until SR create) |
| No GAP-OD07 title row | PASS (0 rows) |
| No approvals/audits for TicketId > 98 before SR | PASS |
| Orphans unchanged | PASS |

## SR26120010 final header

| Column | Value |
| --- | --- |
| TicketNumber | SR26120010 |
| StatusId / Name | 5 / Closed |
| RequesterCode | AHO445 |
| AssigneeCode | AHO523 |
| SupportGroupId | 1 |
| CompanyId | 1094 |

## TicketApprovals (TicketId = 99)

| Id | ApprovalLevel | ApproverCode | ApprovalStatus |
| --- | --- | --- | --- |
| 57 | Manager | AHO540 | Approved |

## TicketAuditLog (TicketId = 99) — observed

| Id | ActionType | OldValue | NewValue | ActorCode | Detail | CompanyId | ActionedOn (UTC) |
| --- | --- | --- | --- | --- | --- | --- | --- |
| 238 | Created | null | Pending Approval | AHO445 | SR26120010; IT Head row skipped because that employee is already the Manager approver. | 1094 | 2026-12-04 16:12:26 |
| 239 | Approval | Pending | Approved | AHO540 | null | 1094 | 2026-12-04 16:15:12 |
| 240 | StatusChange | Pending Approval | New | AHO540 | null | 1094 | 2026-12-04 16:15:12 |
| 241 | Reassignment | Unassigned | AHO523 | AHO523 | Accepted | 1094 | 2026-12-04 16:18:06 |
| 242 | StatusChange | New | In Progress | AHO523 | null | 1094 | 2026-12-04 16:19:13 |
| 243 | StatusChange | In Progress | Resolved | AHO523 | GAP-OD08 fulfilment complete: Windows Server provisioning request completed in controlled localhost UAT. | 1094 | 2026-12-04 16:21:07 |
| 244 | StatusChange | Resolved | Closed | AHO445 | null | 1094 | 2026-12-04 16:22:57 |

All audit rows CompanyId **1094**. No writes performed by the verifier.
