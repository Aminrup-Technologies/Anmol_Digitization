# Audit & DB Verification — Localhost E2E 2026-12-04

Access: MCP `user-AnmolDristi-UAT-Reader` read-only against `AnmolDristiDev`. No SQL writes.

## Connection identity

| Item | Value |
|---|---|
| Server | 115.112.186.71 |
| Database | AnmolDristiDev |
| CompanyId under test | 1094 |

## IR26120013

| Field | Value |
|---|---|
| Id | 97 |
| TicketNumber | IR26120013 |
| RequestTypeId | 1 |
| Final StatusId/Name | 5 / Closed |
| CompanyId | 1094 |
| BranchId | 6 |
| RequesterCode | AHO526 |
| Final AssigneeCode | S522 |
| SupportGroupId | null |
| Category/Item | CategoryId 3, SubCategoryId 5, ItemId 6 |

### Audit trail

| ActionType | OldValue | NewValue | ActorCode | Detail | CompanyId |
|---|---|---|---|---|---|
| Created | null | New | AHO526 | IR26120013 | 1094 |
| StatusChange | New | In Progress | AHO523 | null | 1094 |
| Reassignment | AHO523 | S522 | AHO523 | LOCALHOST-E2E reassign AHO523 to S522 same company | 1094 |
| StatusChange | In Progress | Resolved | S522 | LOCALHOST-E2E resolution: WiFi connectivity restored after AP reset. | 1094 |
| StatusChange | Resolved | Closed | AHO526 | null | 1094 |

UI and DB status transitions consistent.

## SR26120009

| Field | Value |
|---|---|
| Id | 98 |
| TicketNumber | SR26120009 |
| RequestTypeId | 2 |
| Final StatusId/Name | 8 / Rejected |
| CompanyId | 1094 |
| BranchId | 6 |
| RequesterCode | AHO526 |
| AssigneeCode | null |
| SupportGroupId | 1 |
| Category/Item | CategoryId 6, ItemId 13 |

### Approvals (at rejection)

Manager AHO420 and ItHead AHO540 were Pending before rejection; rejection by AHO540 terminalized ticket (status Rejected).

### Audit trail

| ActionType | OldValue | NewValue | ActorCode | Detail | CompanyId |
|---|---|---|---|---|---|
| Created | null | Pending Approval | AHO526 | SR26120009 | 1094 |
| Rejection | Pending Approval | Rejected | AHO540 | LOCALHOST-E2E rejection: insufficient business justification for provisioning | 1094 |

## Smoke tickets (unchanged)

| TicketNumber | StatusId | AssigneeCode | SupportGroupId |
|---|---|---|---|
| IR26120012 | 1 | AHS1767 | null |
| SR26120008 | 2 | null | 1 |

## Orphans

`COUNT` where AssigneeCode IS NULL AND SupportGroupId IS NULL = **32** (unchanged).

## Tenant isolation

All new ticket and audit rows observed with CompanyId **1094**. No cross-company audit rows for these tickets.
