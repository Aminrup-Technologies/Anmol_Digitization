# Owner decisions — Admin AHO445 package

**NOT_APPROVED_FOR_EXECUTION**

## OD-RBAC-01 — IsSystem (carried forward; M-2 enforced)

| Field | Value |
| --- | --- |
| Decision | Confirm `@IsSystem = 0` for `ITSMAdmin` **or** authorize a revised package with `1` |
| Package value | **`0`** (unchanged; never silently altered) |
| Enforcement | `02`/`01`/`05`/`06` fail closed if stored `IsSystem <> 0` |
| Blocking for LIVE? | **Yes** until owner confirms |

## OD-ADMIN-01 — AHO445 as sole LIVE ITSM administrator (M-4)

| Field | Value |
| --- | --- |
| Decision | Authorize assigning `ITSMAdmin` to Active `AHO445` / CompanyId 1094 as the **only** holder |
| Enforcement | Preflight/assign/postflight refuse if any other employee already holds `ITSMAdmin` (no auto-revoke) |
| Blocking | **Yes** |

## OD-ADMIN-02 — UserRoleAudit (L-1)

| Field | Value |
| --- | --- |
| Decision | Assignment mirrors `UserRoleManager.aspx.cs` (UserRole + GRANT audit) |
| Pre-existing assignment without GRANT audit | Reported as `PASS_WITH_CONDITIONS` — not fabricated |
| Package-created assignment without audit | Structural **FAIL** |

## OD-ADMIN-03 — Cross-company EmployeeCode (M-1)

| Field | Value |
| --- | --- |
| Decision | Refuse if `AHO445` exists under any CompanyId other than 1094 |
| Note | Does not change application authentication resolution |

## Prerequisites

1. Pre-apply verified backup.  
2. `sqlcmd -b -I` runtime copies with `@ConfirmApply = 1` only after written approval.  
3. After SQL PASS: complete **M-5** (`00_ops_prerequisites.md`).  
4. Operational catalog/SLA/groups via LIVE UI later — out of this package.
