# UAT-10 Steps 2–3 — Switch User AHO540 + Approve SR26120017

| Milestone | Status |
|---|---|
| Switch User AHO445 → AHO540 | **Yes** |
| Active identity AHO540 | **Yes** |
| Approve once | **Yes** |
| Claim / In Progress | **No** |

| Field | Value |
|---|---|
| Executed | 2026-12-05 ~05:46 IST |
| Environment | `https://appsuat.anmolindustries.com` |
| Actor | AHO540 (Subrat Kumar Patra) via Switch User; original AHO445 |
| Ticket | **SR26120017** (`TicketDetail.aspx?id=113`) |

## Identity

| Check | Observed |
|---|---|
| Banner | Impersonating: Subrat Kumar Patra (AHO540) \| Original User: Kaushik Kumar Majhi (AHO445) |
| Home EmpCode | AHO540 |

## Post-approve result

| Field | Observed |
|---|---|
| UI message | Ticket approved successfully. |
| Status | **New** |
| Assignee | **Unassigned** |
| Approval History | Manager — Subrat Kumar Patra — Approved on 05-Dec-2026 05:46 |
| Audit | Approval: Pending → Approved |
| Audit | StatusChange: Pending Approval → New |
| Prior audit | Created 05:45 by Kaushik Kumar Majhi → Pending Approval |

## Evidence

| File | Content |
|---|---|
| `screenshots/UAT-10-SR26120017-approved-New.png` | Header: New + success under AHO540 |
| `screenshots/UAT-10-SR26120017-approve-audit.png` | Approval History + Audit Trail |

## Stop

Awaiting authorization for Return → Switch User **AHO523** and **Take ownership** (then separately In Progress).
