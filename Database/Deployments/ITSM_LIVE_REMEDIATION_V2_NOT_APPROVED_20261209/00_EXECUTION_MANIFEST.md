# Execution manifest — NOT APPROVED FOR EXECUTION

**Target:** `MUMANMOAPP01\SQLEXPRESS` / `AnmolDristi`  
**Tenant:** CompanyId 1094  
**Confirmation:** every apply script requires `@ConfirmApply = 1` (default `0`).  
**Rule:** one stage at a time; stop on any unexpected row count or RAISERROR; no silent continuation.

| Stage | File | Depends on | Notes |
|---|---|---|---|
| 0 | `01_PREFLIGHT.sql` | — | Identity + inventory; hard-fail if `usp_CreateRole` / `Role.CreatedBy` missing |
| 1 | `02_R6_SupportGroups_LIVE.sql` | 0 | Support groups + `Tickets.SupportGroupId` |
| 2 | `03_R8_ResolutionAttachment_LIVE.sql` | 0 | AttachmentPurpose; preserves rows |
| 3 | `04_R7_SlaAndCatalog_LIVE.sql` | 0 | SortOrder + 12 SLA tables; no history write |
| 4 | `05_PhaseE_SchemaOnly_LIVE.sql` | 1 | Company-wide schema; refuses if mappings > 0 |
| 5 | `06_MigrationHistory_LIVE.sql` | 1–4 post-checks | Real Model blobs from `.resx` |
| 6 | `07_RBAC_CreateRoles_LIVE.sql` | 0 | `usp_CreateRole`; fail-closed |
| 7 | `08_RBAC_RegisterPermissions_LIVE.sql` | 6 | Permission keys only |
| 8 | `09_RBAC_GrantRolePermissions_LIVE.sql` | 6–7 | Fail if grants incomplete |
| 9 | `10_AgentAssignment_Prerequisites_LIVE.sql` | 6–8 | Inventory; no user grants by default |
| 10 | Owner seed templates `21`–`27` | 1–8 | **Separate approval**; no invented values |
| 11 | `90_POSTFLIGHT.sql` | 1–10 | Fails if schema/history/RBAC/seeds/tenant checks fail |

Backup **before stage 1**. Restore backup is preferred recovery.

## Explicitly do not run

- V1 package scripts under `ITSM_LIVE_NOT_APPROVED_20261209/`
- `itsm_company_wide_category_routing.sql` (UAT-bound)
- `09d_SOURCE_*_HAS_DEV_USE.sql` (`USE AnmolDristiDev`)
- EF `Update-Database` for MigrationIds recorded by stage 5
