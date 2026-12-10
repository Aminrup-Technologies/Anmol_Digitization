# OD-05 Option A — Dual-Mapping UI Test Plan (Not Executed)

| Field | Value |
| --- | --- |
| Option B | Already **accepted** (code + automated tests) |
| Option A | Additional UI confidence — **prepared only** |
| Feasibility | **PASS** — leaf 2/3/4 has no agent or group maps |

## 1. Proposed temporary configuration

| Element | Value |
| --- | --- |
| Leaf | Software → Other Applications → Password Reset |
| Ids | CategoryId **2**, SubCategoryId **3**, ItemId **4** |
| Temp agent map | Agent **AHO523** at item level 2/3/4 |
| Temp group map | SupportGroupId **1** at item level 2/3/4 |
| Do not touch | Agent maps 1,4–10; Group map Id **1** (Server); Groups 1/2/3 membership/default flags |

## 2. Application services / UI (authorized path)

| Action | UI | Service API |
| --- | --- | --- |
| Add agent map | `CategoryConfig.aspx` → support agent mapping panel → Add | `SupportMappingAdminService.Add(actor, 2, 3, 4, "AHO523")` |
| Deactivate agent map | Same grid → Save with Active unchecked | `SupportMappingAdminService.Save(actor, mappingId, agentCode, isActive: false)` |
| Add group map | `CategoryConfig.aspx` → group fallback panel → Save Mapping | `SupportGroupAdminService.SaveMapping(1094, supportGroupId: 1, categoryId: 2, subCategoryId: 3, itemId: 4, actor)` |
| Deactivate group map | Group mappings grid → Deactivate | `SupportGroupAdminService.DeactivateMapping(1094, mappingId, actor)` |
| Permission | `ITSM.ApprovalConfig.Manage` (and group panel gate on CategoryConfig) | Session USERID/BRANCH |

**Do not** insert/update/delete via raw SQL.

After each Add/SaveMapping, **read back and record the new row Id(s)** — `Add` does not return the IDENTITY in `CatalogSaveResult`.

## 3. Expected routing during dual-map window

| Input | Expected |
| --- | --- |
| Create IR: Software / Other Applications / Password Reset | `AssigneeCode = AHO523`, `SupportGroupId = NULL` |
| Must not | Assign to Group 1 queue / leave unassigned to group |
| Why | Global agent precedence over group mapping (and over company default) |

## 4. Exact UI execution steps (when authorized)

### A. Config actor (e.g. AHO445)

1. Sign in at `http://localhost:53713/login.aspx`.
2. Open **Category Config**.
3. Capture screenshot of agent + group mapping grids (before).
4. Add **agent** mapping: Parent Software → Category Other Applications → Sub-Category Password Reset → Agent AHO523 → Save. Record new agent map **Id = A**.
5. Add **group** mapping: same taxonomy → Group **Local UAT Gap R6 Group (Id 1)** → Save. Record new group map **Id = G**.
6. Confirm Server group map Id 1 still CategoryId 6 only; Groups 1 and 3 unchanged.

### B. Ticket create (authorized requester)

1. Sign in (or Switch User) as authorized requester.
2. **Create Ticket** → IR → Software / Other Applications / Password Reset.
3. Capture ticket number / Id.
4. Open Ticket Detail: assert assignee **AHO523**; Support Group empty/null.
5. Capture TicketAuditLog Created (and any assignment audit) via UI + read-only DB.
6. Do **not** process/close unless separately authorized.

### C. Rollback then verify

Follow `od05_rollback_plan.md`. Then optional create attempt for same leaf → expect route to **IT-HOD Group 3** (company default), **not** Fail Create and **not** AHO523.

## 5. Audit records expected

| Event | Expected evidence |
| --- | --- |
| Agent map add | New `MST_SupportMapping` row; UI “Support agent mapping saved.”; `CreatedByCode`/`ModifiedByCode` = config actor |
| Group map add | New `MST_SupportGroupMapping` row; UI “Support group fallback mapping saved.”; actor codes on row |
| Ticket create | Ticket row CompanyId 1094; AssigneeCode AHO523; SupportGroupId null; TicketAuditLog Created |
| Agent map deactivate | Mapping Id A `IsActive=0`; UI save message |
| Group map deactivate | Mapping Id G `IsActive=0`; UI deactivate message |

## 6. Risks / impact boundary

| Risk | Mitigation |
| --- | --- |
| Software Password Reset temporarily agent-routed | Short window; rollback immediately after one create |
| Accidental edit of Server map Id 1 | Only add item-level 2/3/4; never open Server mapping for edit |
| Confusion with company default Group 3 | During dual maps agent still wins; after rollback expect Group 3, not Fail Create |
| Leaving dual maps active | Gate: zero active maps for CategoryId 2 / ItemId 4 before close |
| Touching Group 1 / Group 3 | Option A must not change membership or IsCompanyDefault |

## 7. Stop

**No mapping mutation and no ticket create in this preparation pack.**
