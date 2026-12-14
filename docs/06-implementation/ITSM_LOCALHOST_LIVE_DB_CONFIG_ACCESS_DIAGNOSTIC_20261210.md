# ITSM — Localhost Configuration Access Diagnostic Against LIVE DB

**Status:** STOPPED at Step 1 (connection not confirmed LIVE) · read-only · no remediation  
**Diagnostic date (local):** 2026-12-10  
**Requested target DB:** `MUMANMOAPP01\SQLEXPRESS` / `AnmolDristi` · CompanyID `1094` · account `AHO445`  
**Requested local URL:** `http://localhost:53713/login.aspx`  
**Safety:** no Web.config change, no LIVE writes, no publish/deploy/commit/push/merge, no password or credential values recorded.

---

## 0. Executive verdict

| Gate | Result |
| :--- | :--- |
| Branch / commit match RC `4bc1456` | **PASS** |
| IIS Express listening on port `53713` | **PASS** |
| Effective `DbConn` is confirmed LIVE (`MUMANMOAPP01\SQLEXPRESS` / `AnmolDristi`) | **FAIL** |
| Steps 2–3 browser / runtime authorization probes | **NOT RUN** (stop condition) |
| Cause of parallel LIVE IIS 403 reproduced on localhost | **Not established** — blocked by wrong database identity |

**Bottom line:** The running localhost/IIS Express site is **not** using the confirmed LIVE database. Per the diagnostic stop rules, no login, page probes, or connection-string change were performed. Owner approval is required before pointing localhost at LIVE and continuing.

---

## 1. Step 1 — Actual runtime configuration

### 1.1 Application process and port

| Item | Observed |
| :--- | :--- |
| IIS Express | Process running (`iisexpress.exe`) |
| Visual Studio | `devenv` running |
| Port `53713` | **Listening** (`*:53713:localhost`) |
| Site mapping (`.vs/config/applicationhost.config`) | Site `AnmolDristi` → physical path under this repository |
| Project IIS URL | `http://localhost:53713/` (`AnmolDristi.csproj` WebProjectProperties) |

### 1.2 Branch and commit

| Item | Value |
| :--- | :--- |
| Worktree | `D:\PersonalRnD\AminrupWorks\Anmol_Digitization` |
| Branch | `Aug26_AILWorks_AmimnrupSupport` |
| HEAD | `4bc1456dfed32d486522131d8d0c517b2ebcdf4b` |
| Expected RC | `4bc1456dfed32d486522131d8d0c517b2ebcdf4b` |
| Match | **Yes** |

### 1.3 Effective connection identity (credentials redacted)

Source of truth for IIS Express Debug: tracked `AnmolDristi/Web.config` `connectionStrings/DbConn` (transforms are **not** applied by IIS Express to replace this entry at runtime; `Web.LIVE.config` / `Web.UAT.config` do not redefine `DbConn` here).  
Environment overrides `DbConn` / `SQLCONNSTR_DbConn` / `CUSTOMCONNSTR_DbConn`: **unset**.

| Field | Expected (LIVE diagnostic) | Observed (localhost effective) |
| :--- | :--- | :--- |
| Data Source / Server | `MUMANMOAPP01\SQLEXPRESS` | `115.112.186.71` |
| Initial Catalog | `AnmolDristi` | `AnmolDristiDev` |
| Authentication material | — | Present; **values not recorded** |
| LocalDB | Must not be used | **Not** LocalDB |
| UAT/Dev naming | Must not be used | Catalog name ends with **`Dev`** |

Independent read-only LIVE reader check (separate MCP connection, not the web app):

| Item | Value |
| :--- | :--- |
| LIVE reader `server_name` | `MUMANMOAPP01\SQLEXPRESS` |
| LIVE reader `database_name` | `AnmolDristi` |
| LIVE reader edition | SQL Server 2019 Express |

**Conclusion:** Localhost `DbConn` ≠ confirmed LIVE. Stop condition met.

### 1.4 CompanyID 1094

**Not verified in-app** — authentication and session probes were not started after the connection mismatch.

---

## 2. Step 2 — Browser verification

**Status:** Not executed.

No localhost login as AHO445, and no HTTP status capture for:

- `CategoryConfig.aspx`
- `SlaConfig.aspx`
- `SupportGroupConfig.aspx`
- `ApprovalConfig.aspx`
- `TicketList.aspx`
- `CreateTicket.aspx`

Reason: continuing would test configuration access against **`AnmolDristiDev`**, not the requested LIVE database, and would invalidate the “against LIVE DB” objective.

---

## 3. Step 3 — Authorization diagnosis (source-only; no localhost runtime)

Runtime ASP.NET vs IIS denial on localhost was **not** observed. The following is code-path inventory at HEAD `4bc1456` only, for comparison with the parallel LIVE site finding.

### 3.1 Application permission keys (config pages)

| Page | Permission demand | Mechanism |
| :--- | :--- | :--- |
| `CategoryConfig.aspx` | `ITSM.CategoryConfig.Manage` (group-fallback panel also needs `ITSM.ApprovalConfig.Manage`) | `BasePage.RequirePermission` via `DemandManagePermission` |
| `SlaConfig.aspx` | `ITSM.SlaConfig.Manage` | `EnsureManagePermission` → `RequirePermission` |
| `SupportGroupConfig.aspx` | `ITSM.ApprovalConfig.Manage` | `RequirePermission` on load/postbacks |
| `ApprovalConfig.aspx` | `ITSM.ApprovalConfig.Manage` | `RequirePermission` on load/postbacks |

### 3.2 What application-level denial looks like

`BasePage.RequirePermission` (when the permission key is missing from the session permission set):

1. Sets `Response.StatusCode = 403`
2. Redirects to `~/AccessDenied.aspx?perm={permissionKey}`
3. Calls `CompleteRequest()`

That path is an **ASP.NET / application RBAC denial**, not a raw IIS generic Forbidden page.

### 3.3 Comparison with parallel LIVE site (quoted prior record)

From `docs/06-implementation/ITSM_AHO445_CONFIG_ACCESS_BROWSER_VERIFICATION_20261210.md` (LIVE host `https://ailqaqc.aminruptechnologies.co.in/`, 2026-12-10):

| Surface | LIVE result (quoted) |
| :--- | :--- |
| Four config ASPX | HTTP **403** — IIS generic Forbidden HTML |
| Body | IIS “You do not have permission…” — **not** `AccessDenied.aspx?perm=…` |
| TicketList / CreateTicket | **PASS** (operational pages load) |
| Classification | IIS/server denial **before** usable ASP.NET permission UI |

So the LIVE parallel-site symptom is classified as **IIS/host early denial**, not application `RequirePermission` redirect. Localhost-vs-LIVE reproduction of that IIS layer was **not** possible in this run because the local app is not bound to LIVE DB (and host authorization may also differ between IIS Express and the LIVE IIS site even after a LIVE DbConn is approved).

---

## 4. Exact cause (this diagnostic)

| Question | Answer |
| :--- | :--- |
| Do the four config pages also 403 on localhost against LIVE? | **Unknown — diagnostic stopped** |
| Established blocker for this run | Localhost effective catalog/server is **`AnmolDristiDev` @ `115.112.186.71`**, not **`AnmolDristi` @ `MUMANMOAPP01\SQLEXPRESS`** |
| Was ASP.NET reached for config pages locally? | Not tested |
| Required permissions (code) | Listed in §3.1 |
| AHO445 effective role on localhost LIVE session | Not tested |

---

## 5. Recommended next action (approval required)

1. **Owner decision:** Approve or reject temporarily pointing the **local IIS Express** `DbConn` at confirmed LIVE (`MUMANMOAPP01\SQLEXPRESS` / `AnmolDristi`) for a repeat of this diagnostic only.  
   - Do **not** treat this as authorization to publish, deploy, or change LIVE IIS.  
   - Prefer an owner-supervised, reversible local-only change; restore prior local target afterward.
2. After LIVE DbConn is confirmed on localhost, re-run Steps 2–3:
   - Login as AHO445 (manual password entry; do not log credentials).
   - Record HTTP status / final URL for the four config pages plus TicketList / CreateTicket.
   - Distinguish IIS Express 403 HTML vs `AccessDenied.aspx?perm=…` vs successful render.
3. Keep LIVE IIS 403 investigation on the **host** (`ailqaqc…`) as a separate Ops track — prior evidence already points to IIS/NTFS/`<location>` filtering, independent of RBAC grants.
4. Do **not** assign roles, grant permissions, or alter LIVE data to “test” this symptom until the host vs app denial class is confirmed on a true LIVE-connected localhost session.

---

## 6. Stop-condition checklist

| Condition | Triggered? |
| :--- | :--- |
| Connection is not the confirmed LIVE database | **Yes — stopped** |
| Application attempts a database write | No (no app session exercised) |
| Authentication fails | N/A (not attempted) |
| Schema or migration change appears necessary | No |
| Test requires changing configuration or permissions | Would be required to continue; **not done** without approval |

---

## 7. Limitations

- No browser evidence pack was produced for localhost in this run.
- `115.112.186.71` was not asserted to be (or not be) a network alias of `MUMANMOAPP01`; catalog name **`AnmolDristiDev`** alone fails the requested LIVE identity (`AnmolDristi`).
- Web.config password/user values were redacted and are not present in this document.
