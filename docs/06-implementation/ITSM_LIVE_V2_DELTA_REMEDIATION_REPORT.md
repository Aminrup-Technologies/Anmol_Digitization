# ITSM LIVE V2 Delta Remediation Report

**Date authored:** 2026-12-09  
**Step:** A — package authoring only  
**Package:** `Database/Deployments/ITSM_LIVE_REMEDIATION_V2_DELTA_20261209_NOT_APPROVED/`  
**Worktree:** `D:\PersonalRnD\AminrupWorks\Anmol_Digitization_itsm_project_remediation`  
**Branch / HEAD:** `release/itsm-project-remediation` / `ff504f935a665450b3f32eb5a833f8bc968ed1d0`

## Verdict

Delta package authored for residual LIVE gaps. **Not approved for execution.** Disposable DB validation and FreeBuff review remain separate steps. V1, V2, primary checkout, and LIVE writes were not performed by this task.

## Revalidation (read-only LIVE)

Against `MUMANMOAPP01\SQLEXPRESS` / `AnmolDristi` via AnmolDristi-LIVE-Reader MCP:

| Check | Result |
|---|---|
| Tickets.SupportGroupId FK | MISSING |
| IX_SupportGroupId on Tickets | MISSING |
| AttachmentPurpose | MISSING |
| SupportMapping.CompanyId | MISSING |
| SupportMapping.BranchId nullable | NO |
| MetricDef rows | 0 |
| SupportMapping / Attachment rows | 0 / 0 |
| Group IsCompanyDefault | PRESENT |
| History R6–PhaseE | absent |
| Approved tenant | CompanyId 1094 present in MST_UserMaster |

Findings match reconciliation report; package authored against that residual set.

## Implemented in the package

| Area | Residual content |
|---|---|
| R6 | Tickets FK + `IX_SupportGroupId` only |
| R7 | Global Response/Resolution metric seeds only |
| R8 | AttachmentPurpose + DF + CK + filtered unique index |
| Phase E | `MST_SupportMapping` only (CompanyId, BranchId nullability, indexes) |
| History | Four MigrationIds with verified gzip `.resx` Target Models |
| RBAC | ITSM_Agent, ITSMAdmin, 12 permissions, RoleKey grants; no UserRole |
| Seeds | Owner templates 21–27 blocked |
| Pre/Post | Identity guards; fail-closed residual checks |

## Static validation passed

- Model hex SHA256 match expected `.resx` Targets; gzip magic `1F8B`.
- R8 hex byte-identical to Phase E hex (documented Designer fact).
- SQL stages include NOT APPROVED banner and `@ConfirmApply = 0`.
- History gate requires R6 FK/IX, metric seeds, R8 column, Phase E SupportMapping nullability.
- No `USE AnmolDristiDev`; no hardcoded role/employee IDs in apply path.
- Agent inventory emits counts only (no employee names).
- V1 and V2 package directory hashes not modified by this authorship pass (separate dirs).

## Not validated by SQL execution

- No disposable DB apply.
- No LIVE write.
- Batch/GO variable isolation checked by review only (no SSMS parse run in this environment).
- Postflight PASS not observed (execution forbidden).

## Blocked by missing owner data

- Eight ticket statuses.
- Category hierarchy / catalog.
- Priority, impact, urgency, request type.
- SLA calendar, business hours, policies, targets, applicability.
- Support groups, members, category/group mappings (operational rows).
- Named EmployeeCodes for ITSM_Agent UserRole (after role exists).

## Requires independent FreeBuff review

- Residual DDL safety vs manual LIVE objects.
- Phase E SupportMapping fail-closed backfill policy.
- History Model reuse of R8 blob for Phase E MigrationId.
- RBAC permission set vs application authorization queries.
- WHO-1 Option A preservation (no manager blanket approval grants).

## Untouched confirmations

| Boundary | Status |
|---|---|
| V1 package dir | Not modified by delta authorship |
| V2 package dir | Not modified by delta authorship |
| Application source | Not modified |
| Primary checkout | Not used for package files |
| LIVE database | Read-only MCP only; no writes |
| Git commit / push / branch switch | Not performed |

## Limitations

Static checks only. Disposable execution evidence does not exist yet and must not be inferred as PASS.
