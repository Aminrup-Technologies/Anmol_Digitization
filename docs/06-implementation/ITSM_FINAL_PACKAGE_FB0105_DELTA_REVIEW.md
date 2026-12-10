# ITSM FINAL package — independent FB-0105 delta review

| Field | Value |
| --- | --- |
| Review type | Independent, read-only delta review of the FB-01..05 remediation |
| Worktree reviewed | `D:\PersonalRnD\AminrupWorks\Anmol_Digitization_itsm_project_remediation` |
| Branch / baseline | `release/itsm-project-remediation` / `ff504f935a665450b3f32eb5a833f8bc968ed1d0` |
| Package | `Database/Deployments/ITSM_LIVE_FINAL_NOT_APPROVED/` |
| Remediation report | `docs/06-implementation/ITSM_FINAL_PACKAGE_FB0105_REMEDIATION_REPORT.md` |
| Review request | `Database/Deployments/ITSM_LIVE_FINAL_NOT_APPROVED/00_FREEBUFF_REVIEW_REQUEST.md` |
| Aggregate SHA256 claimed | `8771EC7577104FDCBA5DA46B2B8AD0E5298BACD702A1CB7DED29A83D6ABA9AFA` |
| SQL executed by reviewer | **None** (no LIVE, no disposable, no connection) |
| Repository files modified | **None**, except this review file |
| LIVE cutover | **NOT APPROVED — outside reviewer authority** |
| **Overall verdict** | **REJECT — REMEDIATION REQUIRED** (scoped: see §7) |

---

## 1. Method and evidence base

I read the SQL files themselves, not only the remediation report. Evidence used:

- Full text of `01_PREFLIGHT.sql`, `02`–`06`, `07`–`09`, `10`, `90_POSTFLIGHT.sql`, `00_DEPLOYMENT_ORDER.md`, `00_LIVE_EXECUTION_RUNBOOK.md`, `00_MIGRATION_HISTORY_STRATEGY.md`, `99_ROLLBACK_COMPENSATION.md`, `20_SEED_PREREQUISITES.md`.
- Mechanical batch split on `^GO` for `02`–`06`, with a per-batch check for the temp-table gate and for batch-level writes (script listing every batch after gate creation).
- Re-computation of all 38 manifest hashes from disk (Python, CRLF-normalised parsing). Result: **38 ok / 0 mismatch / 0 missing**.
- Inventory diff: 38 manifest entries vs **63 files on disk**.
- Attempt to reproduce the claimed aggregate hash with 360 documented-input variants (path/size/hash permutations, 5 separators, 2 orderings, 2 hashes cases, 3 line endings). Result: **no match** (§6).
- Cross-check against repository source: `AnmolDristi/ITSM/DAL/Entities/SupportMapping.cs`, `AnmolDristi/ITSM/DAL/Migrations/202612041200000_CompanyWideCategoryRouting.cs` (+`.Designer.cs`, `.resx`), `AnmolDristi/ITSM/DAL/ItsmDbContext.cs`, `Database/Tables/MST_UserMaster.sql`.
- Reading of the retained Phase 2 evidence (`evidence/disposable_db/01`–`11`, `runtime/00_RUNTIME_COPY_HASHES.csv`) and of the pre-remediation runtime copies.

No claim below rests on a static-check document. Where a static check and the SQL disagree, the SQL governs.

---

## 2. Finding-by-finding disposition

### 2.1 FB-04 — `05_PhaseE_SupportMapping_FINAL.sql`

| Sub-requirement | Disposition |
| --- | --- |
| `CompanyId NOT NULL` precedes CompanyId-keyed indexes | **PASS** |
| Null-data handling | **PASS** |
| Existing-index detection | **FAIL (narrow)** — name-based only (N-04) |
| Index recreation | **PASS WITH RESIDUAL** (N-09) |
| Safe rerun behaviour | **PASS AS DESIGNED, BUT DEAD-ENDS** (N-01, N-06) |

Order verified in the file:

- line 296 `ALTER TABLE itsm.MST_SupportMapping ALTER COLUMN BranchId INT NULL;`
- line 401 `ALTER TABLE itsm.MST_SupportMapping ALTER COLUMN CompanyId INT NOT NULL;`
- line 418 `CREATE INDEX IX_MST_SupportMapping_Company ON itsm.MST_SupportMapping (CompanyId);`
- lines 426/428/430 `CREATE UNIQUE INDEX UIX_MST_SupportMapping_Active{Parent,Category,Item} … (CompanyId, …)`

No CompanyId-keyed index is created before line 401. This matches `AnmolDristi/Database/itsm_company_wide_category_routing.sql` order and closes the Msg 5074/4922 cause observed in `evidence/disposable_db/07_STAGE05_PHASEE_OUTPUT.txt`. In that evidence the runtime copy shows the old order (`IX_MST_SupportMapping_Company` at line 327, `ALTER … NOT NULL` at line 348), so the failure evidence is genuine and was not rewritten.

Null-data handling: the block at lines 381–386 refuses when `CompanyId IS NULL` rows remain; the block at lines 388–400 refuses when any of the four named CompanyId indexes already exist; line 401 then runs the `ALTER`. The preceding backfill transaction (lines 186–210) already refuses if any row stays `NULL`. Correct and fail-closed.

Existing-index detection is **name-list based** (lines 388–395). A CompanyId-keyed index under any other name (for example a DBA-created `IX_SupportMapping_CompanyId`) is not detected here, and would re-trigger Msg 5074/4922 at line 401 — the exact original defect, one precondition away. It still fails closed, but after four already-committed DDL batches.

Rerun: any partial Phase E footprint sets `@PartialFail = 1` (line 104, refuse at line 115) and the script refuses. That is deliberate and documented. Consequence: a mid-script error cannot be recovered by rerun — only by restore. The package documents this in `99_ROLLBACK_COMPENSATION.md`, so it is a constraint, not a surprise.

### 2.2 FB-01 — `06_MigrationHistory_FINAL.sql`

**PASS.**

- Gate `#FinalHistOk` is created at line 83, only after server/DB guard, `@ConfirmApply = 1`, `__MigrationHistory` existence, R6 FK/IX, R7 metrics, R8 column/DF/CK/UX and the full Phase E shape (lines 33–81).
- All four insert batches are gated: line 87 (before the insert at 91), 108/112, 129/133, 150/154.
- The post-check batch is gated at line 170.
- Every empty-`Model` refusal drops the gate first (lines 100–101, 121–122, 142–143, 163–164), so later batches cannot insert.
- Post-check threshold `@Have <> 4` over `DATALENGTH(Model) > 0` is a valid presence/non-empty post-check.

Residual (N-13, Low): the post-check verifies presence and non-empty only, not that the stored `Model` equals the intended blob. A pre-existing non-empty but wrong snapshot would pass.

### 2.3 FB-02 — `04_R7_SlaMetricSeeds_FINAL.sql`

**PASS.**

- Gate `#FinalR7Ok` created at line 66, after identity, confirmation, table/column prerequisites (SLA tables, `SortOrder` on all three catalog tables) and the inactive-only collision refusals.
- The only write batch is gated at line 71 and is the only batch with DML: `BEGIN TRAN` (73), two guarded `INSERT`s, `SELECT @Have` count, `ROLLBACK` + gate drop + `RAISERROR` when `@Have <> 2` (89–92), `COMMIT` (95).
- `SET XACT_ABORT ON` is present, so an unexpected error rolls back the transaction and aborts the batch.

No path writes metrics when a prerequisite fails.

### 2.4 FB-03 — `05` post-guard batches

**PASS (13 / 13).**

Mechanical split on `GO` gives 16 segments in `05`; one is the empty tail after the final `GO`. Every non-empty batch after gate creation begins with `IF OBJECT_ID(N'tempdb..#FinalPhaseEOk') IS NULL … RETURN` (with the `#FinalPhaseEApplied` no-op branch where applicable). No ungated mutating batch exists.

### 2.5 FB-05 — gate invalidation across early-return paths (`02`–`06`)

**PASS for every intentional refusal path.**

- `02` line 22, `03` line 22, `04` line 23, `05` lines 30–31, `06` line 26 drop stale gates before any decision.
- Each mid-script refusal drops the gate before `RETURN` (`02` 77/110; `03` 63/79/91/116/159; `04` 90; `05` 181/196/208/263/277/336/383/397/412/…; `06` 101/122/143/164).
- Batches that can fail only on an unexpected runtime error keep the gate, so a following batch continues. That is the `-b` dependency in N-03, not an FB-05 regression.

### 2.6 FB-09 — preflight `Permission.CreatedBy` and Phase E inventory

| Item | Disposition |
| --- | --- |
| `Permission.CreatedBy` hard check | **PASS** — `01_PREFLIGHT.sql:83` increments `@HardFail`; `dbo.Role.CreatedBy` at line 82 |
| Phase E inventory rows | **PASS** — `CompanyId` (line 135 `CompanyId_NOT_NULL`), `CreatedByCode` 141, `ModifiedByCode` 142, `BranchId_nullable`, `IX_Company` 151, three filtered UIX 157/…, `BranchId_FK_trusted` 178 |
| Inventory completeness | **PASS WITH RESIDUAL** (N-07) |

The Phase E inventory now matches the shape that `05` and `90` require, with one omission: `IX_BranchId` is required by `05` (line 418 region / post-check) and checked by `90` (line 81) but is **not** reported by preflight. A pre-apply inventory will therefore not show that gap.

### 2.7 Session settings, transactions, batch boundaries, sqlcmd error handling

| Item | Disposition |
| --- | --- |
| `QUOTED_IDENTIFIER ON` / `ANSI_NULLS ON` on `02`–`06` | **PASS** — present before the first `GO`, so they persist for all later batches in the session; required for filtered-index creation in `03` line 140 and `05` lines 426–430 |
| Explicit transactions where claimed | **PASS** — `04` 73–95, `05` backfill, `07`, `08`, `09` |
| DDL stages transaction-free | **PASS, documented** — `02`/`03`/`05` DDL is autocommit per batch; recovery is restore (`99_ROLLBACK_COMPENSATION.md`) |
| Batch boundaries | **PASS** — no batch depends on a variable declared in a previous batch; every cross-batch value travels via the gate temp table (`BeforeCnt`, `ApprovedCompanyId`) |
| sqlcmd error handling | **FAIL (control gap)** — N-03 |

The scripts are only fail-closed if the caller aborts on severity ≥ 16. `RETURN` ends a batch, not the file, and `RAISERROR(…,16,…)` does not stop later batches. The gate covers intended refusals; it does **not** cover an unexpected error inside a work batch (for example a failed `CREATE INDEX` at `02:62`), because the gate is still present and the next batch proceeds.

Phase 2 used `sqlcmd -I -b` (`02_RUNTIME_CONTROLS.md`). `00_LIVE_EXECUTION_RUNBOOK.md` **does not require `-b` or `-I`**, and it does not define the runtime-copy control for LIVE. This is a live-execution control gap, not a cosmetic omission.

### 2.8 Tenant isolation, CompanyId 1094 backfill

**PASS on intent; the backfill is blocked by N-01.**

- `05` never assigns a company by inference: the only write is `UPDATE … SET m.CompanyId = u.CompanyId … WHERE m.CompanyId IS NULL AND u.CompanyId = @ApprovedCompanyId` (`05:186`). Unresolved rows cause `ROLLBACK` and refusal; rows outside 1094 cause `ROLLBACK` and refusal.
- Post-check (`05:473`) fails on `CompanyId IS NULL` or `CompanyId <> 1094`.
- `06` and `90` both require the Phase E shape before history.

Gap (N-12): `90_POSTFLIGHT.sql:173` checks only `CompanyId IS NULL`, not `CompanyId <> 1094`. A wrong-tenant value (for example `0`) would pass postflight while the `05` post-check (`05:473`) would have refused it.

### 2.9 WHO-1 Option A — no blanket approval authority for `ITSM_Manager`

**PASS on construction; not verified by postflight (N-08).**

- `07:24` declares `@CreateManager bit = 0`; the Manager creation block is conditional on `= 1`. Default path does not create `ITSM_Manager`.
- `09` grants only to `ITSM_Agent` (5) and `ITSMAdmin` (12); no `ITSM_Manager` grant, and no permission key that confers blanket approval.
- `90` counts grants for `ITSM_Agent` (line 156) and `ITSMAdmin` (line 169) only.

Gap: if a pre-existing `ITSM_Manager` already holds approval permissions (for example `ITSM.Approval.View` or `ITSM.ApprovalConfig.Manage`) from an earlier manual step, no stage detects or revokes it, and `90` still reports STRUCTURAL PASS. WHO-1 Option A is therefore asserted, not evidenced.

### 2.10 Manifest integrity and preflight → execution → postflight consistency

| Item | Disposition |
| --- | --- |
| 38 manifest hashes vs disk | **PASS** — 38/38 match |
| Manifest scope | **FAIL** — 24 files on disk are unmanifested (N-05) |
| Aggregate hash `8771EC…` | **NOT VERIFIABLE** (N-06) |
| Executed-artifact identity | **FAIL (control gap)** — N-03 |
| Preflight vs `05` vs `90` shape | **PASS WITH RESIDUAL** — `IX_BranchId` missing from preflight; `<> 1094` missing from postflight |
| Preflight vs `06` shape | **PASS** |
| Phase 2 evidence preserved | **PASS** — `runtime/05` still contains the pre-remediation order; `runtime/00_RUNTIME_COPY_HASHES.csv` records the pre-remediation source hashes; nothing was rewritten as PASS |

Postflight thresholds match the RBAC stages exactly: 12 permissions, 5 agent grants, 12 admin grants, 4 history rows, `ProductVersion = '6.4.4'`. No threshold is weaker than the apply stage that feeds it.

---

## 3. New findings

### N-01 — HIGH — Stage 05 backfill ambiguity test refuses on ordinary data

`05_PhaseE_SupportMapping_FINAL.sql:172–184` (predicate at line 178):

```sql
IF EXISTS (
    SELECT m.SupportAgentCode
    FROM itsm.MST_SupportMapping AS m
    INNER JOIN dbo.MST_UserMaster AS u ON u.EmployeeCode = m.SupportAgentCode
    WHERE m.CompanyId IS NULL
    GROUP BY m.SupportAgentCode
    HAVING COUNT(DISTINCT u.CompanyId) > 1 OR COUNT(*) > 1)
```

`dbo.MST_UserMaster.EmployeeCode` is the **primary key** (`Database/Tables/MST_UserMaster.sql:56`). The join cannot fan out. Therefore `COUNT(*)` counts **mapping rows per agent**, not user rows.

Effect: any agent with two or more mapping rows — one row per category/item, which is the normal routing shape — trips `COUNT(*) > 1`, the batch does `ROLLBACK`, drops the gate and refuses with "ambiguous SupportAgentCode".

Why this matters beyond the refusal:

- The check is in batch 6, after four committed DDL batches (three `ADD` columns, FK drop, `BranchId` nullable, `IX_BranchId` recreate, FK recreate and trust).
- The refusal leaves exactly the partial footprint that `05` treats as unrecoverable (`@PartialFail`), so the package dead-ends until restore.
- It does not fire today only because `MST_SupportMapping` has 0 rows on the LIVE baseline (reconciliation) and on the disposable DB.

Required action: replace `HAVING COUNT(DISTINCT u.CompanyId) > 1 OR COUNT(*) > 1` with a company-only ambiguity test (`HAVING COUNT(DISTINCT u.CompanyId) > 1`), or compare distinct company counts to distinct agent codes explicitly. Optionally, run the same test in preflight/read-only form so an operator sees it before any DDL.

### N-02 — MEDIUM — Stage 06 inserts a Phase E model snapshot that the Designer file says must be regenerated first

`06_MigrationHistory_FINAL.sql` inserts, for `202612041200000_CompanyWideCategoryRouting`, the same blob as `202611271610000_AddResolutionAttachmentPurpose` (`models/202612041200000_CompanyWideCategoryRouting.hex` and `…AddResolutionAttachmentPurpose.hex` share SHA256 `2AE88AF5…`; `cmp` shows the two `.resx` files are byte-identical).

`AnmolDristi/ITSM/DAL/Migrations/202612041200000_CompanyWideCategoryRouting.Designer.cs` states, in the file itself:

> PLACEHOLDER: the .resx Target currently holds the model snapshot of 202611271610000_AddResolutionAttachmentPurpose (the model BEFORE Phase E).
> Regenerate it from the current ItsmDbContext before this migration is applied anywhere, or the next Add-Migration will re-scaffold these changes.

`06` marks that migration as applied with the pre-Phase-E snapshot. The package documents the byte identity but not this consequence.

Impact, precisely:

- Runtime is **not** broken by a model-compatibility check: `AnmolDristi/ITSM/DAL/ItsmDbContext.cs:41` sets `Database.SetInitializer<ItsmDbContext>(null)`.
- The database model history is wrong for the last ITSM migration. Any `CompatibleWithModel` check, any future `Add-Migration`, and any environment that scaffolds from this package will treat the Phase E schema as pending and re-scaffold it.
- The package therefore records a migration as applied using a snapshot the Designer explicitly forbids applying.

Required action: regenerate `202612041200000_CompanyWideCategoryRouting.resx` (Target) from the current `ItsmDbContext`, re-extract the hex, and update `06` + `models/` + manifest hashes. Until then the history row is documented-but-invalid.

### N-03 — MEDIUM — LIVE runbook does not mandate `-b`/`-I`, and hashed files cannot be executed unmodified

Two coupled control gaps:

1. `00_LIVE_EXECUTION_RUNBOOK.md` lists the script order but not the `sqlcmd` flags. Every apply stage hardcodes `DECLARE @ConfirmApply bit = 0;` (`02:26`, `03:26`, `04:27`, `05:36`, `06:30`, `07:21`, `08:15`, `09:17`). Authorized execution requires editing those files, so the executed artifact never matches the manifest hash. Phase 2 solved this with hashed runtime copies (`runtime/00_RUNTIME_COPY_HASHES.csv`); the LIVE runbook does not require the same control.
2. Without `-b`, an unexpected severity-16 error inside a work batch does not stop later batches, and the gate is still present (see §2.7). The package's fail-closed claim then depends on an operator flag that the runbook does not state.

Required action: make the runbook mandate `sqlcmd -I -b -S … -d …`, and either parameterise confirmation (`:setvar`/`$(ConfirmApply)`) or require the runtime-copy + hash-CSV control for LIVE.

### N-04 — MEDIUM — CompanyId index detection is name-based

`05:387–395` refuses only for the four exact names `IX_MST_SupportMapping_Company`, `UIX_MST_SupportMapping_ActiveParent/Category/Item`. A CompanyId-keyed index with any other name is invisible to this guard, is not in the `@PartialFail` scan, and would fail the `ALTER COLUMN` at line 401 with Msg 5074/4922 after the earlier DDL is committed.

Required action: detect by dependency (`sys.index_columns` on `CompanyId`, non-PK) instead of by name, as `02`/`03` already do for their objects.

### N-05 — MEDIUM — Manifest covers 38 of 63 files; the evidence path is unprotected

`00_SHA256_MANIFEST.txt` has 38 entries and all match disk. The package directory holds **63 files**. The 24 unmanifested files are the entire Phase 2 evidence set and the runtime copies:

- `evidence/disposable_db/01_RESTORE_EVIDENCE_20261209.md`, `02_RUNTIME_CONTROLS.md`, `03`–`11` outputs and report;
- `evidence/disposable_db/runtime/00_RUNTIME_COPY_HASHES.csv` and 11 `.sql` copies.

Only `evidence/disposable_db/00_EVIDENCE_STATUS.md` is hashed. The remediation report's "39 files incl. manifest" is true only for the manifest's own scope, not for the directory. The evidence that justifies the FB-04 fix — and the evidence that the disposable DB is in a partial state — is therefore not integrity-protected.

Required action: extend the manifest to all package files (or explicitly declare the evidence folder out of scope in the manifest header and in the report).

### N-06 — LOW/MEDIUM — The aggregate hash cannot be recomputed

The claimed `8771EC7577104FDCBA5DA46B2B8AD0E5298BACD702A1CB7DED29A83D6ABA9AFA` is described as "39 files incl. manifest; forward-slash paths + bytes". I reproduced 360 variants of that description (path/size/hash permutations, separators `""`, `|`, ` `, `,`, newline; sorted and manifest order; upper/lower hash; LF/CRLF/no trailing newline). None produced the value.

A hash that no reader can recompute is not an integrity control. Either publish the exact recipe (field order, separators, line endings, ordering, whether the manifest hashes itself) or drop the claim and rely on the per-file manifest.

### N-07 — LOW/MEDIUM — Preflight does not validate every object the later stages depend on

Checked today: `dbo.Role.CreatedBy` and `dbo.Permission.CreatedBy` (`01:82–83`). Not checked:

- `dbo.Permission.PermissionType`, `PagePath`, `ControlId`, `IsObsolete` — inserted by `08`;
- `dbo.Role.CreatedAtUTC` — selected by `07` **after** `COMMIT TRAN`, so a missing column lets the roles commit and then errors;
- `itsm.MST_SupportMapping` `IX_BranchId` — required by `05`/`90`, absent from the preflight inventory;
- uniqueness/duplicate preconditions for the new filtered unique indexes, and orphan counts for the `02` FK.

The first three are cheap `COL_LENGTH`/`sys.indexes` checks. The data preconditions are N-09's subject.

### N-08 — LOW — WHO-1 Option A is not verified by postflight

`90` counts Agent and Admin grants only. No check asserts that `ITSM_Manager` holds no approval grants, and no stage audits a pre-existing `ITSM_Manager`. Add a structural assertion (count of approval-type grants for `ITSM_Manager` must be 0) so the control is evidenced, not assumed.

### N-09 — MEDIUM — No pre-DDL data validation before unique-index and FK creation

- `05:426–430` creates three filtered unique indexes; duplicates in existing active mappings abort the batch after `IX_MST_SupportMapping_Company` is already committed.
- `03:103` adds a `WITH CHECK` constraint (safe here, because the column is new and defaulted).
- `02:93` adds the FK after the index is committed; orphan `SupportMapping`/`SupportGroupId` values abort the FK batch and leave the index.

A read-only duplicate/orphan probe placed **before** the first DDL batch (in `05` batch 1 and in preflight) would turn a partial-state failure into a clean refusal.

### N-10 — LOW — Reused index/constraint definitions are not verified

`05:425–430` creates the filtered uniques only when the name is absent; an existing same-name index with a different key or filter is accepted silently. `90:…` likewise checks name/`is_unique`/`has_filter` only. `02` and `03` do validate key and filter; `05` should match that standard.

### N-11 — LOW — RBAC edge checks

- `08` skips a key that exists but is `IsObsolete = 1` (its `NOT EXISTS` predicate does not test `IsObsolete`), so an obsolete ITSM permission can survive and still be granted by `09`.
- `07` does not verify that an existing `ITSM_Agent`/`ITSMAdmin` row has the expected `IsSystem`/name.

Both are low impact for a first application on the LIVE baseline (no ITSM roles exist there) but matter for rerun on a drifted database.

### N-12 — LOW — Postflight does not enforce the 1094-only tenant rule it claims

`90_POSTFLIGHT.sql:173` fails on `CompanyId IS NULL` only. The `05` post-check (`05:473`) also fails on `CompanyId <> 1094`. A mapping row carrying `0` or another tenant would pass postflight. Align `90` with `05` (both predicates, or one `IS NULL OR <> @ApprovedCompanyId`).

### N-13 — LOW — History post-check verifies presence, not content

`06:170–196` counts four rows with `DATALENGTH(Model) > 0`. It does not compare the stored blob with the intended `.resx` Target (or with `models/*.hex`). A pre-existing non-empty but wrong snapshot passes. Optional strengthening: compare `HASHBYTES('SHA2_256', Model)` against the values already recorded in `00_MIGRATION_HISTORY_STRATEGY.md`.

---

## 4. What I could not check

- No execution of any stage. All statements about runtime behaviour are static. The Msg 5074/4922 failure and the 13 gated batches are verified as code and against retained evidence, not by running the remediated files.
- `dbo.Role`, `dbo.Permission`, `dbo.RolePermission`, `dbo.UserRole` DDL is not in this branch's `Database/` tree (only the LIVE contract is quoted). Column presence beyond `CreatedBy` is unverified (N-07); the `Permission` column list is corroborated by `ITSM_LIVE_NOT_APPROVED_20261209/08a_SOURCE_itsm_navigation_permissions.sql`.
- LIVE residual state, `itsm.__MigrationHistory` contents and `MST_SupportMapping` row count were not re-queried; I relied on `evidence/disposable_db/08_LIVE_BOUNDARY_CHECK.txt` and `11_PHASE2_SCHEMA_VALIDATION_REPORT.md`.
- Application behaviour after Phase E was not run.

---

## 5. Scope of the rejection

This is **not** a re-opening of FB-01..05. Those five findings are substantially closed:

| Finding | Disposition |
| --- | --- |
| FB-01 history inserts ungated | **PASS** |
| FB-02 R7 write ungated | **PASS** |
| FB-03 Phase E post-guard batches ungated | **PASS (13/13)** |
| FB-04 CompanyId ALTER after indexes | **PASS** |
| FB-05 stale/mid-refusal gate | **PASS** |

The rejection rests on **N-01** (a functional defect introduced in the remediated Stage 05), plus the pre-execution controls N-02..N-06 that make the package unverifiable or unsafe to drive from the current runbook.

---

## 6. Required actions before any disposable re-apply

1. **N-01** — fix the ambiguity predicate at `05:178`; re-hash `05`.
2. **N-02** — regenerate the `202612041200000_CompanyWideCategoryRouting` `.resx` Target, re-extract the hex, update `06` and `models/`, re-hash.
3. **N-04** — make CompanyId index detection dependency-based, not name-based.
4. **N-05/N-06** — extend or explicitly scope the manifest; publish the aggregate-hash recipe or withdraw the claim.
5. **N-03** — add `-I -b` and the runtime-copy/hash control to `00_LIVE_EXECUTION_RUNBOOK.md`; state why hardcoded `@ConfirmApply = 0` does not break hash identity for the executed artifact.
6. **N-07/N-09** — add the missing preflight checks and one read-only data probe before the first DDL batch in `05`.
7. **N-08** — add the `ITSM_Manager` grant assertion to `90`.

Items 1, 3, 7 are SQL edits; 2 is a repository regeneration; 4–6 are integrity and control documents plus small additions. None require LIVE access.

---

## 7. Verdict

**REJECT — REMEDIATION REQUIRED.**

The FB-01..05 remediation is correct and verifiable in the SQL: the gate model works, the Phase E order matches the canonical script, the history inserts are gated, and the R7 write is transactional and gated. The package is close.

It is not acceptable yet because Stage 05 contains a new fail-closed-but-destructive predicate (N-01) that refuses on ordinary routing data after four committed DDL batches, and because the migration-history snapshot for the Phase E migration is a placeholder the repository's own Designer file says must not be applied (N-02). The manifest and runbook cannot currently prove that the artifact executed is the artifact reviewed (N-03, N-05, N-06).

LIVE execution remains **not approved**. This review grants no authorization to run any stage against `MUMANMOAPP01\SQLEXPRESS` / `AnmolDristi`.

---

### Reviewer statement

Read-only review. No SQL executed against LIVE or disposable. No package file modified. The only file written is this review. The partial Phase E state on `AnmolDristi_ITSM_Validation` remains as found and still requires an owner-authorized restore before any re-apply.
