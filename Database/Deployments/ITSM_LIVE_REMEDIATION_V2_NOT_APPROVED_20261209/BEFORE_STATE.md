# Quoted record from V1 package (not re-captured)

# LIVE Before-State Inventory (read-only)

Captured via `user-AnmolDristi-LIVE-Reader` on **2026-12-09 ~15:48 IST**.

## Identity

| Field | Value |
|---|---|
| @@SERVERNAME | MUMANMOAPP01\SQLEXPRESS |
| DB_NAME() | AnmolDristi |
| SUSER_SNAME | sa |
| ProductVersion | 15.0.2000.5 |
| Edition | Express Edition (64-bit) |
| ProductLevel | RTM |
| compatibility_level | 140 |

## itsm.__MigrationHistory (5)

1. 202608120550515_InitialItsmSchema  
2. 202608201200000_AddTicketAuditLog  
3. 202608210700000_AddTicketCompanyId  
4. 202608220132564_AddBranchLegacyId  
5. 202608240451107_AddApprovalConfiguration  

## itsm tables present (17) — ApproxRows

__MigrationHistory 5; MST_ApprovalConfiguration 0; MST_Category 0; MST_Impact 0; MST_Item 0; MST_Priority 0; MST_PriorityMatrix 0; MST_RequestType 0; MST_SubCategory 0; **MST_SupportMapping 0**; MST_TicketStatus 0; MST_Urgency 0; TicketApprovals 0; TicketAttachments 0; TicketAuditLog 0; TicketComments 0; Tickets 0.

## Missing objects (expected by approved release)

- itsm.MST_SupportGroup / Member / GroupMapping  
- itsm.Tickets.SupportGroupId  
- SLA set (MST_Sla*, TicketSlaClock, TicketSlaMonitorEvent)  
- TicketAttachments.AttachmentPurpose  
- SortOrder on Category/SubCategory/Item  
- SupportMapping.CompanyId (+ Phase E columns)  
- SupportGroup.IsCompanyDefault  

## RBAC

| Metric | Value |
|---|---|
| dbo.Role rows | 17 (no ITSM_*) |
| ITSM RoleKeys | 0 |
| dbo.Permission | 40 |
| ITSM-like PermissionKeys | 0 |
| dbo.RolePermission | 92 |
| dbo.UserRole | 958 |
| Duplicate (UserId,RoleId) | 0 |

## CompanyId 1094 / identity

| CompanyId | UserRows | ActiveRows |
|---|---|---|
| NULL | 279 | 247 |
| 0 | 17 | 17 |
| 1094 | 4358 | 4305 |

`dbo.MST_Branch`: 40 rows; columns Id, Branch_Description, Branch_ID, VMS_Menu — **no CompanyId**.

## Mapping duplicates / orphans

`itsm.MST_SupportMapping` row count **0** — no duplicate active mappings; no orphan agent codes in mapping table.

