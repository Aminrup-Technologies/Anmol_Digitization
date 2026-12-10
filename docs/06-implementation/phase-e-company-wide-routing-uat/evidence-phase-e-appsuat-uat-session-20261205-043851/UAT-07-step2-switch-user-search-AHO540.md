# UAT-07 Step 2 prep — Switch User search (AHO540)

| Field | Value |
|---|---|
| Milestone | **Switch User search completed** |
| Switch User executed | **No** |
| Active identity verified as AHO540 | **No** |
| Approval action executed | **No** |
| Executed | 2026-12-05 ~04:53 IST |
| Environment | `https://appsuat.anmolindustries.com` |

## Session verification

| Check | Observed |
|---|---|
| URL host | `appsuat.anmolindustries.com` |
| Page before search | `TicketDetail.aspx?id=111` (SR26120015) then `SwitchUser.aspx` |
| Active identity (UI) | **Kaushik Kumar Majhi** (AHO445) |
| Logout | Not performed |

## Search result

| Field | Observed |
|---|---|
| Search term | AHO540 |
| Result count | 1 |
| Employee code | **AHO540** |
| Displayed name | **Subrat Kumar Patra** |
| Status | **Active** |
| Matches ticket Manager | Yes — Manager on SR26120015 is Subrat Kumar Patra |

## Evidence

| File | Content |
|---|---|
| `screenshots/UAT-07-step2-AHO540-identity-search.png` | Switch User search: AHO540 Subrat Kumar Patra Active; header still Kaushik |

## Ready for confirmation?

**Yes** — single Active match AHO540 / Subrat Kumar Patra; session still AHO445; Switch User button **not** clicked.

## Stop

Awaiting explicit human authorization to execute Switch User to AHO540 only (then verify identity + open SR26120015; no Approve until separately authorized).
