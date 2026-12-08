# OD-05 Option A — Dual-Mapping UAT Execution Report

**Result:** **PASS** (agent AHO523 beat Group 1; rollback restored; Group 3 fallback verified)  
**Date/time:** 2026-12-04 ~17:56–18:02 IST  
**App:** `http://localhost:53713`  
**DB:** `AnmolDristiDev` @ `MUMANMOAPP01\SQLEXPRESS` / Data Source `115.112.186.71`  
**Operator session:** AHO445 (Kaushik Kumar Majhi)  
**Prep baseline:** `evidence-phase-e-od05-option-a-prep-20261204-175209/`

## Identity gate

| Check | Result |
| --- | --- |
| Localhost DbConn catalog | AnmolDristiDev |
| `@@SERVERNAME` / `DB_NAME()` | `MUMANMOAPP01\SQLEXPRESS` / AnmolDristiDev |
| Before-state vs prep | **MATCH** — proceed |

## Temporary mappings

| Map | Service | New Id | Target | Active after create |
| --- | --- | --- | --- | --- |
| Agent | `SupportMappingAdminService.Add(AHO445, 2, 3, 4, AHO523)` | **11** | AHO523 @ 2/3/4 | Yes |
| Group | `SupportGroupAdminService.SaveMapping(1094, 1, 2, 3, 4, AHO445)` | **2** | Group 1 @ 2/3/4 | Yes |

Pre-create `DispatchService.ResolveDispatch(1094,2,3,4)` → Assignee **AHO523**, SupportGroupId null.

## Ticket

| Field | Value |
| --- | --- |
| TicketNumber | **IR26120014** |
| Id | 100 |
| Requester | AHO445 |
| CompanyId | 1094 |
| Taxonomy | CategoryId 2 / SubCategoryId 3 / ItemId 4 |
| AssigneeCode (DB) | **AHO523** |
| SupportGroupId (DB) | **null** |
| Precedence | **PASS** — agent won over Group 1 |

## Rollback

| Step | Result |
| --- | --- |
| `SupportMappingAdminService.Save(..., 11, AHO523, false)` | OK — Id 11 inactive |
| `SupportGroupAdminService.DeactivateMapping(1094, 2, ...)` | OK — Id 2 inactive |
| Maps 5–10 / Server map Id 1 | Unchanged active |
| Groups 1 & 3 / memberships / Group 3 default | Unchanged |

## Post-rollback fallback

`DispatchService.ResolveDispatch(1094,2,3,4)` → SupportGroupId **3**, assignee empty, IsGroupQueue true.  
**Not** Fail Create. **Not** AHO523.

## Exclusions

No Production/appsuat IIS/DLL/Web.config/source/git mutations. No additional tickets. No Group 1/3 membership or default changes.
