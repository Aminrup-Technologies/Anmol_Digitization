# OD-05 Option A — Before State (Read-Only)

**Captured:** 2026-12-04 ~17:52 IST  
**App:** `http://localhost:53713`  
**DbConn:** Data Source `115.112.186.71`, Initial Catalog **`AnmolDristiDev`**  
**SQL:** `MUMANMOAPP01\SQLEXPRESS` / `AnmolDristiDev` · CompanyId **1094**  
**No mutations in this pack.**

## 1. Identity

| Check | Result |
| --- | --- |
| Localhost DbConn catalog | **AnmolDristiDev** |
| `@@SERVERNAME` / `DB_NAME()` | `MUMANMOAPP01\SQLEXPRESS` / `AnmolDristiDev` |
| Matches owner UAT designation | **PASS** |

## 2. Taxonomy target 2 / 3 / 4

| Level | Id | Name | Active |
| --- | --- | --- | --- |
| Parent Category | 2 | Software | Yes |
| Category (SubCategory) | 3 | Other Applications | (joined; Item active) |
| Item | 4 | Password Reset | Yes |

## 3. Agent mappings (`itsm.MST_SupportMapping`, Co 1094)

### Full company inventory (all rows returned)

| Id | CategoryId | SubCategoryId | ItemId | Agent | IsActive | Notes |
| --- | --- | --- | --- | --- | --- | --- |
| 1 | null | null | null | B0704 | false | Legacy inactive |
| 4 | null | null | null | AHO085 | false | Legacy inactive |
| 5 | 4 | null | null | AHO004 | true | Parent-level |
| 6 | 3 | null | null | AHO523 | true | Network parent |
| 7 | 5 | null | null | AHO526 | true | Parent-level |
| 8 | 5 | 9 | 11 | BS636 | true | Item-level |
| 9 | 7 | 13 | 17 | AHO489 | true | Item-level |
| 10 | 8 | 14 | 18 | AHS1767 | true | Item-level |

### Hierarchy 2 / 3 / 4 specifically

| Query | Result |
| --- | --- |
| Any row with `CategoryId = 2` | **None** |
| Item-level agent map for ItemId 4 | **Does not exist** |
| Category-level agent map for SubCategoryId 3 under Cat 2 | **Does not exist** |
| Parent-level agent map for CategoryId 2 | **Does not exist** |

**Safe to add** a new item-level agent map at 2/3/4 without colliding with an active duplicate node.

## 4. Group mappings (`itsm.MST_SupportGroupMapping`, Co 1094)

| Id | CategoryId | SubCategoryId | ItemId | SupportGroupId | IsActive |
| --- | --- | --- | --- | --- | --- |
| **1** | **6** (Server) | null | null | **1** | true |

| Query | Result |
| --- | --- |
| Item-level group map for ItemId 4 | **Does not exist** |
| Any group map with CategoryId 2 | **None** |
| Parent/category maps affecting Software 2/3/4 | **None** (only Server parent map Id 1) |

**Safe to add** a temporary item-level group map at 2/3/4 → Group 1 without editing map Id 1.

## 5. Groups (must remain structurally unchanged by Option A)

| Id | Name | Active | Company Default | Members |
| --- | --- | --- | --- | --- |
| 1 | Local UAT Gap R6 Group | Yes | No | AHO523 TL only |
| 2 | Pan India Infra Team | No | No | AHO085 (unchanged; out of scope) |
| 3 | IT-HOD Group | Yes | **Yes** | OD-04 roster (do not modify) |

## 6. Agent eligibility

| Code | Name | Status | CompanyID |
| --- | --- | --- | --- |
| AHO523 | Dinabandhu Adhikary | Active | 1094 |

Eligible for `SupportMappingAdminService.Add` (Active + same company).

## 7. Current create behavior for Software / Password Reset (no dual maps yet)

No agent map and no group map at any Software level → dispatch falls through to **company default Group 3 (IT-HOD)**.  
This **supersedes** the pre–OD-04 Fail Create expectation for this leaf.

## 8. Precedence (code)

`SupportGroupRules.ResolveDispatch`: **any eligible agent (item → category → parent) beats every group level**, then company default, then fail create.  
Confirmed in `AnmolDristi/ITSM/BLL/SupportGroupRules.cs`.
