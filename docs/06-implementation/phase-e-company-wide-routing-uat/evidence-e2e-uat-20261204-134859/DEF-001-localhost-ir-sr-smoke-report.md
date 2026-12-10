# DEF-001 — Localhost IR/SR Creation Smoke Report

| Field | Value |
|---|---|
| Date/time | 2026-12-04 15:24–15:30 +05:30 |
| Localhost URL | http://localhost:53713 |
| Account | AHO445 : Kaushik Kumar Majhi |
| Authorization | Owner authorized IR/SR creation on AnmolDristiDev (stated = UAT DB) |
| CR | Excluded (not tested) |
| Workflow mutations | Not performed (no reassignment/rejection) |

## Build / connection identity

| Item | Value | Status |
|---|---|---|
| Project `bin\AnmolDristi.dll` SHA-256 | `ABFFCFBB926D571A4F7BD220BC15AFAD6BB35C2F84A6E3671BE910CF64D3CA6A` | Differs from candidate `5576B73C…` |
| Candidate remediation SHA-256 | `5576B73C12BDC88F0DD3F41A0FF77C7293E5F3960D061AC81F048BE4C0A44554` | Not matched by current bin |
| CreateTicket / TicketList / TicketDetail | Loaded without ItsmDbContext model exception | Observed PASS functionally |
| DbConn server | `115.112.186.71` | Recorded |
| DbConn database | `AnmolDristiDev` (owner: UAT) | Authorized for this smoke |
| Credentials | Not exposed | — |

**Note:** Smoke executed under owner DB authorization despite DLL hash ≠ prior approved candidate. Functional create succeeded; hash discrepancy remains an open release-control item.

## Results matrix

| Test ID | Scenario | Result | Evidence |
|---|---|---|---|
| IR-01 | Create IR Storage → NAS → New Shared Storage | **PASS** | `#IR26120012`, detail screenshot |
| SR-01 | Create SR Server → Windows → Server Provisioning | **PASS** | `#SR26120008`, detail screenshot |
| TL-01 | Tickets visible in Ticket Queue (My Tickets / list) | **PASS** | Both ticket numbers listed |
| RT-01 | Phase E routing (DB read-only) | **PASS** | See routing table |
| AU-01 | UI audit trail + DB `TicketAuditLog` | **PASS** | UI Created rows + DB rows |
| TN-01 | Company/tenant on ticket + audit | **PASS** | `CompanyId = 1094` on tickets and audits |

## Ticket register

| Ticket | Type | Requester | Category | AssigneeCode | SupportGroupId | Status (UI) | StatusId (DB) | CompanyId | BranchId |
|---|---|---|---|---|---|---|---|---|---|
| IR26120012 | IR | AHO445 | Storage > NAS > New Shared Storage | AHS1767 | null | New | 1 | 1094 | 6 |
| SR26120008 | SR | AHO445 | Server > Windows > Server Provisioning | null | 1 | Pending Approval | 2 | 1094 | 6 |

### Routing vs Phase E expectations

| Ticket | Expected (register) | Actual (DB) | Match |
|---|---|---|---|
| IR Storage/NAS/New Shared Storage | Assignee `AHS1767`; group null | `AHS1767`; `SupportGroupId` null | Yes |
| SR Server path | `SupportGroupId` 1; assignee null | `1`; assignee null | Yes |
| Branch reporting | Requester branch retained | `BranchId` 6 (Corporate East) | Consistent with UI Branch |

### Audit (`itsm.TicketAuditLog`, read-only)

| Ticket | ActionType | NewValue | ActorCode | CompanyId | Detail (abbrev.) |
|---|---|---|---|---|---|
| IR26120012 | Created | New | AHO445 | 1094 | IR26120012 |
| SR26120008 | Created | Pending Approval | AHO445 | 1094 | SR26120008; IT Head row skipped because that employee is already the Manager approver |

UI audit trail on both detail pages showed Created / actor Kaushik Kumar Majhi, matching DB ActorCode AHO445.

## Screenshots

- `screenshots/DEF001-IR-create-result.png`
- `screenshots/DEF001-SR-create-result.png`
- `screenshots/DEF001-MyTickets-list.png`

## Non-actions

- No schema / `__MigrationHistory` / `Update-Database` / Phase E SQL
- No source changes during this smoke
- No deploy / commit / push
- No CR, reassignment, or rejection

## Overall

**PASS** for authorized IR/SR creation smoke on localhost → AnmolDristiDev, with Phase E routing and audit verified in UI and read-only DB.

**Open item:** reconcile running DLL hash `ABFFCFBB…` with approved remediation candidate `5576B73C…` before treating the build as release-signed.
