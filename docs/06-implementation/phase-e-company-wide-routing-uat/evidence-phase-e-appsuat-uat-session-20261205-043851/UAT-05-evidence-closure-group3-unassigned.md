# UAT-05 Evidence Closure — IR26120020 Group 3 unassigned queue

| Field | Value |
|---|---|
| Executed | 2026-12-05 ~04:58 IST |
| Environment | `https://appsuat.anmolindustries.com` |
| Ticket | **IR26120020** (`TicketDetail.aspx?id=110`) |
| Assessment | **PASS** (UI-observable Group 3 unassigned-queue membership) |

## Active identity

| Check | Observed |
|---|---|
| Identity | **Kaushik Kumar Majhi (AHO445)** |
| Impersonation | None (already AHO445; no Switch User / Return required) |
| Expected Group 3 member | AHO445 — matches |

## Unassigned queue

| Check | Observed |
|---|---|
| Page | `ITSM/UI/TicketList.aspx` — tab **Unassigned** |
| Search | `IR26120020` |
| Present | **Yes** — 1 ticket(s) |
| Row | IR26120020 · New · Assignee **Unassigned** · Software · Corporate East · Created 05-Dec-2026 04:47 |
| Timestamp (footer) | ~4:58:23 AM |

## Ticket detail — Take Ownership

| Check | Observed |
|---|---|
| Status | **New** |
| Assignee | **Unassigned** |
| Take ownership | **Visible** (`ContentPlaceHolder1_btnTakeOwnership`) — **not clicked** |
| Reassign agent list (corroboration) | AHO523, AHO445, AHO004, B0704, AHO540 — matches known Group 3 membership |
| Support group name / Id on detail | Still not rendered as a labeled field |
| Timestamp (footer) | ~4:58:35 AM |

## Evidence

| File | Content |
|---|---|
| `screenshots/UAT-05-closure-unassigned-queue-IR26120020.png` | Unassigned tab + search hit |
| `screenshots/UAT-05-closure-take-ownership-visible-IR26120020.png` | Actions: Take ownership visible |

## Assessment rationale

PASS because AHO445 (documented Group 3 member) sees IR26120020 on **Unassigned**, detail shows **New / Unassigned**, and **Take ownership** is offered. SupportGroupId=3 label remains UI-hidden; group membership is corroborated by reassign candidate set matching IT-HOD Group members.

## Stop

No Take Ownership / assign / status change performed.
