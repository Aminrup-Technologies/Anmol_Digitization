# ITSM LIVE — Configuration Pages HTTP 403 Root Cause

**Status:** diagnostic only · awaiting owner approval · no remediation executed  
**Date (local):** 2026-12-10  
**Application:** `https://ailqaqc.aminruptechnologies.co.in/`  
**RC inspected:** `4bc1456dfed32d486522131d8d0c517b2ebcdf4b`  
**Authenticated probe identity:** AHO445 (SuperAdmin — Option A)  
**Prior evidence read:**  
- `docs/06-implementation/ITSM_AHO445_CONFIG_ACCESS_BROWSER_VERIFICATION_20261210.md`  
- `docs/06-implementation/evidence-aho445-config-access-20261210/`  

**Safety:** no IIS writes, no NTFS ACL changes, no Web.config edits, no source edits, no SQL, no deploy, no recycle, no role changes, no commits. Pre-existing working-tree changes preserved. No credentials or connection strings recorded.

---

## 0. Executive conclusion

| Item | Finding |
| --- | --- |
| Symptom | Four ITSM config ASPX return **HTTP 403** with the **IIS stock Forbidden HTML** (body length 1233), **before** ASP.NET page execution |
| Same-folder working siblings | `TicketList.aspx`, `CreateTicket.aspx`, `TicketDetail.aspx` return **200** with `X-AspNet-Version: 4.0.30319` |
| Missing file control | Nonexistent ASPX returns **404** (ASP.NET) |
| Application RBAC (`RequirePermission`) | **Ruled out** as the primary cause for these four URLs |
| Most probable cause class | **IIS request-path restriction matching the substring `config`** (Request Filtering *filteringRules* / equivalent deny rule, or equivalent URL Rewrite abort), inherited at **site/server** level — **not** present in RC application `Web.config` |
| Exact 403.**substatus** / Win32 | **Not available** from the browser alone; requires IIS W3C logs or Failed Request Tracing (missing in this diagnostic) |
| Owner Option A | Unchanged — do not assign ITSMAdmin |

---

## 1. Phase 1 — Source inspection (RC `4bc1456`)

### 1.1 Virtual paths and page directives

| Page | Virtual path | `@Page` inheritance | Master | Code-behind auth key |
| --- | --- | --- | --- | --- |
| CategoryConfig | `/ITSM/UI/CategoryConfig.aspx` | `AnmolDristi.ITSM.UI.CategoryConfig` : `BasePage` | `~/Dristi.Master` | `ITSM.CategoryConfig.Manage` (+ group panel `ITSM.ApprovalConfig.Manage`) |
| SlaConfig | `/ITSM/UI/SlaConfig.aspx` | `AnmolDristi.ITSM.UI.SlaConfig` : `BasePage` | `~/Dristi.Master` | `ITSM.SlaConfig.Manage` |
| SupportGroupConfig | `/ITSM/UI/SupportGroupConfig.aspx` | `AnmolDristi.ITSM.UI.SupportGroupConfig` : `BasePage` | `~/Dristi.Master` | `ITSM.ApprovalConfig.Manage` |
| ApprovalConfig | `/ITSM/UI/ApprovalConfig.aspx` | `AnmolDristi.ITSM.UI.ApprovalConfig` : `BasePage` | `~/Dristi.Master` | `ITSM.ApprovalConfig.Manage` |
| Working sibling | `/ITSM/UI/TicketList.aspx` | `AnmolDristi.ITSM.UI.TicketList` : `BasePage` | `~/Dristi.Master` | Queue/session gates (not Manage config keys) |

All four failing pages and the working siblings share:

- Directory: `AnmolDristi/ITSM/UI/`
- Namespace: `AnmolDristi.ITSM.UI`
- Handler type: standard Web Forms ASPX + `BasePage`
- No nested `Web.config` under `ITSM/` or `ITSM/UI/` in RC

### 1.2 Project / publish inclusion

RC `AnmolDristi.csproj` includes **Content** and **Compile** entries for all four config ASPX + code-behind.  
Working TicketList/CreateTicket/TicketDetail are likewise included.

`Web.Release.config` at RC only:

- Removes `compilation` debug attribute  
- Adjusts unrelated appSettings (`VmsPublicBaseUrl`, removes `ItsmPublicBaseUrl`)  
- **No** authorization, location, requestFiltering, or handler transforms  

Publish profile `ailqaqc.aminruptechnologies.co.in - Web Deploy.pubxml`:

- `SkipExtraFilesOnServer=True` (does not delete extra server files; does not by itself block new files)  
- Owner note: **root `Web.config` was explicitly unchecked during Visual Studio publishing** — therefore LIVE site authorization/requestFiltering must be treated as **whatever already exists on the host**, not assumed equal to RC `Web.config`

### 1.3 RC application Web.config (structure only — no secret values)

Boolean inspection of RC `AnmolDristi/Web.config` (values not reproduced):

| Feature | Present in RC app Web.config? |
| --- | --- |
| Forms authentication | Yes |
| `<authorization>` / `<deny users>` | **No** |
| `<location path=…>` restrictions | **No** |
| `hiddenSegments` | **No** |
| `fileExtensions` deny list | **No** (only `requestLimits`) |
| `filteringDenyUrlSequences` / `filteringRules` | **No** |
| WebDAV module config | **No** |
| Explicit `<handlers>` map for these pages | **No** |

`UploadedFiles/ITSM/web.config` exists and **deny-all** HTTP access to attachment storage only. It does **not** govern `/ITSM/UI/*.aspx`.

### 1.4 What application auth would look like (for contrast)

`BasePage.RequirePermission` sets HTTP 403 and redirects to `~/AccessDenied.aspx?perm=…`.  
`AccessDenied.aspx.cs` also sets `Response.StatusCode = 403` and writes an HTML body containing **“Required permission”**.

That path is **not** what the four config URLs return (see §2).

---

## 2. Phase 2 — HTTP evidence from LIVE (authorized browser session)

Server header on probes: `Microsoft-IIS/10.0`, `X-Powered-By: ASP.NET`.

### 2.1 Status matrix (authenticated AHO445)

| Path | HTTP status | `X-AspNet-Version` | Body class | Interpretation |
| --- | --- | --- | --- | --- |
| `/ITSM/UI/TicketList.aspx` | **200** | 4.0.30319 | App HTML | ASP.NET executed |
| `/ITSM/UI/CreateTicket.aspx` | **200** | 4.0.30319 | App HTML | ASP.NET executed |
| `/ITSM/UI/TicketDetail.aspx` | **200** | 4.0.30319 | App HTML | ASP.NET executed |
| `/ITSM/UI/CategoryConfig.aspx` | **403** | **absent** | IIS stock 403 HTML (len 1233) | Blocked **before** page execution |
| `/ITSM/UI/SlaConfig.aspx` | **403** | **absent** | IIS stock 403 | Same |
| `/ITSM/UI/SupportGroupConfig.aspx` | **403** | **absent** | IIS stock 403 | Same |
| `/ITSM/UI/ApprovalConfig.aspx` | **403** | **absent** | IIS stock 403 | Same |
| `/ITSM/UI/DoesNotExistXYZ.aspx` | **404** | 4.0.30319 | ASP.NET 404 | Missing file handled by ASP.NET |
| `/Claims_Config.aspx` (non-ITSM) | **403** | **absent** | IIS stock 403 | Same early block; name contains `config` |
| `/ITSM/UI/TicketList.aspx?probe=CategoryConfig` | **200** | 4.0.30319 | App HTML | Query-string `Config` does **not** trigger the block |
| `/ITSM/` and `/ITSM/UI/` (directories) | **403** | absent | IIS stock 403 | Expected when directory browsing is disabled |
| `/AccessDenied.aspx` | **403** | **4.0.30319** | IIS stock 403 HTML (no “Required permission” text) | ASP.NET **did** enter managed pipeline; see §2.3 |
| `/PermissionList.aspx`, `/UserRoleManager.aspx`, `/RolePermissionManager.aspx`, `/PolicyMatrixAdmin.aspx`, `/DebugPermissions.aspx`, `/home.aspx` | **200** | 4.0.30319 | App HTML | Unrelated admin pages work |

GET/HEAD/OPTIONS/POST to `CategoryConfig.aspx` all returned **403**.

### 2.2 Pattern that fits the four failures

Every early-block (no `X-AspNet-Version`) failure observed in this session had the substring **`config`** in the **URL path** (case-insensitive), including:

- `CategoryConfig.aspx`, `SlaConfig.aspx`, `SupportGroupConfig.aspx`, `ApprovalConfig.aspx`  
- `Claims_Config.aspx`  
- `/web.config` (also blocked; note `.config` extension deny is a separate, normal IIS hardening control)

Working pages in the **same** `ITSM/UI` folder do **not** contain `config` in the path.

This is stronger than “ITSM folder broken” and stronger than “RBAC Manage keys missing.”

### 2.3 AccessDenied is a different 403

| Signal | Config ASPX | AccessDenied.aspx |
| --- | --- | --- |
| `X-AspNet-Version` | Missing | Present |
| Contains path token `config` | Yes | No |
| Custom “Required permission” body | No | No (stock IIS body observed) |

AccessDenied is therefore **not** proof that config pages hit application RBAC. It shows that when ASP.NET itself emits status 403, IIS may still present the stock Forbidden document (likely `httpErrors` / custom error replacement). Config pages never get that far.

### 2.4 IIS diagnostics **not** available in this session

The following were **not** collected (no authorized host/log access from this workspace):

| Needed evidence | Status |
| --- | --- |
| W3C access log `sc-status` / `sc-substatus` / `sc-win32-status` for each URL | **Missing** |
| Failed Request Tracing XML for 403 | **Missing** (not confirmed enabled) |
| Application pool identity name | **Missing** |
| Effective `applicationHost.config` / site `web.config` requestFiltering | **Missing** |
| NTFS ACL listings for the four files vs TicketList.aspx | **Missing** |
| Handler mapping dump for `*.aspx` | **Missing** |

**Exact 403 substatus and Win32 status therefore cannot be asserted.** Do not treat any substatus guess as observed fact.

---

## 3. Phase 3 — Root cause table

| Page | HTTP status | Substatus | Win32 status | Root cause | Evidence |
| --- | --- | --- | --- | --- | --- |
| CategoryConfig.aspx | 403 | **Unknown (logs missing)** | **Unknown** | **IIS early path denial** — highly consistent with a site/server Request Filtering rule (or equivalent) matching URL substring `config`; **not** ASP.NET `RequirePermission` | No `X-AspNet-Version`; stock IIS body; same-folder TicketList 200; missing ASPX 404; Claims_Config also 403; query-string Config OK |
| SlaConfig.aspx | 403 | Unknown | Unknown | Same as above | Same signature |
| SupportGroupConfig.aspx | 403 | Unknown | Unknown | Same as above | Same signature |
| ApprovalConfig.aspx | 403 | Unknown | Unknown | Same as above | Same signature |

### Cause classes — ruled in / out

| Class | Verdict |
| --- | --- |
| ASP.NET application-level authorization (`RequirePermission` / missing SuperAdmin grants) | **Ruled out** for these URLs (would execute ASP.NET; AccessDenied path differs; SuperAdmin already holds Manage keys per prior LIVE RBAC audit) |
| Missing deployed ASPX | **Ruled out** (missing control → 404, not 403) |
| Entire `ITSM/UI` handler/NTFS failure | **Ruled out** (siblings 200) |
| RC app `Web.config` location/authorization | **Ruled out** as source of the rule (no such sections in RC; root Web.config often not republished) |
| Directory browsing deny on `/ITSM/UI/` | **Normal** for directory URL only; does not explain file ASPX 403 by itself |
| IIS Request Filtering / URL deny matching `config` (or Rewrite abort) | **Leading hypothesis** — fits path pattern; **needs host log/config confirmation** |
| NTFS deny on only the four files | **Possible but weaker** — would also need to explain `Claims_Config.aspx`; still needs ACL evidence |
| WebDAV verb restriction | **Unlikely** — GET blocked, not only PROPFIND/PUT |
| Handler mapping broken for subset of ASPX | **Unlikely** — same `*.aspx` mapping serves TicketList |

---

## 4. Phase 4 — Minimal remediation proposal (**NOT EXECUTED**)

### 4.1 Recommended approach (smallest targeted fix)

**On the LIVE IIS site for `ailqaqc.aminruptechnologies.co.in` only**, after confirming the rule in Failed Request Tracing / Configuration Editor:

1. Locate Request Filtering → **Filtering Rules** / **Deny URL Sequences** (or URL Rewrite abort rules) that match the substring `config` (or a pattern covering `*Config*.aspx`).  
2. **Narrow** the rule so it continues to block sensitive configuration *files* (especially `*.config` via **fileExtensions**, which should remain denied) but **does not** deny legitimate application pages whose names contain `Config`.  
3. Prefer **allow-list exceptions** for these exact URLs if a broad hardening rule must remain:
   - `/ITSM/UI/CategoryConfig.aspx`  
   - `/ITSM/UI/SlaConfig.aspx`  
   - `/ITSM/UI/SupportGroupConfig.aspx`  
   - `/ITSM/UI/ApprovalConfig.aspx`  
   - (Optional, unrelated product page) `/Claims_Config.aspx` if business still needs it  
4. Do **not** disable Request Filtering globally.  
5. Do **not** assign ITSMAdmin; do **not** change RolePermission; do **not** broaden anonymous access.  
6. Do **not** edit application `Web.config` unless host evidence shows the deny rule lives there (RC does not define it; owner said root Web.config was not published).

### 4.2 Explicit non-fixes

| Action | Why not |
| --- | --- |
| Re-grant SuperAdmin ITSM permissions | Already present; cannot fix pre-ASP.NET 403 |
| Assign ITSMAdmin to AHO445 | Violates Option A; irrelevant to IIS path deny |
| Rename all `*Config*.aspx` in source | Large blast radius; only if owner rejects IIS rule change |
| `handlers accessPolicy` open for site | Weakens security |
| Deploy full RC Web.config blindly | Out of scope; may overwrite LIVE secrets/settings |

### 4.3 Security impact

| Change | Impact |
| --- | --- |
| Removing a blunt `config` URL deny for ASPX names | Restores intended admin UI; **keep** `.config` file extension blocked so raw config files stay unreadable |
| Overly broad disable of Request Filtering | Increases exposure to path probing — **avoid** |
| Application RBAC after pages load | Still enforced by `RequirePermission` Manage keys on SuperAdmin |

### 4.4 Rollback

1. Re-enable the prior Request Filtering / Rewrite rule (export rule XML before change).  
2. Confirm the four URLs return 403 again and TicketList still 200.  
3. No database rollback required (no DB changes in this remediation).

### 4.5 Ops confirmation commands (for owner/ops — not run here)

Exact commands depend on host access. Conceptually:

- Inspect W3C log fields for one failing GET: `sc-status`, `sc-substatus`, `sc-win32-status`, `cs-uri-stem`.  
- FREB for status 403 on `*Config.aspx`.  
- IIS Configuration Editor → `system.webServer/security/requestFiltering`.  
- Compare NTFS ACLs: `CategoryConfig.aspx` vs `TicketList.aspx` (only if FREB points to ACL).

---

## 5. Phase 5 — Verification plan (after approved remediation)

1. Sign in as AHO445 (SuperAdmin).  
2. Direct-URL load each of the four config pages → expect **200** and application chrome (not IIS 403).  
3. Confirm `X-AspNet-Version` present and page content shows config UI.  
4. Confirm Manage gates still apply (optional: temporary permission removal on a **non-prod** copy only — not on LIVE without approval). On LIVE: verify controls visible for SuperAdmin without saving business data.  
5. Ticket Queue + Create Ticket still **200**.  
6. Spot-check `PermissionList` / `UserRoleManager` still **200**.  
7. Confirm `/web.config` remains **not** downloadable (still blocked by extension rule).  
8. No Role/UserRole/permission row changes; no config catalog saves unless owner supplies a disposable test record.

---

## 6. Missing evidence checklist (owner/ops)

To close substatus definitively, provide read-only extracts (redact secrets):

- [ ] One W3C log line per failing URL with substatus + win32  
- [ ] FREB trace for `CategoryConfig.aspx`  
- [ ] Screenshot/export of site Request Filtering rules  
- [ ] App pool identity (name only)  
- [ ] Optional: `icacls` for `CategoryConfig.aspx` vs `TicketList.aspx`

---

## 7. Stop point

Diagnostic complete. **Awaiting owner approval** before any IIS rule change, ACL change, publish, or recycle.
