# UAT-08 / UAT-09 — Shared SR create (setup only)

| Field | Value |
|---|---|
| Purpose | Fresh Pending Approval SR for UAT-09 then UAT-08 |
| Executed | 2026-12-05 ~05:14 IST |
| Actor | AHO445 (Kaushik Kumar Majhi) — no Switch User |
| Environment | `https://appsuat.anmolindustries.com` |
| Result | **Created** — Pending Approval; reject/approve **not** performed |

## Ticket

| Field | Observed |
|---|---|
| Ticket # | **SR26120016** |
| Id (URL) | `TicketDetail.aspx?id=112` |
| Request type | SR - Service Request |
| Status | **Pending Approval** |
| Title | APPSUAT-UAT-08-09 SR Server reject-empty-then-reject-with-reason AHO445 |
| Category path | Server > Windows > Server Provisioning |
| Taxonomy IDs posted | RequestType 2 / Category 6 / Sub 11 / Item 13; Impact 1 / Urgency 1 |
| Requester | Kaushik Kumar Majhi (AHO445) |
| Assignee | Unassigned |
| Pending approver | Manager — **Subrat Kumar Patra** (AHO540) — Pending |
| Audit | Created → Pending Approval; IT Head row skipped (employee already Manager approver) |
| Tenant | Anmol Industries Ltd |
| Created | 05-Dec-2026 05:14 |

## Evidence

| File | Content |
|---|---|
| `screenshots/UAT-08-09-ticket-detail-SR26120016.png` | Detail: Pending Approval, Unassigned |
| `screenshots/UAT-08-09-create-form-or-detail-SR26120016.png` | Post-create capture |
| `screenshots/UAT-08-09-SR26120016-create-audit.png` | Approval History + Created audit (if captured) |

## Not performed

- Switch to AHO540
- UAT-09 empty reject
- UAT-08 reject with reason
- Approve / claim / resolve / close

## Stop

Awaiting separate authorization for **UAT-09**.
