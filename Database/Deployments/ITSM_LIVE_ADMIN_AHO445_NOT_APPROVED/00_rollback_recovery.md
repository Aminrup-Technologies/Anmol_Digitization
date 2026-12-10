# Rollback / recovery — Admin AHO445 package

**NOT_APPROVED_FOR_EXECUTION**  
**This is not an executable rollback script.**

## Preferred recovery

1. Capture a verified full backup of `MUMANMOAPP01\SQLEXPRESS` / `AnmolDristi` **before** any `@ConfirmApply = 1` stage.  
2. On failure or unwanted apply: **restore that backup**.

## Compensation notes (manual, owner-authorized only)

| Object | If created solely by this package |
| --- | --- |
| `UserRole` for AHO445 → ITSMAdmin | May be deleted by UserRoleId after audit `REVOKE` (mirror `UserRoleManager`) — only if no other process depends on it |
| `RolePermission` rows for ITSMAdmin | Removable by RoleKey/PermissionKey if Admin was created only for this go-live |
| `Permission` ITSM keys | Remove only if unused by any other role |
| `Role` ITSMAdmin | Remove only if no UserRole references remain |

Partial reverse-DML is **not** claimed bit-identical to pre-apply state. Prefer restore.

## Idempotence / safety on rerun

- Role create skips when `ITSMAdmin` exists; does not overwrite `IsSystem` / `RoleName`.  
- Permission insert skips existing keys; refuses obsolete required keys.  
- Grants insert missing only; refuses unexpected Admin totals.  
- Assignment inserts only if AHO445 lacks ITSMAdmin; never revokes other roles.
