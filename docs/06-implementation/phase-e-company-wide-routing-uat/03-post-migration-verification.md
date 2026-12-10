# Post-migration verification checklist (operator)

Run **after** applying `itsm_company_wide_category_routing.sql` on authorised UAT. Do not mark PASS until observed.

## Additive conflict notice — company default (D1 / D2)

The §Data block below still says **“No company default yet”** / expect **0** rows for
`IsCompanyDefault = 1`. That text is a **pre–OD-04** checkpoint and is **stale**
relative to UAT (`Group 3 IT-HOD Group` is Active + company default).

| Source | Claim |
| --- | --- |
| This file §Data (below) | Expect 0 company-default groups |
| OD-04 execution + formal prep baseline | Group 3 is company default |
| Owner **D2** (2026-12-05) | Retain Group 3 as active company default; UAT-06 Fail Create superseded by UAT-05 |

**Decision pending for D1 doc rewrite** — both sides kept; do not silently delete the
historical expectation. Operators following **current** formal UAT must use
`TESTER-CHECKLIST-IR-SR.md` (UAT-05 → SupportGroupId **3**), not the Fail Create
line under §Application smoke below.

## Schema

- [ ] `MST_SupportMapping.CompanyId` exists and is NOT NULL
- [ ] `MST_SupportGroup.IsCompanyDefault` exists (default 0)
- [ ] `MST_SupportGroupMapping.ItemId` nullable column exists
- [ ] `BranchId` nullable on SupportMapping / SupportGroup / SupportGroupMapping
- [ ] Filtered unique indexes for company Parent/Category/Item agent and group nodes present
- [ ] `UIX_MST_SupportGroup_OneActiveCompanyDefault` present
- [ ] Backup tables `itsm._bak_*_20261204` exist and row counts match pre-apply

## Data

```sql
-- Branch defaults retired
SELECT Id, SupportAgentCode, IsBranchDefault, IsActive
FROM itsm.MST_SupportMapping WHERE Id IN (1,4);
-- Expect IsActive = 0 for both; employees B0704/AHO085 still Active in MST_UserMaster

-- Taxonomy mappings promoted
SELECT Id, CompanyId, CategoryId, SubCategoryId, ItemId, SupportAgentCode, IsActive
FROM itsm.MST_SupportMapping WHERE Id BETWEEN 5 AND 10;
-- Expect CompanyId = 1094, IsActive = 1

-- Group 1 / Server mapping preserved
SELECT * FROM itsm.MST_SupportGroup WHERE Id IN (1,2);
SELECT * FROM itsm.MST_SupportGroupMapping WHERE Id = 1;
SELECT TicketNumber, AssigneeCode, SupportGroupId, BranchId
FROM itsm.Tickets WHERE SupportGroupId = 1;
-- Expect Group 2 still inactive; three historical tickets unchanged

-- No company default yet  (HISTORICAL checkpoint — see additive notice above)
SELECT Id, Name FROM itsm.MST_SupportGroup
WHERE CompanyId = 1094 AND IsActive = 1 AND IsCompanyDefault = 1;
-- Historical expect: 0 rows until HOD roster configured
-- Current UAT (post OD-04 / D2): expect Group 3 IT-HOD Group (do not clear)
```

## Application smoke (after deploy)

- [ ] CategoryConfig opens; mappings listed company-wide (no branch-default UI)
- [ ] SupportGroupConfig lists Group 1; company-default control present but unset *(historical — post OD-04 Group 3 is set; D2 retains it)*
- [ ] Create IR Storage/NAS/New Shared Storage → AHS1767
- [ ] Create SR Server → SupportGroupId 1, Assignee null
- [ ] Create under Non-SAP Apps/Printer with no default → clear error, no ticket row *(historical Fail Create — **superseded by D2 / formal UAT-05** while Group 3 default remains)*
