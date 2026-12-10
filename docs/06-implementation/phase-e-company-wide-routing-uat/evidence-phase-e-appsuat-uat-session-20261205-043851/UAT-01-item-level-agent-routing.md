# UAT-01 — IR creation and item-level agent routing

| Field | Value |
|---|---|
| Test ID | UAT-01 |
| Executed | 2026-12-05 ~04:41–04:43 IST |
| Actor | AHO445 (Kaushik Kumar Majhi) — session retained; Switch User search only (no impersonation) |
| Environment | `https://appsuat.anmolindustries.com` |
| Result | **PASS** |

## Expected

Ticket created; AssigneeCode **AHS1767**; SupportGroupId null; CompanyId 1094; status New; taxonomy Storage / NAS / New Shared Storage; IR only.

## Actual (observed)

| Field | Observed |
|---|---|
| Ticket # | **IR26120018** |
| Id (URL) | `TicketDetail.aspx?id=107` |
| Request type | IR - Incident Request |
| Status | **New** |
| Title | APPSUAT-UAT-01 IR Storage NAS New Shared Storage AHO445 |
| Category path | Storage > NAS > New Shared Storage |
| Requester | Kaushik Kumar Majhi (AHO445) |
| Assignee (UI name) | **Ajay Kumar** |
| Assignee EmpCode | Confirmed **AHS1767** via Switch User search result “AHS1767 Ajay Kumar” Active (no switch performed) |
| Support group (UI) | Not shown / individual assignee — consistent with SupportGroupId null |
| Tenant | Anmol Industries Ltd |
| Branch | Corporate East |
| Audit | Created → New by Kaushik Kumar Majhi; detail IR26120018 |
| CR | Not used |

## Evidence

| File | Content |
|---|---|
| `screenshots/UAT-01-create-form-ready.png` | Create form before submit |
| `screenshots/UAT-01-ticket-detail-IR26120018.png` | Detail after create |
| `screenshots/UAT-01-ticket-detail-IR26120018-confirm.png` | Detail reconfirm |
| `screenshots/UAT-01-AHS1767-identity-search.png` | AHS1767 = Ajay Kumar (search only) |

## Defect / observation

None. Item-level map to AHS1767 observed via assignee name + identity search correlation.

## Stop

UAT-01 complete. Awaiting authorization for the next test ID.
