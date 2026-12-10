# Deployment Order — Delta Package

**NOT APPROVED FOR EXECUTION — DISPOSABLE DATABASE VALIDATION REQUIRED**

```
01_PREFLIGHT.sql
    │
    ├─► 02_R6_SupportGroups_RESIDUAL.sql      (Tickets FK + IX only)
    ├─► 03_R8_ResolutionAttachment_DELTA.sql  (independent of R6/R7)
    ├─► 04_R7_SlaMetricSeeds_RESIDUAL.sql     (metrics only; SLA tables must exist)
    └─► 05_PhaseE_SupportMapping_RESIDUAL.sql (SupportMapping only; groups already Phase E)
            │
            ▼
    06_MigrationHistory_DELTA.sql   ← ONLY after 02–05 post-checks PASS
            │
            ▼
    07_RBAC_CreateRoles_DELTA.sql
    08_RBAC_RegisterPermissions_DELTA.sql
    09_RBAC_GrantRolePermissions_DELTA.sql
            │
            ▼
    10_AgentAssignment_Inventory_DELTA.sql   (inventory; no UserRole by default)
            │
            ▼
    21–27 seed TEMPLATES                     (blocked until owner values)
            │
            ▼
    90_POSTFLIGHT.sql
```

## Confirmation model

Each apply stage has its own `@ConfirmApply = 0` default. History has a separate confirmation after schema verification.

## Preconditions (summary)

| Before stage | Must be true |
|---|---|
| Any apply | Exact server/db; preflight hard prerequisites OK |
| 02 | SupportGroup tables + Tickets.SupportGroupId column exist |
| 03 | TicketAttachments exists |
| 04 | SLA tables + SortOrder columns exist |
| 05 | Group Phase E present; MappingRows empty or backfill-safe |
| 06 | 02–05 residuals validated |
| 07–09 | `usp_CreateRole` + `Role.CreatedBy` present |
| Seeds | Owner-approved REPLACE_* values |

## Postconditions

`90_POSTFLIGHT.sql` must fail if any residual schema, history Model, RBAC count, or required seed condition remains unmet.
