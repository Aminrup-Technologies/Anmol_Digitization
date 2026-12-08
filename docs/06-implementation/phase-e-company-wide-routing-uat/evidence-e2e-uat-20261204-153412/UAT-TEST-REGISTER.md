# UAT Test Register — Phase E IR/SR E2E (2026-12-04 15:34)

| Test case ID | Ticket number | Ticket type | Requester | Category path | Expected route | Actual route | Expected status | Actual status | Actor | Audit verification | Result | Evidence |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| GATE-A01 | — | — | — | — | Appsuat login page loads | Login form present | Reachable | Reachable | none | N/A | **PASS** | `screenshots/GATE-appsuat-login-page.png` |
| GATE-L01 | — | — | AHO445 | — | Localhost CreateTicket loads post-DEF-001 | Form loaded; no model exception | Page usable | Page usable | AHO445 | N/A | **PASS** | `screenshots/GATE-localhost-CreateTicket-loads.png` |
| GATE-DB01 | IR26120012 / SR26120008 | IR+SR | AHO445 | (prior smoke) | Smoke rows + 32 orphans unchanged | IR/SR rows match smoke; orphans=32 | Preserved | Preserved | read-only | Prior smoke audits not re-mutated | **PASS** | `UAT-DB-VERIFICATION.md` |
| GATE-U01 | — | — | — | — | Formal appsuat E2E after remediation deploy | Blocked: remediation not confirmed on appsuat | Proceed | Stopped at deploy gate | — | — | **BLOCKED** | `UAT-EXECUTION-REPORT.md` |
| A-AUTH-* | — | — | multi | — | Direct login + Switch User + RBAC | Not run | — | — | — | — | **NOT PERFORMED** | — |
| B-IR-LIFE-* | — | IR | — | — | Full IR lifecycle | Not run | — | — | — | — | **NOT PERFORMED** | — |
| C-SR-LIFE-* | — | SR | — | — | Full SR lifecycle | Not run | — | — | — | — | **NOT PERFORMED** | — |
| D-ROUTE-* | — | — | — | — | Routing edge matrix | Not run | — | — | — | — | **NOT PERFORMED** | — |
| E-REJ-AUD-* | — | — | — | — | Rejection reason + TicketAuditLog | Not run | — | — | — | — | **NOT PERFORMED** | — |
| F-TENANT-* | — | — | — | — | Company isolation functional tests | Not run (DB read-only spot check only) | — | — | — | — | **NOT PERFORMED** | — |

## Totals

| PASS | FAIL | BLOCKED | NOT PERFORMED |
|---|---|---|---|
| 3 | 0 | 1 | 6 (grouped) / 11 scenario families if expanded |

## Preserved smoke tickets (do not reuse as new UAT cases)

| Ticket | Type | CompanyId | Notes |
|---|---|---|---|
| IR26120012 | IR | 1094 | Localhost smoke; leave intact |
| SR26120008 | SR | 1094 | Localhost smoke; leave intact |

## Prior pack (quoted; unchanged)

Quoted record: `evidence-e2e-uat-20261204-134859/UAT-REPORT.md` overall **FAIL** due to DEF-001 on appsuat under DLL `6D91AA3F…`.
