# UAT-07 — SR approval and fulfilment

| Field | Value |
|---|---|
| Test ID | UAT-07 |
| Executed | 2026-12-05 ~04:50–05:08 IST |
| Environment | `https://appsuat.anmolindustries.com` |
| Ticket | **SR26120015** (`id=111`) |
| Result | **PASS** |

## Expected (full case)

Pending Approval → New (post-approve) → In Progress → Resolved → Closed; SupportGroupId 1 retained through approve; audits Approval + StatusChange (+ claim as applicable). Fresh SR; do not reuse Rejected SR26120009.

## Step 1 — Create (observed)

| Field | Observed |
|---|---|
| Ticket # | **SR26120015** |
| Id (URL) | `TicketDetail.aspx?id=111` |
| Request type | SR - Service Request |
| Status | **Pending Approval** |
| Title | APPSUAT-UAT-07 SR Server Windows Server Provisioning approve-fulfil-close AHO445 |
| Category path | Server > Windows > Server Provisioning |
| Taxonomy IDs posted | RequestType 2 / Category 6 / Sub 11 / Item 13; Impact 1 / Urgency 1 |
| Requester | Kaushik Kumar Majhi (AHO445) |
| Assignee (UI) | **Unassigned** |
| Approval | Manager — Subrat Kumar Patra — Pending |
| Audit | Created → Pending Approval; IT Head row skipped (employee already Manager approver) |
| Tenant | Anmol Industries Ltd |
| Created | 05-Dec-2026 04:50 |

## Steps 2–4

| Step | Actor | Action | Status |
|---|---|---|---|
| 2a | AHO540 via Switch User | Identity switch | **Done** — see `UAT-07-step2-switch-user-executed-AHO540.md` |
| 2b | AHO540 | Approve SR26120015 | **Done** — status **New**; see `UAT-07-step3-approve-SR26120015.md` |
| 3a | AHO523 | Take ownership | **Done** — see `UAT-07-step4-take-ownership-AHO523.md` |
| 3b | AHO523 | In Progress | **Done** — see `UAT-07-step5-in-progress.md` |
| 3c | AHO523 | Resolve | **Done** — see `UAT-07-step6-resolved.md` |
| 4 | AHO445 | Close | **Done** — see `UAT-07-step7-requester-close.md` |

## Evidence index

| File | Content |
|---|---|
| `screenshots/UAT-07-step1-ticket-detail-SR26120015.png` | Create: Pending Approval |
| `UAT-07-step2-switch-user-executed-AHO540.md` | Switch to AHO540 |
| `UAT-07-step3-approve-SR26120015.md` | Approve → New |
| `UAT-07-step4-take-ownership-AHO523.md` | Claim → AHO523 |
| `UAT-07-step5-in-progress.md` | New → In Progress |
| `UAT-07-step6-resolved.md` | In Progress → Resolved |
| `UAT-07-step7-requester-close.md` | Resolved → Closed |
| `screenshots/UAT-07-step7-SR26120015-Closed.png` | Final Closed header |
| `screenshots/UAT-07-step7-SR26120015-Closed-audit.png` | Full audit chain |

## Defect / observation

- SupportGroupId not labeled on Ticket Detail; Group 1 destination corroborated via AHO523 Unassigned visibility (UAT-03 closure pack) and Server path routing.
- Manager/ItHead collapse Option B: Subrat Kumar Patra = AHO540.

## Stop

UAT-07 complete.
