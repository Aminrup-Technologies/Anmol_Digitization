# Phase 2 — Disposable schema validation report

**Timestamp (approx IST):** 2026-12-09 23:47–23:55  
**Authorization:** Owner Phase 2 — structural SQL against `AnmolDristi_ITSM_Validation` only  
**LIVE deployment:** **NOT authorized / NOT performed**

## 1. Identity

| Item | Value | Result |
| --- | --- | --- |
| Worktree | `Anmol_Digitization_itsm_project_remediation` | |
| Branch / HEAD | `release/itsm-project-remediation` / `ff504f935a665450b3f32eb5a833f8bc968ed1d0` | **PASS** |
| Instance | `MUMANMOAPP01\SQLEXPRESS` | **PASS** |
| Target | `AnmolDristi_ITSM_Validation` (`database_id` **15**) | **PASS** |
| LIVE | `AnmolDristi` (`database_id` **5**, ONLINE, unchanged residuals) | **PASS** |
| CompanyId | **1094** only | **PASS** |
| Source backup | `AnmolDristi` full 09-Dec-2026 (`AnmolDristiDev_09Dec26.bak`) | quoted + restore evidence |

## 2. Package integrity

| Check | Result |
| --- | --- |
| Manifest stage `.sql` hashes vs disk | **PASS** (all stage SQL unchanged) |
| Manifest overall | **37/38** — only `evidence/disposable_db/00_EVIDENCE_STATUS.md` diverges (restore/status evidence) |
| FreeBuff FINAL review | Present — recommendation **2** (remediate FB-01..07). Phase 2 proceeded under owner disposable authorization with controlled runtime copies. |

## 3. Runtime copies (FB-06 control)

Original package SQL **not modified**.

Executed from `evidence/disposable_db/runtime/` with documented deltas only:

1. `@ExpectedDatabase` → `AnmolDristi_ITSM_Validation`
2. `@ConfirmApply = 1` on stages `02`–`09`
3. Header comment `SupportGroup*/` → `SupportGroup* /` (premature block-comment close)
4. Preflight: `RAISERROR(..., DB_NAME(), ...)` → assign `@ActualDatabase` first (T-SQL forbids function-call args)
5. Unicode dash normalization in comments
6. Tool: `sqlcmd -I -b` (QUOTED_IDENTIFIER ON; abort on severity ≥ 16)

Hashes: `runtime/00_RUNTIME_COPY_HASHES.csv`  
Controls: `02_RUNTIME_CONTROLS.md`

## 4. Isolation

| Control | Result |
| --- | --- |
| Writes only on `AnmolDristi_ITSM_Validation` | **PASS** |
| Instance SQL Agent jobs | Not disabled (`syspolicy_purge_history` only; shared with LIVE) |
| App/email/SMS against disposable | Not configured / not exercised this phase |
| Seed templates 21–27 | **NOT APPLIED** |
| Agent UserRole grants | **NOT APPLIED** |
| Dev/UAT sync | **NOT PERFORMED** |
| WHO-1 Option A | `@CreateManager = 0` preserved; RBAC stages not reached |

## 5. Stage results

| Stage | Script (runtime copy) | Result | Evidence |
| --- | --- | --- | --- |
| Preflight | `01_PREFLIGHT.sql` | **PASS** — HardFailCount 0; residual gaps as expected | `03_PREFLIGHT_OUTPUT.txt` |
| 02 R6 | `02_R6_SupportGroups_FINAL.sql` | **PASS** — post-check FailCount 0 | `04_STAGE02_R6_OUTPUT.txt` |
| 03 R8 | `03_R8_ResolutionAttachment_FINAL.sql` | **PASS** — attachment rows 0→0 | `05_STAGE03_R8_OUTPUT.txt` |
| 04 R7 | `04_R7_SlaMetricSeeds_FINAL.sql` | **PASS** — Response + Resolution global active | `06_STAGE04_R7_OUTPUT.txt` |
| 05 Phase E | `05_PhaseE_SupportMapping_FINAL.sql` | **FAIL** — FB-04 confirmed (Msg 5074/4922) | `07_STAGE05_PHASEE_OUTPUT.txt`, `07_STAGE05_PHASEE_PARTIAL_STATE.txt` |
| 06 History | — | **NOT RUN** (stopped) | |
| 07–09 RBAC | — | **NOT RUN** (stopped) | |
| 10 Agent inventory | — | **NOT RUN** (stopped) | |
| Seeds 21–27 | — | **BLOCKED** (owner values; authorization stop) | |
| 90 Postflight | `90_POSTFLIGHT.sql` (diagnostic after stop) | **STRUCTURAL FAIL 7** / **OPERATIONAL BLOCKED 5** | `10_POSTFLIGHT_PARTIAL_OUTPUT.txt` |

### Stage 05 failure (observed = FreeBuff FB-04)

```
Msg 5074: indexes IX_MST_SupportMapping_Company / UIX_* depend on CompanyId
Msg 4922: ALTER COLUMN CompanyId failed because one or more objects access this column
```

**Partial state left on disposable DB (not cleaned up):**

- Columns present: `CompanyId` (**still NULLABLE**), `CreatedByCode`, `ModifiedByCode`; `BranchId` nullable
- Indexes created including Company + three filtered uniques
- `FK_MST_SupportMapping_Branch` present, enabled/trusted
- Post-check never reached PASS

## 6. LIVE boundary (independent check)

| LIVE residual | After Phase 2 |
| --- | --- |
| Tickets.SupportGroupId FK | **MISSING** |
| AttachmentPurpose | **MISSING** |
| Global metric defs Response/Resolution | **0** |
| SupportMapping.CompanyId | **MISSING** |
| R6–PhaseE history rows | **absent** |

Evidence: `08_LIVE_BOUNDARY_CHECK.txt`

## 7. Validation DB after stop

| Check | Result |
| --- | --- |
| R6 FK trusted + `IX_SupportGroupId` | **OK** |
| R8 AttachmentPurpose | **OK** |
| R7 metric defs | **2** |
| Phase E CompanyId NOT NULL | **YES_PARTIAL** (nullable) |

Evidence: `09_VALIDATION_POST_STAGE04_CHECKS.txt`

## 8. Mandatory stop

**STOPPED after Stage 05 FAIL.** Per authorization: no continue after failed postcondition / transaction failure; no owner seeds; no agent grants; no LIVE writes; no commit/push/merge/deploy.

### Required before resume

1. Package remediation of **FB-04** (reorder `ALTER COLUMN CompanyId INT NOT NULL` before CompanyId indexes), plus FB-01/02/03/05 gating per FreeBuff §10.
2. FreeBuff delta re-review of remediated package.
3. Disposable recovery: restore `AnmolDristi_ITSM_Validation` again from the 09-Dec bak (preferred) or owner-authorized repair — **not performed automatically**.
4. Re-authorize Phase 2 continuation naming the remediated package hash.

## 9. Explicit non-actions

- No LIVE DDL/DML
- No primary checkout modification
- No commit / push / merge / tag / deployment
- No disposable DB drop/cleanup
- No application regression (blocked by structural stop)
