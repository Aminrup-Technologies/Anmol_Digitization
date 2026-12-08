# OD-03 / OD-08 — Fresh SR Approval and Fulfilment

| Field | Value |
| --- | --- |
| Test ID | OD-03 / OD-08 |
| Ticket | **SR26120010** (`Tickets.Id` = 99) |
| Do not reuse | SR26120009 (Rejected) — not used |
| Requester | AHO445 (Kaushik Kumar Majhi) |
| ReportingManagerCode (expected) | AHO540 |
| Manager approver | AHO540 (Subrat Kumar Patra) |
| Support group (expected) | Group 1 |
| Claim agent | AHO523 (Dinabandhu Adhikary) |
| Catalog | SR → Server → Windows → Server Provisioning |
| CompanyId | 1094 |
| Result | **PASS** |

## Approval-chain note (documented, not a block)

Assessment Option B expected Manager AHO540. Observed:

- One `TicketApprovals` row: Level **Manager**, Approver **AHO540**, initially Pending → Approved.
- Create audit Detail: `IT Head row skipped because that employee is already the Manager approver.`
- Chain matches controlled path (single Manager approve by AHO540). No discrepancy requiring stop.

## Sequence and evidence

| Step | Actor | Expected | Actual | UI |
| --- | --- | --- | --- | --- |
| 1 Create | AHO445 | Pending Approval; Group 1; Manager AHO540 | Status Pending Approval; `SupportGroupId=1`; approval Manager AHO540 Pending | `ui-od03-sr-created-pending.png` |
| 2 Approve | AHO540 | Approved → New (unassigned group) | Approval Approved; Status New; Assignee null; Group 1 | `ui-od03-sr-approved-new.png` |
| 3 Claim | AHO523 | Take ownership → Assignee AHO523 | Reassignment Unassigned→AHO523 (Accepted) | `ui-od08-sr-claimed.png` |
| 4 Fulfil | AHO523 | In Progress | New → In Progress | `ui-od08-sr-in-progress.png` |
| 5 Resolve | AHO523 | Resolved + summary | In Progress → Resolved with OD-08 summary | `ui-od08-sr-resolved.png` |
| 6 Close | AHO445 (requester) | Closed | Resolved → Closed | `ui-od08-sr-closed.png` |

## Routing / status summary

| | Expected | Actual |
| --- | --- | --- |
| Routing | Group 1; no direct assignee at create | `SupportGroupId=1`, `AssigneeCode` null at create |
| After approve | New / group queue | Status New, Group 1, unassigned |
| After claim | AHO523 | `AssigneeCode=AHO523` |
| Terminal | Closed | StatusId 5 Closed |

No SQL bypass of approval or ticket tables. All transitions via UI workflow.
