# Recovery — NOT APPROVED FOR EXECUTION

**Package:** `ITSM_LIVE_FINAL_NOT_APPROVED`  
**This document is NOT an executable rollback script.**

## Preferred recovery

1. Capture a verified full backup of `MUMANMOAPP01\SQLEXPRESS` / `AnmolDristi` **before** any apply stage.  
2. Record the recovery point name/path and the last stage that completed successfully.  
3. On failure, **restore the database from that backup**.

Partial reverse-DDL is not claimed to restore bit-identical prior state.

## Stage recovery notes

| Stage | Boundary | On failure |
|---|---|---|
| 01 Preflight | Read-only | N/A |
| 02 R6 | Index + FK DDL; multi-batch; `#FinalR6Ok` gate | Prefer restore |
| 03 R8 | Column + DF + CK + UX; multi-batch | Prefer restore |
| 04 R7 metrics | Explicit `BEGIN TRAN` / `COMMIT` / `ROLLBACK` | Transaction rolls back inserts |
| 05 Phase E SM | Multi-batch DDL; backfill in transaction | Prefer restore |
| 06 History | Inserts only when schema verified; refuses empty Model | Prefer restore; do not overwrite empty Models |
| 07–09 RBAC | Explicit transactions; RoleKey/PermissionKey based | Prefer restore |
| 10 Agent | No grants by default | N/A |
| 21–27 Seeds | Templates only | Separate owner authorization |
| 90 Postflight | Read-only | N/A |

## Rerun behavior

- Stages are idempotent where objects already match the contract.  
- Incompatible existing objects **refuse** rather than mutate silently.  
- Phase E already-applied gate requires **all** columns/indexes/FK; partial state fails closed.  
- History does not replay MigrationIds already present with non-empty Model.  
- History refuses existing empty `Model = 0x` rows (manual reconcile required).

## Explicit non-claims

- No guarantee that dropping newly created objects alone restores prior LIVE.  
- Disposable-database validation is required before any LIVE consideration.
