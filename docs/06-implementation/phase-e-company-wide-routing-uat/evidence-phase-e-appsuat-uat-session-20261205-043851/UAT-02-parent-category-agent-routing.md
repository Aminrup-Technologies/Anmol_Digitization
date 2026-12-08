# UAT-02 — Parent-category agent routing

| Field | Value |
|---|---|
| Test ID | UAT-02 |
| Executed | 2026-12-05 ~04:43–04:44 IST |
| Actor | AHO445 (Kaushik Kumar Majhi) — Switch User search only; no impersonation |
| Environment | `https://appsuat.anmolindustries.com` |
| Result | **PASS** |

## Expected

IR under Network with no more-specific item agent; assignee **AHO523**; CompanyId 1094.

## Actual (observed)

| Field | Observed |
|---|---|
| Ticket # | **IR26120019** |
| Id (URL) | `TicketDetail.aspx?id=108` |
| Request type | IR - Incident Request |
| Status | **New** |
| Title | APPSUAT-UAT-02 IR Network WiFi Unable to Connect AHO445 |
| Category path | Network > Wi-Fi > Unable to Connect |
| Taxonomy IDs posted | Category 3 / Sub 5 / Item 6 |
| Requester | Kaushik Kumar Majhi (AHO445) |
| Assignee (UI name) | **Dinabandhu Adhikary** |
| Assignee EmpCode | Confirmed **AHO523** via Switch User search “AHO523 Dinabandhu Adhikary” Active |
| Support group (UI) | Not shown (individual assign) |
| Tenant | Anmol Industries Ltd |
| Audit | Created present on detail |

## Evidence

| File | Content |
|---|---|
| `screenshots/UAT-02-ticket-detail-IR26120019.png` | Detail after create |
| `screenshots/UAT-02-AHO523-identity-search.png` | AHO523 = Dinabandhu Adhikary |

## Defect / observation

None. Parent Network agent map (Id 6 → AHO523) applied for Wi-Fi / Unable to Connect leaf without item-level agent.

## Stop

UAT-02 complete. Awaiting authorization for the next test ID.
