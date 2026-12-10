# UAT-07 Step 2 — Switch User executed to AHO540

| Milestone | Status |
|---|---|
| Switch User search completed | Yes (prior) |
| **Switch User executed** | **Yes** |
| **Active identity verified** | **Yes — AHO540** |
| Approval action executed | **No** |

| Field | Value |
|---|---|
| Executed | 2026-12-05 ~04:54 IST |
| Environment | `https://appsuat.anmolindustries.com` |
| From | AHO445 (Kaushik Kumar Majhi) |
| To | **AHO540 (Subrat Kumar Patra)** |

## Identity verification (observed)

| Check | Observed |
|---|---|
| Home header | Subrat Kumar Patra |
| Home heading | Employee Code : **AHO540** ; **AHO540 : Subrat Kumar Patra** |
| Impersonation banner | Impersonating: Subrat Kumar Patra (AHO540) \| Original User: Kaushik Kumar Majhi (AHO445) |
| Return to My Account | Present (not clicked) |

## Ticket check — SR26120015

| Check | Observed |
|---|---|
| URL | `TicketDetail.aspx?id=111` |
| Ticket # | **SR26120015** |
| Status | **Pending Approval** |
| Assignee | Unassigned |
| Approve / Reject controls | Visible to AHO540 — **not clicked** |

## Evidence

| File | Content |
|---|---|
| `screenshots/UAT-07-step2-AHO540-identity-verified.png` | Home after switch: AHO540 identity + impersonation banner |
| `screenshots/UAT-07-step2-SR26120015-as-AHO540-pending.png` | Ticket still Pending Approval under AHO540 |
| `screenshots/UAT-07-step2-AHO540-identity-search.png` | Prior search-only evidence |

## Stop

Awaiting separate authorization to click **Approve** on SR26120015.
