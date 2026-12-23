# ITSM Phase 1B — Company-Wide Category-Based Routing Redesign

| | |
| :--- | :--- |
| **Status** | `owner-decisions-confirmed · design-finalised · phase-e-implemented` — R-1…R-6 confirmed; application + migration artefacts prepared for IR/SR UAT; **DB apply / deploy / live UAT create not executed** |
| **Baseline** | `783846816e7c4b8617c743f97be82e576ab73843` (`ITSM Phase 1B: integrate R6 R7 TAT and mobile UAT candidate`) |
| **Environment audited** | UAT reader → `appsuat.anmolindustries.com` data (read-only MCP, snapshot **04-Dec-2026**, revalidated during Phase E) |
| **Scope pages** | `CategoryConfig.aspx`, `SupportGroupConfig.aspx` |
| **UAT pack** | `docs/06-implementation/phase-e-company-wide-routing-uat/` |
| **This document** | Phases A–E. Phase E authorises implementation artefacts only. No database writes, IIS deploy, Pan India activation, or IT HOD roster invention by the implementation agent. |

**Additive conflict notice.** This design **supersedes by intent** the R6 dispatch precedence and Team-Leader-only claim rule recorded in [`docs/itsm-r6-group-assignment-plan.md`](itsm-r6-group-assignment-plan.md). Both documents are retained. Owner decisions R-1…R-6 are **confirmed** for the target redesign. Deployed/HEAD behaviour remains the R6 hybrid (group-first, branch-scoped) until a separately authorised implementation and cutover. Agreement to these routing decisions is **not** permission to execute migration, schema changes, or deployment.

**Additive notice (2026-12-21).** [`docs/itsm_branch_routing_layer_design.md`](itsm_branch_routing_layer_design.md) proposes a branch routing layer in front of the company-wide routing below, which would make the requester-selected service branch a routing input again when a branch-specific mapping exists. This document is unchanged. The requester approved the direction in chat on 2026-12-21; that is not a signed owner decision, and R-1/R-2 above stand as recorded until the owner confirms (`docs/INDEX.md` §8, `C-11`).

---

## 0. Executive verdict

Current routing cannot express company-wide / Pan-India support because:

1. `MST_SupportMapping` is **branch-only** (no `CompanyId`).
2. `MST_SupportGroup` / `MST_SupportGroupMapping` require **CompanyId + BranchId**.
3. `SupportGroupConfig` membership is filtered to the administrator’s **session branch**.
4. Create-time dispatch filters both individual and group mappings by the **requester’s branch**.
5. Completely unmapped tickets are still created as orphan-unowned (`AssigneeCode` and `SupportGroupId` both null). UAT (04-Dec-2026 snapshot) had **32** such tickets.

**Approved target routing rule (owner-confirmed):**

`Category Agent → Category Support Group → Company IT HOD Queue → Fail Create`

Resolved as: company-scoped category hierarchy → most-specific **eligible agent** → most-specific **eligible Support Group** → active **company IT HOD Support Group** (`IsCompanyDefault = 1`) → **fail create** with a clear configuration error. A ticket must **not** be created as an orphan when no valid destination can be resolved. Requester `BranchId` remains on the ticket for location and reporting only; it is **not** used for routing or agent/group eligibility.

**Company default destination:** a company-wide **IT HOD Support Group** queue (not branch-scoped). Do **not** use the inactive Pan India Infra Team shell as the default. Do **not** automatically promote Local UAT Gap R6 Group as the default. Actual IT HOD identity and authorised membership roster remain **outstanding** and must be confirmed before data migration/configuration.

---

## PHASE A — Read-only audit (as-is)

### A.1 Taxonomy (retain unchanged)

| Physical table | UI label | Scope |
| :--- | :--- | :--- |
| `itsm.MST_Category` | Parent Category | Global — no `CompanyId` / `BranchId` |
| `itsm.MST_SubCategory` | Category | Global |
| `itsm.MST_Item` | Sub-Category | Global |

Preserve IDs, parent-child links, `IsActive`, `SortOrder`, ticket FKs, and global catalogue permissions. **Do not** add `CompanyId` to catalogue tables in this redesign.

**UAT active parent categories (no parent named “Infrastructure”):**

| Id | Name | Active |
| ---: | :--- | :---: |
| 1 | Non-SAP Apps | Yes |
| 2 | Software | Yes |
| 3 | Network | Yes |
| 4 | SAP | No |
| 5 | HR Application | No |
| 6 | Server | Yes |
| 7 | Punch | Yes |
| 8 | Storage | Yes |

**Infrastructure business scope (R-5, owner-confirmed):** both **Network** (Parent Category ID 3) and **Server** (Parent Category ID 6) are in scope for future Infrastructure support. Use these existing catalogue nodes; do **not** create or rename an `Infrastructure` parent category in this redesign. Approval of this scope is **not** approval to activate or configure the Pan India Infra Team (see §D.2 / R-5).

### A.2 Current entities

| Entity | Table | Routing dimensions today | Gap vs target |
| :--- | :--- | :--- | :--- |
| `SupportMapping` | `itsm.MST_SupportMapping` | Required `BranchId`; no `CompanyId`; optional taxonomy; `IsBranchDefault` | Must become company-scoped; drop branch from routing; replace branch default with company IT HOD group |
| `SupportGroup` | `itsm.MST_SupportGroup` | Required `CompanyId` + `BranchId` | Drop `BranchId`; add `IsCompanyDefault` for IT HOD queue |
| `SupportGroupMember` | `itsm.MST_SupportGroupMember` | Group FK only; BLL enforces same company **and** same branch | Keep company check; remove branch check |
| `SupportGroupMapping` | `itsm.MST_SupportGroupMapping` | Required `CompanyId` + `BranchId`; Parent/Category only (no Item) | Drop `BranchId`; add optional Item level |
| `Ticket` | `itsm.Tickets` | Snapshots `CompanyId`, `BranchId`, taxonomy, `AssigneeCode`, `SupportGroupId` | Keep `BranchId` for location/reporting; stop using it in dispatch |

**Physical column names (R-6, owner-confirmed).** Requirement language may use clearer business terms in UI/docs. Physical schema and tickets **retain**:

- `CategoryId` → `MST_Category` (Parent Category)
- `SubCategoryId` → `MST_SubCategory` (UI Category)
- `ItemId` → `MST_Item` (UI Sub-Category)

Do **not** rename physical columns or change ticket foreign keys solely to align database terminology with UI terminology.

### A.3 Current dispatch (HEAD) — legacy behaviour

`DispatchService.ResolveDispatch` + `SupportGroupRules.ResolveDispatch` (**legacy / as-deployed**, not target):

1. Active **category-level group** (`SubCategoryId` match) for company **and branch**
2. Active **parent-category group** for company **and branch**
3. Individual Item → SubCategory → Category → **BranchDefault** (branch filter only)
4. Else unassigned (`AssigneeCode` null, `SupportGroupId` null) — create still succeeds

Group win: `AssigneeCode = null`, `SupportGroupId` set.  
Agent win: `AssigneeCode` set, `SupportGroupId` null.

Post-resolve in `TicketService.CreateTicket`: if agent’s `CompanyId` ≠ requester company, assignee is nulled **without** falling through the hierarchy. Agent **active** status is not checked at dispatch.

IR / SR / CR share this dispatch path; approval seeding remains independent (`ApprovalAuthorityRules`).

**Legacy rules explicitly retired in the target model:** branch-default individual fallback; group-before-agent precedence; soft-orphan create; requester-branch filters on agent/group eligibility.

### A.4 Current assignment behaviour

| Action | Who today | Notes |
| :--- | :--- | :--- |
| Claim unassigned mapped individual ticket | Current resolved mapped agent | Via `DispatchService.IsMappedAgent` (still branch-scoped) |
| Claim unassigned group ticket | Any **active group member** (incl. TL) | Matches target; contradicts older R6 plan text (“TL only” — legacy plan text, not target) |
| Assign unassigned group ticket | Any active group member → active member of same group | Reason defaults to `GroupAssign` if blank |
| Reassign **already assigned** ticket | Current assignee only (`CanProcessTicket`) | **Gap:** target allows any active same-group member with mandatory reason |
| Cross-group / cross-company | Denied | Keep |
| Status on assign/claim | Unchanged | Already does **not** force In Progress — keep |
| Admin/Manager role keys | Do not grant claim/assign | Keep |

### A.5 Configuration UI (as-is)

**CategoryConfig.aspx**

- Auth: `ITSM.CategoryConfig.Manage`
- Session requires `WORKMAN`, `USERID`, `BRANCH`
- Support Agent Mapping grid filtered by session branch via `SupportMappingAdminService.GetForBranch`
- Agent picker: active employees in actor’s **company** (already not branch-filtered)

**SupportGroupConfig.aspx**

- Auth: reuses `ITSM.ApprovalConfig.Manage` (no dedicated group key) — **retained for now** (owner-confirmed; see §B.4)
- Session requires `USERID`, `BRANCH`
- Groups / members / mappings scoped to company + session branch
- Member picker: same company **and** same branch — **blocks** Pan India membership today

### A.6 Architecture constraints (verified)

- UI → BLL → EF6 DAL (`ItsmDbContext`); BLL has no `System.Web` in services/rules
- Reads commonly use `AsNoTracking()` + DTO/`Select` projections
- Tenant operations that touch groups already carry `CompanyId`; individual mappings infer company from actor/agent
- .NET Framework 4.8 / VS2015-compatible patterns in tree
- ADR intent still places repositories in DAL; HEAD continues BLL-direct `ItsmDbContext` usage (existing pattern — do not invent a new abstraction layer in this redesign)

---

## PHASE A — UAT mapping conflict inventory (2026-12-04)

Environment: AnmolDristi UAT reader. Counts are observed snapshots, not certified evidence. Snapshot date: **04-Dec-2026**.

### A.7 SupportMappings (8 active rows)

| Id | Branch (PK / name) | Level | Taxonomy | Agent | Agent branch | Active |
| ---: | :--- | :--- | :--- | :--- | :--- | :---: |
| 1 | 4 Corporate North | BranchDefault | — | B0704 Sachin Srivastava | Corporate North | Yes |
| 4 | 6 Corporate East | BranchDefault | — | AHO085 Swarup Ghosh | Corporate East | Yes |
| 5 | 6 Corporate East | Parent | SAP (4) | AHO004 | Corporate East | Yes |
| 6 | 6 Corporate East | Parent | Network (3) | AHO523 | Corporate East | Yes |
| 7 | 6 Corporate East | Parent | HR Application (5) | AHO526 | Corporate East | Yes |
| 8 | 6 Corporate East | Item | HR / Attendance / Zone Wise | BS636 | Hajipur Plant | Yes |
| 9 | 6 Corporate East | Item | Punch / Data In-Out / In | AHO489 | Corporate East | Yes |
| 10 | 6 Corporate East | Item | Storage / NAS / New Shared Storage | AHS1767 | Sales East | Yes |

**Duplicate / conflict findings**

| Finding | Detail | Disposition (owner-confirmed) |
| :--- | :--- | :--- |
| Duplicate branch-default **across branches** | Two active branch defaults, different agents (B0704 vs AHO085) | **R-2:** retire both `IsBranchDefault` records during approved migration (deactivate, do not delete); do not promote either as company-wide default agent |
| Same-node agent conflicts within one branch | None found | — |
| Cross-branch agent already present | Item rows 8 and 10 map Corporate East taxonomy to agents in Hajipur / Sales East | **R-3:** valid under company-wide agent rule; preserve on migrate subject to same-company validation |
| Taxonomy rows only on branch 6 | Corporate North has only a branch default | Branch defaults retired per R-2; taxonomy mappings 5–10 promoted per R-3 |

### A.8 SupportGroups / members / mappings

| Id | Name | CompanyId | BranchId | Active | TL | Active members |
| ---: | :--- | ---: | ---: | :---: | :--- | :--- |
| 1 | Local UAT Gap R6 Group | 1094 | 6 | Yes | AHO523 | AHO523 |
| 2 | Pan India Infra Team | 1094 | 6 | **No** | *(none)* | AHO085 only |

**SupportGroupMappings (1 row)**

| Id | Company | Branch | Level | Taxonomy | Group | Active |
| ---: | ---: | ---: | :--- | :--- | :--- | :---: |
| 1 | 1094 | 6 | Parent | Server (CategoryId 6) | Local UAT Gap R6 Group | Yes |

No conflicting active group mappings at the same company/branch/taxonomy node.

**Pan India proposed roster (eligibility check — do not migrate in this redesign)**

| Code | Name | Status | CompanyId | Branch | Same company as group 1094? | Same branch as group shell (Corporate East)? |
| :--- | :--- | :---: | ---: | :--- | :---: | :---: |
| B0704 | Sachin Srivastava | Active | 1094 | Corporate North | Yes | **No** |
| AHO085 | Swarup Ghosh | Active | 1094 | Corporate East | Yes | Yes (already member of inactive shell) |
| B0718 | Harsh Kumar Tripathi | Active | 1094 | Greater Noida Plant | Yes | **No** |
| S522 | Tinku Kumar Roy | Active | 1094 | Dankuni Staff Plant | Yes | **No** |

Under HEAD rules, B0704 / B0718 / S522 **cannot** be added to the Corporate East group shell. Company-wide membership is a prerequisite for the Pan India scenario.

**Explicit hold:** do **not** activate, remembership, or remap the inactive Pan India Infra Team shell in this phase. R-5 confirms Infrastructure **category scope** only; it does **not** authorise Group ID 2 activation, roster changes, or mappings.

### A.9 Tickets referencing groups / unresolved ownership

| SupportGroupId | Group | Tickets | Unassigned | Non-closed-ish |
| ---: | :--- | ---: | ---: | ---: |
| 1 | Local UAT Gap R6 Group | 3 | 1 | 3 |

Observed tickets: `IR26110018` (In Progress, assigned AHO523), `IR26120009` (New, unassigned), `IR26120010` (New, assigned AHO523). All `CompanyId=1094`, `BranchId=6`, taxonomy Server / Windows.

| Metric | Count |
| :--- | ---: |
| Total tickets | 91 |
| Assigned (`AssigneeCode` set) | 58 |
| Group-unassigned | 1 |
| Orphan unassigned (no assignee, no group) | **32** |

**Preservation requirement (owner-confirmed):** historical ticket `SupportGroupId` / `AssigneeCode` / audit rows must be preserved. Migration must **not** rewrite past routing outcomes. Existing groups with unresolved or active tickets (Local UAT Gap R6 Group) must **not** be deactivated while those tickets remain open. Do **not** silently redirect or overwrite historical ticket references during cutover.

### A.10 Documentation conflicts retained

| Topic | R6 plan / older docs (**legacy**) | HEAD behaviour (**legacy**) | This redesign (**target**) |
| :--- | :--- | :--- | :--- |
| Dispatch precedence | Group before individual | Group before individual | **Agent before group** (owner-confirmed) |
| Claim/assign actors | TL only (R6 plan) | Any active member | Any active member (+ reassign already-assigned within group) |
| Branch in routing | Required | Required | **Removed** from routing model |
| Unmapped create | Soft unassigned | Soft unassigned | **Hard fail** after company IT HOD queue miss — no orphan create |
| Company default | Branch default agents | Branch defaults B0704 / AHO085 | **IT HOD Support Group** (`IsCompanyDefault = 1`) |

---

## PHASE B — Target architecture

### B.1 Entity changes

#### B.1.1 `itsm.MST_SupportMapping` (Support Agent Mapping)

| Column | Target |
| :--- | :--- |
| `Id` | PK (unchanged) |
| `CompanyId` | **Add**, required, tenant key |
| `BranchId` | **Remove from routing model** (drop after migration backfill; see §B.5) |
| `CategoryId` | Parent (`MST_Category`), required for all agent mappings (no branch-default row in target) |
| `SubCategoryId` | Optional UI Category |
| `ItemId` | Optional UI Sub-Category |
| `SupportAgentCode` | Required |
| `IsBranchDefault` | **Retire** (R-2); replaced by company IT HOD **group** default |
| `IsActive` | Keep |
| `CreatedOn` / `ModifiedOn` | Keep |
| `CreatedByCode` / `ModifiedByCode` | **Add** (audit parity with groups) |

**Eligibility on write and resolve:** agent `EmployeeStatus = Active` and `CompanyId` matches mapping company; agent may belong to **any** branch in that company. Cross-company agents are always denied. Cross-branch agents within the same company are valid.

**Uniqueness:** at most one **active** mapping per `(CompanyId, CategoryId, SubCategoryId, ItemId)` node shape:

- Parent: `(CompanyId, CategoryId, SubCategoryId IS NULL, ItemId IS NULL)`
- Category: `(CompanyId, CategoryId, SubCategoryId, ItemId IS NULL)`
- Item: `(CompanyId, CategoryId, SubCategoryId, ItemId)`

Recommend filtered unique indexes (`WHERE IsActive = 1`) plus BLL validation. Do not allow two active agents on the same node.

#### B.1.2 `itsm.MST_SupportGroup`

| Column | Target |
| :--- | :--- |
| `Id` | PK |
| `CompanyId` | Required |
| `BranchId` | **Remove** |
| `Name` | Required; recommend unique active name per company |
| `IsActive` | Keep |
| `IsCompanyDefault` | **Add** bit; at most one active default per `CompanyId` — the **company IT HOD Support Group** queue (R-1) |
| Audit | `CreatedOn`/`By`, `ModifiedOn`/`By` keep |

**Company IT HOD queue (R-1):**

- Unmatched tickets route to this company-wide IT HOD Support Group.
- Represented by `IsCompanyDefault = 1`; maintain at most one active company default group per `CompanyId`.
- Must **not** be branch-scoped.
- The IT HOD and authorised group members can process tickets from this queue.
- Do **not** use inactive Pan India Infra Team (Group ID 2) as the default.
- Do **not** automatically promote Local UAT Gap R6 Group as the default.
- Do **not** invent or hard-code the IT HOD employee identity or membership roster. Actual HOD and authorised members must be confirmed before data migration/configuration (**outstanding business input**).

#### B.1.3 `itsm.MST_SupportGroupMember`

Unchanged shape. Eligibility:

- Active employee
- Same `CompanyId` as group
- **Any** branch within that company (never different companies)
- One active Team Leader per group (existing rule)
- Ordinary members and TL have **equal** claim/assign/reassign rights inside the group

#### B.1.4 `itsm.MST_SupportGroupMapping`

| Column | Target |
| :--- | :--- |
| `CompanyId` | Required |
| `BranchId` | **Remove** |
| `CategoryId` | Parent, required |
| `SubCategoryId` | Optional |
| `ItemId` | **Add**, optional (new Item-level group fallback) |
| `SupportGroupId` | Required; group must be same company and active on write |
| `IsActive` | Keep |
| Audit codes | **Add** `CreatedByCode` / `ModifiedByCode` |

**Uniqueness:** one active mapping per company/taxonomy node (Parent / Category / Item), same shapes as agent mappings. **Never** allow two active group mappings at the same company/category node.

Group target must belong to the same `CompanyId`. Mapping company must equal group company (enforce in BLL; add DB check or trigger only if owner wants belt-and-braces — prefer BLL + filtered unique indexes to stay VS2015/EF6-friendly).

**Interim Server mapping (R-4) and future Pan India conflict:**

- Promote the existing active Server parent-category mapping (Local UAT Gap R6 Group) to company scope, subject to same-company validation.
- Preserve Local UAT Gap R6 Group and its existing ticket references.
- Do **not** deactivate this group while it has unresolved or active tickets.
- Do **not** automatically replace this mapping during the redesign cutover.
- R-5 approves Network and Server as Infrastructure categories for the **future** Pan India Infra Team. Because only one active group mapping is permitted per company/taxonomy node:
  - Local UAT Gap R6 Group remains the **interim** Server fallback after this redesign.
  - When the separate Pan India Infra Team change is approved, the **Server** mapping must be **explicitly replaced or re-scoped** as part of that separate change.
  - Do **not** silently overwrite the existing Server mapping or redirect its tickets.
  - **Network** can receive its future Infrastructure group mapping as a separate approved configuration change (no current Network group mapping conflict in the UAT snapshot).

#### B.1.5 `itsm.Tickets`

No structural change required for routing:

- Continue saving requester `BranchId` for reporting/location
- Continue snapshotting `AssigneeCode` / `SupportGroupId` at create
- Do **not** alter approval requirements or initial status rules
- Do **not** rewrite historical ticket assignment or audit values during migration

### B.2 Deterministic routing service

Single create-time entry point (evolve `DispatchService.ResolveDispatch` / `SupportGroupRules.ResolveDispatch`):

**Inputs:** `companyId`, `categoryId`, `subCategoryId`, `itemId?`  
**Non-inputs for routing:** requester `branchId` (still accepted by create for ticket persistence only).

**Hierarchy specificity:** Item → Category (SubCategory) → Parent Category.

**Global priority (owner-confirmed):**

1. Most-specific eligible **agent** mapping: Item → Category → Parent Category.
2. Most-specific eligible **Support Group** mapping: Item → Category → Parent Category.
3. Active company default **IT HOD Support Group** (`IsCompanyDefault = 1`).
4. **Fail** ticket creation with a clear configuration error.

Agent precedence applies across the whole hierarchy. For example, an eligible Parent Category agent mapping takes priority over a more-specific Item-level group mapping. The resolver must check agent eligibility and continue to the next less-specific hierarchy level when a mapping’s agent is ineligible. The resolver must **not** use requester `BranchId` for routing or agent/group eligibility.

```
1. Load active agent mappings for company covering the ticket hierarchy nodes.
2. Walk Item → Category → Parent:
     - If mapping exists and agent is Active + same CompanyId → AGENT WIN.
     - If mapping exists but agent ineligible (inactive / missing / other company)
       → treat as miss; continue to next less-specific level.
3. If no eligible agent:
     Load active group mappings for company covering the same nodes.
     Walk Item → Category → Parent → first active same-company group → GROUP WIN.
4. If no category group:
     Active company IT HOD default group (IsCompanyDefault=1, IsActive=1) → GROUP WIN.
5. Else → FAIL create with clear routing configuration error.
     Do not insert an orphan ticket.
```

**Outcomes**

| Winner | `AssigneeCode` | `SupportGroupId` |
| :--- | :--- | :--- |
| Agent | Mapped employee | `null` (unless a future explicit requirement says otherwise) |
| Group / IT HOD default group | `null` | Mapped group Id |

**Retired (legacy):** `IsBranchDefault` individual fallback.  
**Retired (legacy):** group-before-agent precedence.  
**Retired (legacy):** soft-orphan create when every destination is unavailable.  
**Unchanged:** approval seeding and initial status (`Pending Approval` vs `New`).

### B.3 Assignment authorization changes

All paths remain transactional with `RowVersion` concurrency and audit in the same transaction (existing transactional audit mechanism).

| Capability | Authorized actor | Rules |
| :--- | :--- | :--- |
| Claim unassigned group ticket | Any active member of that group (incl. TL) | Same company; ticket unassigned; non-terminal |
| Assign unassigned group ticket | Any active member → another active member of **same** group | Preserve `SupportGroupId` |
| Reassign already-assigned group ticket | Any active member of **same** group → another active member | **Require non-empty reason**; preserve `SupportGroupId`; audit |
| Individual mapped claim/reassign | Existing mapped-agent / assignee rules, remapped to company-scoped resolution | Cross-company denied |
| Cross-group assign | Denied | — |
| Global Admin / Manager roles alone | Denied for group assign authority | — |
| Status | No automatic transition to In Progress on claim/assign | — |

**Code gap to close (when implementation is authorised):** `TicketUpdateService.ReassignTicket` today allows group-member assign only when `AssigneeCode` is blank. Extend so that when `SupportGroupId` is set and actor + target are active members of that group, reassignment of an already-assigned ticket is allowed with a mandatory reason.

### B.4 UI changes

#### CategoryConfig.aspx — company-wide routing panels

Auth remains `ITSM.CategoryConfig.Manage`.

Remove signed-in **branch** dependency from both routing panels (session may still exist for other app chrome; routing admin must key off actor **CompanyId**).

**Support Agent Mapping** (refactor existing section)

| Parent Category | Category | Sub-Category | Support Agent | Active | Action |

- Agent dropdown: active employees in company, **any** branch.
- Reject conflicting active mapping at same node.
- Validate agent company on save.
- Use clearer business terminology in labels; physical columns remain `CategoryId` / `SubCategoryId` / `ItemId` (R-6).

**Support Group Fallback Mapping** (new section on same page)

| Parent Category | Category | Sub-Category | Fallback Support Group | Active | Action |

- Group dropdown: active groups for company (branch-agnostic).
- Allow Parent / Category / Item independent mappings.
- One active mapping per node.

Preserve existing catalogue grids and control behaviour where possible.

#### SupportGroupConfig.aspx — company-scoped groups

- Remove branch column / session-branch scoping from group list, create, membership, and mapping admin (category fallback mapping may live primarily on CategoryConfig; SupportGroupConfig can retain group-centric mapping editor if already present — both must write the same company-scoped table).
- Member picker: company-wide active employees.
- Surface / manage **company default** flag for the IT HOD queue (exactly one active default).
- **Permission (owner-confirmed):** retain existing `ITSM.ApprovalConfig.Manage` for now. Do **not** introduce a new permission key as part of this redesign. A separate least-privilege permission review may be undertaken later, outside this change.

### B.5 Migration and rollback design (plan only — no scripts; no target environment authorised)

#### Principles

1. Inventory first (this document §A.7–A.9); **do not** auto-consolidate conflicts; produce a reconciliation report before applying changes.
2. Preserve historical tickets and audit; do not rewrite past `AssigneeCode` / `SupportGroupId`.
3. Do **not** activate or remap inactive **Pan India Infra Team** until a separate owner-approved data/configuration change.
4. Ship schema + code behind a feature flag or coordinated UAT cutover window so create cannot run half-migrated.
5. Owner agreement to R-1…R-6 is **not** authorisation to prepare or execute migration against any environment. A separately named environment authorisation is required before scripts or database work.

#### Proposed migration stages (after separate implementation / migration authorisation)

| Stage | Action | Status after Phase D |
| ---: | :--- | :--- |
| M0 | Take environment backup / export of mapping tables | Requires named-environment authorisation |
| M1 | Add nullable `CompanyId`, audit-by columns, `ItemId` on group mapping, `IsCompanyDefault` | Requires implementation authorisation |
| M2 | Backfill `SupportMapping.CompanyId` from agent authoritative company record; reject/report missing, inactive, ambiguous, cross-company agents | **R-3 confirmed** — reconciliation report required before apply |
| M3 | Reconciliation worksheet: retire branch defaults (R-2); promote valid taxonomy mappings (R-3); promote interim Server group mapping (R-4); ensure IT HOD default group exists (R-1) | Decisions confirmed; execution still blocked |
| M4 | Apply survivors; deactivate losers (`IsActive=0`) rather than delete; do not deactivate employee accounts for retired branch defaults | **R-2 / R-3 confirmed** |
| M5 | Backfill group/mapping company consistency; null-out / drop `BranchId` columns and branch FKs/indexes; replace unique indexes with company-scoped filtered uniques | Requires implementation authorisation |
| M6 | Retire `IsBranchDefault` rows (deactivate); ensure company IT HOD group has `IsCompanyDefault=1` and confirmed membership; do not invent HOD identity | **R-1 / R-2 confirmed**; **HOD roster outstanding** |
| M7 | Deploy BLL/UI that ignores branch in routing and fails closed | Requires implementation + deploy authorisation |
| M8 | Pan India roster + Network/Server Infrastructure fallback mapping (explicit Server replace/re-scope) | **Separate approval** — out of this redesign cutover (R-4 / R-5) |

#### Reconciliation decisions R-1…R-6 (owner-confirmed)

| ID | Decision | Owner-confirmed disposition |
| :--- | :--- | :--- |
| **R-1** | Company default routing destination | **Use a company-wide IT HOD Support Group queue** (`IsCompanyDefault = 1`). At most one active default per `CompanyId`. Not branch-scoped. Do **not** use inactive Pan India Infra Team shell. Do **not** auto-promote Local UAT Gap R6 Group. Actual HOD identity and authorised members must be confirmed before migration/configuration — **outstanding**. |
| **R-2** | Fate of branch defaults B0704 (Corporate North) and AHO085 (Corporate East) | **Retire both** `IsBranchDefault` mapping records during approved migration (deactivate, do not delete). Do **not** promote either as company-wide default agent. Do **not** deactivate either employee account. Future category-mapping or group-membership eligibility assessed independently. Preserve historical ticket assignment and audit values. No branch-based default routing remains in the target design. |
| **R-3** | Existing category agent mappings (UAT Ids 5–10 and other valid active taxonomy mappings) | **Promote all valid existing category mappings to company scope.** Backfill `CompanyId` from mapped employee’s authoritative company record. Require active employee belonging to the same `CompanyId`. Cross-branch agents within the same company are valid. Preserve hierarchy and mapping specificity. Reject/report missing, inactive, ambiguous, and cross-company agents. Do not silently discard or merge. Reconciliation report required before apply. Resolver continues to next less-specific level when a mapped agent is ineligible. |
| **R-4** | Existing Server → Local UAT Gap R6 Group mapping | **Retain as interim company-wide mapping.** Promote subject to same-company validation. Preserve group and ticket references. Do not deactivate group while unresolved/active tickets exist. Do not auto-replace at redesign cutover. Future Pan India Server mapping requires **explicit replace/re-scope** under separate approval; never two active mappings at the same company/category node; never silent overwrite or ticket redirect. Network future mapping is a separate approved configuration change. |
| **R-5** | Infrastructure category scope | **Both Network (Parent ID 3) and Server (Parent ID 6)** are in scope. Use existing catalogue nodes; do not create/rename an `Infrastructure` parent. Future Pan India Infra Team is intended to handle Infrastructure fallback for both. Group ID 2 remains inactive with AHO085 only; do **not** activate, alter roster, or create mappings in this redesign. Final roster, Team Leader, membership, and activation require separately approved data/configuration change. Company-wide membership allows different branches, never different companies. **Approving Network + Server as Infrastructure categories is not approval to activate Group ID 2.** |
| **R-6** | Physical database column names | **Retain** `CategoryId` / `SubCategoryId` / `ItemId`. Use clearer business terminology in UI labels and documentation where appropriate. Do not rename physical columns or change ticket FKs solely for terminology alignment. |

#### Rollback strategy

| Window | Rollback |
| :--- | :--- |
| Before M5 (BranchId still present) | Restore mapping rows from M0 export; drop newly added columns if needed |
| After M5 / code deploy | Redeploy previous application build (`7838468` behaviour); restore `BranchId` columns and indexes from backup tables kept in migration; re-enable branch filters |
| Tickets created under new rules | Remain as created; do not mass-rewrite. New orphan-prevention means failed creates leave no row — safer than old soft-orphan path |

Keep shadow copies `itsm._bak_SupportMapping_*` (naming TBD by DBA) until UAT sign-off + one production cycle. Exact executable SQL is **out of scope** until separate owner authorisation of implementation and a named target environment.

### B.6 Existing mapping conflict report (summary for sign-off)

| Class | UAT result (04-Dec-2026) | Action (owner-confirmed) |
| :--- | :--- | :--- |
| Duplicate agent mappings across branches | Branch defaults only (2 agents, 2 branches) | **R-2:** retire both branch-default records |
| Conflicting agent mappings same node | None | **R-3:** promote Corporate East taxonomy rows (Ids 5–10) subject to eligibility validation + reconciliation report |
| Conflicting group mappings | None | **R-4:** promote Server→Local UAT Gap R6 as interim; future Pan India Server replace/re-scope is separate |
| Tickets referencing groups | 3 on group 1 | Preserve; no historical rewrite |
| Groups with unresolved tickets | Group 1 has open/in-progress work | Block deactivate until drained or explicitly reassigned under separate change |
| Employees branch ≠ proposed company-wide group shell branch | B0704, B0718, S522 | Expected; unblocked only after BranchId removal; Pan India roster still separate |
| Inactive Pan India shell | Present with AHO085 only | **Do not migrate / activate** in this redesign |
| Company default group | None today | **R-1:** create/configure IT HOD queue; HOD identity/roster outstanding |

### B.7 Test strategy

| Layer | Cases |
| :--- | :--- |
| Pure rules (`SupportGroupRules`) | Agent Item > Category > Parent; ineligible agent fall-through; agent Parent beats Item group; group Item > Category > Parent; IT HOD default group; fail when none; company isolation; no BranchId in eligibility |
| Admin services | Reject duplicate active node; reject cross-company agent/group; allow cross-branch same-company member; one default group; one TL |
| CreateTicket | IR/SR/CR same routing; approval flags unchanged; BranchId persisted; fail message when unroutable; no orphan insert |
| Assignment | Member claim; member assign; member reassign-with-reason; deny cross-group; deny role-only; RowVersion conflict; status unchanged |
| Queues | Company-scoped mapped unassigned + group unassigned; requester branch filter optional for display only |
| Regression | Existing group tickets remain visible/claimable by Local UAT Gap R6 Group members after BranchId drop; historical AssigneeCode/SupportGroupId unchanged |
| UAT scenario | After **separate** approval: Pan India Infra Team members across branches can claim Server/Network Infrastructure fallback tickets from any requester branch (requires explicit Server mapping replace/re-scope) |

Do **not** mark PASS unless executed. No test in this document has been executed as part of Phase D design finalisation.

---

## PHASE C — Implementation plan (files + schema)

**Authorisation boundary:** Phase C remains a **plan only**. EF6/entity/schema changes, executable SQL, application implementation, database writes, configuration changes, Pan India activation, and deployment are **not authorised** by Phase D design finalisation.

### C.1 Database schema changes (design list — not executable)

1. `MST_SupportMapping`
   - Add `CompanyId INT NOT NULL` (staged nullable→backfill→NOT NULL)
   - Add `CreatedByCode`, `ModifiedByCode` (nullable varchar(50))
   - Drop `IsBranchDefault` usage; remove column after data retirement (R-2)
   - Drop `BranchId` FK/index/column after backfill
   - Add filtered unique indexes for active Parent/Category/Item nodes per company
2. `MST_SupportGroup`
   - Add `IsCompanyDefault BIT NOT NULL DEFAULT(0)` for IT HOD queue (R-1)
   - Filtered unique: one active default per `CompanyId`
   - Drop `BranchId` FK/index/column
   - Optional: unique active `(CompanyId, Name)`
3. `MST_SupportGroupMapping`
   - Add nullable `ItemId` + FK to `MST_Item`
   - Add audit-by columns
   - Drop `BranchId` FK/index/column
   - Replace company+branch unique indexes with company+taxonomy filtered uniques including Item
4. `MST_SupportGroupMember` — no column change; behaviour change only
5. EF6 migration under `AnmolDristi/ITSM/DAL/Migrations/` + companion idempotent DBA script under `AnmolDristi/Database/` (same dual-path discipline as R6; document any EF-vs-script delta) — **not authorised yet**
6. **No** catalogue table changes (R-5 / R-6)
7. **No** `Web.config` / connection-string changes

### C.2 Exact application files to change (expected)

| Area | Path | Change |
| :--- | :--- | :--- |
| Entities | `AnmolDristi/ITSM/DAL/Entities/SupportMapping.cs` | CompanyId, drop BranchId/IsBranchDefault, audit-by |
| Entities | `AnmolDristi/ITSM/DAL/Entities/SupportGroup.cs` | Drop BranchId; add IsCompanyDefault |
| Entities | `AnmolDristi/ITSM/DAL/Entities/SupportGroupMapping.cs` | Drop BranchId; add ItemId; audit-by |
| Entities | `AnmolDristi/ITSM/DAL/Entities/SupportGroupMember.cs` | Comments only if needed |
| DbContext | `AnmolDristi/ITSM/DAL/ItsmDbContext.cs` | Fluent indexes/FKs if configured |
| Migration | `AnmolDristi/ITSM/DAL/Migrations/<timestamp>_CompanyWideCategoryRouting.cs` (+ Designer/resx) | Schema |
| DBA script | `AnmolDristi/Database/itsm_company_wide_category_routing.sql` | Idempotent companion (after separate authorisation) |
| Rules | `AnmolDristi/ITSM/BLL/SupportGroupRules.cs` | Agent-before-group precedence + eligibility fall-through; row DTOs drop BranchId |
| Dispatch | `AnmolDristi/ITSM/BLL/DispatchService.cs` | Company-only loaders; remove branch filters; fail outcome support |
| Create | `AnmolDristi/ITSM/BLL/TicketService.cs` | Call new resolve; surface config error; keep BranchId persist; harden agent eligibility inside resolve not post-null |
| Agent admin | `AnmolDristi/ITSM/BLL/SupportMappingAdminService.cs` | `GetForCompany` / company writes; conflict checks vs group mappings |
| Group admin | `AnmolDristi/ITSM/BLL/SupportGroupAdminService.cs` | Drop branch parameters; company-wide members; IT HOD default flag; item-level mapping |
| Access | `AnmolDristi/ITSM/BLL/ItsmTicketAccess.cs` | Group checks remain company-scoped (already) |
| Update | `AnmolDristi/ITSM/BLL/TicketUpdateService.cs` | Group member reassign of assigned tickets + required reason |
| Detail/List | `TicketDetailService.cs`, `TicketListService.cs` | Company-scoped mapped-agent resolution for queues/buttons |
| Catalogue admin | `CategoryAdministrationService.cs` | Reference checks must include `SupportGroupMappings` (+ Item) |
| UI | `AnmolDristi/ITSM/UI/CategoryConfig.aspx` (+ `.cs`) | Remove branch gate for routing panels; agent grid columns; new fallback group section |
| UI | `AnmolDristi/ITSM/UI/SupportGroupConfig.aspx` (+ `.cs`) | Remove branch scoping/column; IT HOD default flag; company-wide employee list |
| Tests | Existing SupportGroupRules / dispatch unit tests under ITSM tests tree | Rewrite precedence cases; add fail-closed and eligibility fall-through |
| Docs | This file; optional INDEX entry after further governance update | — |

**Out of scope files:** `Web.config`, catalogue seed data, Pan India activation scripts, approval workflow services (unless a compile break forces signature touch).

### C.3 Implementation sequence (after separate implementation authorisation)

1. Owner has confirmed R-1…R-6 in §B.5 / Phase D (this document). HOD identity/roster still required before M6 data apply.
2. Schema migration only against a **named authorised** environment.
3. Data reconciliation worksheet applied (deactivate, don’t delete); reconciliation report before apply.
4. BLL routing + admin services.
5. UI CategoryConfig + SupportGroupConfig.
6. Assignment reassignment extension.
7. Automated rules tests + controlled UAT create/claim matrix on the authorised environment.
8. Separate change request for Pan India Infra Team activation + Network mapping + explicit Server replace/re-scope.

### C.4 Non-goals (this redesign)

- Introducing `CompanyId` on `MST_Category` / `MST_SubCategory` / `MST_Item`
- Changing IR/SR/CR approval workflows
- Silently consolidating conflicting mappings
- Activating or remapping **Pan India Infra Team**
- Creating/renaming an “Infrastructure” parent
- Treating R-5 Infrastructure scope approval as Pan India activation approval
- Generating or executing SQL without separate named-environment authorisation
- Committing, deploying, or retargeting environments as part of Phase D
- Hard-coding IT HOD employee identity or membership roster
- Historical ticket rewrites or silent Server mapping overwrite

---

## PHASE D — Owner decisions and design finalisation

### D.1 Phase D status (precise)

| Item | Status |
| :--- | :--- |
| Owner decisions R-1 to R-6 | **Confirmed** as specified in the Phase D owner-decision prompt |
| Target routing design | **Approved in principle**, subject to qualifications and future Pan India sequencing documented in this file |
| Design-document finalisation | **Authorised** (this update) |
| Application implementation | **Not authorised** |
| EF6 / entity / schema changes | **Not authorised** |
| Executable SQL or migration scripts | **Not authorised** |
| Database writes or UAT data changes | **Not authorised** |
| Pan India Infra Team activation, membership changes, and mappings | **Not authorised** by this task; separate approval required |
| Deployment or environment changes | **Not authorised** |
| Named target environment for migration preparation | **None authorised** |

Owner agreement to routing decisions must **not** be read as permission to execute migration.

### D.2 Owner-confirmed decision record (R-1…R-6)

| ID | Topic | Confirmed decision | Qualifications / sequencing |
| :--- | :--- | :--- | :--- |
| R-1 | Company default routing | Company-wide **IT HOD Support Group** queue (`IsCompanyDefault = 1`) | HOD identity + authorised roster outstanding before migration/config; not Pan India shell; not auto-promote Local UAT Gap R6 Group; fail create if default unavailable |
| R-2 | Branch defaults B0704 / AHO085 | **Retire both** mapping records (deactivate, keep history) | Do not deactivate employee accounts; no branch-based default remains; future eligibility independent |
| R-3 | Category agent mappings | **Promote** valid existing mappings to company scope | Same-company + active eligibility; reconciliation report before apply; ineligible agents fall through at resolve |
| R-4 | Server → Local UAT Gap R6 Group | **Retain interim** company-wide mapping | Preserve tickets/group; no auto-replace at cutover; future Pan India Server mapping requires explicit replace/re-scope; one active mapping per node |
| R-5 | Infrastructure categories | **Network + Server** in scope for future Infrastructure support | Existing catalogue nodes only; does **not** authorise Group ID 2 activation/roster/mappings |
| R-6 | Physical column names | **Retain** `CategoryId` / `SubCategoryId` / `ItemId` | Clearer UI/docs labels allowed; no FK rename for terminology alone |

### D.3 Outstanding business inputs before data migration

1. **IT HOD identity** for the company default Support Group (CompanyId 1094 / other companies as applicable).
2. **Authorised membership roster** for the IT HOD queue (who may process default-queue tickets), including Team Leader designation under existing one-TL rule.
3. Confirmation that the IT HOD queue name/label for configuration UI is acceptable.
4. Named environment authorisation before any migration preparation or SQL generation.
5. Separate approval package for Pan India Infra Team activation, final roster, Team Leader, Network mapping, and Server mapping replace/re-scope.

### D.4 Interim Server mapping vs future Pan India transition

```
After redesign cutover (authorised later):
  Server (Parent Category ID 6)
    → active group mapping: Local UAT Gap R6 Group  [INTERIM]
  Network (Parent Category ID 3)
    → no Infrastructure group mapping yet
  Company default
    → IT HOD Support Group (IsCompanyDefault = 1)

After separate Pan India change (not authorised here):
  Server mapping must be EXPLICITLY replaced or re-scoped
    → Pan India Infra Team (once activated under that change)
  Network may receive Pan India Infra Team mapping as a separate approved config change
  Never two active mappings at the same company/category node
  Never silent overwrite or historical ticket redirect
```

### D.5 Approval / acknowledgement block

Routing decisions R-1…R-6 are recorded as **owner-confirmed** via the Phase D decision prompt. Formal signature cells below remain available for governance packaging; blank cells mean no wet-ink signature was captured in this document update.

| Role | Name | Signature | Date | Verdict |
| :--- | :--- | :--- | :--- | :--- |
| Business Process Owner | | | | R-1…R-6 confirmed per Phase D prompt |
| ITSM Product Owner | | | | |
| Engineering | | | | Design finalisation only |
| DBA / Ops | | | | No environment authorised |

---

## Appendix — Source anchors (baseline `7838468`)

| Concern | Anchor |
| :--- | :--- |
| Group-first dispatch (**legacy**) | `SupportGroupRules.ResolveDispatch` |
| Branch-filtered loads (**legacy**) | `DispatchService.ResolveDispatch` / `LoadIndividuals` |
| Create soft-unassign on company mismatch (**legacy**) | `TicketService.CreateTicket` (~lines 155–174) |
| Branch session on CategoryConfig (**legacy**) | `CategoryConfig.aspx.cs` `TryReadSessionBranch` |
| Branch member filter (**legacy**) | `SupportGroupAdminService.UpsertMember` |
| Group claim by any member | `TicketUpdateService.TakeOwnership` |
| Assigned reassign assignee-only (**legacy gap**) | `TicketUpdateService.ReassignTicket` |
| R6 plan (superseded by intent; retained) | `docs/itsm-r6-group-assignment-plan.md` |

---

---

## PHASE E — Implementation and IR/SR UAT readiness (working-tree)

| Item | Status |
| :--- | :--- |
| Application implementation (BLL/UI/entities) | Prepared in working tree; Release build produced |
| EF6 migration + DBA script | Artefacts ready; **not applied** |
| Automated SupportGroup / SLA / Approval / Attachment / Reopen tests | Executed locally — see UAT pack evidence register |
| IR/SR controlled UAT on appsuat | Pack ready; **not executed by agent** |
| Database writes / deployment / Pan India / IT HOD create | **Not authorised / not done** |

*End of Phases A–E package. Stop before database execution and deployment.*
