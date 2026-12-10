# UAT-10 Step 4 — Take ownership (AHO523)

| Milestone | Status |
|---|---|
| Return to AHO445 | **Yes** |
| Switch User → AHO523 | **Yes** |
| Take ownership once | **Yes** |
| In Progress | **No** |

| Field | Value |
|---|---|
| Executed | 2026-12-05 ~05:47 IST |
| Actor | AHO523 (Dinabandhu Adhikary) via Switch User; original AHO445 |
| Environment | `https://appsuat.anmolindustries.com` |
| Ticket | **SR26120017** (`TicketDetail.aspx?id=113`) |
| Control | `ContentPlaceHolder1_btnTakeOwnership` — clicked once |

## Result

| Field | Observed |
|---|---|
| Banner | Impersonating: Dinabandhu Adhikary (AHO523) \| Original User: Kaushik Kumar Majhi (AHO445) |
| UI message | You are now the assignee. |
| Status | **New** (unchanged) |
| Assignee before | Unassigned |
| Assignee after | **Dinabandhu Adhikary** |
| EmpCode (audit) | **AHO523** |
| Take ownership button | Gone after claim |

## Audit

| When | Action | Actor | From | To | Detail |
|---|---|---|---|---|---|
| 05-Dec-2026 05:47 | Reassignment | Dinabandhu Adhikary | Unassigned | AHO523 | Accepted |
| 05-Dec-2026 05:46 | Approval / StatusChange | Subrat Kumar Patra | … | New | |
| 05-Dec-2026 05:45 | Created | Kaushik Kumar Majhi | | Pending Approval | SR26120017 |

## Evidence

| File | Content |
|---|---|
| `screenshots/UAT-10-SR26120017-owned-by-AHO523.png` | New + assignee Dinabandhu + success |
| `screenshots/UAT-10-SR26120017-ownership-audit.png` | Reassignment Unassigned → AHO523 |

## Stop

Awaiting separate authorization for **In Progress** only (no Resolve/Close).
