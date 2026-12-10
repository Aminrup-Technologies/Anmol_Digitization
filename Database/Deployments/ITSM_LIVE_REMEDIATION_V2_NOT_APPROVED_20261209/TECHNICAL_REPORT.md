# ITSM LIVE Remediation V2 — Technical report

**Status:** Package authored — **NOT APPROVED FOR EXECUTION**  
**Worktree only:** `Anmol_Digitization_itsm_project_remediation`  
**Primary checkout:** not modified by V2 authoring  
**LIVE DDL/DML:** not executed  
**Commits/pushes:** none  

## Verdict

V2 delivers a corrected SQL package that maps FreeBuff / schema-remediation findings to concrete script fixes. Original V1 package is unchanged. Static checks only.

## Finding → correction

Full table: `00_FREEBUFF_FINDING_MAP.md`.

Highlights:

| Area | V1 defect | V2 fix |
|---|---|---|
| R6 | Missing EF indexes; Tickets FK same-batch risk | Full EF index set; GO between column and FK |
| R7 | Unguarded CREATE; SortOrder same-batch; history INSERT | Guarded tables; GO batches; history deferred |
| R8 | OK shape | Retain guards; count preserve + CK/default checks |
| Phase E | CompanyId same-batch; missing IX_ItemId; FK name LIKE; no NOT NULL | Batched; IX_ItemId; column-based FK; CompanyId NOT NULL; refuse mappings>0 |
| History | `Model = 0x` | Real `.resx` blobs; refuse empty Model |
| RBAC | Soft-fail grants; weak role verify | `usp_CreateRole` signature + CreatedBy gates; fail-closed grants |
| Seeds | Absent | Owner templates only — no invented values |
| Safeguards | Partial | Server/db + `@ConfirmApply`; one stage; stop on fail; backup restore preferred |

## Migration-history strategy

See `00_MIGRATION_HISTORY_STRATEGY.md`.  
`AddCatalogDisplayOrder` not included (absent from release branch; SortOrder via R7).  
Phase E `.resx` Target is byte-identical to R8 in this branch — recorded as repository fact, not fabricated.

## LIVE read-only facts used (not apply)

- `dbo.usp_CreateRole` present; params match `07_*`  
- `dbo.Role.CreatedBy` present (nvarchar(200) NULL)  
- Quoted before-state: empty ITSM operational tables; history stops at `AddApprovalConfiguration`

## Static checks performed

- No `Model = 0x` inserts in V2 `06_*`  
- No `USE AnmolDristiDev` in V2 executable stages  
- Every apply script contains `@ConfirmApply` and server/db guard  
- V1 package files unchanged (hash compare)  
- Primary checkout path not written for V2 package  

## Limitations

- No disposable restored-DB execution performed  
- Postflight will **FAIL** until owner seed templates are filled and applied (by design)  
- Phase E model snapshot quality limited by identical R8/PhaseE `.resx` in repo  
- Seed templates are structural only — column lists must be confirmed by DBA against LIVE before any future authorization  

## Proposed separate validation exercise

Restore LIVE backup to a disposable database → run V2 stages with `@ConfirmApply=1` → capture preflight/postflight result sets → destroy disposable DB. **Do not** target `MUMANMOAPP01\SQLEXPRESS` / `AnmolDristi` production until CAB approval.
