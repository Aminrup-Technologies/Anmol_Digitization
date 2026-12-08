# UAT-11 Step 2 — Switch User AHO523 + Reassign S522

| Milestone | Status |
|---|---|
| Switch User → AHO523 | **Yes** |
| Identity verified AHO523 | **Yes** |
| Reassign → S522 with reason | **Yes** |
| Resolve / Close | **No** |

| Field | Value |
|---|---|
| Executed | 2026-12-05 ~05:52–05:53 IST |
| Environment | `https://appsuat.anmolindustries.com` |
| Actor | AHO523 (Dinabandhu Adhikary) via Switch User; original AHO445 |
| Ticket | **IR26120021** (`TicketDetail.aspx?id=114`) |
| Reassign target | **S522** — Tinku Kumar Roy (present in agent list; preferred over AHO085) |
| Reason | APPSUAT-UAT-11 same-company reassign AHO523 to S522 controlled UAT |

## Observed result

| Field | Observed |
|---|---|
| Banner | Impersonating: Dinabandhu Adhikary (AHO523) \| Original User: Kaushik Kumar Majhi (AHO445) |
| Pre-reassign assignee | Dinabandhu Adhikary (AHO523) |
| Post-reassign assignee | **Tinku Kumar Roy** (S522) |
| Status | **New** (unchanged) |
| Toast | Ticket reassigned successfully. |
| Audit | 05-Dec-2026 05:53 Reassignment Dinabandhu Adhikary AHO523 → S522 (reason as posted) |

## Evidence

| File | Content |
|---|---|
| `screenshots/UAT-11-AHO523-identity-verified.png` | Impersonation banner AHO523 / original AHO445 |
| `screenshots/UAT-11-IR26120021-reassigned-S522.png` | Header: New + assignee Tinku Kumar Roy + success toast |
| `screenshots/UAT-11-IR26120021-reassign-audit.png` | Audit: Reassignment AHO523 → S522 |

## Stop

UAT-11 create + same-company reassign complete. No Resolve/Close. IR26120018/19 untouched.
