# ITSM LIVE DB Deployment Package — NOT APPROVED FOR EXECUTION

**Worktree:** `Anmol_Digitization_itsm_project_remediation`  
**Branch:** `release/itsm-project-remediation` @ `ff504f935a665450b3f32eb5a833f8bc968ed1d0`  
**Primary checkout:** preserved (`cursor/itsm-phase1b-controlled-uat-consolidated`)  
**Inspection IST:** 2026-12-09 ~15:48 (fresh MCP read-only; not prior preflight reuse)

## Target lock

| Item | Value |
|---|---|
| Server | `MUMANMOAPP01\SQLEXPRESS` |
| Database | `AnmolDristi` |
| Edition | Express Edition (64-bit) / 15.0.2000.5 RTM |
| Compatibility | 140 |
| Login observed | `sa` |
| Approved CompanyId | **1094** |

## Before-state (fresh)

See `BEFORE_STATE.md`.

Highlights: MigrationHistory stops at `AddApprovalConfiguration`. Missing R6/R7/R8/Phase E objects. Zero ITSM RoleKeys / PermissionKeys. All `itsm` operational tables empty (0 tickets, 0 mappings, 0 categories). `itsm.MST_SupportMapping` (not `dbo`) has 0 rows — no duplicate mapping survivors to choose. `dbo.MST_Branch` has **no** `CompanyId` column.

## Chosen path: DBA scripts only (no EF Update-Database)

Do **not** also run EF `Update-Database` for the same objects. Insert `__MigrationHistory` only after postflight verifies each step.

## Recommended execution order

Chronology matches EF `MigrationId` (preferred over R6→R8→R7):

| Step | Script | Notes |
|---|---|---|
| 0 | `01_PREFLIGHT.sql` | Refuse wrong server/db; inventory |
| 1 | `02_R6_SupportGroups_LIVE.sql` | Uses R6 companion body |
| 2 | `04_R7_SlaAndCatalog_LIVE.sql` | Guarded; R7 source is **not** fully idempotent |
| 3 | `03_R8_ResolutionAttachment_LIVE.sql` | Idempotent COL_LENGTH guards |
| 4 | `05_PhaseE_SchemaOnly_LIVE.sql` | **Schema only** — UAT data cutover removed |
| 5 | `06_MigrationHistory_LIVE.sql` | After schema post-checks PASS |
| 6 | `07_RBAC_CreateRoles_LIVE.sql` | RoleKey lookup / create |
| 7 | `08_RBAC_RegisterPermissions_LIVE.sql` | Permission keys only |
| 8 | `09_RBAC_GrantRolePermissions_LIVE.sql` | Grants by RoleKey; Phase1B without `USE AnmolDristiDev` |
| 9 | `10_AgentAssignment_Prerequisites_LIVE.sql` | Read-only inventory + **owner-filled** grants (disabled) |
| 10 | `90_POSTFLIGHT.sql` | Full validation |

`99_ROLLBACK_COMPENSATION.md` — compensating ops (no silent delete of mappings).

## Explicit non-goals of this package

- No catalog/SLA/group **seed data** for CompanyId 1094 (empty LIVE; owner must authorize seeds separately).
- No UserRole grants until owner names employee codes.
- No application IIS deploy.
- Do **not** run `AnmolDristi/Database/itsm_company_wide_category_routing.sql` as-is (UAT fingerprint / B0704 / AHO085 / Group 1–2 assertions).

## Ambiguities stopped (not invented)

1. Phase E UAT data path vs empty LIVE → schema-only script prepared; routing data = separate decision.  
2. `MST_Branch` has no CompanyId → tenant isolation uses `UserMaster`/`Tickets`/`SupportGroup.CompanyId`.  
3. Agent codes for Company 1094 → owner must supply.  
4. Whether Express `AnmolDristi` is production LIVE → owner already confirmed in this task.  
5. Empty `MST_Category` / statuses → app create-ticket path remains unsupported until catalog seed authorized.
