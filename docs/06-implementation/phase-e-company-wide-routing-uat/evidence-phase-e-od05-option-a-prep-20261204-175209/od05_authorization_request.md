# OD-05 Option A — Authorization Request

## Status

**Awaiting owner approval.** Preparation only. No mapping or ticket mutations performed.

## Already accepted

- OD-05 **Option B** (code + automated-test evidence).
- OD-04 IT-HOD Group 3 as company default (complete).

## Requested authorization (explicit)

Please approve or decline each item:

| # | Request | Approve? |
| --- | --- | --- |
| 1 | Temporary **agent** map: Co 1094, taxonomy **2/3/4**, agent **AHO523**, via `SupportMappingAdminService.Add` on localhost Category Config | ☐ |
| 2 | Temporary **group** map: Co 1094, taxonomy **2/3/4**, SupportGroupId **1**, via `SupportGroupAdminService.SaveMapping` | ☐ |
| 3 | One **IR create** on Software / Password Reset to prove assignee **AHO523** (agent beats group) | ☐ |
| 4 | Immediate **rollback** by deactivating only the new map Ids (no other mapping/group changes) | ☐ |
| 5 | Optional post-rollback create expecting **Group 3** company-default route (not Fail Create) | ☐ |
| 6 | Named config actor (default proposal: **AHO445**) and named requester account | ☐ |

## Environment lock

| Item | Value |
| --- | --- |
| App | `http://localhost:53713` only |
| Database | `AnmolDristiDev` @ `115.112.186.71` / `MUMANMOAPP01\SQLEXPRESS` |
| Forbidden | Production, appsuat IIS deploy, Web.config change, SQL bypass, Group 1/3 edits |

## Feasibility summary

| Item | Result |
| --- | --- |
| Leaf 2/3/4 free of agent/group maps | **Yes** |
| AHO523 eligible | **Yes** |
| Group 1 active for losing-side map | **Yes** |
| Precedence agent > group | Confirmed in `SupportGroupRules.ResolveDispatch` |
| Rollback precise by Id | **Yes** (deactivate only temp rows) |

Stop until this register is signed / explicitly authorized in chat.
