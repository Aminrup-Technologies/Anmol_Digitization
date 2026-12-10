# Permission inventory — ITSM Admin (AHO445)

**Package:** `ITSM_LIVE_ADMIN_AHO445_NOT_APPROVED`  
**NOT APPROVED FOR EXECUTION**  
**Evidence HEAD:** `4e4846f8fd673916a90be6fd3bdd707d55abab80`

## Method

Enumerated every ITSM UI page under `AnmolDristi/ITSM/UI/`, Master navigation ControlIds, `HasPermission` / `RequirePermission` / `SessionHasPermission` string literals, and companion SQL under `AnmolDristi/Database/itsm_*permissions*.sql`. No new permission keys were invented beyond repository evidence.

## ITSM UI pages (complete set at HEAD)

| Page | Authorization evidence | Permission key(s) |
| --- | --- | --- |
| `TicketList.aspx` | Queue / Approvals tabs | `ITSM.Queue.View`, `ITSM.Approval.View` |
| `CreateTicket.aspx` | Session gate only; nav ControlId | `UI.ITSM_CreateTicket.View` (nav); module always shown |
| `TicketDetail.aspx` | `HasPermission("ITSM.Ticket.View")` | `ITSM.Ticket.View` |
| `DownloadAttachment.ashx` | `SessionHasPermission(..., "ITSM.Ticket.View")` | `ITSM.Ticket.View` |
| `ApprovalConfig.aspx` | `ITSM.ApprovalConfig.Manage` | `ITSM.ApprovalConfig.Manage` + nav `UI.ITSM_ApprovalConfig.View` |
| `CategoryConfig.aspx` | Category manage + group mapping | `ITSM.CategoryConfig.Manage`, `ITSM.ApprovalConfig.Manage` + nav `UI.ITSM_CategoryConfig.View` |
| `SlaConfig.aspx` | Manage on every action | `ITSM.SlaConfig.Manage` (+ Master menu gate same key; `UI.ITSM_SlaConfig.View` registered for ApplyUiPermissions) |
| `SupportGroupConfig.aspx` | **Reuses** ApprovalConfig manage | `ITSM.ApprovalConfig.Manage` (no dedicated UI.*.View key — `Dristi.Master.cs` L281–288) |

## Master navigation (`Dristi.Master` / `.cs`)

| ControlId | Visibility |
| --- | --- |
| `ITSM_Module` | Forced visible for authenticated users; key `UI.ITSM_Module.View` still registered |
| `ITSM_TicketList` | Forced visible; key `UI.ITSM_TicketList.View` |
| `ITSM_CreateTicket` | Forced visible; key `UI.ITSM_CreateTicket.View` |
| `ITSM_ApprovalConfig` | `ApplyUiPermissions` → `UI.ITSM_ApprovalConfig.View` |
| `ITSM_CategoryConfig` | `ApplyUiPermissions` → `UI.ITSM_CategoryConfig.View` |
| `ITSM_SlaConfig` | Forced gate on `ITSM.SlaConfig.Manage` |
| `ITSM_SupportGroupConfig` | Forced gate on `ITSM.ApprovalConfig.Manage` |

## Required keys for ITSMAdmin (12)

| # | PermissionKey | Why required for Admin |
| ---: | --- | --- |
| 1 | `UI.ITSM_Module.View` | Sidebar module ControlId |
| 2 | `UI.ITSM_TicketList.View` | Ticket queue nav ControlId |
| 3 | `UI.ITSM_CreateTicket.View` | Create ticket nav ControlId |
| 4 | `UI.ITSM_ApprovalConfig.View` | Approval config nav |
| 5 | `UI.ITSM_SlaConfig.View` | SLA nav ControlId (ApplyUiPermissions) |
| 6 | `UI.ITSM_CategoryConfig.View` | Category config nav |
| 7 | `ITSM.Ticket.View` | Ticket detail + attachment download |
| 8 | `ITSM.ApprovalConfig.Manage` | Approval admin **and** Support Group admin **and** category↔group mapping |
| 9 | `ITSM.SlaConfig.Manage` | SLA admin + Master menu |
| 10 | `ITSM.CategoryConfig.Manage` | Category hierarchy admin |
| 11 | `ITSM.Queue.View` | My Queue / All Open |
| 12 | `ITSM.Approval.View` | Pending Approvals tab |

## Explicit non-keys

| Candidate | Finding |
| --- | --- |
| `UI.ITSM_SupportGroupConfig.View` | **Not implemented.** Support Group menu/page use `ITSM.ApprovalConfig.Manage`. |
| Separate mapping permission | Category↔group mapping requires both Category + ApprovalConfig Manage. |
| Agent-only keys beyond Admin set | None required for Admin completeness. |

**Verdict:** Repository evidence shows **exactly these 12 keys** are necessary and sufficient for every implemented ITSM admin/feature page. No additional ITSM PermissionKey literals exist in application authorization checks at this HEAD.
