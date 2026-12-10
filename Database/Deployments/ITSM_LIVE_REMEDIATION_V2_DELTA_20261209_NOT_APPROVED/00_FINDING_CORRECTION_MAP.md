# Finding → Correction Map (Delta)

**Source:** `docs/06-implementation/ITSM_LIVE_SCHEMA_RECONCILIATION_20261209.md`  
**Revalidated (read-only LIVE MCP, 2026-12-09):** residuals unchanged.

| Finding | LIVE evidence (revalidated) | Delta correction | Stage |
|---|---|---|---|
| Tickets.SupportGroupId FK missing | FK MISSING | Add EF FK `FK_itsm.Tickets_itsm.MST_SupportGroup_SupportGroupId` | `02_R6_*` |
| Tickets IX_SupportGroupId missing | IX MISSING | `CREATE INDEX IX_SupportGroupId` | `02_R6_*` |
| Support Group tables already exist | Present | **Do not recreate** | Preflight refuse if absent |
| SLA tables + SortOrder present | Present | Preserve; no table DDL | `04` / preflight |
| Metric seeds missing | MetricDefRows = 0 | Insert Response/Resolution global defs | `04_R7_*` |
| AttachmentPurpose absent | MISSING | Column + DF + CK + filtered UX | `03_R8_*` |
| TicketAttachments rows | 0 | Preserve; default Create | `03` |
| SupportGroup Phase E partial/complete | IsCompanyDefault PRESENT; group uniques present | **Do not re-apply** | `05` prerequisite |
| MST_SupportMapping pre-Phase E | CompanyId MISSING; BranchId NOT NULL; no UIX | CompanyId + null BranchId + indexes | `05_PhaseE_*` |
| SupportMapping rows | 0 | Safe empty backfill path; fail if unresolved | `05` |
| History R6/R7/R8/PhaseE missing | 0 rows | Insert with .resx Target Models | `06` after schema |
| ITSM roles/permissions absent | Absent | RoleKey/PermissionKey RBAC | `07`–`09` |
| Operational seeds zero | Status/catalog 0 | Templates only | `21`–`27` |
| App source incompatible with LIVE | Report | Out of scope for this package | — |

## Explicit non-corrections

- No UserRole assignments in default path.
- No ITSM_Manager blanket approval grants (WHO-1 Option A).
- No invented SLA policy/calendar/target values.
- No `AddCatalogDisplayOrder` history row (not in release chain).
- No modifications to V1 or V2 package directories.
