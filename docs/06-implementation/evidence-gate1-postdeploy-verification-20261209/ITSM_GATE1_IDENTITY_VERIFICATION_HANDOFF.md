# ITSM Gate 1 — AppSuat Agent Eligibility Identity Verification Handoff

**Report date:** 2026-12-09  
**Mode:** Repository inspection + evidence preparation only.  
**Environment target for verification:** AppSuat UAT (application `https://appsuat.anmolindustries.com`).  
**Not executed:** No AppSuat DB query run by this task. No SQLEXPRESS Dev query treated as AppSuat evidence. No role, ticket, register, source, or config changes.

**Retest readiness:** G1-SR25 and G1-IR29 remain **not ready** until actual AppSuat identity evidence is returned against this handoff.

**Additive notice (2026-12-09):** Owner later authorized read-only Steps A–E against `MUMANMOAPP01\SQLEXPRESS` / `AnmolDristiDev` via `user-AnmolDristi-UAT-Reader`. Results are filed as `ITSM_GATE1_IDENTITY_SQLEXPRESS_DEV_RESULTS.md` and `sqlexpress-dev-identity-*` artefacts. That pack is **Dev-only** and does **not** satisfy AppSuat evidence requirements; §5–§6 below stay **NOT RECEIVED** / **NOT VERIFIED** for AppSuat.

---

## 1. Repository baseline

| Item | Value | Classification |
|---|---|---|
| Branch | `cursor/itsm-phase1b-controlled-uat-consolidated` | Observed (`git rev-parse`) |
| HEAD | `de8de545571e9fee990ce987ce51723b2514adfc` | Observed |
| Approved Gate 1 commit | `6d764b7c6bfa0bd9f9a9c58c9be295080cc2601f` | Ancestor of HEAD (prior preflight) |
| Related preflight | `ITSM_GATE1_RETEST_PREFLIGHT.md` (same evidence folder) | Existing |
| Pre-existing dirty/untracked work | Preserved | Observed |

---

## 2. Implementation schema findings (repository-derived)

Sources cited are repository files. Column/table names below are taken from those sources; none are invented.

### 2.1 Decision A RoleKey

| Finding | Repository evidence |
|---|---|
| Exact RoleKey for agent-path eligibility | `"ITSM_Agent"` — `ItsmAgentEligibilityRules.AgentRoleKey` (`AnmolDristi/ITSM/BLL/ItsmAgentEligibilityRules.cs`) |
| Matching DAL constant | `"ITSM_Agent"` — `ItsmAgentRoleLookup.ItsmAgentRoleKey` (`AnmolDristi/ITSM/DAL/ItsmAgentRoleLookup.cs`) |
| `ITSMAdmin` alone | Does **not** grant agent-path eligibility (`RoleKeyGrantsAgentAssignment`; both roles qualify only when `ITSM_Agent` is present) |
| Permission seed lookup | `AnmolDristi/Database/itsm_role_permissions.sql` selects `dbo.Role` where `RoleKey = N'ITSM_Agent'` |

### 2.2 Role lookup tables and employee relationship

Gate 1 company-scoped role presence SQL (production path):

```text
FROM dbo.MST_UserMaster AS u
INNER JOIN dbo.UserRole AS ur ON ur.UserId = u.Id
INNER JOIN dbo.Role AS r ON r.RoleId = ur.RoleId
WHERE u.EmployeeCode = @p0
  AND r.RoleKey = @p1          -- N'ITSM_Agent'
  AND u.CompanyId = @p2
```

Evidence: `ItsmAgentRoleLookup.EmployeeHoldsItsmAgentRole` and header comments stating tables are not EF-mapped ITSM entities; join uses `MST_UserMaster.Id → UserRole.UserId` (same surface referenced for BasePage permissions).

| Object | Role in Gate 1 | Evidence |
|---|---|---|
| `dbo.MST_UserMaster` | Employee master; `EmployeeCode`, `CompanyId`, `EmployeeStatus`; RBAC join via `Id` | `ItsmAgentRoleLookup.cs`; EF entity `UserMaster.cs` maps `EmployeeCode` (as EF `[Key]`) / `CompanyId` / `EmployeeStatus` (does **not** map `Id`, but live Gate 1 SQL and `UserRoleManager` use `MST_UserMaster.Id`) |
| `dbo.UserRole` | Assignment of roles to user; `UserId`, `RoleId` | `ItsmAgentRoleLookup.cs`; `UserRoleManager.aspx.cs` also references `UserRoleId` for grant/revoke |
| `dbo.Role` | Role catalog; `RoleId`, `RoleKey` (also `RoleName`, `IsSystem` in admin UI) | `ItsmAgentRoleLookup.cs`; `RoleList.aspx.cs` |

**Join rule verified in repository:** `MST_UserMaster.Id` → `UserRole.UserId` → `Role.RoleId` (`ItsmAgentRoleLookup`; same surface as BasePage permission loader comments).

Active agent inventory SQL (picker / mapping stamp path):

```text
SELECT DISTINCT u.EmployeeCode
FROM dbo.MST_UserMaster AS u
INNER JOIN dbo.UserRole AS ur ON ur.UserId = u.Id
INNER JOIN dbo.Role AS r ON r.RoleId = ur.RoleId
WHERE u.CompanyId = @p0
  AND u.EmployeeStatus = N'Active'
  AND r.RoleKey = @p1          -- N'ITSM_Agent'
```

Evidence: `ItsmAgentRoleLookup.LoadActiveItsmAgentEmployeeCodes`.

### 2.3 Active status

| Finding | Evidence |
|---|---|
| Field | `MST_UserMaster.EmployeeStatus` |
| Active value used by Gate 1 SQL | `N'Active'` (exact literal in `LoadActiveItsmAgentEmployeeCodes`) |
| BLL comparison | `SupportGroupRules.IsActiveStatus` — trim + ordinal-ignore-case equals `"Active"` |

### 2.4 Company ownership / tenant

| Finding | Evidence |
|---|---|
| Ticket tenant field | `itsm.Tickets.CompanyId` — immutable snapshot of requester company at create (`Ticket.cs`) |
| Employee company field | `dbo.MST_UserMaster.CompanyId` |
| Alignment | Ticket tenant must equal employee `CompanyId` for eligibility (`IsActiveEmployeeOfCompany`; role lookup filters `u.CompanyId = @companyId`) |
| Support group tenant | `itsm.MST_SupportGroup.CompanyId` must equal ticket company for Lead/member eligibility |

### 2.5 Central eligibility predicate

`ItsmAgentEligibilityRules.IsEligibleAgentPathAssignee` requires **all** of:

1. `holdsItsmAgentRole == true` (company-scoped RoleKey `ITSM_Agent`)  
2. `SupportGroupRules.IsActiveEmployeeOfCompany` (same `EmployeeCode`, `EmployeeStatus` Active, `CompanyId == ticketCompanyId`)

Role presence alone is never enough.

### 2.6 Group Lead authority

| Finding | Evidence |
|---|---|
| Membership table | `itsm.MST_SupportGroupMember` — `SupportGroupId`, `EmployeeCode`, `IsTeamLeader`, `IsActive` |
| Group table | `itsm.MST_SupportGroup` — `Id`, `CompanyId`, `Name`, `IsActive` |
| Lead predicate | Active membership + `IsTeamLeader` + employee Active + employee/group `CompanyId` = ticket company (`SupportGroupRules.IsActiveTeamLeader` / `IsEligibleMembership`) |
| Ticket group snapshot | `itsm.Tickets.SupportGroupId` (nullable; null = group-less / agent-path) |

### 2.7 Administrative interfaces that expose roles / groups

| Interface | Path | What it can show | Limitation for Gate 1 evidence |
|---|---|---|---|
| User → Role Manager | `UserRoleManager.aspx` | Load roles for an employee code; checkbox list from `dbo.Role.RoleName` | ResolveUserId is **`EmployeeCode` only** (not company-scoped). Displays **RoleName**, not RoleKey. Has a **Save Assignments** control — **must not be used** during verification. |
| Role list | `RoleList.aspx` | `RoleId`, `RoleKey`, `RoleName`, `IsSystem` | Useful to correlate RoleName ↔ `ITSM_Agent` RoleKey before interpreting UserRoleManager. |
| Support Group Config | `ITSM/UI/SupportGroupConfig.aspx` | Group name, TL, members, Active | UI confirmation of TL; still need ticket `CompanyId` match for Decision A tenant scope. |
| Access Controls menu | `Dristi.Master` `AccessMST` → `href="#"` | Not a usable RoleKey inventory in observed AppSuat sessions | Not sufficient |

**Preferred evidence class:** AppSuat DB read-only results using the queries in §3–§4.  
**Secondary class:** AppSuat UI screenshots from RoleList + UserRoleManager (Load only) + SupportGroupConfig, explicitly noting company-scope gap on UserRoleManager.

---

## 3. AppSuat read-only verification procedure

### 3.1 Preconditions

1. Named environment: **AppSuat UAT** database behind `appsuat.anmolindustries.com` / `DbConn` for that host.  
2. Authorization: read-only `SELECT` only — no `INSERT` / `UPDATE` / `DELETE` / DDL; no role grants; no ticket or membership changes.  
3. Session context: set the connection / `USE` to the **AppSuat** database only. Do not rely on a default database that might be Dev.  
4. Do **not** run these queries against `MUMANMOAPP01\SQLEXPRESS` / `AnmolDristiDev` / local Dev and label the output AppSuat.  
5. Cursor MCP readers currently resolve to SQLEXPRESS Dev — **out of scope** for AppSuat PASS evidence.  
6. Record on every artefact: SQL Server instance name, database name, login type (Windows/SQL — **not** the password), executor, timestamp IST, ticket numbers checked.

### 3.2 Step A — Resolve ticket tenant (required first)

```sql
-- READ-ONLY. AppSuat UAT only.
-- Resolve CompanyId for Gate 1 target tickets.
SELECT
    t.Id,
    t.TicketNumber,
    t.CompanyId,
    t.AssigneeCode,
    t.RequesterCode,
    t.SupportGroupId,
    t.StatusId
FROM itsm.Tickets AS t
WHERE t.TicketNumber IN (N'SR26120025', N'IR26120029');
```

| Expected columns | Use |
|---|---|
| `Id`, `TicketNumber`, `CompanyId`, `AssigneeCode`, `RequesterCode`, `SupportGroupId`, `StatusId` | `@TicketCompanyId` for all later queries; confirm group-less when `SupportGroupId` IS NULL |

If `CompanyId` IS NULL → stop; ticket cannot support tenant-scoped eligibility evidence.

### 3.3 Step B — Candidate identity matrix (company-scoped)

Replace `@TicketCompanyId` with the value from Step A (SR26120025 for G1-SR25; same company expected for IR fixture planning).

```sql
-- READ-ONLY. AppSuat UAT only.
-- Gate 1 Decision A shape for named candidates.
DECLARE @TicketCompanyId int = /* from Step A */;

;WITH Candidates AS (
    SELECT v.EmployeeCode, v.ProposedRole
    FROM (VALUES
        (N'AHO489', N'EligibleAgentCandidate'),
        (N'AHO523', N'GroupLeadAndAgentCandidate'),
        (N'AHS1767', N'IrMappedAgentCandidate'),
        (N'AHO456', N'CurrentSrAssignee_EligOrIneligUnknown'),
        (N'AHO450', N'IneligibleCandidate'),
        (N'AHO445', N'OperatorHost'),
        (N'AHO540', N'AlternateGroupLeadCandidate'),
        (N'AHO364', N'IrRequesterCandidate')
    ) AS v(EmployeeCode, ProposedRole)
)
SELECT
    c.ProposedRole,
    u.EmployeeCode,
    u.EmployeeName,
    u.EmployeeStatus,
    u.CompanyId,
    CASE
        WHEN u.CompanyId = @TicketCompanyId THEN N'Y'
        ELSE N'N'
    END AS SameCompanyAsTicket,
    CASE
        WHEN u.EmployeeStatus = N'Active' THEN N'Y'
        ELSE N'N'
    END AS IsActiveExactLiteral,
    CASE
        WHEN EXISTS (
            SELECT 1
            FROM dbo.UserRole AS ur
            INNER JOIN dbo.Role AS r ON r.RoleId = ur.RoleId
            WHERE ur.UserId = u.Id
              AND r.RoleKey = N'ITSM_Agent'
        ) THEN N'Y'
        ELSE N'N'
    END AS HoldsItsmAgent_OnThisUserRow,
    CASE
        WHEN EXISTS (
            SELECT 1
            FROM dbo.UserRole AS ur
            INNER JOIN dbo.Role AS r ON r.RoleId = ur.RoleId
            WHERE ur.UserId = u.Id
              AND r.RoleKey = N'ITSMAdmin'
        ) THEN N'Y'
        ELSE N'N'
    END AS HoldsItsmAdmin_OnThisUserRow,
    CASE
        WHEN u.CompanyId = @TicketCompanyId
         AND u.EmployeeStatus = N'Active'
         AND EXISTS (
            SELECT 1
            FROM dbo.UserRole AS ur
            INNER JOIN dbo.Role AS r ON r.RoleId = ur.RoleId
            WHERE ur.UserId = u.Id
              AND r.RoleKey = N'ITSM_Agent'
         ) THEN N'ELIGIBLE_AGENT_PATH'
        WHEN u.CompanyId = @TicketCompanyId
         AND u.EmployeeStatus = N'Active'
         AND NOT EXISTS (
            SELECT 1
            FROM dbo.UserRole AS ur
            INNER JOIN dbo.Role AS r ON r.RoleId = ur.RoleId
            WHERE ur.UserId = u.Id
              AND r.RoleKey = N'ITSM_Agent'
         ) THEN N'ACTIVE_SAME_COMPANY_WITHOUT_ITSM_AGENT'
        ELSE N'NOT_ELIGIBLE_OR_OUT_OF_SCOPE'
    END AS Gate1DecisionAClass
FROM Candidates AS c
LEFT JOIN dbo.MST_UserMaster AS u
    ON u.EmployeeCode = c.EmployeeCode
ORDER BY c.ProposedRole, u.EmployeeCode;
```

**Interpretation (must match Gate 1 code):**

- `ELIGIBLE_AGENT_PATH` ↔ usable as eligible ITSM Agent for assignment / My Queue happy path.  
- `ACTIVE_SAME_COMPANY_WITHOUT_ITSM_AGENT` ↔ usable as ineligible negative target (even if `ITSMAdmin` = Y).  
- `HoldsItsmAdmin_OnThisUserRow = Y` with `HoldsItsmAgent_OnThisUserRow = N` confirms Admin-alone negative case.  
- Rows with `SameCompanyAsTicket = N` cannot be used for the ticket’s agent-path tests.

**Join note (repository uncertainty):** Step B joins `MST_UserMaster` on `EmployeeCode` only so out-of-company rows remain visible for diagnosis. Gate 1 production role SQL also filters `u.CompanyId = @companyId`. If AppSuat returns more than one `MST_UserMaster` row per code, keep every row; use only the row with `SameCompanyAsTicket = Y` for Gate 1 persona lock.

### 3.4 Step C — Company-scoped Active `ITSM_Agent` inventory

```sql
-- READ-ONLY. AppSuat UAT only.
-- Mirrors ItsmAgentRoleLookup.LoadActiveItsmAgentEmployeeCodes.
DECLARE @TicketCompanyId int = /* from Step A */;

SELECT DISTINCT
    u.EmployeeCode,
    u.EmployeeName,
    u.EmployeeStatus,
    u.CompanyId
FROM dbo.MST_UserMaster AS u
INNER JOIN dbo.UserRole AS ur ON ur.UserId = u.Id
INNER JOIN dbo.Role AS r ON r.RoleId = ur.RoleId
WHERE u.CompanyId = @TicketCompanyId
  AND u.EmployeeStatus = N'Active'
  AND r.RoleKey = N'ITSM_Agent'
ORDER BY u.EmployeeCode;
```

### 3.5 Step D — Group Lead AHO523 authority (tenant-scoped)

For **group-less** tickets (`SupportGroupId` NULL on SR26120025 per UI preflight), Lead authority for G1-SR25-06 is demonstrated against an **active same-company support group** where AHO523 is Team Leader (preflight UI: Local UAT Gap R6 Group). Still verify in DB:

```sql
-- READ-ONLY. AppSuat UAT only.
DECLARE @TicketCompanyId int = /* from Step A */;
DECLARE @LeadCode varchar(50) = 'AHO523';

SELECT
    g.Id AS SupportGroupId,
    g.Name AS SupportGroupName,
    g.CompanyId AS GroupCompanyId,
    g.IsActive AS GroupIsActive,
    m.EmployeeCode,
    m.IsTeamLeader,
    m.IsActive AS MembershipIsActive,
    u.EmployeeStatus,
    u.CompanyId AS EmployeeCompanyId,
    CASE
        WHEN g.IsActive = 1
         AND g.CompanyId = @TicketCompanyId
         AND m.IsActive = 1
         AND m.IsTeamLeader = 1
         AND u.EmployeeStatus = N'Active'
         AND u.CompanyId = @TicketCompanyId
        THEN N'Y'
        ELSE N'N'
    END AS QualifiesAsGate1GroupLeadForTicketCompany
FROM itsm.MST_SupportGroupMember AS m
INNER JOIN itsm.MST_SupportGroup AS g ON g.Id = m.SupportGroupId
INNER JOIN dbo.MST_UserMaster AS u ON u.EmployeeCode = m.EmployeeCode
WHERE m.EmployeeCode = @LeadCode
  AND m.IsTeamLeader = 1
ORDER BY g.Name;
```

If Step A returns a non-null `SupportGroupId`, also run the same filters constrained to that `SupportGroupId` (ticket’s own group).

**Join note:** Membership joins employee by `EmployeeCode` (matches EF `SupportGroupMember` → `UserMaster`). Prefer rows where `QualifiesAsGate1GroupLeadForTicketCompany = Y`. If multiple employee rows appear for `AHO523`, report all and lock Lead only on the ticket-company Active row with active TL membership.

### 3.6 Step E — Requester resolution (SR / IR)

```sql
-- READ-ONLY. AppSuat UAT only.
SELECT
    t.TicketNumber,
    t.RequesterCode,
    u.EmployeeName,
    u.EmployeeStatus,
    u.CompanyId,
    CASE WHEN u.CompanyId = t.CompanyId THEN N'Y' ELSE N'N' END AS RequesterSameCompanyAsTicket
FROM itsm.Tickets AS t
LEFT JOIN dbo.MST_UserMaster AS u ON u.EmployeeCode = t.RequesterCode
WHERE t.TicketNumber IN (N'SR26120025', N'IR26120029');
```

Resolves the ambiguous UI name “Jiten Das” to the ticket’s stored `RequesterCode`.

### 3.7 Approved UI verification procedure (fallback / supplement)

Use only on **AppSuat**. Do **not** click Save / Create / Activate / Deactivate.

1. Confirm host session on `https://appsuat.anmolindustries.com`.  
2. Open `RoleList.aspx` — screenshot row where `RoleKey = ITSM_Agent` (record RoleId and RoleName).  
3. Open `UserRoleManager.aspx` — for each candidate code: enter code → **Load Roles** only → screenshot selected roles → **do not Save**. Correlate checkbox label to RoleKey via Step 2.  
4. Open `ITSM/UI/SupportGroupConfig.aspx` — Select Local UAT Gap R6 Group (or ticket group if present) — screenshot TL row for AHO523.  
5. Open ticket detail for SR26120025 / IR26120029 — screenshot assignee, absence/presence of Support Group, tenant banner.  
6. Record that UserRoleManager is **not company-scoped**; treat UI RoleKey evidence as **partial** unless Step B DB results confirm `CompanyId` match.

---

## 4. DBA handoff (required — no authorized AppSuat read connection in this session)

### 4.1 Request

| Field | Value |
|---|---|
| Request type | Read-only SELECT evidence pack |
| Environment | **AppSuat UAT** (IIS app `appsuat.anmolindustries.com`) |
| Database | The SQL database that AppSuat `DbConn` targets (**not** `MUMANMOAPP01\SQLEXPRESS` / `AnmolDristiDev`) |
| Executor | Authorized DBA / AppSuat data steward |
| Mode | `SELECT` only — no INSERT/UPDATE/DELETE/DDL; no role grants; no ticket updates |
| Credentials | **Do not place credentials in this document or in evidence packs** |

### 4.2 Exact DBA execution instructions

1. Connect **only** to the AppSuat UAT SQL database that serves `appsuat.anmolindustries.com`.  
2. Confirm and write down: instance name + database name (required attestation).  
3. Run **Step A** (§3.2). Capture `@TicketCompanyId` from `CompanyId`. Stop if `CompanyId` is NULL.  
4. Substitute that integer into Steps B–D. Run **Step B** (§3.3), **Step C** (§3.4), **Step D** (§3.5), **Step E** (§3.6) in that order.  
5. Export grids (CSV or screenshot). Redact secrets per §4.4. Do **not** include passwords, connection strings, or unused PII (email/mobile).  
6. Return artefacts under the path in §4.6 with the attestation file naming instance + database + executor + IST timestamp.  
7. Do **not** change roles, memberships, users, tickets, assignments, or ticket states. Do **not** create tickets.

Do not skip Step A. Do not substitute SQLEXPRESS / Dev results.

### 4.3 Expected output columns

| Query | Columns |
|---|---|
| Step A | `Id`, `TicketNumber`, `CompanyId`, `AssigneeCode`, `RequesterCode`, `SupportGroupId`, `StatusId` |
| Step B | `ProposedRole`, `EmployeeCode`, `EmployeeName`, `EmployeeStatus`, `CompanyId`, `SameCompanyAsTicket`, `IsActiveExactLiteral`, `HoldsItsmAgent_OnThisUserRow`, `HoldsItsmAdmin_OnThisUserRow`, `Gate1DecisionAClass` |
| Step C | `EmployeeCode`, `EmployeeName`, `EmployeeStatus`, `CompanyId` |
| Step D | `SupportGroupId`, `SupportGroupName`, `GroupCompanyId`, `GroupIsActive`, `EmployeeCode`, `IsTeamLeader`, `MembershipIsActive`, `EmployeeStatus`, `EmployeeCompanyId`, `QualifiesAsGate1GroupLeadForTicketCompany` |
| Step E | `TicketNumber`, `RequesterCode`, `EmployeeName`, `EmployeeStatus`, `CompanyId`, `RequesterSameCompanyAsTicket` |

### 4.4 Redaction instructions

- Redact connection strings, passwords, account secrets.  
- Prefer employee **codes** + names already used in UAT; omit personal mobile/email unless required.  
- Do not export unrelated PII columns.  
- Watermark or header every file: `AppSuat UAT — READ ONLY — Gate 1 identity evidence — <timestamp IST>`.  
- Include server + database names in the evidence header so Dev SQLEXPRESS results cannot be misfiled.

### 4.5 Evidence artefacts required

1. Query result grids (CSV or screenshot) for Steps A–E.  
2. Explicit statement of SQL Server instance + database name (environment identification).  
3. Executor name + timestamp IST.  
4. Optional: AppSuat UI supplement screenshots (§3.7) — Load Roles only.  
5. After review of AppSuat outputs only: update §5 checklist and §6 matrix (change NOT VERIFIED / NOT RECEIVED only with those results).

### 4.6 Return path

File results under:

`docs/06-implementation/evidence-gate1-postdeploy-verification-20261209/`

Suggested names:

- `appsuat-identity-stepA-tickets.csv`  
- `appsuat-identity-stepB-candidates.csv`  
- `appsuat-identity-stepC-agent-inventory.csv`  
- `appsuat-identity-stepD-grouplead-aho523.csv`  
- `appsuat-identity-stepE-requesters.csv`  
- `appsuat-identity-executor-attestation.md` (server/db/time/executor; no secrets)

---

## 5. Evidence checklist (pending AppSuat DBA output)

Every row stays **NOT RECEIVED** / **NOT VERIFIED** until AppSuat Step A–E output is attached and reviewed. Preflight UI and SQLEXPRESS Dev do **not** clear any row.

| ID | Evidence required | Source | Status |
|---|---|---|---|
| E-01 | Ticket tenant / company identification (`CompanyId`, group snapshot) for SR26120025 and IR26120029 | Step A | **NOT RECEIVED** |
| E-02 | Active, same-company `ITSM_Agent` candidates (named codes + company inventory) | Steps B + C | **NOT RECEIVED** |
| E-03 | Same-company Active employee who is **not** an `ITSM_Agent` (`ACTIVE_SAME_COMPANY_WITHOUT_ITSM_AGENT`) | Step B | **NOT RECEIVED** |
| E-04 | Group Lead identity and active same-company TL membership for **AHO523** | Step D | **NOT RECEIVED** |
| E-05 | Suitable requester identity (ticket `RequesterCode` + Active / same-company) | Step E | **NOT RECEIVED** |
| E-06 | Executor attestation: AppSuat instance + database name + IST timestamp (no secrets) | Attestation file | **NOT RECEIVED** |

**Gate rule:** Do not mark G1-SR25 / G1-IR29 retest ready, and do not mark any persona VERIFIED, until E-01–E-05 are received from AppSuat and reviewed.

---

## 6. Retest identity result matrix (pending AppSuat evidence)

All Decision A cells remain **NOT VERIFIED** until §4 results arrive. UI observations from the earlier preflight are noted but do **not** clear RoleKey.

| Persona | Proposed candidate | Code | Active | Same company as ticket | `ITSM_Agent` | Group Lead | Overall |
|---|---|---|---|---|---|---|---|
| Eligible active ITSM Agent | Anindita Dam (mapped Punch agent) **or** inventory pick from Step C | AHO489 (candidate) | NOT VERIFIED (AppSuat DB) | NOT VERIFIED | **NOT VERIFIED** | N/A | **NOT VERIFIED** |
| Eligible active ITSM Agent (IR mapping) | Ajay Kumar | AHS1767 | NOT VERIFIED (AppSuat DB) | NOT VERIFIED | **NOT VERIFIED** | N/A | **NOT VERIFIED** |
| Active ineligible (no `ITSM_Agent`) | Ram Kumar Sinha | AHO450 | NOT VERIFIED (AppSuat DB) | NOT VERIFIED | **NOT VERIFIED** (must be absent) | N/A | **NOT VERIFIED** |
| Current SR assignee (classify only) | Nabarun Basu | AHO456 | UI Active (preflight) — DB still required | UI Corp East (preflight) — DB still required | **NOT VERIFIED** | N/A | **NOT VERIFIED** |
| Group Lead | Dinabandhu Adhikary | AHO523 | NOT VERIFIED (AppSuat DB) | NOT VERIFIED | NOT VERIFIED (RoleKey optional for Lead step; still needed if also used as Agent) | **NOT VERIFIED** pending Step D (UI TL observed earlier is not DB-closed) | **NOT VERIFIED** |
| Requester (SR) | From ticket `RequesterCode` | TBD via Step E | NOT VERIFIED | NOT VERIFIED | N/A | N/A | **NOT VERIFIED** |
| Requester (IR) | Ramesh Chandra Nayak | AHO364 (UI candidate) | NOT VERIFIED (AppSuat DB) | NOT VERIFIED | N/A | N/A | **NOT VERIFIED** |
| Operator / Switch host | Kaushik Kumar Majhi | AHO445 | Session observed | UI Corp East | NOT VERIFIED | N/A | Host usable; RoleKey **NOT VERIFIED** |

**Selection rule after evidence arrives:**

1. Eligible Agent = any Step C code, preferably also present in reassign picker / mapping.  
2. Ineligible = Step B class `ACTIVE_SAME_COMPANY_WITHOUT_ITSM_AGENT`. Prefer Admin-only if present.  
3. Group Lead = AHO523 with Step D `QualifiesAsGate1GroupLeadForTicketCompany = Y` on an active same-company group (or on ticket group if set).  
4. Do not authorize G1-SR25 / G1-IR29 execution until rows 1–3 are VERIFIED on AppSuat.

---

## 7. Outstanding authorization requirements

| ID | Requirement | Status |
|---|---|---|
| A-01 | Authorize read-only AppSuat DB access for DBA / steward | Pending |
| A-02 | Confirm AppSuat server + database name in writing | Pending |
| A-03 | Execute Steps A–E; return redacted evidence pack | Pending |
| A-04 | Owner lock of eligible / ineligible / Lead / requester identities from results | Pending |
| A-05 | Separate authorization for SR26120025 re-baseline / G1-SR25 mutations | Pending (out of scope here) |
| A-06 | Separate authorization for synthetic IR / G1-IR29 | Pending (out of scope here) |

**Explicit non-declarations:** This handoff does **not** declare G1-SR25 ready, G1-IR29 ready, Phase 1B accepted, or UAT complete. No Gate 1 retest is marked PASS by this document.

---

## 8. Unresolved assumptions / repository limits

| ID | Item | Status |
|---|---|---|
| U-01 | Exact AppSuat SQL Server instance + database name | **Unresolved** until DBA attestation (A-02 / E-06). Queries are written for `itsm` / `dbo` objects but must be executed only after the AppSuat DB is identified. |
| U-02 | `MST_UserMaster.Id` for RBAC | **Verified in repo SQL** (`ItsmAgentRoleLookup`, `UserRoleManager`) but **not** mapped on EF `UserMaster` (EF `[Key]` is `EmployeeCode`). Do not invent alternate key columns. |
| U-03 | Whether AppSuat can hold multiple `MST_UserMaster` rows per `EmployeeCode` | **Not proven** from repository alone. Steps B/D/E keep EmployeeCode joins (matches EF FKs) and require company-scoped interpretation. |
| U-04 | Numeric `CompanyId` for SR26120025 / IR26120029 | **NOT VERIFIED** until Step A; UI tenant banner is not a substitute. |
| U-05 | IR26120029 row still present / Resolved | Assumed from prior AppSuat UI preflight only; Step A must confirm. |

No table or column names beyond those cited in §2 were introduced.

---

## 9. Change-control confirmation

| Check | Result |
|---|---|
| Roles / permissions modified | No |
| Ticket assignments / transitions / re-baseline | No |
| Synthetic incident created | No |
| UAT register modified | No |
| Application source / configuration modified by this task | No |
| Database writes | No |
| Queries executed against AppSuat or SQLEXPRESS as AppSuat evidence | No |
| Commit / push | No |
| File updated by this task | `docs/06-implementation/evidence-gate1-postdeploy-verification-20261209/ITSM_GATE1_IDENTITY_VERIFICATION_HANDOFF.md` only |
| Pre-existing working-tree changes | Preserved |

---

*End of handoff. Fill §5–§6 only after AppSuat Step A–E evidence is attached. No identity is verified until then.*
