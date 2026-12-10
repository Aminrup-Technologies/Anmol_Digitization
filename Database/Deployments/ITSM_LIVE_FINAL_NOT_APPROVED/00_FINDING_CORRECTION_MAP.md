# Finding → Correction Map (FINAL)

**NOT APPROVED FOR EXECUTION**  
**Source:** `docs/06-implementation/ITSM_LIVE_SCHEMA_RECONCILIATION_20261209.md` (quoted)  
**Consolidates:** V2 DELTA residual sequence with strengthened validations

| Finding | LIVE evidence (quoted) | FINAL correction | Stage |
|---|---|---|---|
| Tickets.SupportGroupId FK missing | FK MISSING | Add EF FK; validate enabled+trusted | `02_R6_*` |
| Tickets IX_SupportGroupId missing | IX MISSING | Create non-unique `IX_SupportGroupId(SupportGroupId)` | `02_R6_*` |
| Support Group tables already exist | Present | Do not recreate | Preflight refuse if absent |
| SLA tables + SortOrder present | Present | Preserve; no table DDL | `04` / preflight |
| Metric seeds missing | MetricDefRows = 0 | Insert Response/Resolution global active defs | `04_R7_*` |
| AttachmentPurpose absent | MISSING | Column + DF + CK (trusted) + filtered UX | `03_R8_*` |
| TicketAttachments rows | 0 | Preserve count/IDs | `03` |
| SupportGroup Phase E present | IsCompanyDefault + group uniques present | Do not re-apply | `05` prerequisite |
| MST_SupportMapping pre-Phase E | CompanyId MISSING; BranchId NOT NULL | Columns + null BranchId + indexes/FK | `05_PhaseE_*` |
| FB-04 CompanyId ALTER after indexes | Disposable Msg 5074/4922 | `ALTER COLUMN CompanyId NOT NULL` **before** CompanyId indexes | `05_PhaseE_*` |
| FB-01/02/03 ungated batches after `GO` | FreeBuff static | Temp-table gate on every mutating/post-check batch | `02`–`06` |
| FB-05 stale/mid-refusal gate | FreeBuff static | Drop gate first; invalidate gate before mid-script `RETURN` | `02`–`06` |
| Blind BranchId index drops | Risk | Drop only SupportMapping BranchId FK + obsolete `IX_BranchId`; refuse other BranchId-keyed indexes | `05` |
| Partial Phase E “already applied” | Risk | Full column/index/FK checklist; partial FAIL | `05` |
| SupportMapping rows | 0 | Unambiguous CompanyId=1094 backfill only; refuse null/ambiguous/cross-tenant | `05` |
| History R6/R7/R8/PhaseE missing | 0 rows | Insert with `.resx` Target Models after schema PASS | `06` |
| Empty Model history | Forbidden | Refuse `Model = 0x`; never overwrite empty rows | `06` |
| ITSM roles/permissions absent | Absent | `usp_CreateRole` + PermissionKey + grants | `07`–`09` |
| WHO-1 Option A | Manager policy | `ITSM_Manager` off; no blanket approval grants | `07`/`09` |
| Operational seeds zero | Status/catalog 0 | Templates only; operational BLOCKED in postflight | `20`/`21`–`27`/`90` |
| App source incompatible with LIVE | Report | Out of scope for this package | — |

## Explicit non-corrections

- No UserRole assignments in default path.
- No invented SLA policy/calendar/target/group/status values.
- No `AddCatalogDisplayOrder` history row (not in release chain).
- No modifications to V1, V2, or V2 DELTA package directories.
- No LIVE or disposable execution during authoring.
