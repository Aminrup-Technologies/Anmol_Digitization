# ITSM LIVE — AHO445 Configuration Access Verification Audit

**Status:** read-only audit · awaiting owner approval · no remediation executed  
**Audit date (local):** 2026-12-10  
**Target application:** `https://ailqaqc.aminruptechnologies.co.in/`  
**LIVE database (verified via read-only reader):** `AnmolDristi`  
**CompanyID:** `1094`  
**Safety:** no SQL writes, no schema changes, no source edits, no deployment, no commits, no permission grants, no role assignments.

---

## 0. Executive verdict

| Gate | Result |
| --- | --- |
| RC source config authorization keys exist and are permission-based | **PASS** |
| LIVE ITSMAdmin (`RoleId = 18`) exists with exactly twelve non-obsolete ITSM grants | **PASS** |
| Expected mapping `AHO445 → UserRoleId 984 → RoleId 18 (ITSMAdmin)` | **FAIL — assignment missing** |
| AHO445 effective config access today | **YES via SuperAdmin (`UserRoleId = 15`, `RoleId = 1`)**, which also holds the same twelve ITSM keys |
| Source Manage keys vs ITSMAdmin grants for configuration pages | **PASS** (matrix below) |
| Remediation executed | **No** — proposal only |

**Bottom line:** Application-side authorization for ITSM configuration pages already matches the twelve LIVE ITSMAdmin permission keys. The gap is that AHO445 is **not** assigned `ITSMAdmin`; the expected `UserRoleId = 984` row does not exist. AHO445 currently reaches those pages only because `SuperAdmin` mirrors the same twelve grants.

---

## 1. Source baseline

| Item | Value |
| --- | --- |
| Expected branch | `release/itsm-primary-controlled-integration` |
| Expected / inspected commit | `4bc1456dfed32d486522131d8d0c517b2ebcdf4b` |
| Commit subject | `feat(itsm): implement R9 automatic ticket closure` |
| Inspection method | Read-only `git show` / `git grep` against that commit (workspace remained on `Aug26_AILWorks_AmimnrupSupport`; no checkout) |

---

## 2. Phase 1 — Source authorization audit

### 2.1 Configuration page inventory (RC)

ITSM administrative configuration is concentrated in **four ASPX pages** under `AnmolDristi/ITSM/UI/`. Several intended “pages” in the business list are **panels on the same ASPX**, not separate routes.

| # | Intended configuration surface | ASPX path | Code-behind |
| ---: | --- | --- | --- |
| 1 | Category Management (Parent Categories + Categories) | `~/ITSM/UI/CategoryConfig.aspx` | `CategoryConfig.aspx.cs` |
| 2 | Subcategory Management | same (`Sub-Categories` panel) | same |
| 3 | SLA Configuration (policies) | `~/ITSM/UI/SlaConfig.aspx` | `SlaConfig.aspx.cs` |
| 4 | Business Hours / Calendar Configuration | same (`Service calendars`, `Working hours`, `Holidays`) | same |
| 5 | Support Group Management | `~/ITSM/UI/SupportGroupConfig.aspx` | `SupportGroupConfig.aspx.cs` |
| 6 | Support Group Membership | same (`Members` panel) | same |
| 7 | Category-to-Group Mapping | `SupportGroupConfig.aspx` Taxonomy Mappings **and** `CategoryConfig.aspx` Support Group Fallback Mapping panel | both |
| 8 | Assignment Configuration (agent → taxonomy) | `CategoryConfig.aspx` support-agent mapping panel | `CategoryConfig.aspx.cs` |
| 9 | Approval Configuration | `~/ITSM/UI/ApprovalConfig.aspx` | `ApprovalConfig.aspx.cs` |
| 10 | Other ITSM admin config pages discovered | **None.** Only the four ASPX above. Operational pages `TicketList.aspx` / `CreateTicket.aspx` / `TicketDetail.aspx` are not configuration screens. | — |

Sidebar entries (`Dristi.Master`):

- `ITSM_ApprovalConfig` → Approval Config  
- `ITSM_CategoryConfig` → Category Config  
- `ITSM_SlaConfig` → SLA Config  
- `ITSM_SupportGroupConfig` → Support Group Config  

There is **no** `UI.ITSM_SupportGroupConfig.View` control-key in source or LIVE catalog.

### 2.2 Authorization helper model

| Component | Behavior at RC `4bc1456` |
| --- | --- |
| `BasePage.RequirePermission` / `HasPermission` | Permission-key check against session-cached set loaded from `UserRole → RolePermission → Permission` where `Permission.IsObsolete = 0`. Missing key → HTTP 403 + redirect `~/AccessDenied.aspx?perm=…`. |
| `PermissionHelper.ApplyUiPermissions` | For each control ID, if `UI.{ControlId}.View` exists in `dbo.Permission`, sets `Visible` from the same permission set. |
| `PermissionHelper.CurrentUserHasPermission` | Same permission-set lookup for Master pages that do not inherit `BasePage`. |
| Role-based page gates for config ASPX | **Not used.** Config pages do not check `ITSMAdmin` / `ITSM_Agent` role keys for page entry. |
| `ItsmTicketAccess.CanApproveTicket` | **Not used for configuration pages.** Approves only when actor ≠ requester and a **Pending** `TicketApprovals` row names the actor. `ApprovalAuthorityRules.RoleGrantsApproval` always returns `false` (WHO-1: role membership alone does not approve). |

### 2.3 Per-page source permission checks

#### CategoryConfig (`CategoryConfig.aspx.cs`)

| Aspect | Detail |
| --- | --- |
| Page gate | `DemandManagePermission()` → `RequirePermission("ITSM.CategoryConfig.Manage")` |
| Action gate (catalog add/save, agent mapping) | Same `ITSM.CategoryConfig.Manage` on every mutating handler |
| Group fallback panel visibility | `HasPermission("ITSM.ApprovalConfig.Manage")` |
| Group fallback mutations | `DemandManagePermission()` **and** `DemandGroupPermission()` (`ITSM.ApprovalConfig.Manage`) |
| Nav visibility | `UI.ITSM_CategoryConfig.View` via `ApplyUiPermissions` (Master does **not** override) |
| Page vs action consistency | **Consistent** for catalog/agent mapping (Manage everywhere). Group fallback correctly requires the second Manage key. |
| Nav vs page consistency | **Split by design:** nav uses `UI.*.View`; page uses `*.Manage`. ITSMAdmin is granted both. A View-only user would see the menu and get 403 on open. |
| CompanyID isolation | **Catalog rows are global** (service comments: no `CompanyId` on parent/category/sub-category tables). **Agent mapping and group fallback are company-scoped** via `SupportMappingAdminService.GetForCompany` / support-group services and `ItsmTenantContext.ResolveCompanyId(CurrentEmployeeCode)`. Session `BRANCH` is a login gate only (Phase E). |

#### SlaConfig (`SlaConfig.aspx.cs`)

| Aspect | Detail |
| --- | --- |
| Page + action gate | `ITSM.SlaConfig.Manage` on load and every mutate |
| Nav visibility | Master **overrides** `ApplyUiPermissions`: menu visible only if `ITSM.SlaConfig.Manage` (no read-only View mode) |
| CompanyID isolation | **Enforced.** `TryResolveCompany` uses `ItsmTenantContext.ResolveCompanyId`; non-positive CompanyId blocks admin with an on-page message. |

#### SupportGroupConfig (`SupportGroupConfig.aspx.cs`)

| Aspect | Detail |
| --- | --- |
| Page + action gate | `ITSM.ApprovalConfig.Manage` (intentional reuse; no dedicated SupportGroup Manage key in catalog) |
| Nav visibility | Master gates on `ITSM.ApprovalConfig.Manage` (no `UI.ITSM_SupportGroupConfig.View`) |
| Page vs action / nav consistency | **Consistent** (same Manage key) |
| CompanyID isolation | **Enforced** via `ItsmTenantContext.ResolveCompanyId`. Groups, members, and taxonomy mappings are company-wide (Phase E); `BRANCH` is login-only. |

#### ApprovalConfig (`ApprovalConfig.aspx.cs`)

| Aspect | Detail |
| --- | --- |
| Page + action gate | `ITSM.ApprovalConfig.Manage` on load and mutate handlers |
| Nav visibility | `UI.ITSM_ApprovalConfig.View` via `ApplyUiPermissions` |
| CompanyID isolation | **Not tenant-filtered in BLL.** Request-type flags and IT Head assignment are application-global configuration under the Manage permission (no `CompanyId` predicate observed in `ApprovalConfigurationService`). |

### 2.4 `CanApproveTicket` (relevant boundary)

```text
CanApproveTicket(context, ticketId, actorCode, requesterCode):
  deny if actor blank
  deny if actor == requester (ApprovalAuthorityRules.IsOwnRequest)
  allow only if TicketApprovals has Pending row for (ticketId, actorCode)
```

ITSMAdmin / Manage permissions do **not** grant ticket approval. This audit does **not** propose any change to that path.

### 2.5 Master force-visibility note (non-config)

`Dristi.Master.cs` forces `ITSM_Module`, `ITSM_TicketList`, and `ITSM_CreateTicket` visible for every authenticated employee after `ApplyUiPermissions`. That affects operational menus, not the Manage-gated configuration entries (Approval/Category remain View-gated; SLA/Support Group remain Manage-gated).

---

## 3. Phase 2 — LIVE RBAC verification (read-only)

Connection: approved `user-AnmolDristi-LIVE-Reader` · database name confirmed `AnmolDristi`.  
Credentials and connection strings are **not** reproduced here.

### 3.1 Expected vs observed — AHO445

| Check | Expected | LIVE observed | Result |
| --- | --- | --- | --- |
| UserCode → UserId | AHO445 → 48 | `Id=48`, `EmployeeCode=AHO445`, `EmployeeName=Kaushik Kumar Majhi`, `EmployeeStatus=Active` | **PASS** |
| CompanyId | 1094 | `CompanyId=1094` | **PASS** |
| UserRoleId | 984 | **No row with `UserRoleId = 984`**. Max `UserRoleId` = **983** (ClaimsSubmitter for unrelated users 980–983). `IDENT_CURRENT('dbo.UserRole')` = **1000**. | **FAIL** |
| Role assignment | RoleId 18 / ITSMAdmin | AHO445 has **one** role: `UserRoleId=15`, `RoleId=1`, `RoleKey=SuperAdmin` (AssignedAtUTC `2026-06-15`). `HasITSMAdmin=0`. | **FAIL** |
| RoleId 18 is ITSMAdmin | yes | `RoleId=18`, `RoleKey=ITSMAdmin`, `RoleName=ITSM Admin`, `IsSystem=1` | **PASS** |
| Assignees of RoleId 18 | AHO445 at minimum | **`AssigneeCount = 0`** | **FAIL** |

### 3.2 Twelve ITSM permission keys (exact LIVE names)

All twelve exist, `IsObsolete = 0`:

| PermissionId | PermissionKey | Type | PagePath / ControlId |
| ---: | --- | --- | --- |
| 41 | `ITSM.Approval.View` | Business | `~/ITSM/UI/TicketList.aspx` |
| 42 | `ITSM.ApprovalConfig.Manage` | ITSM | `ITSM/UI/ApprovalConfig.aspx` |
| 43 | `ITSM.CategoryConfig.Manage` | ITSM | `ITSM/UI/CategoryConfig.aspx` |
| 44 | `ITSM.Queue.View` | Business | `~/ITSM/UI/TicketList.aspx` |
| 45 | `ITSM.SlaConfig.Manage` | ITSM | `ITSM/UI/SlaConfig.aspx` |
| 46 | `ITSM.Ticket.View` | ITSM | `~/ITSM/UI/TicketDetail.aspx` |
| 47 | `UI.ITSM_ApprovalConfig.View` | UI | ControlId `ITSM_ApprovalConfig` |
| 48 | `UI.ITSM_CategoryConfig.View` | UI | ControlId `ITSM_CategoryConfig` |
| 49 | `UI.ITSM_CreateTicket.View` | UI | ControlId `ITSM_CreateTicket` |
| 50 | `UI.ITSM_Module.View` | UI | ControlId `ITSM_Module` |
| 51 | `UI.ITSM_SlaConfig.View` | UI | ControlId `ITSM_SlaConfig` |
| 52 | `UI.ITSM_TicketList.View` | UI | ControlId `ITSM_TicketList` |

### 3.3 Grants on RoleId 18 (ITSMAdmin)

`GrantCount = 12`. Keys match the twelve above one-for-one. **No extra RolePermission rows** on RoleId 18 beyond those twelve.

### 3.4 Unintended role / grant observations

| Observation | Evidence | Classification |
| --- | --- | --- |
| `ITSMAdmin` has zero user assignees | `COUNT(*) FROM UserRole WHERE RoleId=18` → 0 | Gap vs expected AHO445 assignment |
| `SuperAdmin` also holds the same twelve ITSM keys | RolePermission rows for RoleId 1 mirror all twelve ITSM/UI.ITSM keys | Parallel grant path; **not** introduced by assigning ITSMAdmin to AHO445 (assignment still missing). Package grant scripts reviewed under `Database/Deployments/**/09_RBAC_GrantRolePermissions*.sql` target `ITSMAdmin` / `ITSM_Agent` by RoleKey — SuperAdmin mirroring is a separate LIVE fact. |
| `ITSM_Agent` / `ITSM_Manager` roles | `RoleKey LIKE 'ITSM%'` returns **only** `ITSMAdmin` | Those roles are **absent** on LIVE (out of config-access scope; noted so they are not assumed present) |
| AHO445 not assigned `ITSM_Agent` or `ITSM_Manager` | Only SuperAdmin | Satisfies “do not assign Agent/Manager to AHO445” |
| Nearby employee UserRole rows (980–983) | ClaimsSubmitter for AHS1949–AHS1953 | Unrelated; no ITSMAdmin pollution observed in that band |
| Company 1094 active non-SuperAdmin sample | Recent rows remain Claims*/VMS/Quality roles | No evidence in this sample that ITSMAdmin was mass-assigned |

### 3.5 Effective permission path for AHO445 **today**

`BasePage` / `PermissionHelper` resolve permissions by **UserId → all roles → RolePermission**. Because AHO445 holds SuperAdmin, and SuperAdmin holds the twelve ITSM keys, AHO445 **already satisfies** every Manage/View key the config pages and menus require — **without** ITSMAdmin membership.

That is **effective access**, not the **intended ITSMAdmin role model**.

---

## 4. Phase 3 — Authorization matrix

| Configuration Page | Source Permission Key | LIVE Grant Exists (on ITSMAdmin) | AHO445 Access Expected | Finding |
| --- | --- | --- | --- | --- |
| Category Management | Page/actions: `ITSM.CategoryConfig.Manage`; Nav: `UI.ITSM_CategoryConfig.View` | Yes (both) | Yes if ITSMAdmin **or** SuperAdmin path | **PASS** source↔ITSMAdmin grants; **assignment gap** (see §5) |
| Subcategory Management | `ITSM.CategoryConfig.Manage` (+ nav View as above) | Yes | Yes (same) | **PASS** source↔ITSMAdmin grants; **assignment gap** |
| SLA Configuration | `ITSM.SlaConfig.Manage` (page + Master nav) | Yes (`UI.ITSM_SlaConfig.View` also granted but Master nav uses Manage) | Yes (same) | **PASS** |
| Business Hours / Calendar | `ITSM.SlaConfig.Manage` | Yes | Yes (same) | **PASS** |
| Support Group Management | `ITSM.ApprovalConfig.Manage` (page + Master nav) | Yes | Yes (same) | **PASS** (intentional key reuse) |
| Support Group Membership | `ITSM.ApprovalConfig.Manage` | Yes | Yes (same) | **PASS** |
| Category-to-Group Mapping | `ITSM.ApprovalConfig.Manage` (SupportGroupConfig + CategoryConfig group fallback); Category page also requires `ITSM.CategoryConfig.Manage` | Yes (both) | Yes (same) | **PASS** |
| Assignment Configuration (agent mapping) | `ITSM.CategoryConfig.Manage` | Yes | Yes (same) | **PASS** |
| Approval Configuration | Page/actions: `ITSM.ApprovalConfig.Manage`; Nav: `UI.ITSM_ApprovalConfig.View` | Yes (both) | Yes (same) | **PASS** |
| Other dedicated config ASPX | — | — | — | **PASS** — none discovered |

Supporting operational keys on ITSMAdmin (not config pages, listed for completeness of the twelve):  
`UI.ITSM_Module.View`, `UI.ITSM_TicketList.View`, `UI.ITSM_CreateTicket.View`, `ITSM.Ticket.View`, `ITSM.Queue.View`, `ITSM.Approval.View` — all present on RoleId 18.

### Finding legend applied

| Code | Used when |
| --- | --- |
| **PASS** | Source key and ITSMAdmin LIVE grant align for that surface |
| **MISSING GRANT** | Source requires a key RoleId 18 lacks — **not observed** for config Manage keys |
| **SOURCE MISMATCH** | Incorrect/inconsistent key — Support Group reuse of `ITSM.ApprovalConfig.Manage` is **documented intentional**, not scored as mismatch |
| **MISSING AUTHORIZATION** | Config page lacks a check — **not observed** on the four admin ASPX |
| **BLOCKED** | Evidence unavailable — **not used** (LIVE reader answered) |

---

## 5. Discrepancies (owner attention)

1. **Expected ITSMAdmin assignment missing (primary).**  
   Expected: `UserRoleId = 984`, `UserId = 48`, `RoleId = 18`.  
   Observed: no `984`; AHO445 has only SuperAdmin `UserRoleId = 15`; **zero** ITSMAdmin assignees.

2. **Effective access already present via SuperAdmin.**  
   Config Manage/View checks will succeed for AHO445 today. Aligning to the ITSMAdmin model still requires an explicit `UserRole` insert (or owner decision to rely on SuperAdmin only).

3. **Nav View vs page Manage split (Approval / Category).**  
   By design; ITSMAdmin holds both. Not a LIVE grant gap. Risk only for hypothetical View-without-Manage personas.

4. **Support Group has no dedicated permission key.**  
   Reuses `ITSM.ApprovalConfig.Manage`. Consistent in page, actions, and Master nav. Changing this would be a catalog+source expansion, not required for AHO445 access.

5. **Category catalog is global; ApprovalConfig is not company-scoped.**  
   Documented source behavior. SLA / support groups / agent mappings are company-scoped via `ItsmTenantContext` for CompanyId 1094.

6. **`ITSM_Agent` / `ITSM_Manager` roles absent on LIVE.**  
   Outside config-page access for AHO445; recorded so approval authority assumptions are not inferred from missing roles. `CanApproveTicket` remains row-based.

---

## 6. Phase 4 — Minimal remediation proposal (NOT EXECUTED)

### 6.1 Goals preserved

- Keep the ITSMAdmin role and its twelve grants as the admin model.  
- Do **not** assign `ITSM_Agent` or `ITSM_Manager` to AHO445.  
- Do **not** change `CanApproveTicket` / approval authority.  
- Do **not** grant ITSM Manage keys to all employees.  
- Do **not** modify unrelated modules.  
- Do **not** run SQL until owner approval.

### 6.2 Smallest correction

**Assign `ITSMAdmin` (`RoleId = 18`) to `UserId = 48` (AHO445).**  
No source change is required for config authorization alignment — RC keys already match LIVE ITSMAdmin grants.

Optional owner decisions (larger than minimum; not required for menu/page Manage checks):

- Whether AHO445 should **retain** SuperAdmin after ITSMAdmin is added.  
- Whether SuperAdmin should **keep** the mirrored twelve ITSM grants (least-privilege cleanup is separate).  
- Whether `UserRoleId` must be exactly `984` (cosmetic identity) vs accepting the next identity value.

### 6.3 Proposed SQL (owner approval required — DO NOT RUN YET)

**Option A — minimal insert (recommended unless identity 984 is contractually required):**

```sql
-- NOT APPROVED — DO NOT EXECUTE
-- Intent: grant ITSMAdmin to AHO445 (UserId 48). Leaves SuperAdmin unchanged.
-- Expected next UserRoleId is NOT 984 (IDENT_CURRENT observed = 1000; MAX = 983).

SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF NOT EXISTS (
    SELECT 1
    FROM dbo.UserRole
    WHERE UserId = 48 AND RoleId = 18
)
BEGIN
    INSERT INTO dbo.UserRole (UserId, RoleId, AssignedBy)
    VALUES (48, 18, N'ITSM_AHO445_CONFIG_ACCESS_ALIGNMENT'); -- AssignedBy text owner-approved
END

-- Verification (read):
SELECT ur.UserRoleId, ur.UserId, ur.RoleId, r.RoleKey
FROM dbo.UserRole ur
INNER JOIN dbo.Role r ON r.RoleId = ur.RoleId
WHERE ur.UserId = 48
ORDER BY ur.UserRoleId;

COMMIT TRANSACTION;
```

**Option B — force `UserRoleId = 984` (only if owner requires that exact id):**

```sql
-- NOT APPROVED — DO NOT EXECUTE
-- Uses IDENTITY_INSERT because 984 is currently unused (gap below IDENT_CURRENT 1000).

SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF EXISTS (SELECT 1 FROM dbo.UserRole WHERE UserRoleId = 984)
    THROW 50001, N'UserRoleId 984 already exists — refuse', 1;

IF EXISTS (SELECT 1 FROM dbo.UserRole WHERE UserId = 48 AND RoleId = 18)
    THROW 50002, N'AHO445 already has ITSMAdmin — refuse duplicate', 1;

SET IDENTITY_INSERT dbo.UserRole ON;

INSERT INTO dbo.UserRole (UserRoleId, UserId, RoleId, AssignedBy)
VALUES (984, 48, 18, N'ITSM_AHO445_CONFIG_ACCESS_ALIGNMENT');

SET IDENTITY_INSERT dbo.UserRole OFF;

COMMIT TRANSACTION;
```

### 6.4 Source changes

**None proposed** for authorization alignment.

If a future owner wants a dedicated Support Group permission key, that would be a **separate** catalog + `SupportGroupConfig.aspx.cs` + `Dristi.Master.cs` change — out of scope for this minimal alignment.

### 6.5 Explicit non-actions

- No `RolePermission` inserts (twelve grants already present).  
- No permission deletes from SuperAdmin in this minimal proposal.  
- No employee profile updates.  
- No Agent/Manager role creation or assignment in this proposal.

---

## 7. Phase 5 — Browser verification checklist (post-approval / post-deploy)

Execute only after remediation is approved and applied. Do **not** alter LIVE configuration data merely to test authorization.

### 7.1 Session hygiene

- [ ] Sign out completely from `https://ailqaqc.aminruptechnologies.co.in/`  
- [ ] Recycle the **correct** IIS application pool for this site (owner/ops names the pool; not inferred here)  
- [ ] Sign in as **AHO445**  
- [ ] Confirm identity shows AHO445 / Company context for Aminrup (CompanyId 1094)  
- [ ] If permissions were cached in session from an earlier login, confirm a fresh session after recycle

### 7.2 Navigation + direct URL (AHO445)

| Surface | Menu path | Direct URL | Expect |
| --- | --- | --- | --- |
| Category Config | ITSM → Category Config | `/ITSM/UI/CategoryConfig.aspx` | Visible + loads |
| SLA Config | ITSM → SLA Config | `/ITSM/UI/SlaConfig.aspx` | Visible + loads |
| Support Group Config | ITSM → Support Group Config | `/ITSM/UI/SupportGroupConfig.aspx` | Visible + loads |
| Approval Config | ITSM → Approval Config | `/ITSM/UI/ApprovalConfig.aspx` | Visible + loads |

### 7.3 Permitted create/edit smoke (approved config values only)

- [ ] Category: add or edit using **owner-approved** catalog names only; or open existing rows without inventing taxonomy  
- [ ] Sub-category: same constraint  
- [ ] SLA: open calendars / hours / policies for CompanyId 1094; save only if owner supplies approved values  
- [ ] Support group: open group list/members/mappings for company 1094; mutate only with approved values  
- [ ] Category→group / agent assignment panels: verify visible; mutate only with approved values  
- [ ] Approval Config: verify request-type grid and IT Head section load; mutate only with approved values  

### 7.4 Negative controls

- [ ] User **without** ITSM Manage / config View grants: direct URL to each of the four ASPX → AccessDenied / 403  
- [ ] Confirm non-administrative ITSM functions remain appropriately restricted (e.g. ticket process still assignee-based; approval still `CanApproveTicket` / pending row — ITSMAdmin alone does not approve)  
- [ ] Confirm AHO445 was **not** given `ITSM_Agent` / `ITSM_Manager`  

### 7.5 Post-check RBAC readback (read-only)

- [ ] Re-query `UserRole` for UserId 48: expect SuperAdmin **and** ITSMAdmin (if Option A/B applied without removing SuperAdmin)  
- [ ] Re-query RoleId 18 grants: still exactly the twelve keys  
- [ ] Confirm no new unintended RolePermission rows on non-ITSM roles from this change  

---

## 8. Limitations

- Browser verification was **not** executed in this audit (pre-remediation stop).  
- Workspace branch differed from the RC branch; source was verified at the pinned commit via git object reads only.  
- `Web.config` / connection strings were not opened (security boundary).  
- SuperAdmin’s full non-ITSM grant set was not inventoried beyond the twelve ITSM keys.  
- “Existing employee roles remain unchanged” was sampled (AHO445 composition + UserRole 980–983 + recent Company 1094 non-SuperAdmin roles), not a full 958-row diff against a historical snapshot (no prior snapshot provided in-repo for UserRoleId 984).

---

## 9. Stop point

Audit complete. **Awaiting owner approval** before any LIVE `UserRole` insert, identity-insert variant, SuperAdmin grant cleanup, source change, app-pool recycle instruction execution, or browser sign-in verification.
