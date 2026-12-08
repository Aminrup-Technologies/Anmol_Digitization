# UAT-07 Step 4 prep — Switch User search (AHO523)

| Milestone | Status |
|---|---|
| Switch User search completed (AHO523) | **Yes** |
| Switch User executed to AHO523 | **No** |
| Active identity verified as AHO523 | **No** |
| Claim / process action | **No** |

| Field | Value |
|---|---|
| Executed | 2026-12-05 ~04:56–04:57 IST |
| Environment | `https://appsuat.anmolindustries.com` |

## Navigation note

| Check | Observed |
|---|---|
| As AHO540 | `SwitchUser.aspx` → **Access Denied** (not authorized for Switch User) |
| Return to My Account | Used (authorized for navigation) → back to **AHO445 / Kaushik Kumar Majhi** |
| Search performed as | AHO445 |

## Search result

| Field | Observed |
|---|---|
| Current identity | **Kaushik Kumar Majhi (AHO445)** — unchanged |
| Search term | AHO523 |
| Result count | 1 |
| Employee code | **AHO523** |
| Displayed name | **Dinabandhu Adhikary** |
| Status | **Active** |
| Switch User button | Present — **not clicked** |

## Evidence

| File | Content |
|---|---|
| `screenshots/UAT-07-step4-AHO523-identity-search.png` | Search: AHO523 Dinabandhu Adhikary Active |
| `screenshots/UAT-07-step4-returned-AHO445-for-switch-user.png` | Post–Return to My Account as AHO445 (if captured) |

## Ready for confirmation?

**Yes** — single Active match AHO523 / Dinabandhu Adhikary; session still AHO445.

## Stop

Awaiting explicit authorization to execute Switch User → AHO523 only (then verify identity + open SR26120015 New; no Claim until separately authorized).
