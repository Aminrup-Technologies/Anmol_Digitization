# UAT-07 Step 4 — Take ownership (AHO523)

| Milestone | Status |
|---|---|
| Take ownership executed | **Yes — once** |
| Resolve / close / fulfilment notes | **No** |

| Field | Value |
|---|---|
| Executed | 2026-12-05 ~05:02 IST |
| Actor | AHO523 (Dinabandhu Adhikary) via Switch User; original AHO445 |
| Environment | `https://appsuat.anmolindustries.com` |
| Ticket | **SR26120015** (`TicketDetail.aspx?id=111`) |
| Control | `ContentPlaceHolder1_btnTakeOwnership` — clicked once |

## Result

| Field | Observed |
|---|---|
| UI message | You are now the assignee. |
| Status | **New** (unchanged) |
| Assignee | **Dinabandhu Adhikary** |
| EmpCode (audit) | **AHO523** |
| Take ownership button | No longer visible after claim |

## Audit

| When | Action | Actor | From | To | Detail |
|---|---|---|---|---|---|
| 05-Dec-2026 05:02 | Reassignment | Dinabandhu Adhikary | Unassigned | AHO523 | Accepted |
| 05-Dec-2026 04:55 | Approval | Subrat Kumar Patra | Pending | Approved | |
| 05-Dec-2026 04:55 | StatusChange | Subrat Kumar Patra | Pending Approval | New | |
| 05-Dec-2026 04:50 | Created | Kaushik Kumar Majhi | | Pending Approval | SR26120015 |

## Evidence

| File | Content |
|---|---|
| `screenshots/UAT-07-step4-SR26120015-owned-by-AHO523.png` | Header: New + assignee Dinabandhu |
| `screenshots/UAT-07-step4-SR26120015-ownership-audit.png` | Audit: Reassignment Unassigned → AHO523 Accepted |
| `screenshots/UAT-07-step4-SR26120015-take-ownership-ready.png` | Pre-click (prior) |

## Stop

No In Progress / Resolve / Close. Awaiting next authorization.
