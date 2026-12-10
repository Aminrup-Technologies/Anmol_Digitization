# Phase B — Repository reconciliation (worktree)

Branch `release/itsm-project-remediation` @ `ff504f93…`

## EF migration ↔ DBA companion

| Capability | EF MigrationId | DBA companion | LIVE package step |
|---|---|---|---|
| R6 Support Groups + Tickets.SupportGroupId | `202611261430000_AddSupportGroups` | `itsm_r6_support_groups.sql` | `02_*` |
| R7 SortOrder + SLA tables | `202611262145000_AddSlaTatMonitoring` | `itsm_r7_AddSlaTatMonitoring_from_AddSupportGroups.sql` | `04_*` |
| R7 SLA permission keys | (same / app) | `itsm_r7_sla_tat.sql` | folded into `08`/`09` |
| R8 AttachmentPurpose | `202611271610000_AddResolutionAttachmentPurpose` | `itsm_r8_resolution_attachment.sql` | `03_*` |
| Phase E company-wide | `202612041200000_CompanyWideCategoryRouting` | `itsm_company_wide_category_routing.sql` (**UAT data**) | `05_*` **schema-only LIVE** |
| RBAC roles | none | RoleList / `usp_CreateRole` | `07_*` |
| Permission register | none | `itsm_navigation_permissions.sql`, `ITSM_TicketView_Permission.sql`, category, phase1b keys | `08_*` |
| RolePermission grants | none | `itsm_role_permissions.sql`, category, phase1b, r7_sla | `09_*` |

## Dual-path rule

Use **DBA LIVE package only**. Do not run EF `Update-Database` for the same MigrationIds.

## Scripts that must not be executed twice

| Artifact | Reason |
|---|---|
| `04_R7_*` / R7 source CREATE TABLE | Not IF-guarded; wrapper refuses if `MST_SlaCalendar` exists |
| `05_PhaseE_*` | Refuses if `IsCompanyDefault` present |
| `itsm_company_wide_category_routing.sql` | UAT assertions — **do not run on LIVE** |
| `09d_SOURCE_*_HAS_DEV_USE.sql` | Contains `USE AnmolDristiDev` — use `09_*` instead |
| History `06_*` | Only after schema verify; idempotent IF NOT EXISTS |

## Gate 1 dependency

Code: `ItsmAgentRoleLookup` / `ItsmAgentEligibilityRules` — requires RoleKey `ITSM_Agent` + Active + `CompanyId` match. Schema package alone does not create UserRole rows (`10_*`).
