# ITSM FINAL package remediation — FreeBuff FB-01..05

| Field | Value |
| --- | --- |
| Mode | **Static package remediation only.** No SQL executed against LIVE or disposable. |
| Worktree | `D:\PersonalRnD\AminrupWorks\Anmol_Digitization_itsm_project_remediation` |
| Branch / HEAD baseline | `release/itsm-project-remediation` / `ff504f935a665450b3f32eb5a833f8bc968ed1d0` |
| Package | `Database/Deployments/ITSM_LIVE_FINAL_NOT_APPROVED/` |
| Trigger | Phase 2 Stage 05 FAIL — Msg 5074/4922 (`evidence/disposable_db/07_STAGE05_PHASEE_OUTPUT.txt`) |
| Prior review | `ITSM_FREEBUFF_FINAL_PACKAGE_REVIEW.md` recommendation 2 |
| Primary checkout | **Not modified** (`cursor/itsm-phase1b-controlled-uat-consolidated` @ `fe20e9c…`) |
| Commit / push / merge | **Not performed** |

## 1. Dependency that caused 5074 / 4922

Stage 05 created these indexes **while `CompanyId` was still nullable**:

- `IX_MST_SupportMapping_Company (CompanyId)`
- `UIX_MST_SupportMapping_ActiveParent/Category/Item` (CompanyId-leading keys)

Then it ran:

```sql
ALTER TABLE itsm.MST_SupportMapping ALTER COLUMN CompanyId INT NOT NULL;
```

SQL Server rejects `ALTER COLUMN` when indexes depend on the column → **Msg 5074** (dependent index) → **Msg 4922** (ALTER failed). Observed verbatim in Phase 2 output. Matches FreeBuff **FB-04**. Canonical order in `AnmolDristi/Database/itsm_company_wide_category_routing.sql` is ALTER NOT NULL **then** create CompanyId indexes.

## 2. Finding → correction matrix

| ID | Finding (summary) | Correction | Affected files | Static result |
| --- | --- | --- | --- | --- |
| **FB-04** | CompanyId indexes created before `ALTER … NOT NULL` | Move `ALTER COLUMN CompanyId INT NOT NULL` **before** `IX_MST_SupportMapping_Company` and all three filtered UIX creates; refuse if CompanyId-keyed index already exists while column still nullable | `05_PhaseE_SupportMapping_FINAL.sql` | **PASS** — CREATE INDEX positions after ALTER (`ORDER_OK=True`) |
| **FB-01** | `06` INSERT batches ungated after `GO` | Create `#FinalHistOk` only after confirmation + schema gates; every INSERT batch and post-check requires the gate; drop gate on empty-Model refuse | `06_MigrationHistory_FINAL.sql` | **PASS** (static gate presence on all insert batches) |
| **FB-02** | `04` write batch ungated | Create `#FinalR7Ok` only after confirmation; write/post-check batch requires gate | `04_R7_SlaMetricSeeds_FINAL.sql` | **PASS** |
| **FB-03** | `05` seven DDL batches ungated | Every post-guard batch checks `#FinalPhaseEOk` (or `#FinalPhaseEApplied` no-op) | `05_PhaseE_SupportMapping_FINAL.sql` | **PASS** (13 guard-missing checks) |
| **FB-05** | Mid-refusal / stale session gate | Drop gate **first** in batch 1; drop gate before mid-script `RETURN` after gate creation (02/03/04/05/06) | `02`, `03`, `04`, `05`, `06` | **PASS** (static) |
| FB-07 (related) | Filtered indexes need `QUOTED_IDENTIFIER ON` | Add `SET QUOTED_IDENTIFIER ON; SET ANSI_NULLS ON;` on remediated stages | `02`–`06` | **PASS** |
| FB-09 (related) | `Permission.CreatedBy` unchecked | HardFail if `COL_LENGTH(dbo.Permission,'CreatedBy')` null | `01_PREFLIGHT.sql` | **PASS** |
| FB-10 (docs) | Static checks overstated guard effectiveness | Additive conflict notice + remediated PASS rows | `00_STATIC_CHECKS.md` | Updated |
| Preflight exec bugs | Header `SupportGroup*/` closes comment; `RAISERROR(..., DB_NAME(), …)` illegal | Escape comment; assign `@ActualDatabase` | `01_PREFLIGHT.sql` | **PASS** |
| Phase E inventory | Preflight under-reported CompanyId nullability/indexes/FK | Added residual gap rows aligned with 05/90 | `01_PREFLIGHT.sql` | **PASS** |

### Explicit non-changes

- **R6 / R8 / R7 residual business DDL/DML intent** unchanged except fail-closed gating + session settings (`02`/`03`/`04`).
- **RBAC 07–09**, seeds 21–27, `90_POSTFLIGHT` structural thresholds: **not weakened**.
- **Tenant 1094** backfill/refuse rules in Stage 05 preserved; post-check still fails on `CompanyId IS NULL` or `CompanyId <> 1094`.
- **V1 / V2 / DELTA** packages untouched.
- Phase 2 evidence (`07_STAGE05_*`, `11_PHASE2_*`, etc.) **preserved** (not rewritten as PASS).

## 3. Stage 05 safe order (after remediation)

1. Confirm server/DB/`@ConfirmApply`; refuse partial; mark already-applied  
2. Add `CompanyId` / `CreatedByCode` / `ModifiedByCode`  
3. Backfill unambiguous CompanyId **1094** only  
4. Drop BranchId FK + obsolete `IX_BranchId`; `ALTER BranchId NULL`; recreate IX + FK + trust  
5. **`ALTER CompanyId INT NOT NULL`** (after NULL/tenant checks; refuse if CompanyId indexes already present)  
6. Create `IX_MST_SupportMapping_Company`  
7. Create three filtered UIX  
8. Full post-check (unchanged required shape + tenant asserts)

Rerun safety: any partial Phase E footprint still **REFUSE** (fail closed). Existing disposable partial state from Phase 2 remains blocked until restore — script does not silently “repair” by dropping CompanyId indexes.

## 4. Manifest / hashes

| Item | Value |
| --- | --- |
| Manifest entries | **38 / 38 PASS** (regenerated 2026-12-10) |
| Aggregate package SHA256 (39 files incl. manifest; forward-slash paths + bytes) | `8771EC7577104FDCBA5DA46B2B8AD0E5298BACD702A1CB7DED29A83D6ABA9AFA` |

### Remediated SQL hashes (current)

| File | SHA256 |
| --- | --- |
| `01_PREFLIGHT.sql` | `42277A0C86086EA118FC969ACA34CE7AC2031BA118C22A9AE0786270B748B4CB` |
| `02_R6_SupportGroups_FINAL.sql` | `2EAF6598FB7D1B78B2DF60FBD26EEF5DB30ED296636E84A41F2A7582960EA5AE` |
| `03_R8_ResolutionAttachment_FINAL.sql` | `3CD901A5730EA8A9049DC967EA0F02952667E05C0225D5C5302B2DF97EBEA615` |
| `04_R7_SlaMetricSeeds_FINAL.sql` | `DE336F3901081355E692F6C423F554101E97AF9FBB35900F6DBF21B46E029E9E` |
| `05_PhaseE_SupportMapping_FINAL.sql` | `FB86FF6A60958D16F0E127AC675616479D846B298BB31739B92A957A57DBBC48` |
| `06_MigrationHistory_FINAL.sql` | `4B91CA2F2A22C98A219EA25A275A7F0E2A898AF5ADBF411B160B9B9D83ABBD97` |

## 5. Static validation performed (no SQL)

| Check | Result |
| --- | --- |
| Stage 05 ALTER CompanyId before CREATE Company indexes | **PASS** |
| `@ConfirmApply` still defaults to `0` on mutating stages | **PASS** |
| Gate checks present on `02`–`06` post-guard batches | **PASS** |
| Manifest self-consistency | **38/38 PASS** |
| Phase 2 Stage 05 failure evidence retained | **PASS** |
| LIVE / disposable SQL execution this pass | **NOT RUN** |

## 6. Stop for FreeBuff

Independent **delta** review requested in `00_FREEBUFF_REVIEW_REQUEST.md`.

**Do not** re-run disposable apply until:

1. FreeBuff accepts FB-01..05 remediation (or cites remaining defects).  
2. Owner authorizes restore of `AnmolDristi_ITSM_Validation` from the 09-Dec bak (partial Phase E state).  
3. Owner re-authorizes Phase 2 continuation naming the new package hashes.

**LIVE deployment remains unapproved.**
