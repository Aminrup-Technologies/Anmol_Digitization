# ITSM — Branch Routing Layer on top of Company-Wide Routing (Design)

| | |
| :--- | :--- |
| **Status** | `design-direction-approved-in-chat-2026-12-21 · design-only · build-not-authorised` (requester's chat answer; no signed record exists) |
| **Date** | 2026-12-21 |
| **Baseline** | `77273fb` (`feat(itsm): add read-only Routing Dry Run and share ticket-creation planner`) on `Q3_Oct26_Dec26_AILWorks_AminrupSupport` |
| **Evidence** | Read-only queries against LIVE `AnmolDristi` (MCP `AnmolDristi-LIVE`, 2026-12-21); repository code at the baseline |
| **Build plan** | [`itsm_branch_routing_layer_build_plan.md`](itsm_branch_routing_layer_build_plan.md) |
| **Builds on** | [`itsm_company_wide_category_routing_design.md`](itsm_company_wide_category_routing_design.md) (Phase E, owner decisions R-1…R-6) |
| **Authorises** | Nothing. No schema change, migration, data write, build, or deployment is authorised by this document. |

**Additive conflict notice.** Phase E owner decisions (R-1…R-6, confirmed
2026-12-04, recorded in §D.2 of that document) made routing company-wide, and its
§0 states that the requester `BranchId` "remains on the ticket for location and
reporting only; it is **not** used for routing or agent/group eligibility". R-2
retired the branch default mappings.
This design proposes a **branch layer in front of** that company-wide routing, so
branch becomes a routing input again when — and only when — a branch-specific
mapping exists. Both documents are retained. The Phase E document is not edited
except for a pointer to this one. On 2026-12-21 the requester answered "Approve
the design direction for build planning" (§1.1, O-7). That is a chat answer, not a
signed owner decision, and it does not authorise building or deploying anything;
register entry `C-11` in [`INDEX.md`](INDEX.md) §8 carries the status and still
needs the ITSM business owner's confirmation on the record.

---

## 1. Request (recorded as given)

User, 2026-12-21:

> "We have a scope of User Experience enhancement, We can introduce taxonomy
> against the Branch, It will help the Ticket Creator to select his/her current
> branch and that will route the ticket to the agent mapped with that particular
> branch. Now we can have a config page to set the priority and applicability of
> the taxonomy as of business requirements."

Answers given the same day to the design questions:

| Question | Answer (quoted) |
| --- | --- |
| Reversal of R-1/R-2 | "Keeping the Company-Wide routing can we add a layer for Branch?" |
| Branch the creator can pick | "Defaults to home branch; can pick any active branch of their company" |
| Default precedence | "Branch first: any branch-specific agent/group beats every company-wide mapping, then today's 7 steps" |
| Where the selected branch is stored | "Keep BranchId as home branch; add a new 'ServiceBranchId' column for the selected branch" |
| Deliverable | "Design document only (schema, config page, rules, test plan, migration) for review" |

The first answer is a direction, phrased as a question; it is recorded here, not
treated as sign-off.

### 1.1 Answers to the open decisions (2026-12-21, recorded as given)

The answers repeated the label "O-3" and then shifted by one, so they are matched
here by the question asked, not by the number written.

| Decision | Answer (quoted) | Effect in this document |
| --- | --- | --- |
| O-1 Which branches a company has | "a new master table for ITSM, from the MST_Branch that an admin maintains" | §4.4: new `itsm.MST_CompanyBranch`, admin-maintained |
| O-2 SLA and ticket lists | "home branch for now" | `BranchId` (home) stays the SLA and list-filter branch |
| O-3 Must a branch-mapped agent belong to that branch | "Yes" | §3.2 eligibility rule |
| O-4 Policy per Parent Category | first "Need re-discussion"; then option **B** | §3.3 and §4.5: per request type and Parent Category flag |
| O-5 Permission for the Routing Policy page | first "Need to check existing"; then **Reuse** | §8.2: existing keys, no database change |
| O-6 Service branch change after creation | "Yes, when it get reassigned to another agent from different Branch" | §3.4 |
| O-7 Adoption of the branch layer | "Approve the design direction for build planning" (chat, later the same day) | Status line; `INDEX.md` §8 `C-11` updated; build still not authorised |
| O-8 Company with no enrolled branches | "Hide the dropdown; no service branch; feature stays off" | §3.1 |
| O-9 Take Ownership by a group member of another branch | "No, reassignment only" | §3.4 |
| O-10 Branch group steps | "No, group membership stays company-wide" | §3.2 |

---

## 2. As-is (verified 2026-12-21)

### 2.1 Routing today

`SupportGroupRules.ExplainDispatch` evaluates, first eligible match wins:

1. Agent at Sub-Category (`MST_Item`)
2. Agent at Category (`MST_SubCategory`)
3. Agent at Parent Category (`MST_Category`)
4. Group at Sub-Category
5. Group at Category
6. Group at Parent Category
7. Company default group (`IsCompanyDefault = 1`)
8. Otherwise ticket creation fails closed.

Branch is not an input. The same company/taxonomy resolution is reused after
creation by `DispatchService.IsMappedAgent` (callers: `TicketUpdateService`,
`TicketDetailService`, `ItsmTicketAccess`) and `DispatchService.ResolveFromMappings`
(caller: `TicketListService`).

### 2.2 Data on LIVE (`AnmolDristi`, company 1094)

| Fact | Value |
| --- | --- |
| Rows in `itsm.MST_SupportMapping` (agent mappings) | **0** |
| Rows in `itsm.MST_SupportGroupMapping` (group mappings) | **0** |
| Support groups | 1 active: IT HOD Group (company default), `BranchId` null |
| Branches with at least one active employee of company 1094 | **24** |
| Tickets | 9, from 2 distinct `BranchId` values |
| `dbo.MST_Branch` columns | `Id`, `Branch_Description`, `Branch_ID`, `VMS_Menu` — **no `CompanyId`, no active flag** |

### 2.3 Schema facts that shape the design

- `MST_SupportMapping.BranchId` and `MST_SupportGroupMapping.BranchId` still exist
  (nullable, FK `dbo.MST_Branch.Id`), retired by Phase E. Entity comments say
  "code must not read them for routing". On LIVE they hold no rows.
- Phase E filtered unique indexes allow **one active mapping per company and
  taxonomy node**, with no branch column, e.g.
  `UIX_MST_SupportMapping_ActiveParent (CompanyId, CategoryId) WHERE IsActive = 1 AND SubCategoryId IS NULL AND ItemId IS NULL`.
  A branch mapping for the same node as a company-wide mapping would violate them.
- `Tickets.BranchId` is the requester's home branch, resolved from
  `MST_UserMaster.BranchId` (legacy `Branch_ID`) to `MST_Branch.Id`. It feeds the
  ticket-list branch filter (`TicketListService`) and SLA applicability scoring
  (`SlaPolicyRules`, `SlaClockService`).
- `SupportMappingAdminService` and `SupportGroupAdminService` write `BranchId = null`
  on every new row.

---

## 3. Target behaviour

### 3.1 Create Ticket

A **Service branch** dropdown is added to Create Ticket. It lists the active
branches enrolled for the requester's company in `itsm.MST_CompanyBranch` (§4.4)
and defaults to the requester's home branch when that branch is enrolled; otherwise
it shows "-- Select branch --" and the requester must choose. The selection is
stored in the new `Tickets.ServiceBranchId`. `Tickets.BranchId` keeps the home
branch.

A company with **no enrolled branches** does not see the dropdown, and its tickets
get `ServiceBranchId` null, so the feature is dormant for that company until an
admin enrolls branches (decision O-8).

### 3.2 Default routing order (branch first)

| # | Kind | Scope | Level |
| --- | --- | --- | --- |
| B1 | Agent | Service branch | Sub-Category |
| B2 | Agent | Service branch | Category |
| B3 | Agent | Service branch | Parent Category |
| B4 | Group | Service branch | Sub-Category |
| B5 | Group | Service branch | Category |
| B6 | Group | Service branch | Parent Category |
| 1–6 | Agent, then Group | Company-wide | Sub-Category, Category, Parent Category (unchanged) |
| 7 | Company default group | Company | — (unchanged, always last) |
| — | Fail closed | — | — (unchanged) |

Rules:

- A branch step matches only rows whose `BranchId` equals the ticket's
  `ServiceBranchId`. Company-wide steps match only rows whose `BranchId` is null.
  A branch row is never used for another branch.
- With no branch mappings configured — which is the LIVE state today — every
  branch step reports "No mapping" and the outcome is **identical** to today.
- Agent eligibility for the **company-wide** steps is unchanged: active mapping,
  same company, employee Active in the same company, holds `ITSM_Agent`.
- Agent eligibility for the **branch** steps adds one condition (decision O-3,
  "Yes"): the agent's home branch must equal the mapped branch. The agent's home
  branch is `MST_UserMaster.BranchId` (legacy `Branch_ID`) resolved to
  `MST_Branch.Id`, the same resolution used for `Tickets.BranchId`. The check runs
  at routing time, so an agent who has since moved branch is skipped and routing
  falls through to the next step. The admin page also refuses to save a branch
  mapping whose agent is not based in that branch.

**Additive O-3 override note (2026-12-31).** Decision O-3 remains "Yes", and the
paragraph above is kept. A later chat request asked for a case-by-case override:
a Category Config admin who can already save Support Agent Mapping may map a
branch to an agent based elsewhere, with a required reason. Routing then uses
that mapping, including after a later home-branch move, until the row is
switched off. Without the override, save and routing still apply O-3. Changing
O-3 itself remains pending. This note does not authorise a schema run or a
deployment.
- Group eligibility is unchanged: active group of the same company. Group
  membership stays company-wide.
- Approvals, initial status and the Pending Approval assignment rules are not
  affected. Routing decides the destination only.

### 3.3 Routing policy (the config page)

The order above is the built-in default. A company may override it per request
type on a new **Routing Policy** page:

- One ordered list of steps per company for "All types", and optionally one per
  request type (IR, SR, CR). A request-type list, when it exists, replaces the
  "All types" list for that type. This mirrors the 2026-12-16 notification-matrix
  decision (request-type more specific than company).
- Each step is one combination of Kind (Agent, Group), Scope (Service branch,
  Company-wide) and Level (Sub-Category, Category, Parent Category): 12 possible
  steps. A step can be moved up or down and switched off.
- Company default group and fail-closed are fixed at the end and cannot be
  removed or reordered. A ticket can therefore never become an orphan.
- **Reset to default** restores §3.2.
- **Applicability (decision O-4, option B).** On top of the step order, a flag per
  request type and Parent Category says whether the branch steps (Scope = Branch)
  apply. Switching off every branch step for a type still works as the coarse
  switch ("branch routing does not apply to CR"). The flag is the finer one
  ("Hardware yes, Software no"). A combination with no flag row **applies**, so
  adding the table changes nothing until an admin saves a flag. Stored in §4.5.
  The step order stays per request type (not per Parent Category).

### 3.4 After creation

The ticket keeps the `ServiceBranchId` it was routed with, with one exception
(decision O-6): when the ticket is **reassigned** (`TicketUpdateService.ReassignTicket`)
to an agent whose home branch differs from the ticket's `ServiceBranchId`,
`ServiceBranchId` is changed to the new assignee's home branch. The change is
written in the same transaction as the reassignment and recorded as its own audit
row (old branch → new branch, with the reassignment reason). Reassigning to an agent
of the same branch, or to an agent with no resolvable home branch, leaves it
unchanged. Reassigning to an agent whose home branch is not an enrolled, active
branch of the company also leaves it unchanged (decision O-11, answered in chat on
2026-12-21), so `ServiceBranchId` only ever holds a branch the requester could choose. Reassignment does not re-run routing; the new assignee is the
requester's explicit choice. `BranchId` (home) never changes. Whether Take
Ownership by a group member of another branch should also move the service branch
is open decision **O-9**.

Every post-creation
check that re-resolves "the mapped agent" (`IsMappedAgent`, list queues) passes
the ticket's `ServiceBranchId` and the request type, so take-ownership,
reassignment eligibility and queues agree with the creation decision. Tickets
created before this change have `ServiceBranchId` null and resolve exactly as today.

---

## 4. Data model

### 4.1 `itsm.Tickets`

Add `ServiceBranchId int NULL`, FK `dbo.MST_Branch.Id`, index on it. Null for all
existing tickets. `BranchId` is unchanged.

### 4.2 Mapping tables — reuse the retired `BranchId`

`MST_SupportMapping.BranchId` and `MST_SupportGroupMapping.BranchId` become the
branch scope: **null = company-wide, value = that branch only**. Reasons: the
columns, foreign keys and indexes already exist; LIVE holds no rows in either
table, so no legacy branch values can change meaning there.

Required index change (six filtered unique indexes): each existing index gains
`AND BranchId IS NULL` in its filter, and a branch twin is added, for example

```sql
-- company-wide (existing, filter tightened)
CREATE UNIQUE INDEX UIX_MST_SupportMapping_ActiveParent
ON itsm.MST_SupportMapping (CompanyId, CategoryId)
WHERE IsActive = 1 AND SubCategoryId IS NULL AND ItemId IS NULL
  AND CategoryId IS NOT NULL AND BranchId IS NULL;

-- branch (new)
CREATE UNIQUE INDEX UIX_MST_SupportMapping_ActiveParent_Branch
ON itsm.MST_SupportMapping (CompanyId, BranchId, CategoryId)
WHERE IsActive = 1 AND SubCategoryId IS NULL AND ItemId IS NULL
  AND CategoryId IS NOT NULL AND BranchId IS NOT NULL;
```

The same pattern applies to the Category and Item indexes of both tables.

**Precondition on every environment:** before the filters are changed, any
*active* row with a non-null `BranchId` must be listed and either nulled
(promoted to company-wide, its Phase E meaning) or deactivated. LIVE has none;
UAT must be checked. The deployment script fails and stops if such rows exist.

The entity comments "code must not read them for routing" are updated to describe
the new meaning, with the Phase E history kept.

### 4.3 `itsm.MST_RoutingPolicyStep` (new)

| Column | Type | Notes |
| --- | --- | --- |
| `Id` | int identity PK | |
| `CompanyId` | int NOT NULL | |
| `RequestTypeId` | int NULL | FK `MST_RequestType`; null = "All types" |
| `StepOrder` | int NOT NULL | 1-based |
| `Kind` | varchar(10) NOT NULL | `Agent` / `Group` (CHECK) |
| `Scope` | varchar(10) NOT NULL | `Branch` / `Company` (CHECK) |
| `Level` | varchar(15) NOT NULL | `SubCategory` / `Category` / `Parent` (CHECK) |
| `IsActive` | bit NOT NULL | switched-off steps keep their row |
| `CreatedOn`, `CreatedByCode`, `ModifiedOn`, `ModifiedByCode` | | audit, as other ITSM masters |

Unique: `(CompanyId, RequestTypeId, Kind, Scope, Level)` and
`(CompanyId, RequestTypeId, StepOrder)`, each as a plain (unfiltered) unique index.
SQL Server treats NULL keys as equal in a unique index, so a company-wide list
(`RequestTypeId` NULL) is also held to one row per step and one row per order; no
filtered pair is needed. A switched-off step keeps its row, so it keeps its slot.

Resolution for a ticket: rows for `(company, request type)` if any exist, else
rows for `(company, null)`, else the built-in default of §3.2. Saving a list
replaces it as a whole inside one transaction; an audit row records old and new
order.

> **Conflict notice (added 2026-12-21, Phase 4 build) — decision O-12 pending.**
> The sentence above requires an audit row for each policy save, but ITSM has no
> configuration audit table: `TicketAuditLog` requires a ticket, and the other
> ITSM admin pages (Category Config, Support Groups, Company IT Team) record only
> `CreatedOn/CreatedByCode/ModifiedOn/ModifiedByCode` on the row itself. The
> Phase 4 code follows that existing pattern: each saved step row carries who
> saved it and when, and the previous list is not kept. No audit table was
> invented. Whether a policy-history table is required is open as **O-12** (§8);
> the sentence above is kept as written.
>
> **Resolution (2026-12-21, chat):** O-12 answered "Row-level who/when fields are
> enough for now". The row-level fields replace the audit row for policy saves;
> the sentence above is superseded by that answer, not deleted.

### 4.4 `itsm.MST_CompanyBranch` — "branches of a company" (decision O-1)

`dbo.MST_Branch` has no company column and no active flag, so it cannot say which
branches a company serves. Per the owner answer, an ITSM-owned master is added,
populated from `MST_Branch` by an admin:

| Column | Type | Notes |
| --- | --- | --- |
| `Id` | int identity PK | |
| `CompanyId` | int NOT NULL | |
| `BranchId` | int NOT NULL | FK `dbo.MST_Branch.Id` |
| `IsActive` | bit NOT NULL | deactivate instead of delete |
| `CreatedOn`, `CreatedByCode`, `ModifiedOn`, `ModifiedByCode` | | audit |

Unique `(CompanyId, BranchId)`. A new admin page (**Company Branches**) lists the
`MST_Branch` rows, shows which are enrolled for the company, and enrols or
deactivates them. `dbo.MST_Branch` itself is not modified (shared with HRMS/VMS).

Used by: the Create Ticket dropdown (§3.1), the Routing Dry Run selector, and
validation of the branch on a branch mapping (a mapping may only name an enrolled,
active branch). Enrolment is an admin action; no rows are created by the
migration. For reference, LIVE has 24 branches with active employees of company
1094; the admin chooses which to enrol. An optional seed script from that list
may be offered for review, and would not be run without a named-environment
authorisation. Deactivating a branch hides it from new tickets and mappings and
does not alter existing tickets or mappings.

### 4.5 `itsm.MST_BranchRoutingApplicability` (new, decision O-4 option B)

| Column | Type | Notes |
| --- | --- | --- |
| `Id` | int identity PK | |
| `CompanyId` | int NOT NULL | |
| `RequestTypeId` | int NULL | FK `MST_RequestType`; null = all types |
| `CategoryId` | int NOT NULL | Parent Category (`MST_Category`) |
| `BranchRoutingApplies` | bit NOT NULL | 0 = the branch steps are skipped for this combination |
| `CreatedOn`, `CreatedByCode`, `ModifiedOn`, `ModifiedByCode` | | audit |

Unique `(CompanyId, RequestTypeId, CategoryId)` as a plain unique index (NULL
`RequestTypeId` keys compare equal, so one all-types row per Parent Category).
Resolution for a ticket: the row for `(company, request type,
parent)` if any, else the row for `(company, null, parent)`, else **applies**. When
it resolves to "does not apply", every Scope = Branch step is reported as "Not
evaluated: branch routing off for this type and Parent Category" in Routing Dry
Run, and routing continues with the company-wide steps. Only the Parent Category
of the chosen taxonomy is consulted, so Category and Sub-Category choices do not
change applicability.

---

## 5. Code changes (by layer)

| Area | Change |
| --- | --- |
| `SupportGroupRules` (pure) | `ExplainDispatch` takes `int? serviceBranchId` and an ordered step list; rows carry `BranchId`. New constants for scope. Branch steps report `NotApplicable` when `serviceBranchId` is null. `ResolveDispatch` keeps returning `ExplainDispatch(...).Outcome`. |
| `RoutingPolicyRules` (new, pure) | Default policy; validation (12 unique steps, contiguous order); resolution request-type → company → default; applicability resolution (§4.5). |
| `DispatchService` | Loads branch-scoped and company-wide rows, and the policy. `IsMappedAgent`, `ResolveAssignee`, `ResolveFromMappings` gain `serviceBranchId` and `requestTypeId`. |
| `TicketCreationPlanner` | Phase 1 validates the chosen service branch (belongs to the requester's company per O-1); default is the home branch. Phase 3 passes it to dispatch. New plan step "Service branch". |
| `TicketService.CreateTicket` | Persists `ServiceBranchId`. Signature gains `int? serviceBranchId`; null keeps today's behaviour. |
| `CreateTicket.aspx` | Service branch dropdown (enrolled branches, default home branch; hidden when the company has none enrolled). |
| `TicketUpdateService.ReassignTicket` | After the existing target checks, if the target's home branch differs from `ServiceBranchId`, update it and add a "Service branch change" audit row in the same transaction (O-6). |
| `TicketUpdateService`, `TicketDetailService`, `ItsmTicketAccess`, `TicketListService` | Pass the ticket's `ServiceBranchId` and request type to the mapped-agent checks. List filters and SLA keep using `BranchId` (O-2). |
| `CompanyBranchAdminService` + `CompanyBranchConfig.aspx` (new) | Admin page for `MST_CompanyBranch` (§4.4). |
| `SupportMappingAdminService`, `SupportGroupAdminService` + `SupportGroupConfig.aspx` | Branch selector on a mapping ("Company-wide" default, enrolled branches only). For an agent mapping, refuse when the agent's home branch differs (O-3). Grid shows scope. |
| `RoutingDryRunService` + `RoutingDryRun.aspx` | Service branch selector; trace shows the effective policy, B-steps included. |
| `RoutingPolicyConfig.aspx` (new) | The config page of §3.3: step order per request type plus the request type × Parent Category applicability grid (§4.5). |
| EF6 | Entities `RoutingPolicyStep`, `CompanyBranch`, `Ticket.ServiceBranchId`, `DbSet`s; migration with the index changes of §4.2. |

The new pages sit under ITSM next to Support Group Config and Routing Dry Run.
Their permission is open decision **O-5** (§8).

---

## 6. Migration and deployment

1. EF6 migration for UAT/dev parity.
2. A guarded T-SQL package for LIVE in `Database/Deployments/`, in this order:
   precondition check (§4.2, stops on failure) → `Tickets.ServiceBranchId` →
   index filter replacement → `MST_CompanyBranch` → `MST_RoutingPolicyStep` →
   `MST_BranchRoutingApplicability`. No permission script is needed (decision O-5,
   existing keys are reused). No branch, policy or applicability rows are inserted; with no enrolled branch the dropdown is hidden, and the
   built-in default policy applies until an admin saves one.
3. Rollback script: drops the new table, the new column, the branch indexes, and
   restores the Phase E index filters. It refuses to run while any active
   branch-scoped mapping exists.
4. Application release after the schema package. Because the default policy and
   empty branch mappings reproduce today's routing, the release changes no
   destination on its own.

---

## 7. Test plan

- **Parity:** with the default policy, no branch rows and `serviceBranchId`
  null or set, the outcome equals today's `ResolveDispatch` on the existing
  2,916-combination matrix (extend `DRY-01`).
- **Branch precedence:** a branch Category agent beats a company Sub-Category
  agent; a branch group beats a company agent; a branch row of branch X is ignored
  for branch Y; an ineligible branch agent falls through to the next step.
- **Policy:** request-type list overrides "All types"; switched-off steps report
  "Not evaluated by policy"; company default and fail-closed cannot be removed;
  invalid lists (duplicates, gaps) are rejected.
- **Post-creation:** `IsMappedAgent` gives the same answer as the creation
  decision for branch-routed tickets, and today's answer for legacy tickets.
- **Agent branch rule (O-3):** a branch-mapped agent whose home branch differs is
  skipped and routing falls to the next step; the admin page refuses to save such a
  mapping; a company-wide mapping of the same agent is unaffected.
- **Service branch change (O-6):** reassigning to an agent of another branch
  updates `ServiceBranchId` and writes the audit row; same-branch reassignment
  and legacy tickets (`ServiceBranchId` null) behave as today; `BranchId`, SLA and
  list filters are unchanged (O-2); a failed reassignment leaves the column unchanged.
- **Applicability (O-4 B):** no flag row = applies; a request-type row beats an
  all-types row; a "does not apply" Parent Category skips every branch step for that
  parent and routes by the company-wide steps, while other parents of the same type
  still use branch steps; Routing Dry Run shows the reason.
- **Take Ownership (O-9):** taking ownership never changes `ServiceBranchId`.
- **Company branches (O-1):** only enrolled, active branches appear; a company with
  none enrolled sees no dropdown and gets null `ServiceBranchId`.
- **Indexes:** a branch row and a company row for the same node can both be
  active; two active rows for the same branch and node are refused.
- **UI:** Create Ticket default branch, change of branch, Routing Dry Run with
  branch, Routing Policy save/reset — manual on UAT.

---

## 8. Open decisions

| ID | Question | Status | Outcome / proposal |
| --- | --- | --- | --- |
| O-1 | How is "branches of a company" defined? | **Answered** | New admin-maintained `itsm.MST_CompanyBranch` fed from `MST_Branch` (§4.4). |
| O-2 | SLA applicability and ticket-list branch: `ServiceBranchId` or `BranchId`? | **Answered** | Home branch (`BranchId`) for now. Revisit with reporting owners. |
| O-3 | Must a branch-mapped agent belong to that branch? | **Answered** | Yes (§3.2). Group steps are not covered by this answer; see `O-10`. |
| O-4 | Is applicability needed per Parent Category, not only per request type? | **Answered** | Option B (§8.1): a flag per request type and Parent Category (§4.5); step order stays per request type. |
| O-5 | Which permission protects the new pages? | **Answered** | Reuse existing keys (§8.2). No registration script. |
| O-6 | May the service branch change after creation? | **Answered** | Yes, when reassigned to an agent of a different branch (§3.4). |
| O-7 | Adoption of the branch layer (partial reversal of R-1/R-2) | **Direction approved in chat; not signed** | Requester answered "Approve the design direction for build planning" on 2026-12-21. `INDEX.md` §8 `C-11` is updated additively; the ITSM business owner's confirmation on the record and a separate build authorisation remain outstanding. |
| O-8 | Company with no enrolled branches | **Answered** | Dropdown hidden, `ServiceBranchId` null, feature dormant until branches are enrolled (§3.1). |
| O-9 | Does Take Ownership by a group member of another branch also move the service branch? | **Answered** | No, reassignment only (§3.4). |
| O-10 | Do branch **group** steps require group members to be based in that branch? | **Answered** | No, group membership stays company-wide (§3.2). |
| O-11 | Reassignment to an agent whose home branch is not enrolled for the company | **Answered** (chat, 2026-12-21) | Keep the current service branch (§3.4). Raised during the Phase 2 build. |
| O-12 | Must a Routing Policy or applicability save keep the previous values (history table)? | **Answered** (chat, 2026-12-21) | "Row-level who/when fields are enough for now." No history table. Policy steps keep `CreatedOn/CreatedByCode` (whole list replaced); applicability and company branches keep `Created…/Modified…`. Raised during the Phase 4 build (conflict notice in §4.3). |

No decision in this table remains open except the signed confirmation of O-7.

> **Additive update (2026-12-23).** On the build plan's D-2 (confirmation of `C-11` / O-7), the requester answered in chat at 10:16 IST: "D-2 : Yes, Accepted." The O-7 row above is kept as written. This is another chat answer: no signature, role or document reference came with it, and this repository does not say whether the requester is the ITSM business owner. Whether it counts as the confirmation "on the record" is for the ITSM business owner / release owner to say. It does not authorise a deployment. Recorded in [`INDEX.md`](INDEX.md) §8 `C-11` and in the build plan §2.

*Added 2026-12-21 (Phase 4 build): O-12 above is also open.*
*Updated 2026-12-21: O-12 answered in chat (row-level fields only).*

### 8.1 O-4 — options discussed (option B chosen)

| Option | What it means | Cost |
| --- | --- | --- |
| A | Applicability per request type only (§3.3). | Smallest. Cannot say "branch routing for Hardware but not for Software". |
| B | A "branch routing applies" flag per request type and Parent Category, on top of the step list. | One more table or column, one more column in the policy grid. The step order stays per request type. |
| C | A full step list per request type and Parent Category. | Largest. Resolution becomes parent → request type → company → default. Hardest to explain and test. |

Chosen on 2026-12-21: **B**.

### 8.2 O-5 — existing permissions checked (read-only, LIVE, 2026-12-21)

- LIVE has seven `ITSM.*` permission keys: `ITSM.Approval.View`,
  `ITSM.ApprovalConfig.Manage`, `ITSM.CategoryConfig.Manage`,
  `ITSM.NotificationConfig.Manage`, `ITSM.Queue.View`, `ITSM.SlaConfig.Manage`,
  `ITSM.Ticket.View`.
- All four `*.Manage` keys are granted to exactly two roles: `ITSMAdmin` and
  `SuperAdmin`.
- Support groups and Routing Dry Run use `ITSM.ApprovalConfig.Manage`; category and
  mapping administration use `ITSM.CategoryConfig.Manage`; Company IT Team Config
  reuses `ITSM.CategoryConfig.Manage` with no new key.
- Notification Config (2026-12-16) is the precedent for a dedicated key: a
  `ITSM.NotificationConfig.Manage` key plus a `UI.ITSM_NotificationConfig.View`
  navigation key, registered by an idempotent script in `Database/Deployments/` and
  granted to `ITSMAdmin`. Navigation keys exist per config page on LIVE.

Chosen on 2026-12-21: **reuse**.

| Page | Permission | Why |
| --- | --- | --- |
| Routing Policy | Reuse `ITSM.ApprovalConfig.Manage` | Same two roles already administer groups and the Dry Run; no database change. |
| Company Branches | Reuse `ITSM.CategoryConfig.Manage` | Same audience as category and mapping administration; matches the Company IT Team precedent. |
| Not chosen | Dedicated `ITSM.RoutingPolicy.Manage` plus a `UI.*` navigation key | Only if someone other than `ITSMAdmin`/`SuperAdmin` must manage routing policy. Needs a registration script per environment. |

Navigation keys are a separate matter: a new page shown in the menu needs a menu
entry gated like the existing config pages, whichever way this is decided.

---

## 9. Not done by this document

No code, schema, migration script, data change, build, test run, or deployment
was produced. LIVE was only read.
