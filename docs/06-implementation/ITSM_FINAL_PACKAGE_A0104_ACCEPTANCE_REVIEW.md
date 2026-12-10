# ITSM FINAL package — A-01..A-04 targeted acceptance review

| Field | Value |
| --- | --- |
| Review type | Independent, read-only, targeted re-review (A-01..A-04) |
| Date | 2026-12-10 |
| Reviewer | FreeBuff |
| Worktree | `D:\PersonalRnD\AminrupWorks\Anmol_Digitization_itsm_project_remediation` |
| Branch / HEAD | `release/itsm-project-remediation` / `ff504f935a665450b3f32eb5a833f8bc968ed1d0` |
| Package | `Database/Deployments/ITSM_LIVE_FINAL_NOT_APPROVED/` |
| Prior review | `ITSM_FINAL_PACKAGE_ACCEPTANCE_REVIEW.md` (REJECT — A-01) |
| Remediation report | `ITSM_FINAL_PACKAGE_A0104_REMEDIATION_REPORT.md` |
| Manifest | 64 entries (65 files incl. manifest); 64/64 match disk |
| Aggregate SHA256 | `FD19CF3AFE5BF1B125107D08333C325864E5A7E39D421EC21A957AB2B5FFB5DA` — **reproduced, twice, identical** |
| SQL executed | **None** |
| Package / database modified | **None** (this report is the only file added) |

## 1. Verdict

**ACCEPT WITH CONDITIONS.**

A-01, A-02, A-03 and A-04 are corrected in the package and the corrections hold
under independent static verification. The aggregate value is now the value that
the published recipe produces. No previously closed finding was reopened.

Two conditions remain. They are execution-proof and diagnostics issues, not
known code blockers:

1. No execution proof exists for this snapshot. A disposable restore from a
   **pre-Phase-E** LIVE backup, then a full `sqlcmd -b -I` run, is still needed.
2. `90_POSTFLIGHT.sql` still has static column references that can turn a
   diagnostic report into a compile failure (R-01, R-02 in §6). These are
   fail-closed and off the runbook's mainline, so they do not block acceptance,
   but they should be closed or recorded as accepted limitations.

LIVE cutover remains **not approved**.

## 2. Integrity (checked independently, not from the remediation report)

| Check | Method | Result |
| --- | --- | --- |
| Manifest entries parsed | Python, 64-char hash + space + path | **64** |
| Duplicate paths | set compare | **0** |
| Entries matching disk bytes | fresh SHA256 per entry | **64 / 64** |
| Files on disk not in manifest | full `os.walk` of package | **0** (65 files = 64 entries + manifest) |
| Listed paths missing on disk | set compare | **0** |
| Aggregate, published recipe (`Array.Sort` + `StringComparer.Ordinal`, forward slash, `path`+LF then bytes, uppercase) | Python ordinal re-implementation | `FD19CF3A…B5DA` — **match** |
| Aggregate run twice | same script, two runs, `diff` | **identical** |
| `05` / `90` hashes | `sha256sum` | `C30C12A9…34F3` / `3AC52C1C…05FF` — match manifest |

Note: manifest paths for `evidence\…` and `models\…` use backslashes; recipe step 2
normalizes to forward slash. Applied as written, the recipe reproduces the
claimed value, so this is consistent, not a defect.

## 3. A-01 — stage 05 compile-time `CompanyId` binding

**Corrected. Verified.**

`05_PhaseE_SupportMapping_FINAL.sql`: batch 1 is lines **28–275** (first `GO` at
276). I stripped comments and string literals from that batch and searched for
identifiers. `itsm.MST_SupportMapping.CompanyId` no longer appears as a static
identifier anywhere in batch 1.

| Batch-1 statement | Line | Column named | Safe when column absent |
| --- | --- | --- | --- |
| Already-applied checklist | 59–86, 87–114 | `COL_LENGTH`, `sys.columns` only | Yes |
| Unresolved `SupportAgentCode` refusal | 140 | `MST_SupportMapping.SupportAgentCode` (pre-existing) | Yes |
| Cross-company ambiguity refusal | 145–156 (`HAVING COUNT(DISTINCT u.CompanyId) > 1` at 153) | `MST_UserMaster.CompanyId` only | Yes |
| Absent-column tenant refusal | `IF COL_LENGTH … IS NULL` branch, `RAISERROR` at **174** | `MST_UserMaster.CompanyId` only | Yes |
| Present-column tenant probe | dynamic, `EXEC sys.sp_executesql` at **193**, refusals 201 / 206 | `@CidProbeSql` text only | Yes — string literal |
| Absent-column duplicate probe | static, `RAISERROR` at **228** | `CategoryId` / `SubCategoryId` / `ItemId` (pre-existing) | Yes |
| Present-column duplicate probe | dynamic, `EXEC sys.sp_executesql` at **249**, refusal 252 | `@DupSql` text only | Yes — string literal |
| Partial-state refusal | 257–270 (`COL_LENGTH` / `sys.indexes` only) | `COL_LENGTH` only | Yes |

Later batches reference `m.CompanyId` statically, which is correct by design:
`ALTER TABLE itsm.MST_SupportMapping ADD CompanyId INT NULL` runs in its own
batch at **283**, and the backfill batch (303–372) compiles after it.

Requirements met:

- Missing `CompanyId` cannot produce compile-time Msg 207 in batch 1. Confirmed
  by identifier scan of the batch, not by execution.
- Existing-`CompanyId` probes run through `sys.sp_executesql` with an
  `OUTPUT` parameter. Confirmed at lines 193 and 249.
- N-01 / N-09 remain effective. The absent-column path (the LIVE first-apply
  path) still refuses: unresolved agent (140), cross-company ambiguity (153,
  `COUNT(DISTINCT u.CompanyId) > 1` — not `COUNT(*)`), non-1094 or NULL
  resolution (174), and post-backfill duplicate violations (228). The
  present-column path keeps the same predicates in dynamic form.
- Invalid data refuses before DDL. All refusals in batch 1 return before the
  gate `#FinalPhaseEOk` is created at 237–238, and every mutating batch
  (2–14) tests the gate first.

## 4. A-03 — stage 90 missing `CompanyId`

**Corrected. Verified for the `CompanyId` case.**

`90_POSTFLIGHT.sql` is one batch (lines 15–371).

| Check | Line | Behaviour when column absent |
| --- | --- | --- |
| `SupportMapping.CompanyId` structural | 76–77 | `COL_LENGTH` / `sys.columns`; `SET @StructuralFail += 1` |
| `SupportMapping` tenant probe | 222–238, `EXEC` at 232 | `COL_LENGTH IS NULL` → `+1`; else dynamic probe |
| `SupportGroup.CompanyId` NULL probe | 240–250, `EXEC` at 245 | guard + dynamic |
| `SupportGroupMapping.CompanyId` NULL probe | 252–262, `EXEC` at 257 | guard + dynamic |
| `SlaPolicy.CompanyId` NULL probe | 264–274, `EXEC` at 269 | guard + dynamic |
| non-1094 tenant inventory | 277–286, `EXEC` at 279 | guarded, dynamic |
| `AgentMaps_1094` | 336–342, `EXEC` at 338 | guarded, dynamic, `@cnt` OUTPUT |

No `RETURN` occurs before the final report at 360, so after a failed `05` the
postflight still prints the STRUCTURAL/OPERATIONAL table and the remaining
counts. The prior A-03 defect (Msg 207 instead of STRUCTURAL FAIL) is closed for
`SupportMapping.CompanyId`.

## 5. A-02 and A-04

**A-02 — corrected.** Manifest header step 3 now names
`Array.Sort(paths, StringComparer.Ordinal)` and warns against culture-aware
`Sort-Object`. The published value `FD19CF3A…B5DA` is the ordinal value; I
reproduced it twice with an ordinal sort over the same entry set and path form.

**A-04 — corrected.** Header line 5 reads `SCOPE: every file under this package
directory except 00_SHA256_MANIFEST.txt.` No `_regen_manifest.ps1` reference
remains in the header, and no such file exists in the worktree (glob for
`**/*regen*` returns nothing). The only remaining `_regen` text in the package is
in `00_FREEBUFF_REVIEW_REQUEST.md` (line 21), where it describes this acceptance
criterion; it is not an instruction to run a missing script.

## 6. New findings (residual risk, not previously raised)

### R-01 — LOW: `90:73` static `AttachmentPurpose` can replace STRUCTURAL FAIL with Msg 207

`90_POSTFLIGHT.sql:73`:

```sql
IF EXISTS (SELECT 1 FROM itsm.TicketAttachments WHERE AttachmentPurpose IS NULL) SET @StructuralFail += 1;
```

`AttachmentPurpose` is added by stage `03` and is recorded MISSING in LIVE before
apply (`00_LIVE_EXECUTION_RUNBOOK.md`, "Expected preflight results"). The
`COL_LENGTH` check at line 71 cannot guard this static reference, because SQL
Server binds the whole batch at compile time — the same rule that made A-01 a
blocker.

Impact: only when `03` did not apply and `90` is run anyway. That is outside the
runbook (stop on any severity ≥ 16), and the failure is still fail-closed
(`-b` aborts, exit code non-zero), but the operator loses the STRUCTURAL FAIL
report that `90` exists to produce. On the mainline path (03 applied) line 73
compiles and runs normally.

### R-02 — LOW: `90` keeps static `CompanyId` references for columns it guards as possibly absent

- `90:308` `itsm.MST_SlaPolicy WHERE CompanyId = @ApprovedCompanyId`
- `90:310` `itsm.MST_SupportGroup WHERE CompanyId = @ApprovedCompanyId`
- `90:52`, `90:350` `itsm.MST_SlaMetricDefinition WHERE CompanyId IS NULL`

These conflict with the `COL_LENGTH` guards at 240 and 264: if those columns were
absent, the guarded branches would never report, because the batch would fail at
compile. `MST_SlaMetricDefinition.CompanyId` is expected to exist before apply
(stage `04` only seeds rows, and `01_PREFLIGHT.sql` reads the same column
statically), and SupportGroup Phase E is recorded PRESENT in LIVE. I could not
re-query LIVE to confirm `MST_SlaPolicy.CompanyId`; this is an unverified risk,
not a confirmed defect.

### R-03 — Evidence gap: no execution proof for this snapshot

The package has never been executed in this state. The Phase 2 disposable
evidence on disk comes from the **pre-remediation** runtime copies (for example
`evidence/disposable_db/runtime/05_PhaseE_SupportMapping_FINAL.sql`, hash
`3B2B5DE4…`, still with the FB-04 order defect), which is correct to preserve but
is not proof of the current files. The claim that stage `05` now compiles on a
column-less table rests on documented binding behaviour and static reading, not
on an observed run.

## 7. Regression safeguards — confirmed intact

| Safeguard | Evidence |
| --- | --- |
| FB-01 history gating | `06`: 5 DML batches, `#FinalHistOk` referenced 17 times, `@ConfirmApply bit = 0` |
| FB-02 R7 write gating | `04`: 3 batches, `#FinalR7Ok`, single transaction |
| FB-03 Phase E gating | `05`: 15 batches, every batch tests `#FinalPhaseEOk` before mutating; `02` 3/3, `03` 4/4, `06` 5/5 |
| FB-04 NOT NULL before indexes | `05`: `ALTER COLUMN CompanyId INT NOT NULL` at 582, `CREATE INDEX IX_MST_SupportMapping_Company` at 600 |
| FB-05 gate invalidation | 16 `DROP TABLE #FinalPhaseEOk` statements, placed before the 39 `PhaseE-SM-FINAL REFUSE` returns; `#FinalPhaseEApplied` blocks the post-check after early success |
| FB-09 `Permission.CreatedBy` | `01`:87–98 hard-checks Role/Permission columns; `08` re-checks all insert columns |
| N-01 / N-09 | See §3 |
| N-08 WHO-1 Option A | `07`: `@CreateManager = 0`; `90`:288–300 fails on any `ITSM_Manager` `%Approval%` / `%ApprovalConfig%` grant |
| N-12 tenant 1094 | `05`:174, 351–372 refuse non-1094 rows before and after backfill; `90`:222–230 fails on NULL/≠1094 |
| RBAC column guards | `01`:87–98; `07`:39–48 column + `usp_CreateRole` signature; `08`:20–30 and obsolete-key refusal at 95–103 |
| Stage order and stop conditions | `00_DEPLOYMENT_ORDER.md`, `00_LIVE_EXECUTION_RUNBOOK.md` §"Failure propagation" |
| `sqlcmd -b -I` guidance | Runbook "Execution tool (mandatory — N-03)"; `-b` and `-I` reasons given; runtime-copy + hash CSV rule kept |

## 8. Not verified

- No SQL was run against LIVE or the disposable database. All findings are static.
- LIVE column contracts are taken from quoted records (`00_RBAC_SCHEMA_EVIDENCE.md`,
  the 2026-12-09 reconciliation and the runbook's expected preflight output). I
  did not re-query LIVE.
- A-01's fix rests on documented SQL Server whole-batch binding, not on an
  observed run.
- R-02's `MST_SlaPolicy.CompanyId` presence on LIVE is unconfirmed.
- Rollback execution, EF replay and application behaviour were not tested.

## 9. Conditions

1. Execute the package on a disposable database restored from a **fresh
   pre-Phase-E** LIVE backup, with `sqlcmd -b -I` runtime copies and a hash CSV,
   and capture the output of every stage. Stage `05` must reach its refusals and
   DDL, not Msg 207.
2. Close R-01 (make `90:73` dynamic, or state the limitation in the runbook), and
   confirm or guard `MST_SlaPolicy.CompanyId` and `MST_SupportGroup.CompanyId`
   under R-02.
3. Do not grant LIVE authority on this review. Any LIVE approval must name
   aggregate `FD19CF3AFE5BF1B125107D08333C325864E5A7E39D421EC21A957AB2B5FFB5DA`
   and the recovery point, as the runbook requires.
