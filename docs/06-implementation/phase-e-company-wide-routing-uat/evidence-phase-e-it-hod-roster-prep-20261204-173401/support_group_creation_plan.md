# Support Group Creation Plan (NOT EXECUTED)

CompanyId **1094**. Preparation only — no CreateGroup / UpsertMember / SetGroupActive / SetCompanyDefault calls were made.

## 1. Service capability summary

| Capability | Location | Supports proposed sequence? |
| --- | --- | --- |
| Create dedicated group | `SupportGroupAdminService.CreateGroup` | **Yes** — IDENTITY `Id`; starts `IsActive=false`, `IsCompanyDefault=false`, `BranchId=null` |
| Add / update members | `UpsertMember` | **Yes** — company match, Active status, single active Team Leader |
| Activate group | `SetGroupActive` | **Yes** — requires active TL when activating |
| Designate company default | `SetCompanyDefault` | **Yes** — clears other defaults first; requires group active |
| One active default | DB `UIX_MST_SupportGroup_OneActiveCompanyDefault` + service guards | **Yes** |
| UI surface | `ITSM/UI/SupportGroupConfig.aspx` | **Yes** |

Do **not** reuse Group 1 or Group 2. Do **not** invent or hardcode the new Id.

## 2. Authorization and permissions

| Gate | Requirement |
| --- | --- |
| Session | `USERID` and `BRANCH` present (login gate; BRANCH not used for company scope) |
| Permission | `ITSM.ApprovalConfig.Manage` (`RequirePermission` on every mutating click) |
| Actor | Session employee code written to `CreatedByCode` / `ModifiedByCode` |

Recommended actor for evidence: an account that already holds `ITSM.ApprovalConfig.Manage` on the target host (localhost / appsuat as authorized). Prefer business owner **AHO540** if that account has the permission; otherwise an ITSMAdmin with that key, recording the actor code in evidence.

## 3. Transaction and audit behavior

- Each public method opens its own EF transaction (`BeginTransaction` → `SaveChanges` → `Commit`).
- There is **no single multi-step transaction** spanning create → members → activate → default. Order matters; verify after each step.
- Group audit fields: `CreatedOn`/`CreatedByCode`, `ModifiedOn`/`ModifiedByCode`.
- Member rows: `CreatedOn`, `ModifiedOn` (no separate member actor column beyond group `ModifiedByCode` after upsert).
- No `TicketAuditLog` entries for group admin — capture UI messages, returned Ids, and read-back queries as evidence.

## 4. Exact proposed operation sequence

**Do not execute until owner authorizes.** Capture returned Ids at each success.

### Step A — Create group (inactive, non-default)

Via Support Group Config → Create Group, or:

```text
SupportGroupAdminService.CreateGroup(
    companyId: 1094,
    name: "IT-HOD Group",   // exact display name pending owner confirm if different
    actorCode: <authorized>)
```

Expected:

- Success; `result.Id` = **SQL IDENTITY value** (record it; never invent).
- Row: `CompanyId=1094`, `IsActive=0`, `IsCompanyDefault=0`, `BranchId=NULL`.

### Step B — Add five approved members

Exactly one active Team Leader. Recommend **AHO540** as TL (IT HOD).

| Order | EmployeeCode | IsTeamLeader | IsActive |
| --- | --- | --- | --- |
| 1 | AHO540 | **true** | true |
| 2 | AHO445 | false | true |
| 3 | B0704 | false | true |
| 4 | AHO004 | false | true |
| 5 | AHO523 | false | true |

Each call:

```text
UpsertMember(1094, <newGroupId>, <code>, isTeamLeader, isActive: true, actorCode)
```

Do not add AHO539 or any other code without a new owner decision.

### Step C — Activate the group

```text
SetGroupActive(1094, <newGroupId>, isActive: true, actorCode)
```

Requires active TL (AHO540). Leaves Groups 1 and 2 untouched.

### Step D — Designate Company Default

```text
SetCompanyDefault(1094, <newGroupId>, isDefault: true, actorCode)
```

Requires group already active. Clears any other company default flags first (currently none). Index enforces at most one active default.

### Step E — Verify (read-only after mutations)

Proposed verification queries (execute only after authorized mutation window):

```sql
-- New group + default
SELECT Id, Name, CompanyId, IsActive, IsCompanyDefault, CreatedByCode, CreatedOn
FROM itsm.MST_SupportGroup
WHERE CompanyId = 1094
ORDER BY Id;

-- Membership of the new group only
SELECT Id, SupportGroupId, EmployeeCode, IsTeamLeader, IsActive
FROM itsm.MST_SupportGroupMember
WHERE SupportGroupId = <newGroupId>
ORDER BY IsTeamLeader DESC, EmployeeCode;

-- Groups 1 and 2 must match pre-change snapshot
SELECT Id, Name, IsActive, IsCompanyDefault
FROM itsm.MST_SupportGroup
WHERE Id IN (1, 2);

SELECT SupportGroupId, EmployeeCode, IsTeamLeader, IsActive
FROM itsm.MST_SupportGroupMember
WHERE SupportGroupId IN (1, 2)
ORDER BY SupportGroupId, Id;
```

Expected membership set exactly: `{AHO540 TL, AHO445, B0704, AHO004, AHO523}` all active.  
Group 1 remains active / non-default / member AHO523 TL.  
Group 2 remains inactive / non-default / member AHO085.

### Step F — Optional post-default routing smoke (separate authorization)

Unmapped category create (e.g. Software item with Fail Create today) should resolve to the new default group with null agent assignee per `SupportGroupRules.ResolveDispatch`. **Not part of this prep pack.** Requires explicit ticket-create authorization.

## 5. Pre-change baseline to preserve

| Id | Name | IsActive | IsCompanyDefault | Members |
| --- | --- | --- | --- | --- |
| 1 | Local UAT Gap R6 Group | true | false | AHO523 TL |
| 2 | Pan India Infra Team | false | false | AHO085 |

Active company defaults before create: **zero**.

## 6. Prerequisites and risks

| Item | Status / note |
| --- | --- |
| Roster vs HR | **Resolved** — all five match; no extra reports |
| Permission holder available | Prerequisite — confirm actor has `ITSM.ApprovalConfig.Manage` on target host |
| Target environment named | Prerequisite — owner must name localhost vs appsuat before mutation |
| New Id unknown until CreateGroup | Expected — capture from result |
| Multi-step not atomic | Risk — stop and report if any step fails; do not force default on inactive/incomplete group |
| Company default changes fallback routing | Risk — unmapped tickets begin assigning to IT-HOD Group after Step D |
| Group 1 Server mapping | Impact boundary — leave mapping Id 1 alone; Server still routes to Group 1 |
| OD-05 Option A dual-map | Still planned separately; do not combine with first default designation unless authorized |
| Source / IIS deploy | Not required for config-only group create on an already Phase-E-capable host |

## 7. Authorization required before any mutation

Explicit owner authorization must name:

1. Environment (e.g. AnmolDristiDev via localhost, or appsuat).
2. Approval to **CreateGroup** named IT-HOD Group (or exact approved name).
3. Approval to add the five members with **AHO540 as sole Team Leader** (or alternate TL if specified).
4. Approval to **activate** the new group.
5. Approval to set **IsCompanyDefault = true** on that group only.
6. Confirmation that Groups 1 and 2 must remain unchanged.

Until that authorization is recorded, **stop** — no configuration mutation or UI create.
