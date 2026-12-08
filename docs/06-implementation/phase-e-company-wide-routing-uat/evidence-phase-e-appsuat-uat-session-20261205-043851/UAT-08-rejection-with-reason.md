# UAT-08 — Rejection with mandatory reason (SR26120016)

| Milestone | Status |
|---|---|
| Active identity AHO540 | **Yes** |
| Reject with authorized reason once | **Yes** |
| Status → Rejected | **Yes — PASS** |
| Reason retained in audit / approval history | **Yes** |
| Further workflow actions | **No** |

| Field | Value |
|---|---|
| Executed | 2026-12-05 ~05:18 IST |
| Environment | `https://appsuat.anmolindustries.com` |
| Ticket | **SR26120016** (`TicketDetail.aspx?id=112`) |
| Actor | **AHO540 (Subrat Kumar Patra)** via Switch User; original AHO445 |
| Prerequisite | UAT-09 PASS (empty reject blocked; no transition) |
| Rejection reason submitted | `UAT validation — request rejected for workflow testing.` |

## Pre-submit

| Check | Observed |
|---|---|
| Banner | Impersonating: Subrat Kumar Patra (AHO540) \| Original User: Kaushik Kumar Majhi (AHO445) |
| Status | **Pending Approval** |
| Manager approval | Pending |
| Reason field exact match | Yes (55 chars) |
| Control | `ContentPlaceHolder1_btnReject` clicked once |

## Post-reject result

| Field | Observed |
|---|---|
| UI message | **Ticket rejected.** |
| Status | **Rejected** |
| Approval History | Manager — **Subrat Kumar Patra** — Rejected on 05-Dec-2026 05:18 |
| Reason shown under approval | `UAT validation — request rejected for workflow testing.` |
| Audit | **Rejection** — Subrat Kumar Patra — Pending Approval → Rejected — detail = same reason |
| Prior audit | Created 05:14 by Kaushik Kumar Majhi → Pending Approval |
| SLA | Closure/Resolution TAT **Stopped** 05-Dec-2026 05:18 · Rejected |
| Assignee | Unassigned |

## Evidence

| File | Content |
|---|---|
| `screenshots/UAT-08-SR26120016-reason-filled-pre-reject.png` | Reason filled; still Pending before submit |
| `screenshots/UAT-08-SR26120016-rejected-detail.png` | Header: Rejected + “Ticket rejected.” under AHO540 |
| `screenshots/UAT-08-SR26120016-rejected-status.png` | Status Rejected confirmation |
| `screenshots/UAT-08-SR26120016-rejected-audit.png` | Approval History + Audit Trail with reason |

## Verdict

**PASS** — rejection with mandatory reason succeeded; transition and actor recorded; reason retained.

## Stop

No further action on SR26120016. Awaiting separate authorization for remaining Phase E cases.
