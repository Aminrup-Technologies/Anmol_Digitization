# VMS-06 — Admin attendance timestamp correction

Deployment package for `dbo.VMS_AttendanceTimestampCorrectionAudit` and `dbo.usp_VMS_CorrectAttendanceTimestamp`.

This package does not change `DbConn`, SQL logins, ITSM, HRMS, or existing VMS grants. It does not implement audit retention or a purge.

## Confirmed UAT principal (not an immutability pass)

| Item | Value |
| --- | --- |
| Application pool | `qaqcuat` |
| Worker PID | 15744 |
| SQL session | 66 |
| Database | `AnmolDristiDev` |
| Login | `sa` |
| Database user | `dbo` |
| Server role | `sysadmin` |
| Database role | `db_owner` |

`sa` / `sysadmin` / `dbo` can bypass `DENY`, disable the mutation trigger, `TRUNCATE`, and drop the table. A run under that principal is not an audit-immutability pass. Do not `DENY` permissions to `sa` or `dbo`.

Human authorization is the existing application role `RoleKey = VMS_Admin` (`IsSystem = 1`). RoleId 13 is evidence only and is not used by these scripts. The SQL application principal is a different control. The intended future principal is not `sysadmin`, `db_owner`, or `db_ddladmin`. It receives `EXECUTE` on the procedure and no direct audit-table `INSERT`, `UPDATE`, `DELETE`, or `SELECT`. The procedure is `WITH EXECUTE AS OWNER` and is the only writer of the audit table.

## D14 execution order

Run each script with `sqlcmd -b` so the first error stops the file. Set `@ConfirmDatabase` to `DB_NAME()` before running. Allowed names are `AnmolDristiDev` and `AnmolDristi`. A script aborts when the variable is null or does not match.

```text
A_Preflight.sql                  (read-only)
        |
000_CreateAuditTable.sql
        |
B_ControlledApply.sql            (procedure, permission seed, conditional grants)
        |
C_PostApplyVerification.sql
        |
application build that calls the procedure
```

Deploy and verify `000` and `B` before the application. If the procedure or audit table is missing, the application fails closed and does not fall back to inline SQL.

`B_ControlledApply.sql` skips least-privilege grants when the executing login is `sysadmin` or `@AppPrincipal` is null. The skip is printed. Grants run only when a non-sysadmin login executes the script and `@AppPrincipal` names a user that is not `sa`, `dbo`, `sysadmin`, `db_owner`, or `db_ddladmin`.

## Business rules these scripts enforce

Eligible parent: `ApprovalStatus = 'Approved'` and `VisitStatus` in `Scheduled`, `Checked-In`, `Checked-Out`. Cancelled visits are excluded. Only `CheckIn` or `CheckOut` is written. Status, approval, validity, `CheckedOutBy`, and remarks are not written. No DayLog or history row is inserted.

There is no same-calendar-day check and no age cutoff. `CorrectionDate` is `VMS_VisitDayLog.VisitDate` for DayLogHistory and DayLogSnapshot, and the existing parent timestamp's date for LegacyParent. A new value on another calendar date is stored only when validity bounds, `ApprovedOn`, `GETDATE()`, and strict chronology all pass. `VisitDate` is not updated.

## Rollback

Set `@RollbackMode` in `D_Rollback.sql`.

| Mode | Behaviour |
| --- | --- |
| R1 | No database change. Redeploy the previous application build. |
| R2 | Drops the procedure, trigger, and table only when the audit table is empty. Aborts when any audit row exists. Keeps the permission row and all role-permission mappings. |
| R3 | Used only when audit rows exist. Revokes `EXECUTE` when a non-sysadmin `@AppPrincipal` is supplied. Keeps the permission row and all role-permission mappings. Does not delete audit rows and does not drop the table. |

R2 and R3 never delete `VMS.AttendanceTimestamp.Correct` or any `RolePermission` mapping. No durable marker records that this deployment created them, and matching attributes or timestamps are not proof, so both are kept and the script prints a manual-review notice. Removing them is an owner decision. Under R3 on a sysadmin login, the database still authorizes corrections until the owner removes the mapping or R1 redeploys the previous application build.

No purge job and no delete path.
