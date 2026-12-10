# OD-05 Option A — Rollback Plan (Not Executed)

Goal: restore mapping state to the **exact before-state** in `od05_before_state.md`.

## Principles

- Deactivate **only** the temporary rows created for this test (captured Ids **A** and **G**).
- Do **not** broad-delete; do **not** wildcard `UPDATE`.
- Do **not** modify agent maps 1, 4–10.
- Do **not** modify group map Id **1** (Server → Group 1).
- Do **not** change Groups 1 or 3 (membership / active / company default).

## Preferred rollback (UI / services)

1. On Category Config agent grid: locate mapping **Id A** (2/3/4 → AHO523) → set Active = unchecked → Save  
   → `SupportMappingAdminService.Save(actor, A, "AHO523", isActive: false)`.
2. On group fallback grid: locate mapping **Id G** (2/3/4 → Group 1) → Deactivate  
   → `SupportGroupAdminService.DeactivateMapping(1094, G, actor)`.
3. If a service call fails, **stop** and report; do not improvise SQL deletes.

## Post-rollback verification queries (read-only)

```sql
-- Expect: no active (and preferably no) item maps for Software Password Reset
SELECT Id, CategoryId, SubCategoryId, ItemId, SupportAgentCode, IsActive
FROM itsm.MST_SupportMapping
WHERE CompanyId = 1094 AND CategoryId = 2;

SELECT Id, CategoryId, SubCategoryId, ItemId, SupportGroupId, IsActive
FROM itsm.MST_SupportGroupMapping
WHERE CompanyId = 1094 AND CategoryId = 2;

-- Server group map unchanged
SELECT Id, CategoryId, SubCategoryId, ItemId, SupportGroupId, IsActive
FROM itsm.MST_SupportGroupMapping
WHERE Id = 1;

-- Groups 1 and 3 unchanged
SELECT Id, Name, IsActive, IsCompanyDefault
FROM itsm.MST_SupportGroup
WHERE Id IN (1, 3);

SELECT SupportGroupId, EmployeeCode, IsTeamLeader, IsActive
FROM itsm.MST_SupportGroupMember
WHERE SupportGroupId IN (1, 3)
ORDER BY SupportGroupId, EmployeeCode;
```

### Success criteria vs before-state

| Check | Pass if |
| --- | --- |
| Active agent maps for CategoryId 2 | **Zero** |
| Active group maps for CategoryId 2 | **Zero** |
| Group map Id 1 | Still Cat 6 / Group 1 / Active |
| Active agent maps 5–10 | Unchanged set |
| Group 1 | Active, non-default, member AHO523 TL only |
| Group 3 | Active, **IsCompanyDefault = true**, OD-04 membership intact |

## Post-rollback create behavior (optional check)

With dual maps removed and OD-04 complete:

- Software / Password Reset create should resolve to **SupportGroupId = 3** (IT-HOD company default), assignee null.
- **Not** Fail Create (that applied only before company default existed).
- **Not** AHO523.

Authorize that optional create separately if desired.

## If temporary maps were never created

No rollback actions — before-state already current.
