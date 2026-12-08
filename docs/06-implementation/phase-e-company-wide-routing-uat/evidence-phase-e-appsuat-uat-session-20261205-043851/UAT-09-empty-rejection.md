# UAT-09 — Empty-rejection validation (SR26120016)

| Milestone | Status |
|---|---|
| Switch User AHO445 → AHO540 | **Yes** |
| Active identity AHO540 verified | **Yes** |
| Empty Reject submitted once | **Yes** |
| Validation blocked rejection | **Yes — PASS** |
| Ticket still Pending Approval | **Yes** |
| Manager still Pending | **Yes** |
| No reject audit row | **Yes** |
| Reason entered / retry / Approve | **No** |

| Field | Value |
|---|---|
| Executed | 2026-12-05 ~05:16 IST |
| Environment | `https://appsuat.anmolindustries.com` |
| Ticket | **SR26120016** (`TicketDetail.aspx?id=112`) |
| Actor | **AHO540 (Subrat Kumar Patra)** via Switch User; original AHO445 |
| Requester | AHO445 — Kaushik Kumar Majhi |

## Identity

| Check | Observed |
|---|---|
| Home after switch | Employee Code : **AHO540** ; AHO540 : Subrat Kumar Patra |
| Banner | Impersonating: Subrat Kumar Patra (AHO540) \| Original User: Kaushik Kumar Majhi (AHO445) |
| Return to My Account | Present — **not clicked** |

## Action executed (once)

| Step | Observed |
|---|---|
| Pre-status | **Pending Approval** |
| Rejection reason field | Empty (`ContentPlaceHolder1_txtRejectionReason` value `""`; placeholder “Mandatory for rejection”) |
| Control | `ContentPlaceHolder1_btnReject` clicked once |
| UI validation | **Rejection reason is mandatory and cannot be empty or whitespace.** |

## Post-attempt state

| Field | Observed |
|---|---|
| Status | **Pending Approval** (unchanged) |
| Approval History | Manager — **Subrat Kumar Patra** — **Pending** |
| Audit Trail | Single row only: **Created** 05-Dec-2026 05:14 by Kaushik Kumar Majhi → Pending Approval (IT Head row skipped detail). **No Reject / Approval / StatusChange row.** |
| Assignee | Unassigned |
| Approve / Reject controls | Still visible |

## Evidence

| File | Content |
|---|---|
| `screenshots/UAT-09-AHO540-identity-verified.png` | AHO540 identity / impersonation after Switch User |
| `screenshots/UAT-09-SR26120016-before-empty-reject.png` | Ticket Pending Approval under AHO540 before Reject |
| `screenshots/UAT-09-SR26120016-actions-empty-reason.png` | Actions: empty Rejection Reason + Approve/Reject |
| `screenshots/UAT-09-SR26120016-empty-reject-validation.png` | Validation banner + status still Pending Approval |
| `screenshots/UAT-09-SR26120016-post-empty-reject-audit.png` | Approval Pending + audit Created-only (no rejection) |

## Verdict

**PASS** — empty rejection blocked by validation; no workflow transition recorded.

## Stop

Awaiting separate owner authorization for **UAT-08** (reject with valid reason). No further action on this ticket.
