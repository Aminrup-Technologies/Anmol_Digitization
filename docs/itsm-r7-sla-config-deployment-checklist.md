# ITSM R7 — SLA Config release / deployment checklist

| | |
| :--- | :--- |
| **When** | 2026-11-29 |
| **Branch tip observed** | `cursor/itsm-category-order-filters` @ `babcdcb` (+ working-tree corrections) |
| **Authority** | Operator must name the target environment before any script runs. This file does not authorize SQL, migration apply, or publish. |

## Order (do not reorder)

1. **Catalog `SortOrder` (required prerequisite)**  
   - Script: `AnmolDristi/Database/itsm_catalog_display_order.sql`  
   - Adds `SortOrder` on `itsm.MST_Category` / `MST_SubCategory` / `MST_Item`.  
   - Uses **separate GO batches** so ALTER and numbering UPDATE compile correctly (avoids Msg 207).  
   - **Idempotent** (`COL_LENGTH` + session temp markers). Safe to re-run.  
   - **Required before either DDL path below.** The SLA SQL package embeds SortOrder statements in the **same batch** as later DDL (no `GO` split), so it **cannot** safely bootstrap `SortOrder` on a fresh database. Do not treat the package as a substitute for this script.  
   - **Do not** treat the empty EF stub `202611260458188_AddCatalogDisplayOrder` as the apply path.

2. **SLA schema (DDL) — choose one path; they are not interchangeable for SortOrder**  
   - **EF path:** migration `202611262145000_AddSlaTatMonitoring` (assumes step 1 already applied catalog columns).  
   - **SQL package path:** `AnmolDristi/Database/itsm_r7_AddSlaTatMonitoring_from_AddSupportGroups.sql` (and its `_REVIEW` twin for parse-only review). Still requires step 1 first; the package’s leading SortOrder IF blocks are **not** a safe fresh-DB bootstrap until the package is split into GO batches.  
   - **Requires operator authorization.** Not run by build.  
   - **Do not run the DDL package twice** against the same database once objects exist (subsequent runs fail on `CREATE TABLE`).

3. **Permission seed + role grant**  
   - **Preferred (fail-closed):** `AnmolDristi/Database/itsm_r7_sla_tat.sql`  
     - Seeds `UI.ITSM_SlaConfig.View` and `ITSM.SlaConfig.Manage`  
     - **Verifies `ITSMAdmin` exists before granting.** If the role is absent, the script **fails closed** (`RAISERROR` severity 16 then `RETURN`) and does not silently skip grants. Permission keys may already have been seeded in earlier batches; the error message states that.  
     - Exit-code behaviour depends on the client (`sqlcmd` needs `-b` to treat severity 16 as a non-zero exit). Treat the `RAISERROR` as the fail-closed signal.  
   - **Split path (not equivalent on fail-closed):** `itsm_navigation_permissions.sql` then `itsm_role_permissions.sql` seed the same keys, but `itsm_role_permissions.sql` **silently skips** grants when `ITSMAdmin` is absent. Do not use the split path when fail-closed role verification is required.  
   - Permission key inserts are **idempotent** (`IF NOT EXISTS`). Role-missing failure on the preferred script is intentional.  
   - **Requires operator authorization.** Not run by build.

4. **Post-permission-seed session refresh (required)**  
   - Recycle the IIS application pool that hosts AnmolDristi for the target environment.  
   - Every user who needs SLA Config must **sign out and sign in** (or otherwise clear the session permission cache) so `ITSM.SlaConfig.Manage` is present in the session set.  
   - Skipping this step leaves the menu hidden or mutations denied even after a successful grant.

5. **Read-only business-hours overlap pre-flight**  
   - Script: `AnmolDristi/Database/itsm_r7_validate_business_hours_overlap.sql`  
   - **SELECT only.** Empty result set = no same-day overlapping intervals.  
   - Run after DDL exists; before or after code deploy is fine.  
   - Does not change data. Operator names the environment.

6. **Application / code deploy**  
   - Publish the Web Forms build that includes `SlaConfig` UI, `SlaPolicyAdminService`, `SlaClockService`, and `SlaCalendarConcurrency`.  
   - **Menu visibility requires `ITSM.SlaConfig.Manage`** (no View-only mode; View-only users must not see a link that always denies access).  
   - `UI.ITSM_SlaConfig.View` remains registered for nav infrastructure; after `ApplyUiPermissions`, Master overrides the SLA menu from Manage alone.  
   - Page load / mutations call `RequirePermission(ITSM.SlaConfig.Manage)`, which redirects to `AccessDenied.aspx` (HTTP 302 after setting 403).

## Must not / caution

| Item | Rule |
| :--- | :--- |
| `AnmolDristi/Web.config` | Local security boundary — do not deploy a developer connection swap. |
| Empty `AddCatalogDisplayOrder` migration stub | Not an apply vehicle. |
| SLA DDL SQL package | Not a SortOrder bootstrap on a fresh DB (no GO split); not idempotent for `CREATE TABLE`. |
| Permission scripts | Prefer `itsm_r7_sla_tat.sql` (fail-closed when `ITSMAdmin` missing). Split path (`itsm_navigation_permissions.sql` + `itsm_role_permissions.sql`) is **not** fail-closed — it silently skips grants if the role is absent. Named-environment authorization still required. |
| Overlap pre-flight | Read-only; never pipe into a mutating job. |
| App-pool / session | Recycle + re-login after permission seed; do not assume in-memory permission caches refresh alone. |

## Environment execution gates (UAT / named host)

Mark **PASS** only with direct evidence from the authorized environment. Preparation and local builds do **not** satisfy these gates.

| Gate | Evidence required | Status |
| :--- | :--- | :--- |
| R7 schema / migration state verified | EF `AddSlaTatMonitoring` **or** SQL apply package applied once; `itsm.__MigrationHistory` row present for `202611262145000_AddSlaTatMonitoring`; SortOrder prerequisite done first | **NOT VERIFIED** |
| `ITSMAdmin` grants verified | Preferred script `itsm_r7_sla_tat.sql` (or approved equivalent); role holds `UI.ITSM_SlaConfig.View` and `ITSM.SlaConfig.Manage` | **NOT VERIFIED** |
| Approved application-pool recycle completed | Named IIS pool recycled after permission seed / code deploy | **NOT VERIFIED** |
| Correct packaged DLL deployed and identified | Deployed `AnmolDristi.dll` path + timestamp; contains `AnmolDristi.ITSM.BLL.SlaCalendarConcurrency` | **NOT VERIFIED** (prep package built locally; not deployed) |
| UAT configuration / connection string via approved process | Environment Web.config or equivalent **not** taken from a developer working tree | **NOT VERIFIED** |
| Tester accounts and test data prepared | Manage admin + ticket creator; company policy/calendar; C-05A/C-05B data from `docs/itsm-r7-concurrency-uat-procedures.md` | **NOT VERIFIED** |

**Prep package (local, not deployed):** `D:\DeployPackages\ITSM_R7_UAT_prep_20261130` — see `PACKAGE_MANIFEST.md` there. Root `Web.config` excluded from that package.

**Concurrency UAT:** `docs/itsm-r7-concurrency-uat-procedures.md` (C-05A / C-05B). Status remains **NOT EXECUTED** until run on authorized UAT.

## Post-deploy smoke (manual; not claimed here)

- User with `ITSM.SlaConfig.Manage` (via `ITSMAdmin` grant) sees **SLA Config** after recycle + re-login.  
- User with only `UI.ITSM_SlaConfig.View` does **not** see the menu item.  
- Direct navigation to `SlaConfig.aspx` without Manage returns 403 / Access Denied.  
- Overlap pre-flight returns empty (or documented accepted exceptions).
