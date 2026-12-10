# FreeBuff review request — ITSM LIVE FINAL package (A-01..A-04)

**Request type:** Independent, read-only review (acceptance re-review after A-01..A-04)  
**Package:** `Database/Deployments/ITSM_LIVE_FINAL_NOT_APPROVED/`  
**Baseline:** `release/itsm-project-remediation` @ `ff504f935a665450b3f32eb5a833f8bc968ed1d0`  
**Prior review:** `docs/06-implementation/ITSM_FINAL_PACKAGE_ACCEPTANCE_REVIEW.md` (**REJECT — A-01**)  
**Remediation report:** `docs/06-implementation/ITSM_FINAL_PACKAGE_A0104_REMEDIATION_REPORT.md`  
**Aggregate:** recompute from `00_SHA256_MANIFEST.txt` header recipe (`Array.Sort` + `StringComparer.Ordinal`); value recorded in the remediation report.  
**Target identity (not to be written by reviewer):** `MUMANMOAPP01\SQLEXPRESS` / `AnmolDristi` / CompanyId 1094  
**Disposable DB:** do **not** execute SQL

## Scope

1. **A-01:** Stage `05` pre-DDL batch compiles when `MST_SupportMapping.CompanyId` is absent; CompanyId-present probes only via `sp_executesql`; N-01/N-09 preserved.  
2. **A-03:** Stage `90` missing CompanyId → STRUCTURAL FAIL without Msg 207; tenant probes dynamic.  
3. **A-02:** Aggregate matches `Array.Sort(..., StringComparer.Ordinal)` recipe; reproduce twice.  
4. **A-04:** Manifest header has no dangling `_regen_manifest.ps1` reference.  
5. Manifest 64/64 vs disk; evidence/runtime frozen.  
6. Do **not** approve LIVE cutover.

## Status

**REQUESTED — A-01..A-04 remediation review; not yet completed.**
