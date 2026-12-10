# ITSM FINAL package — acceptance review (consolidated N-remediation)

| Field | Value |
| --- | --- |
| Review type | Independent, read-only final acceptance review |
| Date | 2026-12-10 |
| Reviewer | FreeBuff |
| Worktree reviewed | `D:\PersonalRnD\AminrupWorks\Anmol_Digitization_itsm_project_remediation` |
| Branch / HEAD | `release/itsm-project-remediation` / `ff504f935a665450b3f32eb5a833f8bc968ed1d0` |
| Package | `Database/Deployments/ITSM_LIVE_FINAL_NOT_APPROVED/` |
| Remediation report | `docs/06-implementation/ITSM_FINAL_PACKAGE_N_CONSOLIDATED_REMEDIATION_REPORT.md` |
| Manifest | 64 entries (65 files incl. manifest); 64/64 match disk |
| Aggregate SHA256 (claimed) | `278D71D5796BA5F235A96BAE980D5E2245D9FA59215851DB5A92572B7AB430B6` |
| SQL executed | **None** |
| Database or repository modified | **None** (this report is the only file added) |

## 1. Verdict

**REJECT — one blocker (A-01).**

Stage `05_PhaseE_SupportMapping_FINAL.sql` cannot compile on the target schema,
because the LIVE database has no `itsm.MST_SupportMapping.CompanyId` column and
the first batch of `05` names that column in a statement that is only guarded by
`COL_LENGTH`. SQL Server resolves column names for the whole batch at compile
time, so the batch fails with Msg 207 before any guard, probe or DDL runs.

All prior FB-01–05, FB-09 and N-01–N-12 logic is otherwise correct. The fix is
small and local. The package is close to acceptable.

## 2. Snapshot note (read this first)

The package was rewritten while this review started. An intermediate state had a
38-entry manifest and aggregate `3DE15C21…`. The final state has a 64-entry
manifest, a new `00_PACKAGE_FILE_CLASSIFICATION.md`, a new
`00_RBAC_SCHEMA_EVIDENCE.md`, and modified `01`, `05`, `07`, `08`, `90` and the
runbook (file times 07:19–07:24 IST). **This review covers the final 64-entry
state only.** Any acceptance must name that snapshot, not the 38-entry one.

## 3. Independent integrity checks

Commands used: fresh SHA256 of every manifest entry, a Python re-implementation
of the aggregate, and a PowerShell re-implementation (the likely authoring tool).

| Check | Result |
| --- | --- |
| Manifest entries parsed | 64 |
| Entries matching disk | **64 / 64** |
| Files on disk not in manifest | **0** (65 files = 64 entries + manifest) |
| Evidence/runtime files unmanifested | **0** (all now listed) |
| Phase 2 runtime copies unchanged | **Yes** — `runtime/05` still has `CREATE INDEX IX_MST_SupportMapping_Company` (pos 17400) **before** `ALTER COLUMN CompanyId … NOT NULL` (pos 18973), i.e. the failed pre-remediation order is frozen, not rewritten |
| EF Target: resx = `models/*.hex` = blob inside `06` | **Yes** for all four MigrationIds (byte-identical; gzip valid) |
| Phase E Target ≠ R8 Target | **Yes** — `c895f869…` / 14364 bytes vs `aeadc713…` / 14169 bytes |
| Aggregate reproduces | **Only with a different sort than the one published** (see A-02) |

### A-02 detail (aggregate recipe mismatch)

| Implementation | Sort used | Result |
| --- | --- | --- |
| Published recipe, step 3 = `System.StringComparer.Ordinal` | ordinal | `AA65157488692643EBE54E17A756CE0A4A1BB9AAC05FAD7B85779A2B92455A8E` |
| PowerShell `Sort-Object` (culture-aware) | culture | `278D71D5796BA5F235A96BAE980D5E2245D9FA59215851DB5A92572B7AB430B6` |

Both runs used the same entry set (manifest + 64 paths), the same path form
(forward slash, `path` + LF then raw bytes), and no BOM. The claimed value is
real and repeatable, but a third party who follows the written recipe gets a
different hash. The recipe text is wrong, or the value must be republished.

## 4. Disposition of prior findings

| ID | Disposition | Evidence |
| --- | --- | --- |
| FB-01 history gates | **PASS** | `06` drops `#FinalHistOk` first; each of the 5 DML batches re-checks the gate; post-check re-checks it |
| FB-02 R7 write gating | **PASS** | `04`: 2/2 DDL batches gated, work in one transaction |
| FB-03 Phase E gating | **PASS** | `05`: 14/14 DDL batches gated; `02`: 3/3, `03`: 4/4, `06`: 5/5 |
| FB-04 NOT NULL before indexes | **PASS** | `05`: `ALTER COLUMN CompanyId INT NOT NULL` at line 560, `CREATE INDEX IX_MST_SupportMapping_Company` at line 578 |
| FB-05 gate invalidation | **PASS** | Gate dropped before every mid-file `RETURN`; `#FinalPhaseEApplied` blocks post-check after early success |
| FB-09 `Permission.CreatedBy` | **PASS** | `01`:87–98 hard-checks Role/Permission columns; `08` re-checks its insert columns |
| N-01 ambiguity predicate | **Logic PASS, execution FAIL (A-01)** | `05`:160–195 uses only `COUNT(DISTINCT u.CompanyId) > 1`, plus unresolved-agent and non-1094 refusals; no `COUNT(*)` ambiguity. The statement cannot compile on the target (A-01) |
| N-02 Phase E Target | **PASS** | See table above; Target `SupportMapping` entity has `CompanyId` Int32 NOT NULL, `BranchId` nullable, `CreatedByCode`/`ModifiedByCode` String(50); R8 has none of these. Designer header no longer says placeholder |
| N-03 runbook | **PASS** | Runbook mandates `sqlcmd -b -I` for every stage, runtime-copy + hash CSV, stop conditions, no in-place `@ConfirmApply` edit |
| N-04 index shape | **PASS** | `05` validates key ordinals, uniqueness, filter tokens, no extra includes for `IX_BranchId`, `IX_MST_SupportMapping_Company` and the three UIX; mirrored in `90`:81–152 |
| N-05 manifest scope | **PASS** | All package files manifested; classes documented; evidence frozen |
| N-06 aggregate | **PARTIAL** | Value reproducible, published recipe is not (A-02) |
| N-07 preflight residual | **PASS** | `01`:168 inventories `IX_BranchId`; RBAC columns checked |
| N-08 WHO-1 Option A | **PASS** | `07` keeps `@CreateManager = 0`; `90`:247–262 fails on any `ITSM_Manager` approval/config grant, including `%Approval%` patterns |
| N-09 duplicate probes | **FAIL on first apply (A-01)** | Correct probes at `05`:198–234, but they cannot be reached on a schema without `CompanyId` |
| N-10 UIX shape | **PASS** | Wrong key/filter/include shape refuses closed |
| N-11 obsolete permission | **PASS** | `08` rolls back when a required key exists with `IsObsolete = 1` |
| N-12 tenant isolation | **PASS** (with A-03 caveat) | `90`:225–238 fails on `SupportMapping` NULL/≠1094, and on NULL `CompanyId` for `SupportGroup`, `SupportGroupMapping`, `SlaPolicy`; global `MST_SlaMetricDefinition` NULL is allowed |
| N-13 model HASHBYTES | **OPEN (deferred, optional)** | Not a blocker |
| RBAC prerequisites | **PASS (static)** | `07` checks `usp_CreateRole` signature and `Role` columns; `08` checks every insert column; both match `00_RBAC_SCHEMA_EVIDENCE.md` |

## 5. New findings

### A-01 — BLOCKER: stage `05` batch 1 cannot compile on the target schema

`05_PhaseE_SupportMapping_FINAL.sql` lines 160–163:

```sql
IF COL_LENGTH(N'itsm.MST_SupportMapping', N'CompanyId') IS NOT NULL
   AND EXISTS (
        SELECT 1 FROM itsm.MST_SupportMapping
        WHERE CompanyId IS NOT NULL AND CompanyId <> @ApprovedCompanyId)
```

The same pattern repeats at lines 185–190 (`m.CompanyId IS NULL`) and 218–229
(the `ELSE` branch of the duplicate probes).

The table exists but the column does not (LIVE reconciliation: Phase E
`CompanyId` MISSING). SQL Server binds column names for a whole batch before it
runs any statement, and a runtime `IF` cannot protect a statically written
column reference. The batch fails with `Msg 207, Invalid column name
'CompanyId'`; the error is severity 16, so `sqlcmd -b` stops the stage.

Effect:

1. Stage 05 can never run on the LIVE pre-apply schema.
2. The N-01 and N-09 pre-DDL refusals never execute, so the remediation that
   this review was asked to verify is unreachable.
3. The disposable re-proof will only catch this if it starts from a **pre-Phase-E**
   restore. The current disposable database still has a nullable `CompanyId`, so
   a re-run there would compile and then refuse as partial state.

Required correction: put every `CompanyId`-dependent probe behind
`EXEC sys.sp_executesql N'…'` (or move it into a batch that runs after
`ADD CompanyId`), and keep the static `COL_LENGTH` branch free of column
references. Re-hash `05` afterwards.

### A-02 — MEDIUM: aggregate recipe does not match the claimed value

See §3. Either change step 3 of the recipe (and the report) to "PowerShell
`Sort-Object` (culture-aware)", or republish the value computed with the
documented ordinal sort.

### A-03 — LOW/MEDIUM: `90_POSTFLIGHT` has the same construct

`90`:225, 229, 234, 238 use `IF COL_LENGTH(…) IS NOT NULL AND EXISTS (SELECT …
WHERE CompanyId …)`. After a successful `05` the column exists, so the normal
path is safe. But if `05` fails, postflight aborts with Msg 207 instead of
reporting `STRUCTURAL FAIL` — the diagnostic case is lost. Use dynamic SQL for
these four tenant checks.

### A-04 — LOW: manifest header names a file that does not exist

The header says the entry set excludes `_regen_manifest.ps1`, but no such file
is in the package. This is a dangling reference, not an integrity gap (no file
is unmanifested).

## 6. What was not verified

- No SQL was run, against LIVE or the disposable database.
- LIVE column contracts come from the quoted `describe_table` record in
  `00_RBAC_SCHEMA_EVIDENCE.md`; I could not re-query LIVE.
- A-01 rests on documented SQL Server binding behaviour and static reading, not
  on an observed failure.
- No disposable re-proof of the consolidated package exists yet.
- Application behaviour, EF replay, and rollback execution were not tested.

## 7. Conditions for the next review

1. Fix A-01 in `05`, regenerate manifest and aggregate.
2. Fix A-02 (recipe text or value).
3. Fix A-03 (postflight dynamic SQL).
4. Correct the A-04 header reference.
5. Owner-authorized disposable restore from a fresh LIVE backup (pre-Phase-E),
   then full re-proof with `sqlcmd -b -I` runtime copies.

LIVE cutover stays **not approved**. A PASS on the disposable re-proof and this
review's conditions does not grant LIVE authority; that remains an owner/CAB
decision that must name the final aggregate hash and recovery point.
