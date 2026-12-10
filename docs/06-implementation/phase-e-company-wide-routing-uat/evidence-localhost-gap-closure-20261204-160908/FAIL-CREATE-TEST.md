# OD-07 — Fail Create Test

| Field | Value |
| --- | --- |
| Test ID | OD-07 |
| Ticket number | **None** (create blocked) |
| Requester / acting account | AHO445 (Kaushik Kumar Majhi) |
| Catalog path | IR → Software → Other Applications → Password Reset |
| Impact / Urgency | Low / Low |
| Title attempted | `GAP-OD07 Fail Create Software Password Reset` |
| Expected routing | No agent map, no group map, no company-default → Fail Create |
| Actual routing | Fail Create (no ticket persisted) |
| Expected status | No ticket |
| Actual status | No ticket |
| Result | **PASS** |

## UI evidence

- Pre-create form: `ui-od07-pre-create.png`
- Error after Create Ticket: `ui-od07-fail-create-error.png`
- Observed message:

> No eligible support agent, support group, or company default group is configured for this category. Configure ITSM routing before creating the ticket. Reference: CT-6B82C82C

- No success toast; form remained on Create Ticket with selections intact.

## Read-only DB evidence (post-attempt)

| Check | Baseline | After | Result |
| --- | --- | --- | --- |
| `MAX(Tickets.Id)` | 98 | 98 | No insert |
| Title like `%GAP-OD07%` | — | 0 | No orphan title |
| Approvals with `TicketId > 98` | — | 0 | No partial approval |
| Audits with `TicketId > 98` | — | 0 | No partial audit |
| Orphan unassigned (`AssigneeCode` NULL AND `SupportGroupId` NULL) | 32 | 32 | Unchanged |

## Verdict

Fail Create behaves safely: clear failure message, no ticket, no orphan, no misleading success, no partial approval/audit rows, historical orphans unchanged.
