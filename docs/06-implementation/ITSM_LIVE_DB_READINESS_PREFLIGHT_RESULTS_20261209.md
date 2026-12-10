# ITSM LIVE DB Readiness Preflight — Execution Results

**Mode:** Read-only `SELECT` via MCP namespace `user-AnmolDristi-LIVE-Reader`.  
**No DML / DDL / migration / role create / UserRole change.**  
**Source queries:** `docs/06-implementation/ITSM_LIVE_DB_READINESS_PREFLIGHT.md` Q1–Q10.

---

## 0. Execution attestation

| Field | Observed value |
|---|---|
| MCP namespace | `user-AnmolDristi-LIVE-Reader` |
| `@@SERVERNAME` | `MUMANMOAPP01\SQLEXPRESS` |
| `DB_NAME()` | `AnmolDristi` |
| Edition | Express Edition (64-bit) |
| SQL version (test_connection) | Microsoft SQL Server 2019 (RTM) 15.0.2000.5 |
| Login (`SUSER_SNAME` / `ORIGINAL_LOGIN`) | `sa` |
| Execution timestamp (server +05:30) | **2026-12-09 15:26:10 IST** (identity query); follow-on queries through **15:27 IST** |
| Mutating statements | **None** |

### Target-identity caution (owner confirmation required)

Prior Gate 1 documentation treated `MUMANMOAPP01\SQLEXPRESS` as the Dev/SQLEXPRESS surface, not AppSuat/production attestation. This MCP namespace is named LIVE-Reader and the default database is `AnmolDristi` (not `AnmolDristiDev`). **Owner must confirm** that Express `AnmolDristi` on this instance is the intended production LIVE target for ITSM go-live. Results below are facts for **this connected database only**.

---

## 1. Verdict (this database)

**Not ready for ITSM agent-path go-live on observed evidence.**

Primary blockers:

1. **Missing RoleKeys** `ITSM_Agent`, `ITSMAdmin`, `ITSM_Manager` (Q3 empty; no ITSM-named roles in full catalog).
2. **Zero** `ITSM_Agent` UserRole mappings / Active agents (Q4/Q6 empty).
3. **`itsm.Tickets.SupportGroupId` column missing**; **`itsm.MST_SupportGroup` / `MST_SupportGroupMember` tables missing**.
4. **Zero tickets** (`TicketRowTotal = 0`).
5. Q10 eligibility matrix **not executed** — no owner-approved employee codes; RoleKey prerequisite absent anyway.

---

## 2. Result sets

### Q1 — Required tables

| SchemaName | TableName |
|---|---|
| dbo | MST_UserMaster |
| dbo | Role |
| dbo | UserRole |
| itsm | Tickets |

**Status:** PASS (all four present).

---

### Q2 — Required columns

Observed 17 rows. Expected Gate 1 / admin set includes 18 names.

| TABLE_SCHEMA | TABLE_NAME | COLUMN_NAME | DATA_TYPE | IS_NULLABLE | CHARACTER_MAXIMUM_LENGTH |
|---|---|---|---|---|---|
| dbo | MST_UserMaster | CompanyId | int | YES | null |
| dbo | MST_UserMaster | EmployeeCode | varchar | NO | 50 |
| dbo | MST_UserMaster | EmployeeName | varchar | NO | 100 |
| dbo | MST_UserMaster | EmployeeStatus | varchar | YES | 50 |
| dbo | MST_UserMaster | Id | int | NO | null |
| dbo | Role | IsSystem | bit | NO | null |
| dbo | Role | RoleId | int | NO | null |
| dbo | Role | RoleKey | nvarchar | NO | 100 |
| dbo | Role | RoleName | nvarchar | NO | 200 |
| dbo | UserRole | AssignedBy | nvarchar | YES | 200 |
| dbo | UserRole | RoleId | int | NO | null |
| dbo | UserRole | UserId | int | NO | null |
| dbo | UserRole | UserRoleId | int | NO | null |
| itsm | Tickets | AssigneeCode | varchar | YES | 50 |
| itsm | Tickets | CompanyId | int | YES | null |
| itsm | Tickets | RequesterCode | varchar | NO | 50 |
| itsm | Tickets | TicketNumber | varchar | NO | 10 |

**Missing object/column:** `itsm.Tickets.SupportGroupId` — **FAIL / blocker** for group-path / Gate 1 group features.

Targeted confirm: SupportGroupId select returned **empty**.

---

### Q3 — Role catalog (`ITSM_Agent` / `ITSMAdmin` / `ITSM_Manager`)

**Result:** empty (`rowCount: 0`).

**Duplicate RoleKey check (`HAVING COUNT(*) <> 1`):** empty (`rowCount: 0`) — vacuously empty because neither key exists.

**Status:** **FAIL** — `ITSM_Agent` absent (blocker for agent eligibility).

#### Full `dbo.Role` catalog (17 rows; no ITSM keys)

| RoleId | RoleKey | RoleName | IsSystem |
|---|---|---|---|
| 1 | SuperAdmin | SuperAdmin | true |
| 2 | QualityDataSubmitter | QualityDataSubmitter | false |
| 3 | QualityDataApprover | QualityDataApprover | false |
| 4 | QualityDataViewer | QualityDataViewer | false |
| 5 | VaultSuperAdmin | VaultSuperAdmin | true |
| 6 | VaultAdmin | VaultAdmin | true |
| 7 | VaultUser | VaultUser | false |
| 8 | ClaimsAdmin | ClaimsAdmin | true |
| 9 | ClaimsSubmitter | Sales Officer | false |
| 10 | ClaimsApprover | ASM | false |
| 11 | ClaimsAuditor | External Auditor | false |
| 12 | ClaimsProcessor | Anmol Accounts | false |
| 13 | VMS_Admin | VMS Admin | true |
| 14 | VMS_Host | VMS Host | false |
| 15 | VMS_Security | VMS Security | false |
| 16 | QualityAdmin | Quality Admin | true |
| 17 | VMS_Reception | VMS Local Admin | false |

ITSM-like name probe (`RoleKey`/`RoleName` LIKE `%ITSM%` or `%Agent%`): **empty**.

---

### Q4 — `ITSM_Agent` UserRole mappings (inventory + orphans)

**Detail result:** empty.  
**MappingClass aggregates:** empty.

| Finding | Count |
|---|---|
| ORPHAN_USERROLE_NO_USERMASTER | 0 |
| USER_MISSING_COMPANYID | 0 |
| ACTIVE_WITH_ITSM_AGENT | 0 |
| INACTIVE_OR_NONACTIVE_WITH_ITSM_AGENT | 0 |

**Orphan mappings:** none observed (no `ITSM_Agent` mappings at all).  
**Inactive agent assignments:** none observed (no agent assignments at all).

---

### Q5 — Duplicate `(UserId, RoleId)` for ITSM roles

**Result:** empty.

---

### Q6 — Active ITSM agents by company

**Counts:** empty.  
**Detail:** empty.

**No Active `ITSM_Agent` in any CompanyId.**

---

### Q7 — Tenant consistency

#### Q7A — `ITSM_Agent` with NULL `CompanyId`

**Result:** empty.

#### Q7B — Duplicate `EmployeeCode` in `MST_UserMaster`

**Result:** empty (no duplicate codes).

#### Q7C — Per-employee company vs ticket tenant

**Not executed** — requires owner-approved `@EmployeeCode` and ticket/`@TicketCompanyId`.

---

### Q8 — Sample tickets

**Result:** empty (`TOP 20` returned 0 rows).  
Summary count: `TicketRowTotal = 0`.

---

### Q9 — Active `ITSMAdmin` without `ITSM_Agent`

**Result:** empty (expected: `ITSMAdmin` RoleKey also absent).

---

### Q10 — Eligibility matrix

**Status: NOT EXECUTED.**

Reasons:

1. No **owner-approved** employee codes were supplied for LIVE smoke personas.  
2. Even if codes were supplied, `ITSM_Agent` RoleKey is missing, so no candidate can reach `ELIGIBLE_AGENT_PATH`.

**Action required from owner:** name approved LIVE employee codes (eligible + negative) for a chosen `CompanyId` after RoleKey remediation is authorized separately. Do **not** invent or copy UAT codes unless LIVE-confirmed.

---

## 3. LIVE CompanyId values (observed)

From `MST_UserMaster` grouping:

| CompanyId | UserRows | ActiveRows |
|---|---|---|
| NULL | 279 | 247 |
| 0 | 17 | 17 |
| **1094** | **4358** | **4305** |

**Interpretation:** Only `1094` is a populated non-null business tenant on this database. `NULL` and `0` are present but fail closed for Gate 1 company-scoped eligibility (`companyId <= 0` / missing company).

Owner should **confirm** whether go-live tenant is `1094` on this instance.

---

## 4. Related schema notes (read-only extras)

| Check | Result |
|---|---|
| `dbo.Role` row total | 17 |
| `dbo.UserRole` row total | 958 |
| `itsm.Tickets` row total | 0 |
| Distinct non-null user CompanyIds | 2 (`0` and `1094`; plus NULL bucket) |
| `itsm.MST_SupportGroup` | **missing** |
| `itsm.MST_SupportGroupMember` | **missing** |
| `itsm.Tickets.CompanyId` | present |
| `itsm.Tickets.SupportGroupId` | **missing** |
| Observed `itsm` tables (17) | `__MigrationHistory`, `MST_ApprovalConfiguration`, `MST_Category`, `MST_Impact`, `MST_Item`, `MST_Priority`, `MST_PriorityMatrix`, `MST_RequestType`, `MST_SubCategory`, `MST_SupportMapping`, `MST_TicketStatus`, `MST_Urgency`, `TicketApprovals`, `TicketAttachments`, `TicketAuditLog`, `TicketComments`, `Tickets` |

---

## 5. Explicit non-actions

- No role rows created or altered.  
- No UserRole mappings granted or revoked.  
- No schema/migration applied.  
- No remediation authorized by this report.

---

## 6. Owner decisions still needed

1. Confirm MCP target `MUMANMOAPP01\SQLEXPRESS` / `AnmolDristi` (Express) **is** production LIVE for ITSM.  
2. Confirm go-live `CompanyId` (observed candidate: **1094**).  
3. After any authorized RoleKey seed (separate change window), supply **owner-approved** employee codes for Q10 matrix re-run.  
4. Authorize separate schema gap review for `SupportGroupId` / support-group tables vs approved release package.
