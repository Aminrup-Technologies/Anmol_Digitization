# OD-04 — SupportGroup Assessment (Read-Only)

CompanyId **1094** · AnmolDristiDev · inspection only · no mutations.

## 1. Existing SupportGroup records

| Id | Name | IsActive | IsCompanyDefault | Notes |
| --- | --- | --- | --- | --- |
| 1 | Local UAT Gap R6 Group | true | false | Used by Server parent group map Id 1 — **do not repurpose** |
| 2 | Pan India Infra Team | false | false | **Do not activate** |

No other SupportGroup rows for CompanyId 1094.

## 2. Existing memberships

| Member Id | SupportGroupId | EmployeeCode | IsTeamLeader | IsActive |
| --- | --- | --- | --- | --- |
| 1 | 1 | AHO523 | true | true |
| 2 | 2 | AHO085 | false | true |

Neither group contains the intended IT-HOD set `{AHO445, B0704, AHO004, AHO523}`.  
No group is named IT-HOD / IT HOD. **No existing group demonstrably represents the IT-HOD Group.**

## 3. Company-default uniqueness

Index `UIX_MST_SupportGroup_OneActiveCompanyDefault`:

- Unique on `CompanyId`
- Filter: `([IsActive]=(1) AND [IsCompanyDefault]=(1))`

**Constraint:** at most **one** active company-default group per company. Currently zero defaults → room for one when authorized. Application also clears/guards competing defaults in `SupportGroupAdminService`.

## 4. Intended roster vs employee master

Owner-approved intent:

| Role | EmpCodes |
| --- | --- |
| IT HOD | AHO445 |
| Direct reports (owner) | B0704, AHO004, AHO523 |
| Membership | AHO445 + those three |
| Business owner | AHO540 |

Read-only `dbo.MST_UserMaster` (Co 1094):

| EmpCode | Name | Status | CompanyId | ReportingManagerCode |
| --- | --- | --- | --- | --- |
| AHO445 | Kaushik Kumar Majhi | Active | 1094 | **AHO540** |
| AHO004 | Navin Chadda | Active | 1094 | **AHO540** |
| AHO523 | Dinabandhu Adhikary | Active | 1094 | **AHO540** |
| B0704 | Sachin Srivastava | Active | 1094 | **AHO540** |
| AHO540 | Subrat Kumar Patra | Active | 1094 | D006 |

Who actually reports to **AHO445** (HR):

| EmpCode | Name | Status |
| --- | --- | --- |
| AHO539 | Ayushi Jaiswal | Active |

### Discrepancies

| Check | Result |
| --- | --- |
| All intended members Active / Co 1094 | **PASS** |
| AHO445 not duplicated as a “direct report” in owner list | **PASS** (list construction) |
| B0704 / AHO004 / AHO523 have `ReportingManagerCode = AHO445` | **FAIL** — all report to **AHO540** |
| AHO445 is manager of those three in HR | **FAIL** — AHO445 also reports to AHO540 |
| HR direct reports of AHO445 include owner list | **FAIL** — only **AHO539** reports to AHO445 |

**Interpretation:** Owner membership is an **explicit roster** that does **not** match HR ReportingManagerCode for “direct reports of AHO445.” Before creating the IT-HOD Group, owner must either:

1. Confirm explicit roster override (membership = AHO445, B0704, AHO004, AHO523 despite HR), **or**
2. Correct the roster to HR direct reports of AHO445 (currently AHO539 + any others), **or**
3. Re-designate HOD EmpCode if IT HOD is meant to be someone else in HR.

Missing/inactive among intended codes: **none** (all Active).

## 5. Recommendation

**Create a dedicated IT-HOD SupportGroup** — do **not** reuse Group 1 or Group 2.

| Why not Group 1 | Server company-wide routing target; membership is only AHO523 TL; name is UAT Gap R6 |
| Why not Group 2 | Inactive Pan India Infra; prior Phase E constraint; member AHO085 ≠ IT-HOD roster |

### How the new Id is generated (do not invent Id)

Use established app path `SupportGroupAdminService.CreateGroup(companyId, name, actorCode)` (Support Group Config UI):

1. Inserts `MST_SupportGroup` with `CompanyId=1094`, name e.g. `IT-HOD Group`, `IsActive=false`, `IsCompanyDefault=false`, `BranchId=null`.
2. SQL Server **IDENTITY** assigns `Id` — capture returned `group.Id` from `SupportGroupAdminResult.Ok(group.Id)`.
3. Subsequent **authorized** steps (separate change ticket): add members (exactly one active Team Leader — recommend **AHO445** as TL), activate group, then set `IsCompanyDefault=true` only after membership validated.

**No Id is proposed here.** Do not hard-code the next identity value.

## 6. Proposed reversible configuration plan (NOT EXECUTED)

Requires separate owner authorization after roster discrepancy resolution:

1. CreateGroup name `IT-HOD Group` → record new Id.
2. Add members AHO445 (TL), B0704, AHO004, AHO523 (active) — if owner confirms explicit roster.
3. Activate group (requires active TL).
4. Set `IsCompanyDefault=true` for that group only (index enforces one active default).
5. UAT: create IR on unmapped category (e.g. Software) → expect `SupportGroupId` = new Id, assignee null.
6. Rollback: clear `IsCompanyDefault` → deactivate or leave inactive → re-verify Software Fail Create (or prior semantics).

**This pack performed none of steps 1–6.**
