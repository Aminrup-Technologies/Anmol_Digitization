# FreeBuff / independent-review finding → V2 correction map

Sources (quoted):  
- `docs/06-implementation/ITSM_LIVE_SCHEMA_REMEDIATION_REVIEW.md` (F-01…F-25)  
- `docs/06-implementation/ITSM_LIVE_NOT_APPROVED_20261209_REVIEW.md` (package-absent BLOCKED items; requirements 1–12)  
- Defects observed in V1 package `ITSM_LIVE_NOT_APPROVED_20261209/`

| Finding / defect | Severity | V2 correction |
|---|---|---|
| Package absent at review time (BLOCKED 1–12) | — | V2 package delivered in remediation worktree; V1 preserved |
| F-04 R7 unguarded CREATE / second run | High | `04_*` IF OBJECT_ID per table; metric/FK guards; post-check |
| R7 SortOrder same-batch Msg 207 | High | ALTER / UPDATE separated by `GO` |
| R7 embeds history INSERT | High | History removed from R7; owned by `06_*` |
| F-05 / F-20 Phase E UAT-bound | Critical | Schema-only LIVE; CompanyId 1094; no UAT fingerprints/deactivations |
| Phase E same-batch CompanyId refs | High | ADD column + `GO` before backfill / NOT NULL |
| Phase E missing `IX_ItemId` | High | Created in `05_*` |
| Phase E BranchId FK `LIKE '%BranchId%'` | High | Column-based FK detect/drop/recreate |
| Phase E silent mapping risk | Critical | Refuse if MappingRows > 0; no deactivate/delete |
| F-10 / Model = 0x in V1 `06_*` | High | Real `.resx` Model blobs; refuse empty Model |
| AddCatalogDisplayOrder ambiguity | Med | Not in chain; documented in `00_MIGRATION_HISTORY_STRATEGY.md` |
| F-07 role creation missing | High | `07_*` via `usp_CreateRole`; LIVE signature verified read-only |
| Role.CreatedBy unknown | High | Preflight + `07_*` verify column before use |
| F-21 grants fail open | Med | `08_*`/`09_*` fail if keys/grants missing |
| F-06 `USE AnmolDristiDev` | High | Not present in V2 executable scripts |
| F-08 / F-09 partial schema vs Gate 1 | Critical | Order doc requires R6+R7+R8+PhaseE before app |
| F-13 double-application rule | Med | Dual-path forbidden in manifest |
| Agent UserRole unapproved | High | `10_*` inventory only; no assignments |
| `@ConfirmApply` / wrong DB | High | All apply scripts guarded |
| Seed data invented | — | Templates only; `20_SEED_PREREQUISITES.md` |
| Incomplete executable rollback | — | Prefer backup restore; no fake rollback SQL |
| F-01 R6 vs EF indexes incomplete in V1 | Med | V2 R6 adds all EF indexes; batch-safe Tickets FK |
| F-02 R8 | — | Retained guarded path; row-count preserve check |
| Postflight weak | High | Explicit FAIL on history/schema/RBAC/seeds/tenant |
| Preflight incomplete | Med | Procs, CreatedBy, counts, orphans, history ModelBytes |

**Still owner decisions (not resolved by V2):** named agents, SLA targets, catalog content, approval chain, KEY-1 RoleKey policy for `ITSM_Manager`, CAB approval to execute.
