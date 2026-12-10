# Company Default Verification

**Status:** Pre-execution only — **IsCompanyDefault not set**.

## Before (read-only, `AnmolDristiDev`, CompanyId 1094)

| Metric | Value |
| --- | --- |
| Active company-default count | **0** |
| Groups with `IsCompanyDefault = 1` (any active state) | **0** (query for IT-HOD name or default returned empty) |
| Group 1 IsCompanyDefault | false |
| Group 2 IsCompanyDefault | false |

Schema note: column `IsCompanyDefault` exists on `itsm.MST_SupportGroup`. EF `__MigrationHistory` does **not** list `202612041200000_CompanyWideCategoryRouting` (T-SQL / cutover path historically used). Index uniqueness for one active default is assumed from prior Phase E migration artefacts; not altered this pack.

## After

**Unchanged** — `SetCompanyDefault` not called.

## Routing mapping baseline (untouched)

| Map type | Active count Co 1094 |
| --- | --- |
| Agent (`MST_SupportMapping`) | 6 |
| Group (`MST_SupportGroupMapping`) | 1 |

No mapping insert/update/delete performed.
