# ITSM FINAL package — consolidated N-01..N-12 remediation report

| Field | Value |
| --- | --- |
| Worktree | `D:\PersonalRnD\AminrupWorks\Anmol_Digitization_itsm_project_remediation` |
| Branch / HEAD | `release/itsm-project-remediation` / `ff504f935a665450b3f32eb5a833f8bc968ed1d0` |
| Package | `Database/Deployments/ITSM_LIVE_FINAL_NOT_APPROVED/` |
| Prior review | `docs/06-implementation/ITSM_FINAL_PACKAGE_FB0105_DELTA_REVIEW.md` (REJECT) |
| SQL executed this pass | **None** (static package editing only) |
| LIVE / disposable apply | **Not performed** |
| Primary checkout | **Not modified** |
| Commit / push | **Not performed** |
| Manifest entries | **64** (all match disk) |
| Aggregate SHA256 | `278D71D5796BA5F235A96BAE980D5E2245D9FA59215851DB5A92572B7AB430B6` |
| Aggregate independently reproduced | **Yes** (two consecutive recipe runs identical) |

---

## Aggregate recipe (N-06) — deterministic

Published in `00_SHA256_MANIFEST.txt` header:

1. Entry set = `00_SHA256_MANIFEST.txt` + every relative path in the manifest body.  
2. Normalize paths to forward slash.  
3. Sort with `System.StringComparer.Ordinal`.  
4. For each path: UTF-8 (no BOM) of `relativePath + LF (0x0A)`, then raw file bytes.  
5. SHA256 of the concatenation; uppercase hex.

---

## Finding-by-finding

### N-01 — SupportMapping ambiguity (HIGH)

| Item | Detail |
| --- | --- |
| Original | `HAVING COUNT(DISTINCT u.CompanyId) > 1 OR COUNT(*) > 1` treated multi-mapping agents as ambiguous after committed DDL |
| Root cause | `EmployeeCode` is PK; `COUNT(*)` counted mapping rows, not user fan-out |
| Correction | Pre-DDL refusals only: unresolved agents; `COUNT(DISTINCT CompanyId) > 1`; non-1094 / NULL resolution for rows needing backfill; existing non-1094 values. Multi-mapping same CompanyId allowed. Defense-in-depth retained in backfill TRAN. |
| Files | `05_PhaseE_SupportMapping_FINAL.sql` |
| Static evidence | `N01_PRE_DDL=True`; `N01_HAS_BAD_OR=False`; checks appear before first `ALTER`/`ADD` |

### N-02 — EF6 Phase E Target model (MEDIUM)

| Item | Detail |
| --- | --- |
| Original | History used R8 placeholder blob; Designer forbade apply |
| Root cause | `.resx` Target never regenerated after Phase E |
| Correction | Regenerated via repository tool `tools/Ef6SnapshotRefresh --write-target`; Target sha256 `c895f8691de8cc585af62f99eb258f42249c527575c0e1a4965498824fa1030c` (14364 bytes) ≠ R8 `aeadc713…` (14169). Hex/sha256/`06`/strategy/Designer aligned. Not fabricated. |
| Files | `AnmolDristi/.../CompanyWideCategoryRouting.resx`, `.Designer.cs`, `06_MigrationHistory_FINAL.sql`, `models/202612041200000_*`, `00_MIGRATION_HISTORY_STRATEGY.md` |
| Static evidence | resx Target hash == models hex == package sha256 file; ≠ R8 |

### N-03 — LIVE runbook (MEDIUM)

| Item | Detail |
| --- | --- |
| Original | No `-b`/`-I`; hashed files edited in place |
| Correction | Runbook mandates `sqlcmd -b -I`; runtime-copy + hash CSV; stop conditions; gate vs `-b` explained |
| Files | `00_LIVE_EXECUTION_RUNBOOK.md` |

### N-04 — Index detection (MEDIUM)

| Item | Detail |
| --- | --- |
| Original | Name-only / weak unique+has_filter checks |
| Correction | CompanyId dependency refuse before `ALTER NOT NULL`; create-or-structurally-validate `IX_BranchId`, `IX_MST_SupportMapping_Company`, three UIX (key ordinals, uniqueness, filter tokens, no unexpected includes). Mirrored in `90`. |
| Files | `05_PhaseE_SupportMapping_FINAL.sql`, `90_POSTFLIGHT.sql` |

### N-05 — Package integrity (MEDIUM)

| Item | Detail |
| --- | --- |
| Original | 24 unmanifested evidence/runtime files |
| Correction | Manifest covers **all** package files (64). Classes in `00_PACKAGE_FILE_CLASSIFICATION.md`. Evidence frozen, not rewritten as PASS. |
| Files | `00_SHA256_MANIFEST.txt`, `00_PACKAGE_FILE_CLASSIFICATION.md` |

### N-06 — Aggregate hash (LOW/MEDIUM)

| Item | Detail |
| --- | --- |
| Original | Claimed aggregate unreproducible |
| Correction | Exact recipe published; value above reproduced twice identically |

### N-08 — WHO-1 (LOW)

| Item | Detail |
| --- | --- |
| Original | Manager approval grants not postflight-asserted |
| Correction | `90` structural fail if `ITSM_Manager` holds approval/config keys (explicit list + `%Approval%` / `%ApprovalConfig%`). `@CreateManager = 0` unchanged. |
| Files | `90_POSTFLIGHT.sql`, `07_RBAC_CreateRoles_FINAL.sql` (preserved) |

### N-12 — Tenant isolation (LOW)

| Item | Detail |
| --- | --- |
| Original | Postflight checked `CompanyId IS NULL` only on SupportMapping |
| Correction | SupportMapping: NULL or ≠ 1094 = fail. SupportGroup / SupportGroupMapping / SlaPolicy: NULL = fail. Other tenants' non-null rows allowed (shared DB). Global `MST_SlaMetricDefinition` NULL CompanyId remains legitimate. Inventory selects for non-1094 groups/policies. |
| Files | `90_POSTFLIGHT.sql` |

### Additional — RBAC schema evidence

| Item | Detail |
| --- | --- |
| Original | FreeBuff could not verify Role/Permission columns beyond CreatedBy |
| Correction | LIVE `describe_table` evidence recorded in `00_RBAC_SCHEMA_EVIDENCE.md`. Preflight/`07`/`08` hard-check non-computed columns used by inserts/selects. `08` refuses obsolete required keys (N-11). |
| Files | `00_RBAC_SCHEMA_EVIDENCE.md`, `01_PREFLIGHT.sql`, `07`, `08` |

### N-07 / N-09 / N-10 / N-11 / N-13

Addressed in the same pass where they overlapped required actions: preflight RBAC columns + IX_BranchId inventory (prior); pre-DDL duplicate probes (N-09); structural UIX (N-10); obsolete permission refuse (N-11). N-13 (HASHBYTES model content check) remains **deferred** optional strengthening.

---

## Files changed (this consolidation)

**Package SQL/docs:** `01`, `05`, `07`, `08`, `90`, `00_LIVE_EXECUTION_RUNBOOK.md`, `00_FREEBUFF_REVIEW_REQUEST.md`, `00_PACKAGE_FILE_CLASSIFICATION.md`, `00_RBAC_SCHEMA_EVIDENCE.md`, `00_SHA256_MANIFEST.txt`  
**Prior N-02 artifacts retained:** `06`, models, strategy, Designer/resx  
**Docs:** this report  

Evidence under `evidence/disposable_db/**` **not modified**.

---

## Remaining blockers (not closed by static edit)

1. FreeBuff independent acceptance of this consolidated package.  
2. Owner-authorized disposable **restore** + full re-proof with `sqlcmd -b -I` runtime copies.  
3. Explicit written LIVE approval naming aggregate `278D71D5796BA5F235A96BAE980D5E2245D9FA59215851DB5A92572B7AB430B6` and recovery point.  
4. Optional N-13 model HASHBYTES post-check.

LIVE cutover remains **not approved**.
