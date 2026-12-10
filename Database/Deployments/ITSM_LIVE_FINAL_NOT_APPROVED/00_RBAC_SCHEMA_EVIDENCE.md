# RBAC schema evidence — dbo.Role / dbo.Permission

**NOT APPROVED FOR EXECUTION**  
**Captured:** 2026-12-10 (read-only `describe_table` via AnmolDristi LIVE Reader MCP)  
**Target:** `MUMANMOAPP01\SQLEXPRESS` / `AnmolDristi`  
**No package SQL executed. No DML/DDL. No restore.**

This file closes the FreeBuff gap that `dbo.Role` / `dbo.Permission` DDL is absent from this branch's `Database/` tree. Column contracts used by stages `01`/`07`/`08`/`90` are taken from the live table metadata below (UAT Reader returned the same column set for `dbo.Role`).

## dbo.Role (LIVE)

| Column | Type | Nullable | Notes |
|---|---|---|---|
| RoleId | int identity | NO | PK |
| RoleKey | nvarchar(100) | NO | UQ_Role_RoleKey |
| RoleName | nvarchar(200) | NO | |
| IsSystem | bit | NO | default 0 |
| CreatedBy | nvarchar(200) | YES | required by `07` / preflight |
| CreatedAtUTC | datetime2 | NO | default sysutcdatetime(); selected after create |
| CreatedAtIST | datetime2 | YES | **computed** `dateadd(minute,330,CreatedAtUTC)` — not inserted |

Indexes: clustered PK on RoleId; unique constraint `UQ_Role_RoleKey` on RoleKey.

## dbo.Permission (LIVE)

| Column | Type | Nullable | Notes |
|---|---|---|---|
| PermissionId | int identity | NO | PK |
| PermissionKey | nvarchar(200) | NO | UQ_Permission_PermissionKey |
| PermissionName | nvarchar(200) | NO | |
| PermissionType | nvarchar(50) | YES | inserted by `08` |
| PagePath | nvarchar(260) | YES | inserted by `08` |
| ControlId | nvarchar(200) | YES | inserted by `08` |
| IsObsolete | bit | NO | default 0; `08` refuses obsolete required keys |
| CreatedBy | nvarchar(200) | YES | FB-09 / `08` |
| CreatedAtUTC | datetime2 | NO | default sysutcdatetime() |
| CreatedAtIST | datetime2 | YES | **computed** — not inserted |

Indexes: clustered PK on PermissionId; unique constraint `UQ_Permission_PermissionKey` on PermissionKey.

## Package usage

- `01_PREFLIGHT.sql` hard-fails when any of the non-computed columns required by `07`/`08` are absent.
- `07` inserts only via `dbo.usp_CreateRole` (signature still verified in-script).
- `08` inserts `(PermissionKey, PermissionName, PermissionType, PagePath, ControlId, IsObsolete, CreatedBy)` only — never writes computed IST columns.
- Row counts observed at capture (informational only): Role ≈ 17, Permission ≈ 40; ITSM RoleKeys/PermissionKeys remain absent per 2026-12-09 reconciliation (quoted record).
