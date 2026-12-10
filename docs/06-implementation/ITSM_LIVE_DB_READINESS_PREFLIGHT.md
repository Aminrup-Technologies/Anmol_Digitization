# ITSM LIVE Database Readiness — Preflight

**Report date:** 2026-12-09  
**Mode:** Repository inspection + DBA read-only query preparation only.  
**Environment target:** LIVE (production) AnmolDristi database behind `apps.anmolindustries.com`.  
**Not executed:** No LIVE connection. No UAT/Dev query treated as LIVE evidence. No INSERT / UPDATE / DELETE / MERGE / DDL / migration / procedure execution. No source, config, or secret inspection. No branch switch, commit, push, package, merge, or deploy.

**Classification rule:** LocalDB / integration-test fixture data (`tests/ITSM.AuthorizationIntegrationTests/AuthDb.cs`) does **not** prove LIVE readiness.

---

## 1. Repository baseline (observed)

| Item | Value |
|---|---|
| Branch | `cursor/itsm-phase1b-controlled-uat-consolidated` |
| HEAD | `de8de545571e9fee990ce987ce51723b2514adfc` |
| Gate 1 eligibility implementation | `AnmolDristi/ITSM/DAL/ItsmAgentRoleLookup.cs`; `AnmolDristi/ITSM/BLL/ItsmAgentEligibilityRules.cs`; `AnmolDristi/ITSM/BLL/ItsmTicketAccess.cs`; `AnmolDristi/ITSM/BLL/SupportGroupRules.cs` |
| Related UAT identity handoff (not LIVE evidence) | `docs/06-implementation/evidence-gate1-postdeploy-verification-20261209/ITSM_GATE1_IDENTITY_VERIFICATION_HANDOFF.md` |

---

## 2. Repository-supported prerequisites

### 2.1 Objects required for agent-path authorization

| Object | Required for | Repository evidence |
|---|---|---|
| `dbo.MST_UserMaster` | Employee identity, tenant, active status; RBAC join key | `Database/Tables/MST_UserMaster.sql` (extracted DDL); `ItsmAgentRoleLookup.cs`; EF `UserMaster.cs` |
| `dbo.Role` | Role catalog keyed by `RoleKey` | `ItsmAgentRoleLookup.cs`; `RoleList.aspx.cs`; `itsm_role_permissions.sql` |
| `dbo.UserRole` | User ↔ role mapping | `ItsmAgentRoleLookup.cs`; `UserRoleManager.aspx.cs`; `BasePage.cs` |

### 2.2 Columns established from repository evidence

**`dbo.MST_UserMaster`** — full CREATE TABLE exists at `Database/Tables/MST_UserMaster.sql` (extracted 2026-08-02 from AnmolDristiDev as production-baseline extraction). Columns used by Gate 1 / agent eligibility:

| Column | Use in production path |
|---|---|
| `Id` | Join key to `UserRole.UserId` (`ItsmAgentRoleLookup`; `UserRoleManager.ResolveUserId`) |
| `EmployeeCode` | Identity key; PK in extracted DDL |
| `CompanyId` | Tenant filter (`u.CompanyId = @companyId`); ticket alignment |
| `EmployeeStatus` | Active gate; SQL literal `N'Active'` in inventory; BLL trim + ordinal-ignore-case `"Active"` |
| `EmployeeName` | Inventory display only (not eligibility) |

**`dbo.Role`** — no repository CREATE TABLE. Columns referenced by production / admin code:

| Column | Evidence |
|---|---|
| `RoleId` | Join / select (`ItsmAgentRoleLookup`; `RoleList`; `UserRoleManager`) |
| `RoleKey` | Eligibility / permission seed lookup (`ITSM_Agent`, `ITSMAdmin`) |
| `RoleName` | Admin UI display (`RoleList`; `UserRoleManager`) |
| `IsSystem` | Admin UI (`RoleList`) |

**`dbo.UserRole`** — no repository CREATE TABLE. Columns referenced:

| Column | Evidence |
|---|---|
| `UserId` | Join to `MST_UserMaster.Id` |
| `RoleId` | Join to `Role.RoleId` |
| `UserRoleId` | Grant/revoke identity (`UserRoleManager`) |
| `AssignedBy` | Insert column on grant (`UserRoleManager`) |

### 2.3 Authoritative company / tenant rules

| Rule | Evidence |
|---|---|
| Ticket tenant is `itsm.Tickets.CompanyId` (immutable snapshot of requester company at create) | `AnmolDristi/ITSM/DAL/Entities/Ticket.cs` |
| Employee tenant is `dbo.MST_UserMaster.CompanyId` | `UserMaster.cs`; `ItsmAgentRoleLookup` |
| Role presence for Gate 1 is company-scoped: `u.CompanyId = @companyId` | `EmployeeHoldsItsmAgentRole` |
| Active + same-company employee check is required in addition to role | `SupportGroupRules.IsActiveEmployeeOfCompany`; `ItsmAgentEligibilityRules.IsEligibleAgentPathAssignee` |
| Missing / non-positive company fails closed | `ItsmAgentRoleLookup`; `IsActiveEmployeeOfCompany` |

### 2.4 Active / inactive status

| Rule | Evidence |
|---|---|
| Field | `MST_UserMaster.EmployeeStatus` |
| Production inventory SQL | `u.EmployeeStatus = N'Active'` (`LoadActiveItsmAgentEmployeeCodes`) |
| BLL comparison | trim + ordinal-ignore-case equals `"Active"` (`SupportGroupRules.IsActiveStatus`) |
| Inactive / null / other values | Fail closed for agent-path eligibility |

### 2.5 Production agent authorization lookup (tenant isolation)

Exact production SQL shapes (from `ItsmAgentRoleLookup.cs`):

**Presence (company-scoped):**

```text
SELECT TOP 1 1
FROM dbo.MST_UserMaster AS u
INNER JOIN dbo.UserRole AS ur ON ur.UserId = u.Id
INNER JOIN dbo.Role AS r ON r.RoleId = ur.RoleId
WHERE u.EmployeeCode = @p0
  AND r.RoleKey = @p1          -- N'ITSM_Agent'
  AND u.CompanyId = @p2
```

**Active agent inventory (company-scoped):**

```text
SELECT DISTINCT u.EmployeeCode
FROM dbo.MST_UserMaster AS u
INNER JOIN dbo.UserRole AS ur ON ur.UserId = u.Id
INNER JOIN dbo.Role AS r ON r.RoleId = ur.RoleId
WHERE u.CompanyId = @p0
  AND u.EmployeeStatus = N'Active'
  AND r.RoleKey = @p1          -- N'ITSM_Agent'
```

**Central eligibility predicate** (`IsEligibleAgentPathAssignee`):

1. `holdsItsmAgentRole == true` (company-scoped `RoleKey = ITSM_Agent`)
2. `IsActiveEmployeeOfCompany` (same `EmployeeCode`, `EmployeeStatus` Active, `CompanyId == ticketCompanyId`)

Role alone is never enough.

**Employee load fail-closed:** `ItsmTicketAccess.LoadEmployee` returns a row only when exactly one `MST_UserMaster` row matches `EmployeeCode` (`Take(2)` then `Count == 1`). Zero or multiple rows → not eligible.

### 2.6 Required role keys and relationships

| RoleKey | Required for agent-path eligibility? | Repository role |
|---|---|---|
| `ITSM_Agent` | **Yes** — sole RoleKey that grants agent-path assignment | `ItsmAgentEligibilityRules.AgentRoleKey`; `ItsmAgentRoleLookup.ItsmAgentRoleKey`; `itsm_role_permissions.sql` |
| `ITSMAdmin` | **No** for agent-path; alone fails closed | Permission seed / admin UI; Gate 1 negative |
| Both `ITSM_Agent` + `ITSMAdmin` | Qualifies **through** `ITSM_Agent` only | `RoleKeyGrantsAgentAssignment` |
| `ITSM_Manager` | **Not** part of agent-path eligibility; `RoleGrantsApproval` returns `false` (approval is not role-membership-driven) | `ApprovalAuthorityRules.cs` |

Expected user-role relationship for an eligible LIVE agent:

`MST_UserMaster` row (`EmployeeStatus` Active, non-null `CompanyId`) → `UserRole` row on that row’s `Id` → `Role` row with `RoleKey = N'ITSM_Agent'`.

Comments in `itsm_role_permissions.sql` mentioning `RoleId = 19` / `18` are **not** authoritative LIVE IDs; production code looks up by `RoleKey`.

### 2.7 Related permission surface (navigation — separate from eligibility)

`BasePage.LoadPermissionSet` joins `UserRole` → `RolePermission` → `Permission` by session `UserId`. Agent eligibility does **not** query permissions; however LIVE ITSM UI still needs role→permission grants for navigation. Seed script: `AnmolDristi/Database/itsm_role_permissions.sql` (looks up roles by RoleKey; does not create Role rows).

---

## 3. Unresolved schema questions (cannot invent)

| # | Question | Why unresolved |
|---|---|---|
| U-1 | Full LIVE DDL for `dbo.Role` (types, nullability, PK/UQ on `RoleKey`, extra columns) | Repository has **no** CREATE TABLE for `dbo.Role`. Only admin/SQL references and a **test fixture** minimal create. |
| U-2 | Full LIVE DDL for `dbo.UserRole` (types, PK, uniqueness of `(UserId, RoleId)`, identity on `UserRoleId`) | Same — no production DDL in repo. Fixture has only `(UserId, RoleId)`. |
| U-3 | Whether LIVE already contains `RoleKey` rows `ITSM_Agent` / `ITSMAdmin` | Not knowable without LIVE catalog read. Scripts assume roles pre-exist. |
| U-4 | Whether LIVE `RolePermission` / `Permission` grants match seed expectations | Out of agent-eligibility scope; required for menus; LIVE apply state unknown. |
| U-5 | Whether LIVE `MST_UserMaster` still matches extracted DDL (especially `Id` IDENTITY + `UQ_MST_UserMaster_Id`) | Extract is dated 2026-08-02 from AnmolDristiDev labelled production-baseline; LIVE drift not verified. |
| U-6 | Canonical LIVE company ID(s) for ITSM go-live tenants | UAT used `1094` in evidence packs; **do not assume** that value on LIVE. |
| U-7 | Named LIVE smoke personas | No LIVE-authorized employee list in repository; DBA/owner must supply codes after inventory. |

---

## 4. DBA verification queries (LIVE — READ ONLY)

**Preconditions for the executor**

1. Named environment: **LIVE** production database only.  
2. `SELECT` only — no DML/DDL; no procedure execution that mutates.  
3. Record on every artefact: instance name, database name, login type (not password), executor, timestamp IST.  
4. Do **not** run against AppSuat / SQLEXPRESS Dev / LocalDB and label output LIVE.  
5. Replace `@CompanyId` only with a LIVE-owner-confirmed tenant (or run inventory first).

---

### Q1 — Required tables present

```sql
-- READ-ONLY. LIVE only.
SELECT
    s.name AS SchemaName,
    t.name AS TableName
FROM sys.tables AS t
INNER JOIN sys.schemas AS s ON s.schema_id = t.schema_id
WHERE (s.name = N'dbo' AND t.name IN (N'MST_UserMaster', N'Role', N'UserRole'))
   OR (s.name = N'itsm' AND t.name = N'Tickets')
ORDER BY s.name, t.name;
```

**Expect:** four rows (`dbo.MST_UserMaster`, `dbo.Role`, `dbo.UserRole`, `itsm.Tickets`). Missing row = blocker for that surface.

---

### Q2 — Required columns present

```sql
-- READ-ONLY. LIVE only.
SELECT
    c.TABLE_SCHEMA,
    c.TABLE_NAME,
    c.COLUMN_NAME,
    c.DATA_TYPE,
    c.IS_NULLABLE,
    c.CHARACTER_MAXIMUM_LENGTH
FROM INFORMATION_SCHEMA.COLUMNS AS c
WHERE
    (c.TABLE_SCHEMA = N'dbo' AND c.TABLE_NAME = N'MST_UserMaster'
        AND c.COLUMN_NAME IN (N'Id', N'EmployeeCode', N'EmployeeName', N'CompanyId', N'EmployeeStatus'))
 OR (c.TABLE_SCHEMA = N'dbo' AND c.TABLE_NAME = N'Role'
        AND c.COLUMN_NAME IN (N'RoleId', N'RoleKey', N'RoleName', N'IsSystem'))
 OR (c.TABLE_SCHEMA = N'dbo' AND c.TABLE_NAME = N'UserRole'
        AND c.COLUMN_NAME IN (N'UserId', N'RoleId', N'UserRoleId', N'AssignedBy'))
 OR (c.TABLE_SCHEMA = N'itsm' AND c.TABLE_NAME = N'Tickets'
        AND c.COLUMN_NAME IN (N'CompanyId', N'TicketNumber', N'AssigneeCode', N'RequesterCode', N'SupportGroupId'))
ORDER BY c.TABLE_SCHEMA, c.TABLE_NAME, c.COLUMN_NAME;
```

**Expect:** all listed columns present. Any missing column used by Gate 1 SQL (`Id`, `EmployeeCode`, `CompanyId`, `EmployeeStatus`, `RoleId`, `RoleKey`, `UserId`) is a **blocker**.  
`UserRoleId` / `AssignedBy` / `RoleName` / `IsSystem` are admin-surface columns; flag if absent but do not invent replacements.

---

### Q3 — Role catalog: required RoleKeys

```sql
-- READ-ONLY. LIVE only.
SELECT
    r.RoleId,
    r.RoleKey,
    r.RoleName,
    r.IsSystem
FROM dbo.Role AS r
WHERE r.RoleKey IN (N'ITSM_Agent', N'ITSMAdmin', N'ITSM_Manager')
ORDER BY r.RoleKey, r.RoleId;
```

**Expect for agent-path readiness:** at least one row with `RoleKey = N'ITSM_Agent'`.  
`ITSMAdmin` expected for admin permission seeding; not a substitute for agent eligibility.  
`ITSM_Manager` informational only for this preflight (approval is not RoleKey-driven).

**Duplicate RoleKey check:**

```sql
-- READ-ONLY. LIVE only.
SELECT
    r.RoleKey,
    COUNT(*) AS RoleRowCount
FROM dbo.Role AS r
WHERE r.RoleKey IN (N'ITSM_Agent', N'ITSMAdmin')
GROUP BY r.RoleKey
HAVING COUNT(*) <> 1;
```

**Expect:** empty. Multiple RoleIds for the same RoleKey is an unresolved LIVE risk (joins would OR-match any of them; admin UIs may confuse operators).

---

### Q4 — UserRole mappings for ITSM_Agent (inventory + orphans)

```sql
-- READ-ONLY. LIVE only.
-- All UserRole rows pointing at ITSM_Agent, with employee context.
SELECT
    ur.UserRoleId,
    ur.UserId,
    ur.RoleId,
    r.RoleKey,
    u.Id AS UserMasterId,
    u.EmployeeCode,
    u.EmployeeName,
    u.EmployeeStatus,
    u.CompanyId,
    CASE
        WHEN u.Id IS NULL THEN N'ORPHAN_USERROLE_NO_USERMASTER'
        WHEN u.CompanyId IS NULL THEN N'USER_MISSING_COMPANYID'
        WHEN u.EmployeeStatus = N'Active' THEN N'ACTIVE_WITH_ITSM_AGENT'
        ELSE N'INACTIVE_OR_NONACTIVE_WITH_ITSM_AGENT'
    END AS MappingClass
FROM dbo.UserRole AS ur
INNER JOIN dbo.Role AS r ON r.RoleId = ur.RoleId
LEFT JOIN dbo.MST_UserMaster AS u ON u.Id = ur.UserId
WHERE r.RoleKey = N'ITSM_Agent'
ORDER BY MappingClass, u.CompanyId, u.EmployeeCode;
```

---

### Q5 — Duplicate (UserId, RoleId) mappings

```sql
-- READ-ONLY. LIVE only.
SELECT
    ur.UserId,
    ur.RoleId,
    r.RoleKey,
    COUNT(*) AS MappingCount
FROM dbo.UserRole AS ur
INNER JOIN dbo.Role AS r ON r.RoleId = ur.RoleId
WHERE r.RoleKey IN (N'ITSM_Agent', N'ITSMAdmin')
GROUP BY ur.UserId, ur.RoleId, r.RoleKey
HAVING COUNT(*) > 1
ORDER BY MappingCount DESC, ur.UserId;
```

**Expect:** empty. Duplicates do not change Gate 1 EXISTS semantics but indicate admin/data hygiene risk.

---

### Q6 — Active ITSM agents by company (mirrors production inventory SQL)

```sql
-- READ-ONLY. LIVE only.
-- Optional filter: set @CompanyId to a LIVE-owner-confirmed tenant; NULL = all companies.
DECLARE @CompanyId int = NULL;  -- e.g. /* owner-confirmed LIVE CompanyId */

SELECT
    u.CompanyId,
    COUNT(DISTINCT u.EmployeeCode) AS ActiveItsmAgentCount
FROM dbo.MST_UserMaster AS u
INNER JOIN dbo.UserRole AS ur ON ur.UserId = u.Id
INNER JOIN dbo.Role AS r ON r.RoleId = ur.RoleId
WHERE u.EmployeeStatus = N'Active'
  AND r.RoleKey = N'ITSM_Agent'
  AND (@CompanyId IS NULL OR u.CompanyId = @CompanyId)
GROUP BY u.CompanyId
ORDER BY u.CompanyId;

SELECT DISTINCT
    u.CompanyId,
    u.EmployeeCode,
    u.EmployeeName,
    u.EmployeeStatus
FROM dbo.MST_UserMaster AS u
INNER JOIN dbo.UserRole AS ur ON ur.UserId = u.Id
INNER JOIN dbo.Role AS r ON r.RoleId = ur.RoleId
WHERE u.EmployeeStatus = N'Active'
  AND r.RoleKey = N'ITSM_Agent'
  AND (@CompanyId IS NULL OR u.CompanyId = @CompanyId)
ORDER BY u.CompanyId, u.EmployeeCode;
```

**Interpretation:** companies with `ActiveItsmAgentCount = 0` cannot support agent-path assignment / picker for that tenant. Non-empty inventory does **not** alone prove go-live readiness (still need app deploy + smoke).

---

### Q7 — Company ownership / tenant consistency diagnostics

```sql
-- READ-ONLY. LIVE only.
-- A) ITSM_Agent grants on users with NULL CompanyId
SELECT
    u.Id,
    u.EmployeeCode,
    u.EmployeeStatus,
    u.CompanyId
FROM dbo.MST_UserMaster AS u
INNER JOIN dbo.UserRole AS ur ON ur.UserId = u.Id
INNER JOIN dbo.Role AS r ON r.RoleId = ur.RoleId
WHERE r.RoleKey = N'ITSM_Agent'
  AND u.CompanyId IS NULL;

-- B) Same EmployeeCode appearing on multiple MST_UserMaster rows
--    (LoadEmployee fails closed when Count <> 1)
SELECT
    u.EmployeeCode,
    COUNT(*) AS UserMasterRowCount
FROM dbo.MST_UserMaster AS u
GROUP BY u.EmployeeCode
HAVING COUNT(*) > 1
ORDER BY UserMasterRowCount DESC, u.EmployeeCode;

-- C) ITSM_Agent held only on a different company than a chosen ticket tenant
--    Replace @TicketCompanyId after a LIVE ticket sample (Q8) or owner input.
DECLARE @TicketCompanyId int = /* owner-confirmed LIVE ticket CompanyId */;
DECLARE @EmployeeCode varchar(50) = /* candidate code */;

SELECT
    u.Id,
    u.EmployeeCode,
    u.CompanyId,
    u.EmployeeStatus,
    CASE WHEN u.CompanyId = @TicketCompanyId THEN N'Y' ELSE N'N' END AS SameCompanyAsTicket,
    CASE
        WHEN EXISTS (
            SELECT 1
            FROM dbo.UserRole AS ur
            INNER JOIN dbo.Role AS r ON r.RoleId = ur.RoleId
            WHERE ur.UserId = u.Id
              AND r.RoleKey = N'ITSM_Agent'
        ) THEN N'Y' ELSE N'N'
    END AS HoldsItsmAgent_OnThisUserRow
FROM dbo.MST_UserMaster AS u
WHERE u.EmployeeCode = @EmployeeCode;
```

---

### Q8 — Optional: sample LIVE ticket tenant (read-only)

Use only if LIVE already has `itsm.Tickets` rows and owner authorizes selecting sample numbers. Do not invent ticket numbers.

```sql
-- READ-ONLY. LIVE only.
-- Replace ticket numbers with LIVE-owner-provided samples, or omit WHERE to peek recent rows.
SELECT TOP (20)
    t.Id,
    t.TicketNumber,
    t.CompanyId,
    t.AssigneeCode,
    t.RequesterCode,
    t.SupportGroupId
FROM itsm.Tickets AS t
ORDER BY t.Id DESC;
```

If `CompanyId` IS NULL on a ticket → that ticket cannot support tenant-scoped agent-path eligibility tests.

---

### Q9 — Admin-only vs Agent (negative-class probe)

```sql
-- READ-ONLY. LIVE only.
-- Finds Active same-company users who hold ITSMAdmin but not ITSM_Agent
-- (Gate 1 negative class shape). Optional @CompanyId filter.
DECLARE @CompanyId int = NULL;

SELECT
    u.CompanyId,
    u.EmployeeCode,
    u.EmployeeName,
    u.EmployeeStatus
FROM dbo.MST_UserMaster AS u
WHERE u.EmployeeStatus = N'Active'
  AND (@CompanyId IS NULL OR u.CompanyId = @CompanyId)
  AND EXISTS (
        SELECT 1
        FROM dbo.UserRole AS ur
        INNER JOIN dbo.Role AS r ON r.RoleId = ur.RoleId
        WHERE ur.UserId = u.Id
          AND r.RoleKey = N'ITSMAdmin'
  )
  AND NOT EXISTS (
        SELECT 1
        FROM dbo.UserRole AS ur
        INNER JOIN dbo.Role AS r ON r.RoleId = ur.RoleId
        WHERE ur.UserId = u.Id
          AND r.RoleKey = N'ITSM_Agent'
  )
ORDER BY u.CompanyId, u.EmployeeCode;
```

Useful for LIVE smoke negative personas; empty result is not a schema failure.

---

### Q10 — Production-shaped eligibility matrix for owner-named candidates

```sql
-- READ-ONLY. LIVE only.
-- Replace VALUES with LIVE-owner-named EmployeeCodes only.
DECLARE @TicketCompanyId int = /* LIVE-owner-confirmed */;

;WITH Candidates AS (
    SELECT v.EmployeeCode, v.ProposedRole
    FROM (VALUES
        (N'/*CODE1*/', N'EligibleAgentCandidate'),
        (N'/*CODE2*/', N'IneligibleNegativeCandidate')
        -- add rows as owner directs; do not copy UAT codes unless LIVE-confirmed
    ) AS v(EmployeeCode, ProposedRole)
)
SELECT
    c.ProposedRole,
    u.EmployeeCode,
    u.EmployeeName,
    u.EmployeeStatus,
    u.CompanyId,
    CASE WHEN u.CompanyId = @TicketCompanyId THEN N'Y' ELSE N'N' END AS SameCompanyAsTicket,
    CASE WHEN u.EmployeeStatus = N'Active' THEN N'Y' ELSE N'N' END AS IsActiveExactLiteral,
    CASE
        WHEN EXISTS (
            SELECT 1
            FROM dbo.UserRole AS ur
            INNER JOIN dbo.Role AS r ON r.RoleId = ur.RoleId
            WHERE ur.UserId = u.Id AND r.RoleKey = N'ITSM_Agent'
        ) THEN N'Y' ELSE N'N'
    END AS HoldsItsmAgent_OnThisUserRow,
    CASE
        WHEN EXISTS (
            SELECT 1
            FROM dbo.UserRole AS ur
            INNER JOIN dbo.Role AS r ON r.RoleId = ur.RoleId
            WHERE ur.UserId = u.Id AND r.RoleKey = N'ITSMAdmin'
        ) THEN N'Y' ELSE N'N'
    END AS HoldsItsmAdmin_OnThisUserRow,
    CASE
        WHEN u.CompanyId = @TicketCompanyId
         AND u.EmployeeStatus = N'Active'
         AND EXISTS (
            SELECT 1
            FROM dbo.UserRole AS ur
            INNER JOIN dbo.Role AS r ON r.RoleId = ur.RoleId
            WHERE ur.UserId = u.Id AND r.RoleKey = N'ITSM_Agent'
         ) THEN N'ELIGIBLE_AGENT_PATH'
        WHEN u.CompanyId = @TicketCompanyId
         AND u.EmployeeStatus = N'Active'
         AND NOT EXISTS (
            SELECT 1
            FROM dbo.UserRole AS ur
            INNER JOIN dbo.Role AS r ON r.RoleId = ur.RoleId
            WHERE ur.UserId = u.Id AND r.RoleKey = N'ITSM_Agent'
         ) THEN N'ACTIVE_SAME_COMPANY_WITHOUT_ITSM_AGENT'
        ELSE N'NOT_ELIGIBLE_OR_OUT_OF_SCOPE'
    END AS Gate1DecisionAClass
FROM Candidates AS c
LEFT JOIN dbo.MST_UserMaster AS u ON u.EmployeeCode = c.EmployeeCode
ORDER BY c.ProposedRole, u.EmployeeCode;
```

---

## 5. Pass / fail interpretation (DBA)

| Check | Pass condition | Fail / blocker |
|---|---|---|
| Q1 tables | All four objects exist | Any missing |
| Q2 columns | Gate 1 join columns present | Missing `Id` / `UserId` / `RoleKey` / `CompanyId` / `EmployeeStatus` |
| Q3 RoleKey | `ITSM_Agent` exists exactly once (preferred) | Missing `ITSM_Agent` |
| Q4 / Q6 agents | At least one Active agent per go-live `CompanyId` | Zero Active agents for that tenant |
| Q5 duplicates | No duplicate `(UserId, RoleId)` | Report; hygiene risk |
| Q7 duplicates / NULL company | No multi-row EmployeeCode; no NULL CompanyId on agents | Fail-closed risk / unusable agents |
| Fixture / Dev / UAT results | Never reused as LIVE PASS | Any such reuse invalidates LIVE readiness claim |

---

## 6. Explicit non-claims

- This document does **not** authorize LIVE connection, data change, or go-live.  
- Passing these queries does **not** certify application package, IIS, or Phase 1B UAT closure.  
- UAT Gate 1 personas (e.g. AHO489 / AHO445 / CompanyId 1094) are **not** asserted as LIVE facts.  
- Test fixture Role/UserRole DDL is evidence of **code dependency shape only**, not LIVE schema certification.

---

## 7. Suggested DBA return pack

Return as text/CSV artefacts named with instance + database + IST timestamp:

1. Q1–Q3 result sets  
2. Q4 mapping class counts  
3. Q5 (empty or rows)  
4. Q6 Active agent counts by `CompanyId` + detail list for go-live tenant(s)  
5. Q7A/Q7B (and Q7C if personas named)  
6. Executor attestation: instance, database, read-only login type, time
