# FreeBuff Independent Review — ITSM LIVE FINAL SQL Package

| Field | Value |
|---|---|
| Reviewer identity | **FreeBuff** (independent, read-only reviewer) |
| Review timestamp | 2026-12-09, approx. 23:33–23:50 IST (UTC+05:30) |
| Mode | **READ-ONLY static review.** No SQL executed against any server. No database restored. No package file modified. No commit / push / merge / deploy. |
| Repository (worktree) | `D:\PersonalRnD\AminrupWorks\Anmol_Digitization_itsm_project_remediation` |
| Branch verified | `release/itsm-project-remediation` (`git rev-parse --abbrev-ref HEAD`) — **PASS** |
| HEAD verified | `ff504f935a665450b3f32eb5a833f8bc968ed1d0` (`git rev-parse HEAD`) — **PASS** |
| Package path | `Database/Deployments/ITSM_LIVE_FINAL_NOT_APPROVED/` (untracked in Git) |
| Review request | `Database/Deployments/ITSM_LIVE_FINAL_NOT_APPROVED/00_FREEBUFF_REVIEW_REQUEST.md` (left unmodified; its `Status` field still reads "REQUESTED") |
| Only file written by this review | `docs/06-implementation/ITSM_FREEBUFF_FINAL_PACKAGE_REVIEW.md` (this file) |
| Package state reviewed | The **39-file** state whose aggregate is `7931FA50…3886` (§3). The package changed **during** this review through a concurrent actor (not this reviewer); see §3.5. |

**Status vocabulary:** PASS | FAIL | BLOCKED | NOT VERIFIED | ENVIRONMENTAL.
Severity: CRITICAL | HIGH | MEDIUM | LOW | INFO.

---

## 1. Executive verdict

**Overall recommendation: 2 — Proceed only after specified remediation.**

The package's integrity, model blobs, RBAC contract, WHO-1 Option A posture, and seed-template discipline all hold up under static review. However, three stages are **fail-open across `GO` batch boundaries**. In `04` and `06`, and in seven DDL batches of `05`, a `RETURN` in the first batch (the `@ConfirmApply = 0`, wrong-server, or schema-verification refusal) does **not** stop the batches that follow. Running `06` unmodified in SSMS writes four EF history rows even with `@ConfirmApply = 0` and with schema stages incomplete. Separately, `05` creates the `CompanyId` indexes **before** `ALTER COLUMN CompanyId INT NOT NULL`. SQL Server's documented `ALTER COLUMN` restrictions mean that alter is expected to fail, so `05` cannot reach its own post-check PASS.

The server/database guards are hard-coded to the LIVE identity, so the package cannot run against a disposable database without per-file edits. There is no controlled mechanism for those edits, so disposable evidence could not be tied to the hashed artifacts.

Disposable **schema-validation** evidence is **absent (stages NOT EXECUTED)**. During this review a concurrent actor added restore-only evidence (§3.5, §8, quoted record). It states that `AnmolDristi_ITSM_Validation` was restored on the **same instance as LIVE**. That means every stage's `DB_NAME() = 'AnmolDristi'` guard refuses on the disposable database, and the ungated batches are the only barrier between a wrong-database session and a LIVE write. No disposable or LIVE execution outcome is claimed by this review. **LIVE cutover is not approved by this review** — that decision belongs to the owner/CAB.

---

## 2. Package inventory (39 files) — every file opened

| # | Relative path | Bytes | Reviewed | Notes |
|---|---|---:|---|---|
| 1 | `_prior_packages_hash_snapshot.csv` | 14881 | Yes | 97 rows; re-verified (§3.3) |
| 2 | `00_DEPLOYMENT_ORDER.md` | 2176 | Yes | |
| 3 | `00_FINDING_CORRECTION_MAP.md` | 2544 | Yes | |
| 4 | `00_FREEBUFF_REVIEW_REQUEST.md` | 1383 | Yes | Not modified; no "NOT APPROVED" banner string (request doc) |
| 5 | `00_HANDOVER.md` | 3215 | Yes | |
| 6 | `00_LIVE_EXECUTION_RUNBOOK.md` | 3501 | Yes | |
| 7 | `00_MIGRATION_HISTORY_STRATEGY.md` | 1582 | Yes | Stale "Delta" naming (FB-14) |
| 8 | `00_SHA256_MANIFEST.txt` | 4149 | Yes | 38 entries; excludes itself |
| 9 | `00_SOURCE_REFERENCES.md` | 2117 | Yes | |
| 10 | `00_STATIC_CHECKS.md` | 1174 | Yes | Conflict notice (FB-10) |
| 11 | `01_PREFLIGHT.sql` | 10069 | Yes | Single batch, read-only |
| 12 | `02_R6_SupportGroups_FINAL.sql` | 7369 | Yes | 5 batches |
| 13 | `03_R8_ResolutionAttachment_FINAL.sql` | 8404 | Yes | 7 batches |
| 14 | `04_R7_SlaMetricSeeds_FINAL.sql` | 4173 | Yes | 3 batches; **write batch ungated** (FB-02) |
| 15 | `05_PhaseE_SupportMapping_FINAL.sql` | 21598 | Yes | 15 batches; **7 DDL batches ungated** (FB-03/04/05) |
| 16 | `06_MigrationHistory_FINAL.sql` | 116914 | Yes | 7 batches; **4 INSERT batches ungated** (FB-01) |
| 17 | `07_RBAC_CreateRoles_FINAL.sql` | 4610 | Yes | Single executable batch |
| 18 | `08_RBAC_RegisterPermissions_FINAL.sql` | 4007 | Yes | Single executable batch |
| 19 | `09_RBAC_GrantRolePermissions_FINAL.sql` | 4264 | Yes | Single executable batch |
| 20 | `10_AgentAssignment_Inventory_FINAL.sql` | 3313 | Yes | Grant template commented out |
| 21 | `20_SEED_PREREQUISITES.md` | 2272 | Yes | |
| 22 | `21_SEED_TicketStatuses_TEMPLATE.sql` | 1517 | Yes | Template only |
| 23 | `22_SEED_CatalogHierarchy_TEMPLATE.sql` | 1250 | Yes | Template only |
| 24 | `23_SEED_PriorityImpactUrgencyRequestType_TEMPLATE.sql` | 1099 | Yes | Template only |
| 25 | `24_SEED_SlaCalendarsBusinessHours_TEMPLATE.sql` | 1449 | Yes | Template only |
| 26 | `25_SEED_SlaPoliciesTargets_TEMPLATE.sql` | 1428 | Yes | Template only |
| 27 | `26_SEED_ApprovalConfiguration_TEMPLATE.sql` | 1005 | Yes | Template only |
| 28 | `27_SEED_SupportGroupsRouting_TEMPLATE.sql` | 1577 | Yes | Template only |
| 29 | `90_POSTFLIGHT.sql` | 12527 | Yes | Single batch, read-only |
| 30 | `99_ROLLBACK_COMPENSATION.md` | 1916 | Yes | |
| 31 | `evidence/disposable_db/00_EVIDENCE_STATUS.md` | 962 | Yes | EMPTY / NOT EXECUTED (as verified; later modified by a concurrent actor, §3.5) |
| 32 | `models/202611261430000_AddSupportGroups.hex` | 21256 | Yes (decoded) | |
| 33 | `models/202611261430000_AddSupportGroups.sha256.txt` | 64 | Yes | |
| 34 | `models/202611262145000_AddSlaTatMonitoring.hex` | 28266 | Yes (decoded) | |
| 35 | `models/202611262145000_AddSlaTatMonitoring.sha256.txt` | 64 | Yes | |
| 36 | `models/202611271610000_AddResolutionAttachmentPurpose.hex` | 28340 | Yes (decoded) | |
| 37 | `models/202611271610000_AddResolutionAttachmentPurpose.sha256.txt` | 64 | Yes | |
| 38 | `models/202612041200000_CompanyWideCategoryRouting.hex` | 28340 | Yes (decoded) | Byte-identical to #36 |
| 39 | `models/202612041200000_CompanyWideCategoryRouting.sha256.txt` | 64 | Yes | Identical to #37 |

Total: **39 files, 354,903 bytes.**

---

## 3. Integrity verification (independent)

### 3.1 SHA256 manifest — 38 entries

Method: parsed every `^[0-9A-F]{64}␠␠<path>` line of `00_SHA256_MANIFEST.txt` and recomputed it with `Get-FileHash -Algorithm SHA256` against the on-disk file.

| Check | Result |
|---|---|
| Manifest entries parsed | 38 |
| Matching hashes | **38 / 38 — PASS** |
| Mismatches | 0 |
| Files on disk not in manifest | 1 — `00_SHA256_MANIFEST.txt` itself (expected; a manifest cannot list its own hash) |
| `00_SHA256_MANIFEST.txt` own SHA256 (observed) | `4349F0A07CC2AE5326E7239A7E04DFAF891D7B235DE4F00171F2591440D1BDA1` |

### 3.2 Package aggregate content hash

| Item | Value |
|---|---|
| Coordinator-stated aggregate | `7931FA50ED594860BFDD69899C49871FBF2FE7A755FBD533C9D8B34E93A63886` |
| Reviewer-observed aggregate | `7931FA50ED594860BFDD69899C49871FBF2FE7A755FBD533C9D8B34E93A63886` — **PASS (reproduced)** |
| Algorithm that reproduces it | SHA256 over the concatenation, for **all 39 files** (manifest included), ordered by forward-slash relative path (ordinal), of `UTF8(relativePath + "\n")` followed by the raw file bytes. |
| Note | The algorithm is not written down anywhere in the package. It is described in prose only in `docs/06-implementation/ITSM_DISPOSABLE_DB_VALIDATION_REPORT.md` §2 as "sorted relative paths + file bytes". The exact separator was inferred by this reviewer through trial. Recommend recording the exact algorithm in the package (FB-20). |
| Supplementary reviewer aggregates (algorithm: `UPPERHASH␠␠relpath(fwd-slash)\n` lines, ordinal sort, trailing LF) | excluding manifest (38): `F87161BFB57528DD0D91516D78AF9C79C102D4A57D6E9D4D52AB0B560F8D8C63`; all 39: `923D76D92AE05875E0A38E7B1DC4ACB8DC5ED2FB08A9F51EBD7E6FE388AC908C` |

### 3.3 Prior-package hash snapshot (`_prior_packages_hash_snapshot.csv`)

| Package | Snapshot rows | Files on disk | Hash matches | Extra files on disk |
|---|---:|---:|---:|---|
| `ITSM_LIVE_NOT_APPROVED_20261209` (V1) | 24 | 24 | 24 | none |
| `ITSM_LIVE_REMEDIATION_V2_NOT_APPROVED_20261209` (V2) | 39 | 39 | 39 | none |
| `ITSM_LIVE_REMEDIATION_V2_DELTA_20261209_NOT_APPROVED` (DELTA) | 34 | 34 | 34 | none |
| **Total** | **97** | **97** | **97 — PASS** | — |

This shows that V1, V2, and DELTA are unchanged **since the snapshot was taken**. It does not prove they are unchanged since the earlier reconciliation audit (see FB-18).

### 3.4 EF history Model blobs

For each MigrationId, I decoded the `.resx` `Target` resource (base64) under `AnmolDristi/ITSM/DAL/Migrations/` and compared it byte-for-byte with: (a) the `0x…` literal inlined in `06_MigrationHistory_FINAL.sql`, (b) `models/*.hex`, and (c) `models/*.sha256.txt`.

| MigrationId | `.resx` bytes / sha256 | Inline `06` | `models/*.hex` | Sidecar | gzip decompress | Result |
|---|---|---|---|---|---|---|
| `202611261430000_AddSupportGroups` | 10627 / `47304bc9…caa5ae` | identical | identical | identical | OK (148,849 B) | **PASS** |
| `202611262145000_AddSlaTatMonitoring` | 14132 / `f0952833…f98b5c` | identical | identical | identical | OK (207,875 B) | **PASS** |
| `202611271610000_AddResolutionAttachmentPurpose` | 14169 / `aeadc713…aa7817` | identical | identical | identical | OK (208,194 B) | **PASS** |
| `202612041200000_CompanyWideCategoryRouting` | 14169 / `aeadc713…aa7817` | identical | identical | identical | OK (208,194 B) | **PASS** (bytes) — see FB-08 |

No `Model = 0x` literal is present in `06`. `ContextKey` = `AnmolDristi.ITSM.DAL.Migrations.Configuration` and `ProductVersion` = `6.4.4` are consistent across `01`, `06`, and `90`.

### 3.5 Package changed during this review (concurrent actor — additive notice)

The post-write re-verification (~23:45 IST) found that the package had changed since the §3.1/§3.2 verification. **This reviewer did not make these changes.** File timestamps precede this report's first write (23:44:51).

| Observation | Value |
|---|---|
| File count | **40** (was 39) |
| Manifest re-check | **37 / 38** — mismatch on `evidence/disposable_db/00_EVIDENCE_STATUS.md` (now 1401 B, SHA256 `9E6D0022F0B1E5444B631BF34ED2FA898EF8B39F57CCA99F8ABFC86EEB0C9781`, written 23:44:07) |
| New file not in manifest | `evidence/disposable_db/01_RESTORE_EVIDENCE_20261209.md` (3971 B, written 23:44:05) |
| SQL stages, docs, models | Unchanged (the other 37 manifest entries still match) |

Consequences:

- The **aggregate `7931FA50…3886` no longer describes the on-disk package.** My verdicts in §4–§12 apply to the reviewed 39-file state. All SQL and Markdown deliverables other than the evidence-status file are byte-identical to that state, so the findings still stand.
- The manifest is now stale for the evidence folder. The package owner must regenerate it, or explicitly exclude `evidence/` from the manifest scope; this review does neither (decision pending).
- Content of the new evidence is summarized in §8 as a **quoted record**; it was not verified by this reviewer.

### 3.6 Concurrent disposable activity observed after the report's first write (snapshot ~23:47 IST)

A final re-check found the package at **54 files** and still changing. Everything below is a **quoted record** of another actor's work; this reviewer only listed, hashed, and diffed files read-only.

| Time | File (under `evidence/disposable_db/`) | Reviewer observation |
|---|---|---|
| 23:46:00 | `runtime/01…90` — 11 runtime copies of stages `01`–`10`, `90` | For `02`–`10` and `90`, `git diff --no-index` against the reviewed originals shows **only** `@ExpectedDatabase` → `N'AnmolDristi_ITSM_Validation'` and, on mutating stages, `@ConfirmApply` → `1`. Runtime `01` **also** changes header comment text (escapes the `*/`, see FB-21) and replaces em-dashes in literals (FB-22). |
| 23:46:00 | `runtime/00_RUNTIME_COPY_HASHES.csv` (11 rows) | Current runtime hashes match the CSV for 10/11 files. `01_PREFLIGHT.sql` does **not** match: it was being re-edited at snapshot time (CSV note: "comment */ escape + prior retarget"). |
| 23:46:08 | `02_RUNTIME_CONTROLS.md` | States: tool `sqlcmd … -d AnmolDristi_ITSM_Validation -I -b`; `@CreateManager` stays 0; it cites this report's recommendation 2 and says the "Owner authorized disposable Phase 2 anyway"; it lists FB-01/02/03 as "mitigated operationally" and FB-04 as "expected FAIL". **The owner authorization is NOT VERIFIED by this reviewer.** |
| 23:46:13 | `03_PREFLIGHT_OUTPUT.txt` | `Msg 102 … Line 12 … Incorrect syntax near '/'` — corroborates FB-21. |

Effect on findings (additive; original package files are unchanged):

- **FB-06:** a controlled runtime-copy mechanism now exists **outside** the hashed package scope, and for 10 of 11 copies it is limited to guard constants (verified by diff). The reviewed package itself is still unparameterized. Classification stays BLOCKED for the package; the runtime-copy approach is noted as a reasonable interim control.
- **FB-07:** the quoted runtime controls name `sqlcmd -I -b`. `-I` addresses the filtered-index setting. `-b` makes `sqlcmd` stop at the first severity-16 error, which also stops the FB-05 refusal cascades. It does **not** remediate FB-01/02/03: in the runtime copies the guards are retargeted and `@ConfirmApply = 1`, so they pass by design, and the package files themselves remain fail-open for anyone who runs them without `-b`.
- No stage transcript beyond the failed preflight was present at snapshot time. **No disposable PASS is recorded.**

---

## 4. Finding register

Terminology: each SQL stage opens with a `SET NOCOUNT/XACT_ABORT … GO` preamble. In this register, "batch 1" means the **guard batch** that follows that preamble (the batch that declares `@ExpectedServer` / `@ConfirmApply` and `RETURN`s on refusal). The batch counts in §2 are `GO` counts. Line numbers refer to the files as hashed in §3.1.

| ID | Severity | Class | Area | Finding (evidence) |
|---|---|---|---|---|
| **FB-01** | **CRITICAL** | **FAIL** | `06` history gate | **History inserts are not gated.** Every refusal (wrong server/DB, `@ConfirmApply <> 1`, R6/R7/R8/Phase E schema incomplete, history table missing) is a `RAISERROR … RETURN` in **batch 1** (lines 22–77). `RETURN` exits only the current batch. The four `INSERT INTO itsm.__MigrationHistory` batches (lines 78–94, 96–112, 114–130, 132–148) follow separate `GO`s and carry **no** gate (no temp-table check, no re-test of `@ConfirmApply`, server, or schema). Executed as authored in SSMS, or in `sqlcmd` without `-b` / `:on error exit`, the script inserts all four rows **with `@ConfirmApply = 0`, against any server/database, and before stages 02–05 pass**. This contradicts `00_DEPLOYMENT_ORDER.md` ("ONLY after 02–05 post-checks PASS"), `00_MIGRATION_HISTORY_STRATEGY.md`, and the script's own header. The impact is persistent EF history/schema drift on the target. |
| **FB-02** | **HIGH** | **FAIL** | `04` confirmation | The guard batch (lines 20–60) uses `RETURN`. The write batch (lines 62–92: `BEGIN TRAN; INSERT … Response/Resolution; COMMIT`) has **no gate**. Running `04` unmodified (`@ConfirmApply = 0`) still inserts the two global `MST_SlaMetricDefinition` rows, on any server/database where that table exists. The row content matches EF `AddSlaTatMonitoring.cs` lines 315–322, but this is still a LIVE write without the confirmation the runbook requires. |
| **FB-03** | **HIGH** | **FAIL** | `05` fail-closed gate enforcement | The already-applied / partial-state **logic** in batch 1 (lines 50–124) is complete: every column, `IX_BranchId`, `IX_MST_SupportMapping_Company`, three filtered uniques, and BranchId FK enabled+trusted, with partial → refuse. **Enforcement is incomplete.** Only batches 2–4, the drop batch, and the `ALTER COLUMN BranchId` batch check `#FinalPhaseEOk`. These seven later batches have **no gate**: `CREATE INDEX IX_BranchId` (273–274); FK add (277–302); FK `WITH CHECK CHECK` (305–323); `CREATE INDEX IX_MST_SupportMapping_Company` (326–327); three `CREATE UNIQUE INDEX … UIX_MST_SupportMapping_*` (330–335); `ALTER COLUMN CompanyId INT NOT NULL` (338–349). Example: in a partial state where `CompanyId` exists but its indexes do not, batch 1 prints "partially applied … fail closed", and the ungated batches then create those indexes anyway. The same ungated batches also run with `@ConfirmApply = 0` and on the wrong server/database (where schema permits). |
| **FB-04** | **HIGH** | **FAIL (static)** / NOT VERIFIED (execution) | `05` DDL ordering | `05` creates `IX_MST_SupportMapping_Company` and the three filtered unique indexes **keyed on `CompanyId`** (lines 326–335), and only **then** runs `ALTER TABLE … ALTER COLUMN CompanyId INT NOT NULL` (line 348). SQL Server does not allow `ALTER COLUMN` on a column used in an index (the only exceptions are widening varchar/nvarchar/varbinary). The expected outcome is an error such as Msg 5074/4922, after which `CompanyId` stays nullable, the post-check FAILs (line 356), and the table is left partially applied (BranchId FK and `IX_BranchId` already dropped and recreated). On rerun, batch 1 classifies the state as partial and refuses. **Stage 05 is not expected to reach PASS as authored.** The repository's own DBA script `AnmolDristi/Database/itsm_company_wide_category_routing.sql` uses the opposite, correct order: `ALTER COLUMN CompanyId INT NOT NULL` at line 1240 **before** the `CompanyId` index creation at lines 1242–1243 and 1291–1298. Confirmation needs a disposable run. |
| **FB-05** | **HIGH** | **FAIL** | `02`/`03`/`05` temp-table gate design | The batch gate (`#FinalR6Ok`, `#FinalR8Ok`, `#FinalPhaseEOk`) has two weaknesses. (a) **Mid-script refusals do not invalidate it.** In `05`, the refusal at line 163 (ambiguous agent mapping) or line 241 (unexpected BranchId-keyed index) issues `RETURN` but leaves `#FinalPhaseEOk` in place. The next gated batches then drop the BranchId FK / `IX_BranchId` and `ALTER COLUMN BranchId INT NULL` (lines 199–271) despite the refusal. The same pattern appears in `02` (line 73 refuse → FK batch still runs) and `03` (line 59 refuse → CK/UX batches still run). (b) **A stale gate from an earlier run in the same session bypasses the batch-1 guards.** The temp table is dropped/created only **after** the server/DB/confirm checks (e.g. `02` lines 45–47). If an operator re-runs in the same session after changing `@ConfirmApply` back to 0, or switches database with `USE`, batch 1 refuses but the later batches still see the old gate. |
| **FB-06** | **HIGH** | **BLOCKED** | Disposable-DB executability | Every stage (`01`–`10`, `21`–`27`, `90`) hard-codes `@ExpectedServer = N'MUMANMOAPP01\SQLEXPRESS'` and `@ExpectedDatabase = N'AnmolDristi'`. A disposable restore on another instance or under another name fails these guards. On the LIVE instance a restore cannot reuse the name `AnmolDristi`. The package has no parameterization (for example SQLCMD variables) and no documented, hashed "disposable variant", so disposable execution needs ad-hoc edits to 21+ files. Those edits break the manifest, which means disposable evidence would not be for the reviewed artifacts unless a controlled diff is recorded. The runbook also requires editing `@ConfirmApply = 1` inside the files, and it does not say how the hashes of the executed copies are recorded. |
| **FB-07** | MEDIUM | FAIL | Session settings / execution tool | No stage pins `SET QUOTED_IDENTIFIER ON` or `SET ANSI_NULLS ON`. Filtered indexes (`03` `UX_itsm_TicketAttachments_OneResolution`; `05` three `UIX_MST_SupportMapping_*`) require `QUOTED_IDENTIFIER ON`. `sqlcmd` connects with `QUOTED_IDENTIFIER OFF` unless `-I` is passed. The runbook names neither the execution tool nor `-b` / `:on error exit`, and those settings also determine the impact of FB-01/02/03. The repo DBA script sets `QUOTED_IDENTIFIER ON` (`itsm_company_wide_category_routing.sql` line 78). |
| **FB-08** | MEDIUM | NOT VERIFIED (owner acceptance) | `06` Phase E Model | Byte identity of the Phase E and R8 Targets is a real repository fact (verified, §3.4), so this is not fabrication. However, the decompressed Phase E EDMX does **not** contain `IsCompanyDefault`, so the history row for `202612041200000_CompanyWideCategoryRouting` records a model that does not describe Phase E. Runtime impact is mitigated by `Database.SetInitializer<ItsmDbContext>(null)` (`AnmolDristi/ITSM/DAL/ItsmDbContext.cs` line 41) and `AutomaticMigrationsEnabled = false` (`Configuration.cs` line 24). Residual risk: a future `Add-Migration` would diff against a stale snapshot and re-scaffold Phase E. The owner must accept this or regenerate the Designer before LIVE; this review does not resolve it. |
| **FB-09** | MEDIUM | NOT VERIFIED | `08` Permission contract | `08` inserts `dbo.Permission(…, IsObsolete, CreatedBy)` (line 53). `01_PREFLIGHT.sql` checks `dbo.Role.CreatedBy` (line 81) but **not** `dbo.Permission.CreatedBy`. The quoted reconciliation (§4.3) verifies only the `usp_CreateRole` signature and Role columns. The repo source scripts (`AnmolDristi/Database/ITSM_TicketView_Permission.sql`, `itsm_phase1b_permissions.sql`) insert **without** `CreatedBy`. If the column is absent, `08` fails at compile and writes nothing, but the stage would then be blocked. |
| **FB-10** | MEDIUM | FAIL (conflict notice) | `00_STATIC_CHECKS.md` | **Conflict (additive; neither source altered).** `00_STATIC_CHECKS.md` records "`@ConfirmApply` defaults to `0` on mutating stages — PASS (authoring)" and "Server/DB guards present on stages — PASS (authoring)". Both statements are literally true for the declarations, but the guards are **not effective** for the ungated batches in `04`, `05`, and `06` (FB-01/02/03). The authoring PASS must not be read as "no LIVE write without confirmation". **Decision pending:** package author to remediate and re-issue the static checks. |
| FB-11 | LOW | FAIL | `05` FK naming | `05` creates `FK_MST_SupportMapping_Branch` (line 285). EF convention and the repo DBA script (line 1212) use `[FK_itsm.MST_SupportMapping_dbo.MST_Branch_BranchId]`. Column-based detection inside the package tolerates any name, but EF `Down()` / `DropForeignKey` by convention would not find it. |
| FB-12 | LOW | FAIL | `05` already-applied path evidence | When the stage is already fully applied, batch 1 `RETURN`s without creating `#FinalPhaseEOk`. Every later gated batch then raises "confirmation guard missing — aborting" at severity 16, so a correct no-op produces error-level output. That pollutes disposable and LIVE evidence and invites operator misreading. |
| FB-13 | LOW | FAIL | `90` / `03` diagnostics | `90_POSTFLIGHT.sql` (lines 73, 173) and the `03` post-check (line 185) reference `AttachmentPurpose` / `MST_SupportMapping.CompanyId` directly. On a database where those columns are absent, the batch fails to compile (Msg 207), so postflight errors out instead of emitting a STRUCTURAL FAIL count. This is fail-closed but not diagnostic. |
| FB-14 | LOW | FAIL | Docs | `00_MIGRATION_HISTORY_STRATEGY.md` is titled "Migration History Strategy — Delta" and says the hex artifacts author `06_MigrationHistory_DELTA.sql`. The FINAL file is `06_MigrationHistory_FINAL.sql`. Stale text carried over from DELTA. |
| FB-15 | LOW | NOT VERIFIED | `02` index naming | The quoted reconciliation (§4.2) lists the missing index as `IX_Tickets_SupportGroupId`. The package (and EF convention for `CreateIndex("itsm.Tickets","SupportGroupId")`) uses `IX_SupportGroupId`. If any SupportGroupId-keyed index under another name appears on LIVE before apply, `02` would add a second index. Preflight should list every index keyed on `Tickets.SupportGroupId`. |
| FB-16 | LOW | FAIL | `90` WHO-1 assertion | Postflight only lists the `ITSM_Manager` RoleKey (line 220). It does not **assert** that `ITSM_Manager` is absent or has zero `RolePermission` rows. WHO-1 Option A therefore has no fail-closed postcondition. |
| FB-17 | LOW | NOT VERIFIED | `07` nested transaction | `07` calls `dbo.usp_CreateRole` inside an outer `BEGIN TRAN`. The procedure body is not tracked in this repository (only `AnmolDristi/RoleList.aspx.cs` calls it), so its internal `BEGIN TRAN` / `ROLLBACK` / `TRY…CATCH` behavior could not be checked. An inner `ROLLBACK` would cause error 266 or roll back the outer transaction. Needs disposable evidence. |
| FB-18 | INFO | NOT VERIFIED | Prior package lineage | The quoted reconciliation (§3) records the V2 package as **31 files**. The FINAL snapshot and the disk now show **39** V2 files. I cannot determine when the extra files were added. The snapshot proves only that V2 has not changed since the snapshot. Recorded, not reconciled. |
| FB-19 | INFO | NOT VERIFIED | LIVE index inventory | The quoted reconciliation's Limitations state that the index dump was **sampled**. The presence of exactly one BranchId-keyed index (`IX_BranchId`) on LIVE `MST_SupportMapping` is therefore not proven by the quoted evidence, although it matches the source (`InitialItsmSchema.cs` lines 31–35). It must come from a fresh preflight. |
| **FB-21** | **HIGH** | **FAIL** | `01_PREFLIGHT.sql` header comment | Line 12 of the header block comment reads `partial manual schema; SupportGroup*/SLA/SortOrder present; …`. The `*/` inside `SupportGroup*/SLA` **closes the block comment early**, so the rest of the header is parsed as T-SQL and the first batch fails to compile (`Incorrect syntax near '/'`). Under `sqlcmd -b` the preflight aborts before any check runs. In SSMS the main batch still runs, but `SET NOCOUNT ON; SET XACT_ABORT ON;` is not applied. Static grep of all 18 package SQL files finds this premature terminator only in `01` (the `21` template's inner comment is a nested `/* … */` pair, which SQL Server permits). **Corroborated by a quoted record:** `evidence/disposable_db/03_PREFLIGHT_OUTPUT.txt` (written by a concurrent actor, §3.6) contains `Msg 102, Level 15, State 1, Server MUMANMOAPP01\SQLEXPRESS, Line 12 — Incorrect syntax near '/'.` |
| FB-22 | LOW | NOT VERIFIED | Non-ASCII characters | The package SQL uses non-ASCII characters (`—`, `→`, `…`) in comments and in `N'…'` RAISERROR/PRINT literals. `sqlcmd` reads input in the OEM code page unless `-f 65001` is given, which garbles message text. The concurrent runtime copy of `01` replaced em-dashes with hyphens (§3.6), which suggests an encoding problem was hit. The runbook should specify the input code page. |
| FB-20 | INFO | FAIL (docs) | Aggregate hash definition | The aggregate content hash is cited by the coordinator and by `ITSM_DISPOSABLE_DB_VALIDATION_REPORT.md`, but its exact algorithm is not recorded in the package. I reproduced it only by trial (§3.2). |

### 4.1 PASS register (verified statically)

| ID | Class | Area | Evidence |
|---|---|---|---|
| P-01 | PASS | Branch / HEAD / path | §0 table; `git rev-parse` |
| P-02 | PASS | Package integrity | 39 files; 38/38 manifest; aggregate `7931FA50…3886` reproduced (§3.1–3.2) |
| P-03 | PASS | Prior package snapshot | 97/97 hashes, no extra files (§3.3) |
| P-04 | PASS | History Model blobs | 4/4 byte-identical to `.resx` Target, valid gzip, no `0x`; empty-Model rows refused rather than overwritten (`06` lines 86–93 etc.) — **logic only; see FB-01 for enforcement** |
| P-05 | PASS | R6 FK trust/enabled | `02` adds `WITH CHECK`; existing untrusted FK → `WITH CHECK CHECK CONSTRAINT`; post-check requires `is_disabled = 0 AND is_not_trusted = 0` and target `itsm.MST_SupportGroup(Id)` (lines 132–159). The same trust checks appear in `05` (lines 305–323, 371–381), `06` gate, and `90`. |
| P-06 | PASS | R8 definitions | Column / DF / CK / filtered UX names and definitions match `202611271610000_AddResolutionAttachmentPurpose.cs`; CK trusted; row-count preservation check (`03` lines 156–193). |
| P-07 | PASS | R7 seeds | Insert matches EF `AddSlaTatMonitoring.cs` lines 315–322; refuses inactive-only collisions; invents no calendar / policy / target data. |
| P-08 | PASS (logic) | Phase E obsolete `IX_BranchId` drop policy | Drops only the BranchId FK (column-detected) and `IX_BranchId` on `itsm.MST_SupportMapping`. Refuses any other BranchId-keyed index and BranchId in PK / unique constraint / INCLUDE (`05` lines 199–264). Consistent with source: `InitialItsmSchema` creates only `IX_BranchId` keyed on BranchId for this table. **Enforcement caveat: FB-05.** |
| P-09 | PASS (logic) | Phase E already-applied gate | Requires all columns, nullability, `IX_BranchId`, `IX_MST_SupportMapping_Company`, 3 filtered uniques (unique + filtered shape), BranchId FK enabled+trusted; any partial presence → refuse (`05` lines 50–124). **Enforcement caveat: FB-03.** |
| P-10 | PASS | Phase E backfill policy | Backfills only rows that map unambiguously to CompanyId 1094; refuses ambiguous, NULL, or cross-tenant rows (lines 150–193). Quoted LIVE count is 0 rows. |
| P-11 | PASS | RBAC 07–09 guards | Each is a single executable batch, so `RETURN` guards are effective. RoleKey / PermissionKey based; no hardcoded RoleId / PermissionId. `07` verifies the `usp_CreateRole` parameter signature. `08` checks the non-ITSM permission count is unchanged. `09` checks the other-role grant count is unchanged and the expected/actual counts. |
| P-12 | PASS | Permission keys vs application | All 12 keys are referenced by the application: `ITSM.*` via `HasPermission` / `CurrentUserHasPermission` (TicketList, TicketDetail, DownloadAttachment, SlaConfig, ApprovalConfig, CategoryConfig, SupportGroupConfig, `Dristi.Master.cs`); `UI.*` via `ControlId` matching `Dristi.Master` `<li id="ITSM_*">` (lines 651–657). Grants: Agent 5 + Admin 12 = 17, consistent with handover. |
| P-13 | PASS | Seeds 21–27 | Each template: guard + `@ConfirmApply = 0`; all DML inside `/* … */`; ends with `RAISERROR('template only — no DML executed')`; only `REPLACE_*` placeholders; no fabricated LIVE values. |
| P-14 | PASS | Agent inventory `10` | Counts only; `@ConfirmUserRoleGrants = 0`; even when set to 1, raises instead of writing; `UserRole` insert template is commented out with `REPLACE_CODE_*`. The join `ur.UserId = u.Id` matches `ItsmAgentRoleLookup.cs` lines 56/83. |
| P-15 | PASS | NOT APPROVED banners | All 18 SQL files and 11 of 12 package Markdown/text docs carry "NOT APPROVED". Exceptions: the review request (a request document), the CSV snapshot, and the 8 model data files (18 + 12 + 1 + 8 = 39). |
| P-16 | PASS | Rollback / compensation posture | `99_ROLLBACK_COMPENSATION.md` correctly prefers full restore from a pre-stage backup, claims no bit-identical reverse-DDL, and makes no unsupported rollback claim. |
| P-17 | PASS | Read-only stages | `01` and `90` contain no DML/DDL; server/DB guard in a single batch. |

---

## 5. WHO-1 Option A — explicit finding

**Verdict: PASS (static) for the package as authored.** No `ITSM_Manager` blanket approval authority is created or granted by the default path.

| WHO-1 requirement | Evidence | Result |
|---|---|---|
| `ITSM_Manager` OFF by default | `07_RBAC_CreateRoles_FINAL.sql` line 24: `DECLARE @CreateManager bit = 0; -- WHO-1 Option A` | PASS |
| No `ITSM_Manager` creation in default path | `07` line 82: creation is wrapped in `IF @CreateManager = 1 AND NOT EXISTS (…)`; only `ITSM_Agent` and `ITSMAdmin` are created unconditionally | PASS |
| No `RolePermission` grants for `ITSM_Manager` | `09` `@Grants` lists only `@AgentRoleId` and `@AdminRoleId` (lines 42–59); no Manager RoleId is resolved anywhere in `09` | PASS |
| Approval-related permissions not granted to give Manager blanket authority | `ITSM.Approval.View` and `ITSM.ApprovalConfig.Manage` / `UI.ITSM_ApprovalConfig.View` are granted to **`ITSMAdmin` only**. `ITSM_Agent` gets no approval-related key. `ITSM.Approval.View` gates visibility of the Approvals tab (`TicketList.aspx.cs` lines 290–300 "AUTH-1 … Does not grant … approve-all"), not approve authority. | PASS |
| Application does not derive approval from role | `AnmolDristi/ITSM/BLL/ApprovalAuthorityRules.cs`: `RoleGrantsApproval(string roleKey) { return false; }`; approval stays `TicketApprovals.ApproverCode` + `CanApproveTicket` (WHO-1 dated 2026-11-30) | PASS (supporting) |
| No UserRole assignment | `10` default path writes nothing; no `UserRole` DML elsewhere | PASS |

Caveats: (a) `90_POSTFLIGHT.sql` does not **assert** WHO-1 (FB-16). (b) If an operator sets `@CreateManager = 1`, the role is created with zero grants, which still does not confer approval under `RoleGrantsApproval`; that switch remains an owner decision (`00_HANDOVER.md` blocker 6). (c) `09`'s invariance count excludes `ITSM_Manager`, so pre-existing Manager grants (none per the quoted reconciliation) would not be detected by `09`.

---

## 6. Residual SQL correctness vs quoted LIVE reconciliation

Quoted sources: `docs/06-implementation/ITSM_LIVE_SCHEMA_RECONCILIATION_20261209.md` (§4.2 "Still absent / incomplete", §6, §9) and `docs/06-implementation/ITSM_LIVE_V2_DELTA_REMEDIATION_REPORT.md` ("Revalidation"). Both are **quoted records**; I did not re-query LIVE.

| Quoted LIVE gap | FINAL stage | Coverage | Correctness (static) |
|---|---|---|---|
| `Tickets.SupportGroupId` FK missing | `02` | Covered | PASS (FK name = EF convention; trusted) |
| Tickets SupportGroupId index missing | `02` | Covered (`IX_SupportGroupId`) | PASS; naming note FB-15 |
| `AttachmentPurpose` + CK + `UX_…OneResolution` missing | `03` | Covered | PASS; session-settings risk FB-07 |
| `MST_SlaMetricDefinition` Response/Resolution = 0 rows | `04` | Covered | Content PASS; **gating FAIL (FB-02)** |
| `MST_SupportMapping` CompanyId / audit codes / nullable BranchId / company indexes missing | `05` | Covered | **Ordering FAIL (FB-04); gating FAIL (FB-03/05)** |
| History R6/R7/R8/Phase E missing | `06` | Covered | Blobs PASS; **gating CRITICAL FAIL (FB-01)** |
| ITSM roles / permissions absent; `usp_CreateRole` present | `07`–`09` | Covered | PASS; `Permission.CreatedBy` NOT VERIFIED (FB-09) |
| Operational data all 0 | `20`–`27`, `10`, `90` | Templates / inventory only | PASS (no invented data) |
| SupportGroup* / SLA tables / SortOrder already present | `01` hard prerequisites; not recreated | Correctly excluded | PASS |

No silent reconciliation was made between the reconciliation doc's `IX_Tickets_SupportGroupId` and the package's `IX_SupportGroupId` (FB-15), or between V2's 31-file record and its 39-file snapshot (FB-18).

---

## 7. Confirmation guards and "no implied LIVE write"

| Control | Present | Effective | Notes |
|---|---|---|---|
| NOT APPROVED banners | Yes (P-15) | n/a | |
| `@ConfirmApply = 0` default | Yes — `02`–`09`, `21`–`27` | **No for `04`, `05` (7 batches), `06`** | FB-01/02/03 |
| Server/DB identity guard | Yes, all stages | **No for those same ungated batches** | FB-01/02/03 |
| `@ConfirmUserRoleGrants = 0` | Yes — `10` | Yes (no DML exists) | P-14 |
| Runbook STOP / explicit approval | `00_LIVE_EXECUTION_RUNBOOK.md` | Procedural | Does not mandate `sqlcmd -b` / `:on error exit` / `-I` (FB-07) |

**Conclusion:** the authoring documents do not *intend* a LIVE write without confirmation. As written, though, the scripts **do permit** confirmation-less writes from `04`, `05`, and `06` if opened and executed in SSMS. This is the main reason for recommendation 2.

---

## 8. Disposable-DB evidence status

| Item | Observed | Class |
|---|---|---|
| `evidence/disposable_db/` contents at §3.1 verification time | Only `00_EVIDENCE_STATUS.md` ("**EMPTY / NOT EXECUTED**") | **BLOCKED** |
| `docs/06-implementation/ITSM_DISPOSABLE_DB_VALIDATION_REPORT.md` (quoted record) | Structural / operational / application verdicts all **BLOCKED**; stopped before restore / preflight / stages 02–09 because this FreeBuff FINAL review was missing | Quoted — **no execution evidence** |
| Disposable stage transcripts, post-checks, postflight, app tests, rerun evidence | None | **BLOCKED / NOT VERIFIED** |
| **Added during this review (§3.5)** — `evidence/disposable_db/01_RESTORE_EVIDENCE_20261209.md` (quoted record) | States that a disposable database **`AnmolDristi_ITSM_Validation`** (database_id 15) was restored **on the LIVE instance `MUMANMOAPP01\SQLEXPRESS`** from `D:\anmoldb\Backups\AnmolDristiDev_09Dec26.bak` (stated source DB `AnmolDristi`, backup finish 2026-12-09 23:33:03, restore 23:43:11, `REPLACE` not used). It states that **no ITSM stage, seed, postflight, or app test** was executed. | **NOT VERIFIED** by this reviewer (no database access). Restore only — **not** schema-validation evidence. |
| **Modified during this review** — `00_EVIDENCE_STATUS.md` (quoted record) | Now reads: restore **DONE**; stages 02–09, seeds, postflight, app regression **NOT EXECUTED**. | Quoted; consistent with "no execution evidence". |

This review records **no PASS** for any disposable or LIVE execution.

**Impact of the quoted restore on findings (additive):**

- **FB-06 becomes concrete.** The disposable target is `MUMANMOAPP01\SQLEXPRESS` / `AnmolDristi_ITSM_Validation`. Every stage's `DB_NAME() <> N'AnmolDristi'` guard therefore refuses on the validation database, and the package cannot be applied there without editing guard constants in every stage. No controlled mechanism for those edits exists.
- **FB-01 / FB-02 / FB-03 become more severe.** The disposable and LIVE databases share one instance and one `@@SERVERNAME`, so only `DB_NAME()` separates them. The ungated batches in `04`, `05`, and `06` do not consult that guard. A session connected to the wrong database on that instance (for example the LIVE `AnmolDristi`) would write metric seeds, Phase E DDL, and history rows **to LIVE** regardless of `@ConfirmApply`. Remediation item 1 (§10) is therefore a precondition for **any** stage execution on this instance, disposable included.
- Whether `AnmolDristiDev_09Dec26.bak` is a "fresh LIVE backup" as the runbook requires is **NOT VERIFIED**. The file name says "Dev" while the stated source database is `AnmolDristi`; this is recorded, not reconciled.

---

## 9. Deployment order, rollback, runbook, static checks, maps, references

| Document | Result | Notes |
|---|---|---|
| `00_DEPLOYMENT_ORDER.md` | PASS (sequence) | Correct order 01 → 02–05 → 06 → 07–09 → 10 → templates → 90. The "History has a separate confirmation after schema verification" claim is not enforced (FB-01). |
| `00_LIVE_EXECUTION_RUNBOOK.md` | PASS with gaps | Preconditions list FreeBuff review, disposable evidence, backup, written approval. Missing: execution tool and session settings (FB-07); hash control for edited copies (FB-06). It correctly lists the R8/Phase E model identity and WHO-1. |
| `99_ROLLBACK_COMPENSATION.md` | PASS | Restore-first; honest non-claims. Note that `05`'s multi-batch DDL without a wrapping transaction makes restore the only reliable recovery — consistent with the doc. |
| `00_STATIC_CHECKS.md` | Conflict (FB-10) | Authoring PASS rows for guards and confirmation are incomplete. |
| `00_FINDING_CORRECTION_MAP.md` | PASS (mapping) | Every row maps to a stage; the "Partial Phase E … partial FAIL" correction is implemented logically but not enforced (FB-03). |
| `00_SOURCE_REFERENCES.md` | PASS | Lineage matches files on disk; model provenance verified (§3.4). |
| `00_MIGRATION_HISTORY_STRATEGY.md` | PASS content / FB-14 naming | |
| `_prior_packages_hash_snapshot.csv` | PASS | §3.3 |
| `20_SEED_PREREQUISITES.md` | PASS | Clear owner inputs; explicit non-seeds include WHO-1. |
| `00_HANDOVER.md` | PASS | Honest "not done" table; matches observed state. |

---

## 10. Required remediation before disposable-DB validation (recommendation 2)

1. **FB-01 / FB-02 / FB-03 — make every mutating batch fail closed.** Either collapse each stage into a single batch (dynamic SQL where needed), or give **every** post-guard batch a gate check. Add `IF OBJECT_ID('tempdb..#Gate') IS NOT NULL DROP TABLE #Gate;` as the **first** statement of batch 1, before any guard. Alternatively, mandate and document `sqlcmd -b` / `:on error exit` with a `SET NOEXEC ON` fallback.
2. **FB-05 — make every refusal invalidate the gate.** Drop the gate temp table before each `RETURN` that follows gate creation.
3. **FB-04 — reorder `05`.** Run `ALTER COLUMN CompanyId INT NOT NULL` (after the NULL-row check) **before** creating `IX_MST_SupportMapping_Company` and the three filtered unique indexes, matching `itsm_company_wide_category_routing.sql` lines 1240–1298.
4. **FB-06 — define a controlled disposable target mechanism.** Either use SQLCMD variables for server, database, and confirmation, or ship a documented "disposable variant" with a published diff limited to guard constants. Record SHA256 of every executed copy.
5. **FB-07 — pin session settings.** Add `SET QUOTED_IDENTIFIER ON; SET ANSI_NULLS ON;` at the top of each stage, and name the execution tool and flags (including the input code page, FB-22) in the runbook.
6a. **FB-21 — fix the `01_PREFLIGHT.sql` header comment** (`SupportGroup*/SLA` → e.g. `SupportGroup* / SLA`) in the package itself, not only in a runtime copy.
6. **FB-09** — add a `COL_LENGTH('dbo.Permission','CreatedBy')` check to preflight, or drop `CreatedBy` from `08` to match the repo scripts.
7. **FB-10 / FB-14 / FB-20** — re-issue the static checks, fix the stale DELTA references, and record the aggregate hash algorithm.
8. Recommended, not blocking: FB-11 (EF-convention FK name), FB-12 (clean no-op path), FB-13 (compile-safe postflight via dynamic SQL), FB-16 (WHO-1 postcondition).

After remediation, regenerate the manifest, re-snapshot, and request a FreeBuff delta re-review of the changed files before disposable execution.

---

## 11. Unresolved conditions / blockers

### 11.1 For disposable-DB validation

| # | Condition | Owner |
|---|---|---|
| D-1 | FB-01, FB-02, FB-03, FB-04, FB-05, FB-21 remediated and re-reviewed | Package author → FreeBuff |
| D-2 | FB-06 controlled disposable-target mechanism defined; executed-copy hashes recorded | Package author / DBA |
| D-3 | FB-07 execution tool and session settings documented | DBA |
| D-4 | Disposable target confirmed and authorized by name. A restore to `AnmolDristi_ITSM_Validation` on `MUMANMOAPP01\SQLEXPRESS` is claimed (quoted record, §8, NOT VERIFIED). Its co-location with LIVE must be explicitly accepted by the owner, the backup's freshness and LIVE provenance confirmed, and D-1 completed **before** any stage runs on that instance. | Owner / DBA |
| D-5 | Evidence capture under `evidence/disposable_db/` per `00_EVIDENCE_STATUS.md` items 1–8 | Validator |
| D-6 | FB-17 (`usp_CreateRole` nested transaction) and FB-09 (`Permission.CreatedBy`) observed on the disposable database | Validator |
| D-7 | Manifest regenerated, or `evidence/` explicitly excluded from manifest scope, after the concurrent evidence change (§3.5) | Package author |

### 11.2 For LIVE (in addition to all of §11.1)

| # | Condition |
|---|---|
| L-1 | Disposable execution evidence reviewed read-only by FreeBuff with all structural post-checks PASS |
| L-2 | ITSM application test suites against the disposable database (create / dispatch / assign / reject / resolution attachment / SLA lookup; tenant isolation; agent eligibility) |
| L-3 | Owner decision on FB-08 (stale Phase E Designer Model) — accept as documented, or regenerate Designer and re-extract |
| L-4 | Fresh LIVE preflight immediately before apply (FB-15, FB-19) |
| L-5 | Owner seed values (`20_SEED_PREREQUISITES.md`) and named Active `ITSM_Agent` EmployeeCodes for CompanyId 1094, or explicit deferral of operational readiness |
| L-6 | Optional owner decision on `ITSM_Manager` (default off) |
| L-7 | Verified pre-apply LIVE backup with a recorded recovery point; explicit written owner/CAB LIVE approval naming the package hash and recovery point |

---

## 12. Overall recommendation

**2 — Proceed only after specified remediation (§10, items 1–7 and 6a).**

The concurrent disposable activity in §3.6 (quoted) does not change this recommendation. That activity cites an owner authorization this reviewer has not verified. Any disposable results it produces must be reviewed against the findings above, and FB-04 and FB-21 are expected to surface there.

Rationale: as authored, the package can write EF history, metric seeds, and Phase E DDL without the `@ConfirmApply` confirmation and outside the server/database guard (FB-01/02/03). Stage 05 is not expected to complete because of the CompanyId index/ALTER ordering (FB-04), and the disposable target cannot be exercised without uncontrolled edits (FB-06). Running disposable validation now would spend a fresh-backup restore on predictable failures and would produce evidence for artifacts that differ from the hashed package. The integrity, Model-blob, RBAC, WHO-1, and seed-template work is sound and does not need rework.

**This review does not approve LIVE cutover.**

---

## 13. Limits of this review

- **No SQL executed** against any server (LIVE, UAT, or disposable). No MCP database tools were used. All SQL conclusions are static. FB-04 relies on documented SQL Server `ALTER COLUMN` restrictions and is not observed.
- **No LIVE/UAT access.** LIVE state is taken solely from the two quoted reconciliation documents, whose own limitations (sampled index inventory) carry over (FB-19).
- `dbo.usp_CreateRole` and `dbo.Permission` definitions are not in the repository and were not inspected (FB-09, FB-17).
- The application was not built and no tests were run.
- Hash verification used PowerShell `Get-FileHash` / .NET SHA256 on the worktree as of the review timestamp. The coordinator's aggregate-hash algorithm was inferred by reproduction (§3.2).
- Working tree before this write: 9 top-level untracked entries (FINAL, V1, V2, DELTA package directories plus 5 untracked docs under `docs/06-implementation/`), no tracked modifications, 141 untracked files in total. After the write: 143 untracked files. That is +1 for this report and +1 for `evidence/disposable_db/01_RESTORE_EVIDENCE_20261209.md`, which a concurrent actor added (§3.5). There are still no tracked modifications. This review added exactly one untracked file (this report) and modified nothing else.
- The package changed during the review window (§3.5, §3.6) and was still changing at the final checks (~23:47 IST: 54 files; ~23:50 IST: 61 files, all additions under `evidence/disposable_db/`, not inspected beyond §3.6). At both checks the 37 non-evidence manifest entries still matched, the manifest's own hash was unchanged (`4349F0A0…BDA1`), and the review request was unchanged (`8088DFA1…6D3`). Findings apply to the reviewed 39-file state; every original SQL stage and package doc other than the evidence-status file is unchanged. Untracked-file counts after the first write therefore include the other actor's evidence files.

*End of FreeBuff FINAL package review.*
