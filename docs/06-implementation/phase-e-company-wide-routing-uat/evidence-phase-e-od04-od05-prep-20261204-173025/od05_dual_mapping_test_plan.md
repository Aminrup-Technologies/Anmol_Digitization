# OD-05 — Option A Dual-Mapping UI Test Plan (Not Executed)

| Field | Value |
| --- | --- |
| Option B | **Accepted** by owner (code + `ItsmSupportGroupTests`) |
| Option A | Additional confidence — **prepared only** |
| Execution | **NOT PERFORMED** |

## Feasibility

**Feasible** on a currently unmapped Software item leaf. No dual agent+group leaf exists today; temporary maps can be added on Software Password Reset without touching Network/Server/Punch/Storage production-like maps.

## Baseline mapping state (Co 1094, read-only)

Active agent maps: Ids 5–10 (SAP inactive cat, Network parent, HR App, Punch item, Storage item).  
Active group maps: Id **1** only — Server parent (CategoryId 6) → SupportGroupId **1**.  
Software (CategoryId **2**) / Non-SAP Apps (CategoryId **1**): **no** agent map, **no** group map → Fail Create (OD-07 PASS).

## Proposed temporary test mapping

| Element | Value |
| --- | --- |
| Leaf | Software → Other Applications → **Password Reset** |
| CategoryId / SubCategoryId / ItemId | **2 / 3 / 4** |
| Temp agent map | CompanyId 1094; Cat 2; Sub 3; Item 4; `SupportAgentCode=AHO523`; IsActive=1 |
| Temp group map | CompanyId 1094; Cat 2; Sub 3; Item 4; `SupportGroupId=1`; IsActive=1 |
| Why this leaf | Currently empty; OD-07 already used Software Fail Create; restore returns Fail Create |
| Why Group 1 as group target | Existing active group; used only as losing side for precedence — not as IT-HOD |
| Why AHO523 as agent | Active Co 1094; known eligible agent from prior UAT |

**Expected create result:** `AssigneeCode=AHO523`, `SupportGroupId=NULL` (agent wins globally over group).  
**Must not** route to Group 1 queue for this leaf while both maps active.

## Test prerequisites (when authorized)

| Item | Requirement |
| --- | --- |
| Change ticket | Explicit authorize temp dual maps + rollback window |
| Actor | Controlled requester with Create Ticket (e.g. AHO445) |
| Config actor | User authorized for Support Mapping / Support Group Mapping admin |
| Timing | Prefer **before** OD-04 `IsCompanyDefault` goes live (keeps rollback = Fail Create) |
| Ticket | One IR create only after maps inserted; do not leave ticket open if not needed |

## Audit / evidence to collect

1. Screenshots: mapping admin before/after; CreateTicket; TicketDetail assignee.
2. Read-only DB: new map row Ids; ticket AssigneeCode / SupportGroupId / CompanyId.
3. TicketAuditLog Created row.
4. Post-rollback: Software Password Reset create fails again (Fail Create message) **or** matches restored policy.
5. Confirm Server map Id 1 and Group 1 membership unchanged.

## Proposed apply path (prefer UI; SQL only if owner mandates)

Prefer Category/Support Mapping admin UI so IDs and validation run through `SupportMappingAdminService` / group mapping admin.

If SQL is later authorized, capture generated Ids then rollback by Id — **do not run SQL in this pack.** Illustrative shape only:

```sql
-- PROPOSED ONLY — DO NOT EXECUTE WITHOUT OWNER AUTH
-- INSERT agent item map (2,3,4) -> AHO523
-- INSERT group item map (2,3,4) -> SupportGroupId 1
-- After test: DELETE or IsActive=0 those rows by captured Id
```

## Exact rollback / restoration

1. Deactivate or delete **only** the temporary agent map and temporary group map for ItemId 4 (captured Ids).
2. Do **not** touch map Id 1 (Server) or agent maps 5–10.
3. Verification queries (read-only after rollback):

```sql
-- PROPOSED verification — run read-only after rollback
SELECT Id, CategoryId, SubCategoryId, ItemId, SupportAgentCode, IsActive
FROM AnmolDristiDev.itsm.MST_SupportMapping
WHERE CompanyId = 1094 AND CategoryId = 2 AND ItemId = 4;

SELECT Id, CategoryId, SubCategoryId, ItemId, SupportGroupId, IsActive
FROM AnmolDristiDev.itsm.MST_SupportGroupMapping
WHERE CompanyId = 1094 AND CategoryId = 2 AND ItemId = 4;

-- Expect: zero active rows for both
```

4. Optional UI: attempt Software → Password Reset create → expect Fail Create (while no company default).

## Risk and impact boundary

| Risk | Mitigation |
| --- | --- |
| Software Password Reset temporarily assignable during window | Short change window; announce; rollback immediately after one create |
| Accidental edit of Server group map | Never open Server mapping for edit; rollback script Ids only |
| Confusion with OD-04 HOD default | Run Option A **before** setting IsCompanyDefault, or retest Fail Create vs HOD after OD-04 |
| Leaving dual maps active | Checklist gate: zero active Software item maps before close |

## Authorization required before execution

1. Owner change ticket for temporary dual maps on ItemId 4.  
2. Authorize one IR create for evidence.  
3. Authorize rollback and post-rollback Fail Create check.  
4. Confirm Option A still desired given Option B already accepted.

**Stop:** no inserts/updates/deletes performed in this pack.
