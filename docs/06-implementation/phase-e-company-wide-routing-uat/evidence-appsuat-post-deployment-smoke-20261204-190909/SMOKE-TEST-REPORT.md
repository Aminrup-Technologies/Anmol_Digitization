# ITSM Phase E — Appsuat Post-Deployment Smoke Test Report

| Field | Value |
|---|---|
| Evidence directory | `docs/06-implementation/phase-e-company-wide-routing-uat/evidence-appsuat-post-deployment-smoke-20261204-190909/` |
| Primary execution window | 2026-12-04 19:09:09 → 19:13:18 +05:30 |
| Continuation check | 2026-12-04 19:15:43 +05:30 — session still authenticated; Ticket Queue reconfirmed (no new screenshots for ST-01) |
| Application URL | `https://appsuat.anmolindustries.com` |
| Final authenticated landing URL | `https://appsuat.anmolindustries.com/home.aspx` |
| Test account (identifier / role only) | **AHO445** — Kaushik Kumar Majhi; ITSM Admin menus observed (Ticket Queue, Category Config, Switch User) |
| Scope | Read-only deployment smoke — **not** full Phase E UAT |
| Overall verdict | **PASS** |

## Deployment baseline (recorded; not re-deployed)

| Item | Value |
|---|---|
| Expected source commit | `c61f1e867331678d4f12b7831d06cd7bfa526064` (local `HEAD` matches) |
| Approved deployed DLL SHA-256 | `343BDBC44D2FD512E3BFD8A5BC1DCDBCF63BF35A8D90BB1A7C4E5DD6AF7F297F` (**owner-verified**; agent did not re-hash Appsuat bin) |
| Appsuat | Server `MUMANMOAPP01`; IIS site/pool `qaqcuat`; path `D:\anmolapps\qaqcuat` |

## Consolidated result matrix (ST-01 → ST-09)

| Test ID | Title | Result | Timestamp (+05:30) |
|---|---|---|---|
| ST-01 | Application availability | **PASS** | 19:09–19:10 *(prior; not repeated)* |
| ST-02 | Login page rendering | **PASS** | 19:10 |
| ST-03 | Authentication | **PASS** | 19:11 |
| ST-04 | Session and navigation | **PASS** | 19:11–19:13; reconfirmed 19:15 |
| ST-05 | Ticket Queue | **PASS** | 19:11; reconfirmed 19:15 |
| ST-06 | Ticket Detail | **PASS** | 19:12 |
| ST-07 | IR/SR visibility | **PASS** | 19:12 |
| ST-08 | Browser / runtime errors | **PASS** | 19:10–19:13 |
| ST-09 | Authorization boundaries | **PASS** | 19:11–19:13 |

---

## ST-01 — Application availability — PASS *(existing; not repeated)*

| Field | Value |
|---|---|
| Expected | Application responds without HTTP 500 |
| Actual | HTTP **200**; no redirect; title `Anmol Industries \| Apps`; content length 17207 |
| Evidence | `screenshots/ST-01-apps-portal.png` |
| Defect / observation | None. Not re-executed in continuation. |

---

## ST-02 — Login page rendering — PASS

| Field | Value |
|---|---|
| Test ID | ST-02 |
| Timestamp | 2026-12-04 19:10 +05:30 |
| Result | **PASS** |
| Expected | Login page renders; CSS/JS/images load; no critical console/network failures |
| Actual | `https://appsuat.anmolindustries.com/login.aspx` title `Apps - Anmol Industries`; Login ID / Password / Login / Forgot Password present; logos rendered; DOM broken-image check empty |
| Evidence | `screenshots/ST-02-login-page.png`; `console-network-notes.md` |
| Defect / observation | None. Password field may show autofill/masking in screenshot; credentials not recorded. |

---

## ST-03 — Authentication — PASS

| Field | Value |
|---|---|
| Test ID | ST-03 |
| Timestamp | 2026-12-04 19:11 +05:30 |
| Result | **PASS** |
| Expected | Authorized UAT account authenticates to expected landing page |
| Actual | AHO445 signed in (credentials entered by owner/tester; not recorded). Redirect to `home.aspx`. Employee Code AHO445; toast “Regular Success / Welcome Back!!” |
| Evidence | `screenshots/ST-03-home-AHO445.png` |
| Defect / observation | None. Invalid-password / lockout **NOT TESTED** (out of scope). |

---

## ST-04 — Session and navigation — PASS

| Field | Value |
|---|---|
| Test ID | ST-04 |
| Timestamp | 2026-12-04 19:11–19:13 +05:30 (reconfirmed 19:15) |
| Result | **PASS** |
| Expected | Session persists; ITSM reachable; no unexpected redirects / access-denied |
| Actual | Path Home → TicketList → TicketDetail → CategoryConfig retained AHO445 session. ITSM menu: Ticket Queue, Create Ticket, Approval/Category/SLA/Support Group Config, Switch User. Continuation at 19:15: TicketList still authenticated (no login redirect). |
| Evidence | `screenshots/ST-04-category-config.png`; ST-05/ST-06 screenshots |
| Defect / observation | None. |

---

## ST-05 — Ticket Queue — PASS

| Field | Value |
|---|---|
| Test ID | ST-05 |
| Timestamp | 2026-12-04 19:11 +05:30 (reconfirmed 19:15) |
| Result | **PASS** |
| Expected | Ticket Queue loads; GridView shows existing tickets; filters render; no modifications |
| Actual | `ITSM/UI/TicketList.aspx` title `ITSM \| Ticket Queue`. Grid showed **CR26110005**. Filters: Status, Priority, Branch, Search. Tabs: My Queue, Unassigned, All Open, My Tickets, Pending Approvals. No records modified. |
| Evidence | `screenshots/ST-05-ticket-queue.png` |
| Defect / observation | None. Dedicated pager control not separately exercised; filter/tab controls rendered. |

---

## ST-06 — Ticket Detail — PASS

| Field | Value |
|---|---|
| Test ID | ST-06 |
| Timestamp | 2026-12-04 19:12 +05:30 |
| Result | **PASS** |
| Expected | Existing ticket detail renders without exception; no workflow submit |
| Actual | Opened Id **44** → **#CR26110005**. Status Resolved; requester Saibesh Nath; assignee Kaushik Kumar Majhi; category Network > VPN; description “VPN issue”. Action controls visible but **not** invoked. |
| Evidence | `screenshots/ST-06-ticket-detail-CR26110005.png` |
| Defect / observation | None. |

---

## ST-07 — IR/SR visibility — PASS

| Field | Value |
|---|---|
| Test ID | ST-07 |
| Timestamp | 2026-12-04 19:12 +05:30 |
| Result | **PASS** |
| Expected | One existing IR and one existing SR display correct request type and details |
| Actual | **IR26120014** (Id 100) — IR - Incident Request, New, Password Reset. **SR26120010** (Id 99) — SR - Service Request, Closed, Server Provisioning. No create/update. |
| Evidence | `screenshots/ST-07-IR26120014-detail.png`, `screenshots/ST-07-SR26120010-detail.png` |
| Defect / observation | None. |

---

## ST-08 — Browser and runtime errors — PASS

| Field | Value |
|---|---|
| Test ID | ST-08 |
| Timestamp | 2026-12-04 19:10–19:13 +05:30 |
| Result | **PASS** |
| Expected | No HTTP 500/ASP.NET errors; no assembly-binding / startup failures on exercised pages |
| Actual | No ASP.NET error page; no `System.Net.Http` / assembly-load / `ItsmDbContext` model-mismatch text. Ticket Detail resource sample: 47 resources; no suspicious zero-transfer JS/CSS/image failures in filtered set. |
| Evidence | `console-network-notes.md`; page screenshots ST-02–ST-07 |
| Defect / observation | Full DevTools HAR/console dump not exported — assessment via page text + Performance resource entries + screenshots. |

---

## ST-09 — Authorization boundaries — PASS

| Field | Value |
|---|---|
| Test ID | ST-09 |
| Timestamp | 2026-12-04 19:11–19:13 +05:30 |
| Result | **PASS** |
| Expected | Authorized account reaches permitted pages; unexpected denials reported; no unauthorized probes |
| Actual | AHO445 accessed ITSM admin surfaces (Ticket Queue, Category Config, Switch User menu) without unexpected access-denied. Unauthorized-access attempts **not** performed (per rules). |
| Evidence | ST-03–ST-05 screenshots; ST-04 Category Config |
| Defect / observation | Negative authorization testing = **NOT TESTED** (explicitly out of smoke scope). |

---

## Successful pages and navigation paths

1. `/` — Apps portal  
2. `/login.aspx`  
3. `/home.aspx` (post-auth landing)  
4. `/ITSM/UI/TicketList.aspx`  
5. `/ITSM/UI/TicketDetail.aspx?id=44` (CR26110005)  
6. `/ITSM/UI/TicketDetail.aspx?id=100` (IR26120014)  
7. `/ITSM/UI/TicketDetail.aspx?id=99` (SR26120010)  
8. `/ITSM/UI/CategoryConfig.aspx`  

Navigation: Login → Home → Ticket Queue → Ticket Detail → Category Config (session retained).

## Tickets viewed (read-only)

| Reference | Id | Type |
|---|---|---|
| CR26110005 | 44 | Change Request (detail smoke) |
| IR26120014 | 100 | Incident Request |
| SR26120010 | 99 | Service Request |

## Browser console / network errors

No critical console errors or failed resource requests observed on exercised pages. See `console-network-notes.md`. Limitation: no full HAR export.

## Blocked / not tested

| Item | Status | Reason |
|---|---|---|
| Invalid password / lockout | NOT TESTED | Explicitly out of scope |
| Ticket create / assign / approve / comment | NOT TESTED | Writes forbidden |
| Unauthorized-access probes | NOT TESTED | Forbidden by ST-09 rules |
| Live Appsuat DLL re-hash from agent | NOT TESTED | Owner already verified |
| Full Phase E IR/SR UAT | NOT TESTED | Separate owner/tester coordination |

## Non-modification confirmation

No application, database, ticket, configuration, or IIS changes were made during this smoke test (including the continuation check). No SQL writes, EF migrations, Web.config edits, pool recycle, or deployment.

## Screenshots index

| File | Captures |
|---|---|
| `screenshots/ST-01-apps-portal.png` | ST-01 *(preserved; not overwritten)* |
| `screenshots/ST-02-login-page.png` | Login page |
| `screenshots/ST-03-home-AHO445.png` | Authenticated home |
| `screenshots/ST-04-category-config.png` | Category Config / session |
| `screenshots/ST-05-ticket-queue.png` | Ticket Queue |
| `screenshots/ST-06-ticket-detail-CR26110005.png` | CR detail |
| `screenshots/ST-07-IR26120014-detail.png` | IR detail |
| `screenshots/ST-07-SR26120010-detail.png` | SR detail |

## Handover

Smoke test **complete** (ST-01–ST-09). Stopped here.

Do **not** begin formal Phase E UAT or create test tickets from this run. Owner to review and separately coordinate IR/SR UAT with the tester.
