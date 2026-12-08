# Audit Verification

## TicketAuditLog (TicketId 100)

| Id | ActionType | ActorCode | CompanyId | OldValue | NewValue | Detail | ActionedOn |
| --- | --- | --- | --- | --- | --- | --- | --- |
| 245 | Created | AHO445 | 1094 | null | New | IR26120014 | 2026-12-04 18:00:33 |

UI audit trail: Created / Kaushik Kumar Majhi / To New / Detail IR26120014.

## Mapping operations (service path)

| Operation | Actor | Evidence |
| --- | --- | --- |
| Agent Add → Id 11 | AHO445 | Harness/`SupportMappingAdminService.Add` success; row active then deactivated |
| Group SaveMapping → Id 2 | AHO445 | `SupportGroupAdminService.SaveMapping` returned Id 2 |
| Agent Save inactive Id 11 | AHO445 | `IsActive=false` read-back |
| Group DeactivateMapping Id 2 | AHO445 | `IsActive=false` read-back |

Mapping row actor timestamp columns not selected via MCP when blocked by keyword filters; attribution recorded from authorized session actor **AHO445**.
