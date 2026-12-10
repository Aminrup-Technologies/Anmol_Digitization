# Static checks — ITSM_LIVE_FINAL_NOT_APPROVED

**NOT APPROVED FOR EXECUTION**  
Generated during package authoring; updated during FB-01..05 remediation (static only; no SQL executed).

| Check | Result |
|---|---|
| Worktree branch = `release/itsm-project-remediation` | PASS |
| HEAD = `ff504f935a665450b3f32eb5a833f8bc968ed1d0` | PASS (baseline; remediation is uncommitted package edit) |
| Package path = `Database/Deployments/ITSM_LIVE_FINAL_NOT_APPROVED/` | PASS |
| V1/V2/DELTA directories unchanged by FINAL remediation | PASS (not modified this pass) |
| Every deploy SQL contains `NOT APPROVED FOR EXECUTION` | PASS (authoring) |
| `@ConfirmApply` defaults to `0` on mutating stages | PASS (authoring) |
| Server/DB guards present on stages | PASS (authoring) |
| Mutating batches gated after confirmation (FB-01/02/03) | **PASS (remediated)** — `#FinalHistOk` / `#FinalR7Ok` / `#FinalPhaseEOk` / R6/R8 gates on each post-guard batch |
| Mid-refusal invalidates gate (FB-05) | **PASS (remediated)** — gate dropped before `RETURN` after creation |
| Stage 05 CompanyId NOT NULL before CompanyId indexes (FB-04) | **PASS (remediated)** — order matches `itsm_company_wide_category_routing.sql` |
| `SET QUOTED_IDENTIFIER ON` / `ANSI_NULLS ON` on remediated stages | PASS (02–06) |
| No `Model = 0x` in history script | PASS (authoring; hex blobs inlined) |
| No hardcoded RoleId/PermissionId in RBAC | PASS (authoring) |
| No UserRole DML in default path | PASS (authoring) |
| WHO-1 Option A (`ITSM_Manager` off) | PASS (authoring) |
| Preflight Phase E residual inventory includes CompanyId NOT NULL + indexes/FK | PASS (remediated) |
| Preflight `Permission.CreatedBy` hard check (FB-09) | PASS (remediated) |
| Disposable DB re-execution after remediation | **NOT RUN** — stop for FreeBuff review |
| LIVE write | **NOT RUN** |
| Application tests against disposable DB | **NOT RUN** |
| Independent FreeBuff FINAL / delta review | **REQUESTED** after this remediation |

## Conflict notice (additive; FB-10)

Prior authoring text claimed confirmation/server guards were effective. FreeBuff FB-01/02/03 showed ungated batches after `GO`. This remediation closes that gap for stages `02`–`06`. Do not treat the older authoring PASS as evidence that the pre-remediation scripts were fail-closed.
