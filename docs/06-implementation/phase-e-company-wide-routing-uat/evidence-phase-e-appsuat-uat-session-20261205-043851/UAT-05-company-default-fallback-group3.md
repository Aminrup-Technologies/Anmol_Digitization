# UAT-05 — IT-HOD Group company-default fallback

| Field | Value |
|---|---|
| Test ID | UAT-05 |
| Executed | 2026-12-05 ~04:47 IST |
| Actor | AHO445 (Kaushik Kumar Majhi) — no Switch User / logout |
| Environment | `https://appsuat.anmolindustries.com` |
| Result | **PASS** (UI-observable criteria; see also evidence-closure pack) |

## Expected

IR on unmapped leaf (Software / Other Applications / Password Reset; OD-05 agent map Id 11 & group map Id 2 remain inactive). Ticket created; `SupportGroupId` = **3** (IT-HOD Group); assignee empty; status New (group queue). **Not** Fail Create while company default active. CompanyId 1094.

## Actual (observed)

| Field | Observed |
|---|---|
| Ticket # | **IR26120020** |
| Id (URL) | `TicketDetail.aspx?id=110` |
| Request type | IR - Incident Request |
| Status | **New** |
| Title | APPSUAT-UAT-05 IR Software Password Reset company-default Group3 AHO445 |
| Category path | Software > Other Applications > Password Reset |
| Taxonomy IDs posted | RequestType 1 / Category 2 / Sub 3 / Item 4; Impact 1 / Urgency 1 |
| Requester | Kaushik Kumar Majhi (AHO445) |
| Assignee (UI) | **Unassigned** |
| Support group (UI) | Not shown on Ticket Detail; Id **3** not rendered in browser |
| Fail Create | **Did not occur** — create succeeded |
| Audit | Created → New; detail IR26120020 |
| Tenant | Anmol Industries Ltd |
| Created | 05-Dec-2026 04:47 |

## Evidence

| File | Content |
|---|---|
| `screenshots/UAT-05-ticket-detail-IR26120020.png` | Detail after create: New, Unassigned, Software path |

## Defect / observation

- Ticket Detail does not display SupportGroupId / group name. Session is authenticated-browser-only (no DB read), so SupportGroupId = 3 is **not directly confirmed** in UI; PASS rests on: unmapped leaf posted, create succeeded (not Fail Create), assignee null, status New.
- OD-05 maps not reactivated; Group 3 company default not cleared; no CR.

## Evidence closure (2026-12-05 ~04:58 IST)

Independent queue check as AHO445: IR26120020 **present** on Unassigned; Take ownership **visible** (not clicked). Detail: `UAT-05-evidence-closure-group3-unassigned.md`.

## Stop

UAT-05 create + closure evidence complete. Awaiting authorization for the next test ID.
