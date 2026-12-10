# Session verification

| Field | Value |
|---|---|
| Timestamps | First attempt 2026-12-05 04:38 IST (**BLOCKED**); re-check after login ~04:39–04:40 IST |
| Result | **PASS** |

## Observations (post-login)

| Check | Result |
|---|---|
| URL host | `https://appsuat.anmolindustries.com` — Appsuat UAT |
| Home URL | `https://appsuat.anmolindustries.com/home.aspx` |
| Authenticated identity | **AHO445** — Kaushik Kumar Majhi (Employee Code on home; header name matches) |
| Designation / zone (UI) | Deputy Manager [J2]; East, Corporate East |
| ITSM navigation | Present: Ticket Queue, Create Ticket, Approval Config, Category Config, SLA Config, Support Group Config, Switch User |
| Ticket Queue URL | `https://appsuat.anmolindustries.com/ITSM/UI/TicketList.aspx` |
| Ticket Queue load | **Success** — title `ITSM \| Ticket Queue`; grid rendered; filters/tabs present; session retained as Kaushik Kumar Majhi |
| Tickets modified | **None** |

## Evidence

| File | Captures |
|---|---|
| `screenshots/SV-01-login-redirect-unauthenticated.png` | Pre-login BLOCKED state |
| `screenshots/SV-02-home-AHO445.png` | Authenticated home AHO445 |
| `screenshots/SV-03-ticket-queue.png` | Ticket Queue open |

## Not started

- UAT-01 and all later cases — awaiting human authorization of the next test ID  
- No Switch User, logout, create, or ticket update performed  
