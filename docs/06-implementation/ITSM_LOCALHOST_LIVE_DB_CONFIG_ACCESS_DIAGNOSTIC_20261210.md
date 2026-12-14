# ITSM — Localhost + LIVE DB config-access diagnostic

| Field | Value |
| --- | --- |
| Date (local) | 2026-12-10 |
| Classification | Read-only diagnostic |
| Verdict | **Localhost against LIVE does not reproduce the hosted-site 403.** All four ITSM config pages return HTTP **200** and render their ASP.NET UI for AHO445. |
| Scope | Visual Studio / IIS Express on `http://localhost:53713` using the application `DbConn` pointed at LIVE |
| Safety | No LIVE row writes, no permission changes, no IIS/Web.config edits, no publish/deploy/commit |

This note does not grant approval to change hosting, permissions, or schema.

---

## 1. Runtime configuration (Step 1)

### 1.1 Process and URL

| Check | Observed |
| --- | --- |
| Visual Studio | `devenv` running (PID 24164) |
| IIS Express | `iisexpress` running (PID 3188) |
| Binding | `http://localhost:53713` listening |
| Physical path (applicationhost) | `D:\PersonalRnD\AminrupWorks\Anmol_Digitization_ITSM_Integration\AnmolDristi` |
| Login probe | Unauthenticated `GET /login.aspx` → HTTP **200** (`Microsoft-IIS/10.0`) |

### 1.2 Branch and commit

| Check | Observed |
| --- | --- |
| Branch | `release/itsm-primary-controlled-integration` |
| `HEAD` | `4bc1456dfed32d486522131d8d0c517b2ebcdf4b` |
| Tip subject | `feat(itsm): implement R9 automatic ticket closure` |
| Expected commit match | **Yes** |

Pre-existing local modifications observed and left untouched:

- `.vs/config/applicationhost.config`
- `AnmolDristi/AnmolDristi.csproj.user`
- `AnmolDristi/Properties/PublishProfiles/ailqaqc.aminruptechnologies.co.in - Web Deploy.pubxml.user`

No source or `Web.config` edits were made in this diagnostic.

### 1.3 Effective database identity (credentials redacted)

Application connection string name: **`DbConn`**.

| Property | Value (non-secret) |
| --- | --- |
| Data Source (Web.config) | `115.112.186.71` |
| Initial Catalog (Web.config) | `AnmolDristi` |
| User ID | present (value redacted) |
| Password key | present (value not displayed) |
| LocalDB indicators | **None** |
| UAT catalog name (`AnmolDristiDev`) | **Not selected** |

Independent read-only identity check via MCP `user-AnmolDristi-LIVE-Reader`:

| Property | Value |
| --- | --- |
| `@@SERVERNAME` | `MUMANMOAPP01\SQLEXPRESS` |
| `DB_NAME()` | `AnmolDristi` |
| Edition | Express Edition (64-bit) |
| Product version | `15.0.2000.5` |

**Interpretation.** Documented LIVE identity is `MUMANMOAPP01\SQLEXPRESS` / `AnmolDristi`. The localhost `DbConn` Data Source `115.112.186.71` is the network address used historically for that instance; the catalog is `AnmolDristi` (LIVE), not `AnmolDristiDev` (UAT). **LIVE confirmed — diagnostic continued.**

CompanyID check for the test account:

| EmployeeCode | User Id | CompanyId | Status |
| --- | --- | --- | --- |
| AHO445 | 48 | **1094** | Active (`EmployeeStatus = Active`) |

---

## 2. Browser verification (Step 2)

### 2.1 Authentication

| Step | Result |
| --- | --- |
| Open `http://localhost:53713/login.aspx` | PASS |
| Manual login as AHO445 | PASS (password not retrieved or recorded) |
| Post-login landing | `home.aspx` — “Employee Code : AHO445”, display name Kaushik Kumar Majhi |
| Designation shown on home | Deputy Manager [ J2 ] |
| ITSM menu | Ticket Queue, Create Ticket, Approval Config, Category Config, SLA Config, Support Group Config all visible |

No form submits, config saves, or ticket actions were performed.

### 2.2 Effective application role / permissions (LIVE DB read)

| Source | Result |
| --- | --- |
| `dbo.UserRole` + `dbo.Role` for UserId 48 | **SuperAdmin** (`RoleId = 1`) |
| ITSM / UI.ITSM_* keys granted via that role | Listed below (all `IsObsolete = 0`) |

Granted keys relevant to this diagnostic:

- `ITSM.Approval.View`
- `ITSM.ApprovalConfig.Manage`
- `ITSM.CategoryConfig.Manage`
- `ITSM.Queue.View`
- `ITSM.SlaConfig.Manage`
- `ITSM.Ticket.View`
- `UI.ITSM_ApprovalConfig.View`
- `UI.ITSM_CategoryConfig.View`
- `UI.ITSM_CreateTicket.View`
- `UI.ITSM_Module.View`
- `UI.ITSM_SlaConfig.View`
- `UI.ITSM_TicketList.View`

### 2.3 Page HTTP status and visible behavior

Session-authenticated `fetch` (same-origin cookies) plus direct browser navigation.

| Page | HTTP | ASP.NET executed? | Visible behavior |
| --- | --- | --- | --- |
| `ITSM/UI/CategoryConfig.aspx` | **200** | **Yes** | Title “ITSM Category Configuration”; admin UI rendered. Catalog empty message shown (see §3.3). |
| `ITSM/UI/SlaConfig.aspx` | **200** | **Yes** | Title “ITSM SLA Configuration”; calendars / policies / rules UI rendered. |
| `ITSM/UI/SupportGroupConfig.aspx` | **200** | **Yes** | Title “ITSM \| Support Groups”; create-group UI rendered. |
| `ITSM/UI/ApprovalConfig.aspx` | **200** | **Yes** | Title “ITSM Approval Configuration”; request-type policy + IT Head employee dropdown populated from LIVE. |
| `ITSM/UI/TicketList.aspx` | **200** | **Yes** | Title “ITSM \| Ticket Queue”; tabs My Queue / Unassigned / All Open / My Tickets / Pending Approvals visible. |
| `ITSM/UI/CreateTicket.aspx` | **200** | **Yes** | Title “ITSM \| Create Ticket”; create form rendered (no ticket submit). |

Control observation (not a tested ITSM page): authenticated `GET /AccessDenied.aspx` returned HTTP **403** with title “Access denied” — confirms the app can emit an application AccessDenied response when that page is hit directly. **None of the six ITSM pages redirected there.**

Denial classes **not** observed on the four config pages:

- IIS / IIS Express classic early 403 body — **No**
- ASP.NET Forms authentication bounce to login — **No** (session already established)
- Application RBAC `RequirePermission` → AccessDenied — **No**
- Yellow-screen / unhandled page-init exception — **No**

---

## 3. Authorization diagnosis (Step 3)

### 3.1 Required application permission keys

| Page | Gate on load | Code location |
| --- | --- | --- |
| CategoryConfig | `ITSM.CategoryConfig.Manage` (`DemandManagePermission` → `RequirePermission`) | `AnmolDristi/ITSM/UI/CategoryConfig.aspx.cs` |
| SlaConfig | `ITSM.SlaConfig.Manage` | `AnmolDristi/ITSM/UI/SlaConfig.aspx.cs` |
| SupportGroupConfig | `ITSM.ApprovalConfig.Manage` | `AnmolDristi/ITSM/UI/SupportGroupConfig.aspx.cs` |
| ApprovalConfig | `ITSM.ApprovalConfig.Manage` | `AnmolDristi/ITSM/UI/ApprovalConfig.aspx.cs` |
| TicketList | Session `WORKMAN`+`USERID`+`BRANCH`; queue tabs use `ITSM.Queue.View` / `ITSM.Approval.View` (not Manage) | `AnmolDristi/ITSM/UI/TicketList.aspx.cs` |
| CreateTicket | Session `WORKMAN`+`USERID`+`BRANCH` only (no Manage gate) | `AnmolDristi/ITSM/UI/CreateTicket.aspx.cs` |

`BasePage.RequirePermission` sets `Response.StatusCode = 403` and redirects to `~/AccessDenied.aspx?perm=...` when the session permission set lacks the key. That path was **not** taken for AHO445 on localhost.

Menu gating (after login): `Dristi.Master.cs` shows SLA Config when `ITSM.SlaConfig.Manage` is present and Support Group Config when `ITSM.ApprovalConfig.Manage` is present. Both links were visible — consistent with the LIVE permission rows above.

### 3.2 Web.config / IIS Express authorization surface (local)

Read-only inspection of local `Web.config` authorization shape (no secrets printed):

- No `system.web/authorization` deny rules
- No `location` path entries denying `ITSM` or `*Config.aspx`
- `system.webServer/security` only sets `requestLimits maxAllowedContentLength` (no hiddenSegments / fileExtensions bans for Config pages)

Local IIS Express therefore has **no application-config deny** that would produce a classic IIS 403 for these pages.

### 3.3 Comparison with working siblings

On the **same** localhost + LIVE session:

- Config pages (Manage-gated) → **200**
- TicketList / CreateTicket (session-gated, not Manage-gated) → **200**

So the localhost failure mode is **not** “config pages blocked while ticket pages work.” All six work.

### 3.4 Comparison with parallel hosted-site 403 behavior

Quoted prior record (UAT hosted site evidence; not re-executed in this session):

- `docs/06-implementation/itsm-phase1b-postdeploy-uat-verification-2026-12-03.md` §3 — AHO445 received classic IIS **403 Forbidden** on all four `*Config.aspx` pages while TicketList / CreateTicket returned **200**.
- Defect register entry **DEF-P1B-001** classifies that as **IIS/NTFS or site authorization**, pending host admin (response body was classic IIS 403, not `AccessDenied.aspx`).

| Aspect | Parallel hosted site (quoted) | Localhost + LIVE (this session) |
| --- | --- | --- |
| Config pages HTTP | **403** classic IIS | **200** ASP.NET UI |
| TicketList / CreateTicket | **200** | **200** |
| Looks like app RBAC AccessDenied | No (IIS body) | No (pages load) |
| AHO445 has Manage keys in LIVE DB | (assumed / separately seedable) | **Yes** (verified) |
| Reproduces on IIS Express + LIVE DB? | — | **No** |

**Exact cause on localhost:** access succeeds; there is no localhost denial to explain.

**Exact cause of the hosted 403 (inference bound to evidence):** not application RBAC against LIVE permissions and not missing pages in this build. The hosted failure pattern remains consistent with **IIS / NTFS / site-level authorization or request filtering on the deployed site**, because the same user, same LIVE permission keys, and same application permission gates allow the pages under IIS Express.

### 3.5 Secondary LIVE data observation (not a 403)

Read-only LIVE counts:

| Object | Count |
| --- | --- |
| `itsm.MST_Category` | **0** |
| `itsm.MST_SubCategory` | **0** |

CategoryConfig therefore renders with “No parent categories have been added.” That is a **catalog emptiness** finding on LIVE, separate from HTTP access. No seed/migration was attempted (stop condition).

---

## 4. Stop-condition checklist

| Condition | Triggered? |
| --- | --- |
| Connection not confirmed LIVE | **No** — stopped only if false; LIVE confirmed |
| Application attempted a DB write | **No** — browser GETs / session fetch only; no saves |
| Authentication failed | **No** |
| Schema / migration change necessary to complete access test | **No** for HTTP access; catalog seed is out of scope |
| Test required changing config or permissions | **No** |

---

## 5. Recommended next action (for owner approval — do not execute here)

1. **Treat localhost + LIVE as a clean negative for DEF-style config ACL:** application code and AHO445 LIVE RBAC are sufficient for config page access under IIS Express.
2. **On the parallel LIVE IIS site**, have the host admin capture IIS substatus / Failed Request Tracing / NTFS ACL / `web.config` location or `requestFiltering` differences specifically for `ITSM/UI/*Config.aspx`, while leaving TicketList/CreateTicket as the working control.
3. **Do not** change LIVE RBAC, `Web.config` connection target, or schema as the first response to the hosted 403 — this diagnostic shows those are not required for the pages to authorize and render.
4. Separately schedule an owner decision on LIVE catalog seed (`itsm.MST_Category` count 0) if Create Ticket category UX must be usable on LIVE; that is independent of the 403 question.

---

## 6. Limitations

- Hosted parallel LIVE IIS 403 was **not re-fetched in this session**; comparison uses quoted DEF-P1B-001 / post-deploy UAT evidence plus the localhost negative result.
- Application event logs / IIS Express failed-request traces were not required because no denial occurred locally.
- `AccessDeniedLog` was not queried (MCP `execute_query` blocked the identifier pattern containing `create` in that table name path during an earlier attempt); denial classification relied on HTTP status, titles, and UI instead.
- No DLL hash of the IIS Express loaded assembly was recorded; source `HEAD` was verified as the expected commit.

---

## 7. Working-tree proof (end of session)

Commands run: `git rev-parse HEAD`, `git status -sb`. Expected commit present. Only the pre-existing local files listed in §1.2 plus this new diagnostic document should appear as changes attributable to documentation; no application or config files were modified for the test.
