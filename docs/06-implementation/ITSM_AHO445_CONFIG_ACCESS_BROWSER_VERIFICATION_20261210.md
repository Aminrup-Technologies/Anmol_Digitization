# ITSM LIVE — AHO445 Configuration Access Browser Verification

**Status:** COMPLETE (browser verification) · no LIVE data changed · no SQL · no role changes  
**Test date/time (local):** 2026-12-10 ≈ 17:11–17:15 IST  
**Application URL:** `https://ailqaqc.aminruptechnologies.co.in/`  
**Database (context only; no SQL this run):** `AnmolDristi` · CompanyId `1094`  
**Owner decision applied:** **Option A** — retain SuperAdmin; do **not** assign ITSMAdmin; no UserRole/permission changes  

---

## 0. Overall result

| Gate | Result |
| --- | --- |
| Login as AHO445 | **PASS** |
| Effective role model | **SuperAdmin** (per owner Option A / prior LIVE reconciliation; role label not shown on Home UI) |
| ITSM config menus present in sidebar DOM | **PASS** (links present) |
| ITSM configuration pages load | **FAIL** — HTTP **403 IIS Forbidden** on all four config ASPX |
| Config action verification (Add/Edit/Save visibility) | **NOT TESTED** — pages never rendered |
| Operational ITSM (Ticket Queue / Create Ticket) | **PASS** |
| Overall recommendation | **Do not proceed to IR/SR testing until config-page IIS 403 is resolved** |

**Verdict:** AHO445 authenticated successfully and can use operational ITSM pages. **All ITSM configuration pages are blocked by an IIS/server 403**, not by the application `AccessDenied.aspx` permission redirect. SuperAdmin’s twelve ITSM permission grants therefore cannot be exercised for configuration UI until the host/deploy authorization issue is fixed.

---

## 1. Phase 1 — Login

| Check | Result |
| --- | --- |
| Open application URL | PASS → login form |
| Authenticated user code | **AHO445** (Home: “Employee Code : AHO445”) |
| Display name | Kaushik Kumar Majhi |
| Password handling | Owner/session supplied credentials; agent did **not** capture, store, or log the password |
| SuperAdmin label on Home | Not displayed in UI; effective role recorded from owner decision + prior LIVE RBAC reconciliation |
| Evidence | `evidence-aho445-config-access-20261210/01-home-AHO445.png` (also reconfirmed on Home after Ticket Queue) |

---

## 2. Configuration page inventory (deployed menus)

Sidebar ITSM entries observed in DOM while authenticated (hrefs from page):

| Menu label | Path |
| --- | --- |
| Ticket Queue | `/ITSM/UI/TicketList.aspx` |
| Create Ticket | `/ITSM/UI/CreateTicket.aspx` |
| Approval Config | `/ITSM/UI/ApprovalConfig.aspx` |
| Category Config | `/ITSM/UI/CategoryConfig.aspx` |
| SLA Config | `/ITSM/UI/SlaConfig.aspx` |
| Support Group Config | `/ITSM/UI/SupportGroupConfig.aspx` |

No additional ITSM configuration ASPX routes were discovered beyond these four config pages (plus operational TicketList / CreateTicket / TicketDetail).

Business surfaces map to those pages as:

| Intended surface | Deployed page |
| --- | --- |
| Category / Subcategory / Assignment / Category-to-Group fallback | `CategoryConfig.aspx` |
| SLA / Business Hours / Calendar | `SlaConfig.aspx` |
| Support Group / Membership / Taxonomy mapping | `SupportGroupConfig.aspx` |
| Approval Configuration | `ApprovalConfig.aspx` |

---

## 3. Access results matrix

| Configuration Page | Loads | Data Visible | Actions Available | Result |
| --- | --- | --- | --- | --- |
| Category Management (`CategoryConfig.aspx`) | No — IIS **403** | No | No | **FAIL** |
| Subcategory Management (same page) | No — IIS **403** | No | No | **FAIL** |
| Assignment Configuration (agent mapping panel) | No — IIS **403** | No | No | **FAIL** |
| Category-to-Group Mapping (fallback panel) | No — IIS **403** | No | No | **FAIL** |
| SLA Configuration (`SlaConfig.aspx`) | No — IIS **403** | No | No | **FAIL** |
| Business Hours / Calendar (`SlaConfig.aspx`) | No — IIS **403** | No | No | **FAIL** |
| Support Group Management (`SupportGroupConfig.aspx`) | No — IIS **403** | No | No | **FAIL** |
| Support Group Membership (same page) | No — IIS **403** | No | No | **FAIL** |
| Category-to-Group Mapping (taxonomy on Support Group page) | No — IIS **403** | No | No | **FAIL** |
| Approval Configuration (`ApprovalConfig.aspx`) | No — IIS **403** | No | No | **FAIL** |

### Same-session HTTP status probe (authenticated fetch)

| Path | Status | Note |
| --- | --- | --- |
| `/ITSM/UI/TicketList.aspx` | **200** | Loads |
| `/ITSM/UI/CreateTicket.aspx` | **200** | Loads |
| `/ITSM/UI/TicketDetail.aspx` | **200** | Loads (app message for missing/unauthorized ticket) |
| `/ITSM/UI/CategoryConfig.aspx` | **403** | IIS generic “403 - Forbidden” HTML |
| `/ITSM/UI/SlaConfig.aspx` | **403** | Same |
| `/ITSM/UI/SupportGroupConfig.aspx` | **403** | Same |
| `/ITSM/UI/ApprovalConfig.aspx` | **403** | Same |
| `/ITSM/UI/DoesNotExist123.aspx` | **404** | Contrasts with config pages → config files are **not simply missing** |

Body snippet for config 403 is the standard IIS Server Error page (“You do not have permission to view this directory or page using the credentials that you supplied.”), **not** `AccessDenied.aspx?perm=…`.

---

## 4. Phase 3 — Configuration action verification

**NOT TESTED** for all config pages.

Reason: pages never rendered; exercising Add/Edit/Save would require a loaded form. Per safety rules, no save/delete/activate was attempted, and no owner test-configuration record was requested because the blocker is page load / IIS 403.

---

## 5. Phase 4 — Direct URL authorization (AHO445 session)

| URL | Authenticated load | Finding |
| --- | --- | --- |
| `…/ITSM/UI/CategoryConfig.aspx` | 403 | Server forbid before usable app UI |
| `…/ITSM/UI/SlaConfig.aspx` | 403 | Same |
| `…/ITSM/UI/SupportGroupConfig.aspx` | 403 | Same |
| `…/ITSM/UI/ApprovalConfig.aspx` | 403 | Same |

Menus expose the links, but direct URL access is denied at **IIS/server** layer. This is stronger than “menu hidden”; it is also **not** the application RBAC `RequirePermission` redirect path observed in source audits.

Unauthorized cross-user testing was **not** performed (per instructions).

---

## 6. Phase 5 — Regression checks

| Check | Result | Notes |
| --- | --- | --- |
| Home / identity dashboard | **PASS** | AHO445 profile card |
| ITSM Ticket Queue | **PASS** | Page title “ITSM Ticket Queue”; filters/tabs present; My Queue showed 0 tickets for filters |
| Create Ticket | **PASS** | Form fields visible; Cancel/Create controls present; no save performed |
| Ticket Detail | **PASS (page)** / expected deny for `id=1` | Message: “Ticket not found or you do not have access.” — no ticket mutation |
| Other modules visible | **PASS** | ADMIN Control, TA/Da, Anmol VMS, Web Logins present in sidebar |
| VMS My Visits probe | **FAIL / session side-effect** | Navigating `VMS_MyVisits.aspx` redirected to `VMS_SelfLogin.aspx` (“Invalid QR Code…”); subsequent Home returned to **Login.aspx** (session ended). Recorded as unexpected; no further login attempted |

No unexpected AccessDenied toasts on Ticket Queue / Create Ticket. Config pages produced IIS 403 instead.

---

## 7. Screenshots (sensitive info)

Folder: `docs/06-implementation/evidence-aho445-config-access-20261210/`

| File | Subject |
| --- | --- |
| `01-home-AHO445.png` | Authenticated Home / AHO445 identity |
| `02-ticket-queue-AHO445.png` | Ticket Queue loads |
| `05-category-config-403.png` | CategoryConfig IIS 403 (representative of all four config pages) |
| `08-ticket-queue-allopen-AHO445.png` | Ticket Queue after All Open interaction |
| `09-ticket-detail-id1-AHO445.png` | Ticket Detail safe deny for id=1 |

No passwords, cookies, or connection strings included. Profile photo was “NO IMAGE AVAILABLE”. Employee name appears on screenshots as shown by the application; treat as internal verification evidence.

**Note:** Some early screenshot filenames may have race duplicates of similar byte size; rely on page URL/title observations and the authenticated fetch matrix above as primary evidence. `05-category-config-403.png` was re-captured on the CategoryConfig 403 URL.

---

## 8. Defects / unexpected behavior

1. **DEFECT (blocker):** All four ITSM configuration ASPX return **IIS HTTP 403** for authenticated AHO445, while sibling ITSM pages return **200**. Missing ASPX returns **404**, so this is not a simple “file not published” miss. Likely IIS/NTFS/request-filtering/`<location>` authorization on those specific resources — **Ops/IIS investigation required**.  
2. **Menu vs page mismatch:** Config menu entries exist in the ITSM sidebar DOM, but destinations are forbidden.  
3. **VMS navigation ended the app session** when probing My Visits (redirect to visitor self-login). Out of config scope but noted.  
4. SuperAdmin role name is not shown on Home; identity verification used Employee Code **AHO445** only.

---

## 9. Recommendation

1. **Stop** IR/SR ticket testing until config pages load for AHO445.  
2. **Do not** assign ITSMAdmin (Option A remains).  
3. **Do not** re-run Admin RBAC package for this symptom — RBAC grants cannot help if IIS returns 403 before ASP.NET permission checks.  
4. Owner/Ops: on the LIVE web host for `ailqaqc.aminruptechnologies.co.in`, inspect why these files deny execute/read for the app-pool identity (or equivalent IIS auth rule):  
   - `ITSM/UI/CategoryConfig.aspx`  
   - `ITSM/UI/SlaConfig.aspx`  
   - `ITSM/UI/SupportGroupConfig.aspx`  
   - `ITSM/UI/ApprovalConfig.aspx`  
5. After IIS/deploy fix: re-run this browser checklist (login → four config pages → non-destructive control visibility → Ticket Queue regression).

---

## 10. Safety confirmation

- No SQL executed.  
- No role/permission/UserRole changes.  
- No configuration records saved/deleted/activated.  
- No tickets modified.  
- No commits/pushes.  
- Pre-existing working-tree changes preserved.  

**Stopped.** Awaiting owner approval before any further testing (including IR/SR).
