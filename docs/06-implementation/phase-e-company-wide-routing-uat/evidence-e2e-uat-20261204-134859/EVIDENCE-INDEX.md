# Evidence Index — ITSM Phase E E2E Controlled UAT

| Evidence ID | File | Captures |
|---|---|---|
| A-01 | `screenshots/A-01-login-page.png` | UAT login page accessible |
| H-01 | `screenshots/H-01-AHO445-home.png` | AHO445 authenticated home / ITSM admin menu |
| H-02 | `screenshots/H-02-switch-user-click.png` | Switch User search page |
| H-03 | `screenshots/H-03-search-AHO526.png` | Search result AHO526 Rituparna Chakraborty Active |
| H-04 | `screenshots/H-04-switched-AHO526-home.png` | Impersonation banner + effective AHO526 identity |
| H-05 | `screenshots/H-05-returned-AHO445.png` | Return to AHO445 / admin menus restored |
| B-01 | `screenshots/B-01-CreateTicket-server-error.png` | CreateTicket.aspx ItsmDbContext model error |
| B-02 | `screenshots/B-02-TicketList-server-error.png` | TicketList.aspx same EF model error |
| G-01 | `screenshots/G-01-SupportGroupConfig-server-error.png` | SupportGroupConfig.aspx same EF model error |
| G-02 | `screenshots/G-02-CategoryConfig-server-error.png` | CategoryConfig.aspx same EF model error |

Notes:
- Incorrect URL `/ITSM/UI/TicketQueue.aspx` returns HTTP 404 (menu correctly points to `TicketList.aspx`).
- Phase notes: `00-phase-a-baseline.md`, `01-execution-log.md`
- Final report: `UAT-REPORT.md`
