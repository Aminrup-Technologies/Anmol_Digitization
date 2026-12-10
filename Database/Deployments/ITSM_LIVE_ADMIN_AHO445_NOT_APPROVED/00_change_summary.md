# Change summary — ITSM LIVE Admin AHO445

**NOT_APPROVED_FOR_EXECUTION**  
**Prepared / revised:** 2026-12-10  
**HEAD:** `4e4846f8fd673916a90be6fd3bdd707d55abab80`

## Purpose of this revision

Close FreeBuff MEDIUM findings **M-1…M-5** and LOW **L-1** on the Admin AHO445 package. Accepted `ITSM_LIVE_RBAC_ONLY_NOT_APPROVED` remains untouched.

## Findings closed

| ID | Closure |
| --- | --- |
| **M-1** | `01`/`05`/`06`: Active+1094 exact match; refuse EmployeeCode under any other CompanyId |
| **M-2** | `02` asserts `IsSystem = 0` after create/idempotent; `01`/`05`/`06` refuse if stored value ≠ 0; value not altered |
| **M-3** | `01` inventories existing Admin grants; refuses unexpected or obsolete grants before Stage 04 |
| **M-4** | `01`/`05`/`06`: refuse if any other employee holds ITSMAdmin; never auto-revoke |
| **M-5** | `00_ops_prerequisites.md` — IIS app-pool recycle + AHO445 re-login + UI verify |
| **L-1** | `06` verifies GRANT audit; package-created missing audit → FAIL; pre-existing missing audit → `PASS_WITH_CONDITIONS` (not fabricated) |

## Sequence (unchanged order)

1. `01_preflight_admin_rbac.sql`  
2. `02_create_itsmadmin_role.sql`  
3. `03_register_itsm_permissions.sql`  
4. `04_grant_admin_permissions.sql`  
5. `05_assign_aho445_admin.sql`  
6. `06_postflight_admin_rbac.sql`  
7. **M-5 operational steps** (`00_ops_prerequisites.md`)

## Files changed in this revision

- `01_preflight_admin_rbac.sql`  
- `02_create_itsmadmin_role.sql`  
- `05_assign_aho445_admin.sql`  
- `06_postflight_admin_rbac.sql`  
- `00_ops_prerequisites.md` (new)  
- `00_package_identity.md`  
- `00_owner_decisions.md`  
- `00_freebuff_review_request.md`  
- `00_change_summary.md` (this file)  
- `00_sha256_manifest.txt` (regenerated)

Unchanged apply scripts: `03_register_itsm_permissions.sql`, `04_grant_admin_permissions.sql`, `00_usp_createrole_readonly.sql`, `00_permission_inventory.md`, `00_rollback_recovery.md`.

## Explicit non-changes

- No LIVE/UAT SQL execution  
- No Agent/Manager provisioning  
- No other employee assignments  
- No auth/cache source changes  
- No commits / pushes / merges / deploy  
