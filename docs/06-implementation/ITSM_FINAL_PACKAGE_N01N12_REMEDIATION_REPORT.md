# ITSM FINAL package — N-01..N-12 remediation report

| Field | Value |
| --- | --- |
| Worktree | `D:\PersonalRnD\AminrupWorks\Anmol_Digitization_itsm_project_remediation` |
| Branch / baseline | `release/itsm-project-remediation` / `ff504f935a665450b3f32eb5a833f8bc968ed1d0` |
| Package | `Database/Deployments/ITSM_LIVE_FINAL_NOT_APPROVED/` |
| Prior delta review | `docs/06-implementation/ITSM_FINAL_PACKAGE_FB0105_DELTA_REVIEW.md` (REJECT) |
| SQL executed | **None** (static remediation only) |
| LIVE / disposable apply | **Not authorized; not performed** |
| Aggregate SHA256 | `3DE15C21633E8AA020168FD3ADCBE201B1EB05F0A22DB4E77B6036639E2244D0` |

## Aggregate recipe (N-06)

Published in `00_SHA256_MANIFEST.txt` header and repeated here:

1. Entry set = `00_SHA256_MANIFEST.txt` + every path listed in the manifest body (38 content files).
2. Normalize each path to forward slash (`\` → `/`).
3. Sort paths with ordinal / invariant culture string compare.
4. For each path in that order: append UTF-8 bytes of `relativePath + LF` (no BOM), then the raw file bytes.
5. SHA256 of the concatenation; uppercase hex.

Recompute after any package edit; do not treat a prior aggregate as durable across edits.

## Manifest scope (N-05)

Manifest covers **38** package control/SQL/model files + status. Explicitly **OUT OF SCOPE**:

- `evidence/disposable_db/*` except `00_EVIDENCE_STATUS.md`
- `evidence/disposable_db/runtime/*` (dated execution copies; hashed separately at execute time)

Phase 2 FAIL evidence remains frozen and unre-written as PASS.

## Finding disposition

| ID | Severity | Disposition | Change |
| --- | --- | --- | --- |
| N-01 | High | **CLOSED (static)** | `05` backfill: `HAVING COUNT(DISTINCT u.CompanyId) > 1` only; comment cites PK join / multi-mapping false positive |
| N-02 | Medium | **CLOSED (static)** | Regenerated `CompanyWideCategoryRouting.resx` Target via `Ef6SnapshotRefresh --write-target`; sha256 `c895f869…` (14364 bytes) ≠ R8 `aeadc713…` (14169); updated `06`, `models/*`, Designer header, strategy doc |
| N-03 | Medium | **CLOSED (static)** | Runbook mandates `sqlcmd -I -b` and runtime-copy + hash CSV; package originals stay `@ConfirmApply = 0` |
| N-04 | Medium | **CLOSED (static)** | Pre-`ALTER` refuse uses `sys.index_columns` on `CompanyId` (non-PK), name-independent |
| N-05 | Medium | **CLOSED (static)** | Manifest header declares evidence/runtime out of scope |
| N-06 | Low/Med | **CLOSED (static)** | Aggregate recipe published; new value above |
| N-07 | Low/Med | **PARTIAL** | Preflight now inventories `IX_BranchId`; PermissionType/PagePath/etc. still optional residual |
| N-08 | Low | **CLOSED (static)** | `90` structural fail if `ITSM_Manager` holds approval/config grants |
| N-09 | Medium | **CLOSED (static)** | Read-only duplicate probes for three filtered UIX keys before first DDL in `05` |
| N-10 | Low | **CLOSED (static)** | Present UIX with wrong unique/filter shape refused |
| N-11 | Low | **OPEN (deferred)** | Obsolete permission skip / existing role shape — low for first LIVE apply |
| N-12 | Low | **CLOSED (static)** | `90` fails on `CompanyId IS NULL OR CompanyId <> @ApprovedCompanyId` |
| N-13 | Low | **OPEN (deferred)** | History post-check still presence/non-empty only; HASHBYTES optional later |

FB-01..05 remain as previously closed by the delta review; this pass does not reopen them.

## Key file hashes (post-remediation)

| Relative path | SHA256 |
| --- | --- |
| `05_PhaseE_SupportMapping_FINAL.sql` | `FD0D643721B1CFFC4B4AB971180D580A246BE4726F547099054752BD23AEE469` |
| `06_MigrationHistory_FINAL.sql` | `3E398199CC245FE5A4E49DDA8F9D830B183D2AFB1922B6127DB4EA0F587DEC84` |
| `01_PREFLIGHT.sql` | `FFD13B1F81B6A8B909E2EEDFD7A77BEC9AEF6B6DF33AA9EAD176514B596D5D7C` |
| `90_POSTFLIGHT.sql` | `84B56CFBD2C20F6679099BB8FEF2CDC4FD549BA834E20076D13B6DC4FD904020` |
| `00_LIVE_EXECUTION_RUNBOOK.md` | `3B4E8F813F855E551F1B5B595B82E22C36C342205E84CD25E5170B727D823192` |
| Phase E model Target | `c895f8691de8cc585af62f99eb258f42249c527575c0e1a4965498824fa1030c` |

Exact current hashes for all 38 entries: `Database/Deployments/ITSM_LIVE_FINAL_NOT_APPROVED/00_SHA256_MANIFEST.txt`.

## What was not done

- No SQL against LIVE or `AnmolDristi_ITSM_Validation`.
- No disposable restore / re-apply of remediated stages.
- No commit, push, or tag move.
- N-11 / N-13 left open as deferred residuals.
- Runtime copies under `evidence/.../runtime/` were **not** overwritten; they remain Phase 2 / pre-N evidence.

## Gate before LIVE

1. FreeBuff delta re-review of this N-remediation (request in package `00_FREEBUFF_REVIEW_REQUEST.md`).
2. Owner-authorized disposable restore, then re-proof stages `01`–`90` with `sqlcmd -I -b` runtime copies.
3. Explicit written LIVE approval naming package aggregate hash and recovery point.
