# Recovery — NOT APPROVED FOR EXECUTION — DISPOSABLE DATABASE VALIDATION REQUIRED

Package: `ITSM_LIVE_REMEDIATION_V2_DELTA_20261209_NOT_APPROVED`

## Preferred recovery

Restore from a verified pre-apply backup of `MUMANMOAPP01\SQLEXPRESS` / `AnmolDristi`.

This package does **not** ship fake reverse-DDL as a substitute for backup restoration.

## Stage notes

| Stage | Transaction / recovery note |
|---|---|
| 01 Preflight | Read-only |
| 02 R6 residual | Index + FK DDL; reverse = drop IX_SupportGroupId / SupportGroupId FK if newly added; prefer restore |
| 03 R8 | Column + CK + filtered UX; reverse = drop index/CK/default/column if newly added; prefer restore |
| 04 R7 metrics | Transactional INSERT; delete Response/Resolution global rows only if package-inserted and unused |
| 05 Phase E SupportMapping | Multi-batch DDL; CompanyId/BranchId changes; prefer restore |
| 06 History | DELETE the four MigrationId rows only if package-inserted and Models match expected SHA256 |
| 07–09 RBAC | Role/permission/grant inserts; reverse by RoleKey/PermissionKey (no hardcoded IDs) |
| 10 Agent inventory | No grants by default |
| 21–27 Seeds | Templates only until owner enables |
| 90 Postflight | Read-only checks |

## Explicit non-claims

- No guarantee that partial reverse DDL restores bit-identical prior state.
- Disposable DB validation is required before any LIVE consideration.
