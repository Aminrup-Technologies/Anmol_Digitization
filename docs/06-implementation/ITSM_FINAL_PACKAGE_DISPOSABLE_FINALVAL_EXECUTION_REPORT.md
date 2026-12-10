# ITSM FINAL package — R-01/R-02 + disposable FinalVal execution report

| Field | Value |
| --- | --- |
| Worktree | `Anmol_Digitization_itsm_project_remediation` |
| Branch / HEAD | `release/itsm-project-remediation` / `ff504f935a665450b3f32eb5a833f8bc968ed1d0` |
| Prior acceptance | `ITSM_FINAL_PACKAGE_A0104_ACCEPTANCE_REVIEW.md` (ACCEPT WITH CONDITIONS) |
| Prior accepted aggregate | `FD19CF3AFE5BF1B125107D08333C325864E5A7E39D421EC21A957AB2B5FFB5DA` |
| Final package aggregate | `40F9BE77263A0D1E28FF2A6BC2AB22C869ABBBC449B944EDA7E8136679E0EAA4` (88 entries; reproduced twice) |
| SQL against LIVE | **None for writes**; read-only post-check that LIVE still has no ITSM RoleKeys |
| Commit / push | **None** |
| Primary checkout | **Not modified** |

## Part A — R-01 / R-02

### R-01 (`AttachmentPurpose`)

Static `EXISTS (… TicketAttachments WHERE AttachmentPurpose IS NULL)` replaced with `COL_LENGTH` + `sp_executesql`. Missing column already increments STRUCTURAL FAIL; present column probes NULLs dynamically. Remaining diagnostics still run.

### R-02 (`MST_SlaPolicy.CompanyId` and peers)

Operational counts for `MST_SlaPolicy` / `MST_SupportGroup` and metric seed / GlobalMetricDefs counts moved behind `COL_LENGTH` + `sp_executesql`. Equivalent scan: no static `WHERE CompanyId` / `AttachmentPurpose` on optional columns remain outside dynamic SQL.

### Baseline metadata (restored disposable — not inferred)

On `AnmolDristi_ITSM_FinalVal_20261210` **before** apply:

| Column | Observed |
| --- | --- |
| `MST_SlaPolicy.CompanyId` | **PRESENT** |
| `MST_SupportGroup.CompanyId` | PRESENT |
| `MST_SupportMapping.CompanyId` | **MISSING** |
| `TicketAttachments.AttachmentPurpose` | **MISSING** |
| `MST_SlaMetricDefinition.CompanyId` | PRESENT |

## Part B — Restore

| Item | Result |
| --- | --- |
| Backup | `D:\anmoldb\Backups\AnmolDristiDev_09Dec26.bak` |
| New DB | `AnmolDristi_ITSM_FinalVal_20261210` (database_id **16**) |
| Prior DB preserved | `AnmolDristi_ITSM_Validation` (database_id **15**) still ONLINE |
| LIVE | `AnmolDristi` (database_id **5**) ONLINE; not written |
| Restore | SUCCESS (468019 pages, ~19.7 s) |

Evidence: `evidence/disposable_db_finalval_20261210/00_RESTORE_AND_BASELINE.md`

## Part C — Stage execution (`sqlcmd -b -I`, runtime copies)

Runtime folder: `evidence/disposable_db_finalval_20261210/runtime/` (`@ExpectedDatabase` = FinalVal; `@ConfirmApply=1` on 02–09; `@CreateManager=0`).

| Stage | Exit | Result |
| --- | --- | --- |
| 01_PREFLIGHT | 0 | PASS — HardFail complete; residual gaps match pre-Phase-E SupportMapping / AttachmentPurpose |
| 02_R6 | 0 | PASS — post-check FailCount 0 |
| 03_R8 | 0 | PASS — attachment rows preserved (0→0) |
| 04_R7 | 0 | PASS — Response/Resolution global metrics seeded |
| 05_PhaseE | 0 | **PASS** — compiled without Msg 207; post-check FailCount 0; MappingRows 0 |
| 06_History | 0 | PASS — 4 non-empty Model rows (10627/14132/14169/14364) |
| 07_RBAC roles | 0 | PASS — ITSM_Agent, ITSMAdmin; Manager not created |
| 08_Permissions | 0 | PASS — 12 ITSM keys |
| 09_Grants | 0 | PASS — 5 agent + 12 admin grants |
| 10_Agent inventory | 0 | BLOCKED operational — 0 agent assignments; no UserRole grants (owner-gated) |
| 90_POSTFLIGHT | 1 | **STRUCTURAL PASS (FailCount 0)**; **OPERATIONAL BLOCKED (5)** — expected schema-only; exit 1 from intentional RAISERROR |

Seeds `21`–`27`: **not executed** — no owner-approved LIVE-specific seed values. Recorded BLOCKED.

Stop conditions: none triggered on structural path. No CompanyId 1094 isolation violation. No WHO-1 Manager approval grants (Manager absent; grant count 0).

## Part D — Postflight / regression

| Check | Result |
| --- | --- |
| R6/R7/R8/Phase E structural | PASS (postflight FailCount 0) |
| History models | PASS (4 rows, non-empty) |
| RBAC | PASS (12 perms, 5+12 grants) |
| WHO-1 Manager approval grants | 0 |
| Tenant inventory non-1094 groups/policies | 0 |
| SupportMapping CompanyId NOT NULL | PRESENT / NOT_NULL after Stage 05 |
| AttachmentPurpose | PRESENT after Stage 03 |
| Business-record sync | None (tickets 0; no employee sync) |
| Application regression suite | **Not run** — no disposable IIS/app pool pointed at FinalVal |

## LIVE confirmation

Read-only check after disposable apply:

- `AnmolDristi` database_id **5** still ONLINE  
- No `ITSM_Agent` / `ITSMAdmin` / `ITSM_Manager` RoleKeys on LIVE  
- Package stages targeted only `AnmolDristi_ITSM_FinalVal_20261210`

## Owner-dependent inputs outstanding

- Seed templates `21`–`27` (statuses, catalog, SLA policies/calendars, groups routing, approval config)  
- Named Active EmployeeCodes for ITSM_Agent UserRole grants (`10`)  
- Until supplied: OPERATIONAL remains BLOCKED; STRUCTURAL PASS stands for schema/RBAC residual

## Package integrity (final)

| Item | Value |
| --- | --- |
| Manifest entries | **88 / 88** match disk (89 files = 88 + manifest) |
| Aggregate | `40F9BE77263A0D1E28FF2A6BC2AB22C869ABBBC449B944EDA7E8136679E0EAA4` |
| Recipe | `Array.Sort` + `StringComparer.Ordinal`; path+LF then bytes; reproduced twice identical |
| Stage 90 hash | `A41692E0ED2BE532027C1609982F95FDDFD250FB28994FD1452F6CC987E29F16` |

## Remaining for LIVE

1. FreeBuff acknowledgment of this execution evidence (optional).  
2. Owner seed/agent values if operational readiness required before cutover.  
3. **Separate explicit LIVE authorization** naming the **final** package aggregate and recovery point. This report does **not** authorize LIVE.
