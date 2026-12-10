# ITSM R7 — Closure / Resolution TAT completion note

| | |
| :--- | :--- |
| **When** | 3 December 2026 |
| **Branch** | `cursor/itsm-r6-final-approval-status-22da` @ `677a87c` |
| **Disposition** | Uncommitted. No migration applied. No deploy. |

## Approved windows

| Product label | Window | Implementation |
| :--- | :--- | :--- |
| Closure TAT | Assigned → Closed | Calculated: first assignment timestamp → `Tickets.ClosedOn` |
| Resolution TAT | In Progress → Resolved | Calculated: processing start (audit) → `Tickets.ResolvedOn` |

Pause intervals use configured `MST_SlaPolicyPauseStatus` names and
`SlaBusinessTimeCalculator.BusinessHoursBetween` (same engine as SLA clocks).
`TicketSlaClock` rows are **not** rewritten.

## Timestamp sources (inspected)

| Event | Source | Notes |
| :--- | :--- | :--- |
| Assignment start | Create-time `AssigneeCode` → `CreatedOn`; else first `TicketAuditLog` Reassignment `Unassigned` → assignee | **No `Tickets.AssignedOn` column** |
| Reassignment | Later Reassignment audits | Do **not** move Closure start |
| Processing start | First StatusChange → `In Progress`; after reopen, latest `Resolved` → `In Progress` | Not SLA Resolution `ClockStart` (create-time) |
| Resolved | `Tickets.ResolvedOn` | Set on resolve; kept on reopen |
| Closed | `Tickets.ClosedOn` | Set on Closed |

## Schema / policy gaps (no migration in this change)

| Missing capability | Why it matters | Minimal future migration (proposed only) |
| :--- | :--- | :--- |
| `itsm.Tickets.AssignedOn` `datetime NULL` | Durable first-assignment time without audit reconstruction; create-time assignee today has no Reassignment row | `ALTER TABLE itsm.Tickets ADD AssignedOn datetime NULL;` set once on first assign / create-with-assignee; never on reassignment |
| Optional `MST_SlaMetricDefinition` code `Closure` + policy targets | Only if Closure must be a polled due/breach SLA clock like Response/Resolution | Seed metric + bind clock; **not** required for calculated TAT display |
| Resolution SLA `ClockStart` at create vs In Progress | Product Resolution TAT ≠ existing Resolution SLA clock start | Do **not** overwrite live `ClockStart` without owner sign-off; keep calculated TAT separate |

## Before / after display

| Surface | Before | After |
| :--- | :--- | :--- |
| Ticket Detail meta | Labels “Response TAT” / “Resolution TAT” showing SLA clock due/stop text | Labels **Closure TAT** / **Resolution TAT** showing calculated business hours + window; SLA clock state appended as secondary “SLA …” lines |

## Files

- `AnmolDristi/ITSM/BLL/TicketTatRules.cs` (new)
- `AnmolDristi/ITSM/BLL/TicketTatService.cs` (new)
- `AnmolDristi/ITSM/UI/TicketDetail.aspx(.cs)`
- `AnmolDristi/AnmolDristi.csproj`
- `tests/ITSM.SlaTests/*` (TAT-1…8)
