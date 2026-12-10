# ITSM Phase 1B – UAT Defect Register (360° Closure Pack)

**Date:** 03–04 December 2026  
**Environment:** `ailqaqc.aminruptechnologies.co.in` (UAT only)  
**Charter:** Test/report only — no source, SQL, config, deploy, or Git changes  

| Defect ID | Severity | Area | Summary | Status | Evidence |
|---|---|---|---|---|---|
| DEF-P1B-001 | High | Hosting / R1 / R6 | ITSM `*Config.aspx` pages return IIS **403 Forbidden** for authenticated AHO445 (`CategoryConfig`, `ApprovalConfig`, `SlaConfig`, `SupportGroupConfig`). Blocks category admin and Support Group “Network Manage” setup. Response body is classic IIS 403; IIS substatus / Win32 / Failed Request Tracing **not** available from browser response. Classify as **IIS/NTFS or site authorization** pending host admin. | Open | Direct URL 03-Dec-2026 ~22:31 and recheck ~23:21; **post-deploy recheck ~23:41 IST still 403** (`itsm-phase1b-postdeploy-uat-verification-2026-12-03.md`) |
| DEF-P1B-002 | High | R4 / R5 / R6 | Sales East synthetic tickets (`IR26120004`, `IR26120005`, `CR26120004`) are not claimable by AHO085 (Corporate East). Take Ownership absent; Unassigned mapping mismatch. | Open | Agent detail/queue observations; CR26120004 still New/Unassigned at 23:23 |
| DEF-P1B-003 | Medium | R10 | Positive SR Manager approve path blocked: SR26120006 Manager = **Ram Kumar Sinha**, not in Switch User inventory. AHO523 is not that Manager. | Open | Approval History on SR26120006 |
| DEF-P1B-004 | Medium (transient) | Platform | Transient `ItsmDbContext` model mismatch via `CreateDatabaseIfNotExists` (~23:13 IST). TicketList/Detail/Create failed; **cleared on re-test ~23:15**. Root cause / recurrence risk open. | Cleared on re-test; root cause open | late-session + retest docs; **not reproduced** on post-deploy smoke ~23:41 |

### Additive note — post-deploy verification (03-Dec-2026 ~23:39–23:44 IST)

No **new** DEF-P1B IDs opened. Smoke/attachment paths PASS. Live hosting-admin DLL SHA-256 still missing → BUILD_IDENTITY remains BLOCKED (see below). Full session: `itsm-phase1b-postdeploy-uat-verification-2026-12-03.md`.

## Not defects (inventory / disposition)

| Item | Notes |
|---|---|
| BUILD_IDENTITY | Deployed SHA not established in UI or approved deployment record this run — **BLOCKED** evidence item, not a functional defect ID. **Post-deploy update:** expected live DLL SHA-256 `004675DDBEF1C76EF84C95CFA8B80EBF8019958251BBFFB7698EDF683D8C74F7` was stated in the verification charter; **hosting administrator live hash was not supplied** → disposition remains **BLOCKED / MISSING EVIDENCE**. |
| AUTH-1 pure non-agent approver | Inventory gap — no approved persona without Agent menus. |
| Decision A / B | Business acceptance pending — see acceptance summary. |

## Correction path (for owners)

Any code/hosting fix requires a separately authorised change cycle, build, review, and UAT deploy. This UAT pack does not implement fixes.
