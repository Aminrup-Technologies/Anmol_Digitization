# ITSM Batch A — AUTH-06 Results

**Execution date:** 2026-12-09 (~10:17–10:18 IST)  
**Environment:** AppSuat UAT `https://appsuat.anmolindustries.com`  
**CompanyId context:** **1094** (acting employee)  
**Branch / HEAD:** `cursor/itsm-phase1b-controlled-uat-consolidated` / `de8de545571e9fee990ce987ce51723b2514adfc`  
**Not started this task:** AUTH-04, SEC-01.

---

## 1. Exact acceptance criterion

| Source | Value |
|---|---|
| Test ID | **AUTH-06** |
| Requirement | AUTH |
| Scenario | **Browser Back after logout** |
| Expected result (verbatim) | **No authenticated content** |
| Register status (historical) | NOT TESTED |

**Batch A sheet Pass:** No authenticated ITSM content after Back.  
**Fail:** Ticket lists, banners, or actions still usable.

---

## 2. Preconditions and identity verification

| Check | Result |
|---|---|
| Acting identity | **AHO445** — Kaushik Kumar Majhi (host; no Switch User impersonation) |
| Active / CompanyId | Active / **1094** (read-only `MST_UserMaster`) |
| Impersonation cleared | Yes — Home/Ticket Queue showed host user only (no Return to My Account banner) |
| Authenticated fixture page | ITSM Ticket Queue `ITSM/UI/TicketList.aspx` (documented example) |
| Ticket create/modify required? | **No** |
| Role/permission changes required? | **No** |

---

## 3. Steps performed

1. Confirmed session as AHO445 (no impersonation).  
2. Opened authenticated ITSM Ticket Queue; noted URL `…/ITSM/UI/TicketList.aspx`.  
3. Captured pre-logout screenshot (queue grid visible).  
4. Application Logout → confirmed Yes → landed on `login.aspx`.  
5. Browser **Back** (Alt+Left) toward prior ITSM URL — **twice**.  
6. Captured resulting page screenshots.  
7. No ticket actions; no AUTH-04 invalid login attempted.

---

## 4. Expected versus actual

| | |
|---|---|
| **Expected** | No authenticated content |
| **Actual after logout** | `login.aspx` — LOGIN ID / Password only |
| **Actual after Browser Back (×2)** | Remained on `login.aspx`; **no** Ticket Queue, ticket numbers, Switch User, or authenticated chrome |
| **Status** | **PASS** |

---

## 5. Evidence paths

| File | Content |
|---|---|
| `12-AUTH-06-pre-logout-TicketQueue-AHO445.png` | Authenticated Ticket Queue before logout |
| `13-AUTH-06-post-logout-login-page.png` | Login page immediately after logout |
| `14-AUTH-06-after-browser-back-login.png` | Still login page after Browser Back |
| This report | Full result |

Folder: `docs/06-implementation/evidence-batch-a/`

---

## 6. Unauthorized / unrelated state change

| Check | Result |
|---|---|
| Tickets created/modified | **No** |
| Roles / permissions / groups / config | **No** |
| Direct SQL writes | **No** |
| Register / source edits | **No** |
| Session after test | **Logged out** (expected for AUTH-06; operator must re-login for later work) |

---

## 7. Git status

| | Before | After |
|---|---|---|
| Branch | `cursor/itsm-phase1b-controlled-uat-consolidated` | same |
| HEAD | `de8de545571e9fee990ce987ce51723b2514adfc` | same |
| Working tree | Pre-existing M/?? preserved | + AUTH-06 results + screenshots (untracked) |

**No commit. No push.**

---

*End of AUTH-06 results. AUTH-04 not started.*
