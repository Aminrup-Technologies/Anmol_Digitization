# Phase B — Repository reconciliation (V2)

Branch `release/itsm-project-remediation` (worktree).

## EF migration ↔ V2 DBA companion

| Capability | EF MigrationId | V2 script |
|---|---|---|
| R6 Support Groups | `202611261430000_AddSupportGroups` | `02_R6_SupportGroups_LIVE.sql` |
| R7 SortOrder + SLA | `202611262145000_AddSlaTatMonitoring` | `04_R7_SlaAndCatalog_LIVE.sql` |
| R8 AttachmentPurpose | `202611271610000_AddResolutionAttachmentPurpose` | `03_R8_ResolutionAttachment_LIVE.sql` |
| Phase E company-wide | `202612041200000_CompanyWideCategoryRouting` | `05_PhaseE_SchemaOnly_LIVE.sql` |
| History markers | (all four) | `06_MigrationHistory_LIVE.sql` |
| RBAC | none | `07` / `08` / `09` |
| Operational seeds | none | `21`–`27` templates (owner) |

## Dual-path rule

Use **V2 DBA package only**. Do not run EF `Update-Database` for the same MigrationIds. Do not run V1 package.
