# UAT-03 — Group routing (Server → Group 1)

| Field | Value |
|---|---|
| Test ID | UAT-03 |
| Executed | 2026-12-05 ~04:45 IST |
| Actor | AHO445 (Kaushik Kumar Majhi) — Switch User search only; no impersonation |
| Environment | `https://appsuat.anmolindustries.com` |
| Result | **PASS** (UI-observable criteria) |

## Expected

SR under Server / Windows / Server Provisioning; `SupportGroupId` = **1**; Assignee null at create; SR may be **Pending Approval** first. Not auto-assigned to an individual unless approval/claim path sets it. CompanyId 1094.

## Actual (observed)

| Field | Observed |
|---|---|
| Ticket # | **SR26120014** |
| Id (URL) | `TicketDetail.aspx?id=109` |
| Request type | SR - Service Request |
| Status | **Pending Approval** |
| Title | APPSUAT-UAT-03 SR Server Windows Server Provisioning AHO445 |
| Category path | Server > Windows > Server Provisioning |
| Taxonomy IDs posted | RequestType 2 / Category 6 / Sub 11 / Item 13; Impact 1 / Urgency 1 |
| Requester | Kaushik Kumar Majhi (AHO445) |
| Assignee (UI) | **Unassigned** |
| Support group (UI) | Not shown on Ticket Detail (same as UAT-01/02); Id **1** not rendered in browser |
| Approval | Manager — Subrat Kumar Patra — Pending |
| Audit | Created → Pending Approval; detail notes IT Head row skipped (employee already Manager approver) |
| Tenant | Anmol Industries Ltd |
| Created | 05-Dec-2026 04:45 |

## Evidence

| File | Content |
|---|---|
| `screenshots/UAT-03-ticket-detail-SR26120014.png` | Detail after create: Pending Approval, Unassigned, Server path |

## Defect / observation

- Ticket Detail does not display SupportGroupId / group name. Session is authenticated-browser-only (no DB read), so SupportGroupId = 1 is **not directly confirmed** in UI; PASS rests on: Server parent taxonomy posted, assignee null, Pending Approval allowed, no individual auto-assign.
- No CR; no mapping/orphan edits.

## Evidence closure (2026-12-05 ~05:00 IST)

As **AHO523** (Group 1): SR26120014 **present** on Unassigned (Pending Approval, Unassigned). Take ownership not clicked. Detail: `UAT-03-evidence-closure-group1-unassigned.md`.

## Stop

UAT-03 create + closure evidence complete.
