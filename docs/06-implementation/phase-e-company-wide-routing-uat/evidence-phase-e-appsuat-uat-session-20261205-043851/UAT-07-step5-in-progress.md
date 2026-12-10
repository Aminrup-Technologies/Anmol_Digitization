# UAT-07 Step 5 — In Progress (AHO523)

| Milestone | Status |
|---|---|
| New → In Progress | **Yes** |
| Fulfilment / process note | **Not required** — not entered |
| Resolve / Close | **No** |

| Field | Value |
|---|---|
| Executed | 2026-12-05 ~05:05 IST |
| Authorization | Approve — note only if required |
| Actor | AHO523 (Dinabandhu Adhikary) |
| Environment | `https://appsuat.anmolindustries.com` |
| Ticket | **SR26120015** (`id=111`) |

## UI rule observed

Client script `itsmStatusActionSelected`: reason prompt only for Resolved / Cancelled / Reopen, or In Progress **when current status is Resolved**. From **New**, In Progress needs no note.

## Result

| Field | Observed |
|---|---|
| UI message | Status updated successfully. |
| Status | **In Progress** |
| Assignee | Dinabandhu Adhikary (AHO523) |
| Available next actions | Cancelled / On Hold / Resolved |

## Audit

| When | Action | Actor | From | To |
|---|---|---|---|---|
| 05-Dec-2026 05:05 | StatusChange | Dinabandhu Adhikary | New | In Progress |
| 05-Dec-2026 05:02 | Reassignment | Dinabandhu Adhikary | Unassigned | AHO523 |

## Evidence

| File | Content |
|---|---|
| `screenshots/UAT-07-step5-SR26120015-InProgress.png` | Header: In Progress + success |
| `screenshots/UAT-07-step5-SR26120015-InProgress-audit.png` | Audit StatusChange New → In Progress |

## Stop

Resolve and Close not authorized.
