# ITSM FINAL package — A-01..A-04 remediation report

| Field | Value |
| --- | --- |
| Worktree | `Anmol_Digitization_itsm_project_remediation` |
| Branch / HEAD | `release/itsm-project-remediation` / `ff504f935a665450b3f32eb5a833f8bc968ed1d0` |
| Package | `Database/Deployments/ITSM_LIVE_FINAL_NOT_APPROVED/` |
| Prior review | `docs/06-implementation/ITSM_FINAL_PACKAGE_ACCEPTANCE_REVIEW.md` (REJECT — A-01) |
| SQL executed | **None** |
| Commit / push | **None** |
| Manifest | **64 / 64** match disk |
| Aggregate SHA256 | `FD19CF3AFE5BF1B125107D08333C325864E5A7E39D421EC21A957AB2B5FFB5DA` |
| Aggregate reproduced twice | **Yes** (identical) |

## A-01 — Stage 05 compile-time CompanyId binding

| Item | Detail |
| --- | --- |
| Original | `COL_LENGTH … IS NOT NULL AND EXISTS (… WHERE CompanyId …)` in the pre-DDL batch; Msg 207 when column absent |
| Correction | Absent-column path uses only `UserMaster.CompanyId` / category-key duplicate probes (static). Present-column tenant and duplicate probes run inside `sys.sp_executesql` so the outer batch never binds `MST_SupportMapping.CompanyId`. N-01/N-09 safeguards preserved. |
| File | `05_PhaseE_SupportMapping_FINAL.sql` (`C30C12A9073479B6A08BADE86546DCC9D831EDF348639102A1AC2DF7F72E34F3`) |
| Static evidence | Probe batch (index 1): `HAS_SP_EXEC=True`; after stripping string literals: no `m.CompanyId`, no bare `WHERE CompanyId`. Backfill batch (after `ADD CompanyId` + `GO`) retains static column refs by design. |

## A-03 — Stage 90 compile-safe tenant checks

| Item | Detail |
| --- | --- |
| Original | Same `COL_LENGTH AND EXISTS (CompanyId …)` pattern; missing column → Msg 207 instead of STRUCTURAL FAIL |
| Correction | Missing `SupportMapping.CompanyId` → `SET @StructuralFail += 1` with no column reference. Present → `sp_executesql` probes. Same for SupportGroup / SupportGroupMapping / SlaPolicy NULL checks. Inventory and `AgentMaps_1094` also dynamic. |
| File | `90_POSTFLIGHT.sql` (`3AC52C1C11D05D27CAA0B7EF445BB14137C0E671EC90F7D55416EFDA00BE05FF`) |
| Static evidence | No static `MST_SupportMapping … WHERE CompanyId` outside string literals; uses `sp_executesql`. |

## A-02 — Aggregate recipe / value

| Item | Detail |
| --- | --- |
| Original | Claimed hash matched culture-aware `Sort-Object`, not published `StringComparer.Ordinal` |
| Correction | Manifest header step 3 now requires `Array.Sort(paths, StringComparer.Ordinal)`. Aggregate recomputed and reproduced twice. Culture sort ≠ ordinal sort confirmed on this entry set. |
| File | `00_SHA256_MANIFEST.txt` |

## A-04 — Manifest header dangling generator reference

| Item | Detail |
| --- | --- |
| Original | Header excluded `_regen_manifest.ps1` though the file is not in the package |
| Correction | Scope line now: every file under the package except `00_SHA256_MANIFEST.txt`. No `_regen` reference. |

## Unchanged (preserved)

- FB-01..05 / N-01..N-12 business logic intent  
- Phase 2 `evidence/disposable_db/**` including runtime copies  
- R6/R8/R7 requirements, WHO-1 Option A, tenant 1094 rules  
- Primary checkout not modified; no commit/push  

## Remaining blockers

1. FreeBuff re-review of A-01..A-04.  
2. Owner-authorized disposable restore from **pre-Phase-E** LIVE backup + `sqlcmd -b -I` re-proof.  
3. Explicit LIVE approval naming aggregate `FD19CF3AFE5BF1B125107D08333C325864E5A7E39D421EC21A957AB2B5FFB5DA`.
