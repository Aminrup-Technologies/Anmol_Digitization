# UAT-13 Step 2 — Switch User → AHO523 (identity only)

| Milestone | Status |
|---|---|
| Switch User → AHO523 | **Yes** |
| Impersonation banner verified | **Yes** |
| Open / claim / status change on IR26120022 | **No** |

| Field | Value |
|---|---|
| Executed | 2026-12-05 ~10:03 IST |
| Environment | `https://appsuat.anmolindustries.com` |
| From | AHO445 (Kaushik Kumar Majhi) |
| To | **AHO523 (Dinabandhu Adhikary)** |
| Page after switch | `home.aspx` |

## Observed result

| Field | Observed |
|---|---|
| Banner | Impersonating: Dinabandhu Adhikary (AHO523) \| Original User: Kaushik Kumar Majhi (AHO445) |
| Home EmpCode | **AHO523** |
| Display name | Dinabandhu Adhikary |
| Toast | Regular Success / Welcome Back!! |

## Evidence

| File | Content |
|---|---|
| `screenshots/UAT-13-AHO523-identity-verified.png` | Impersonation banner AHO523 / original AHO445 + home profile |

## Stop

Identity verified only. Awaiting separate authorization before opening IR26120022 or any workflow action.
