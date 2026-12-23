# ITSM R10 — Consolidated Implementation Delta and Source-Gap Review

| | |
| :--- | :--- |
| **Date** | 2026-12-11 |
| **Status** | Planning / implementation delta (documentation only) |
| **Implementation agent** | Cursor Desktop Agent |
| **Independent reviewer** | FreeBuff |
| **Baseline HEAD** | `4bc1456dfed32d486522131d8d0c517b2ebcdf4b` on `Aug26_AILWorks_AmimnrupSupport` (verified 2026-12-11) |
| **Companion register** | `docs/itsm-r8-r10-owner-decision-register.md` (additive confirmations + D1 refinements) |
| **Companion plan** | `docs/itsm-r10-configurable-approval-plan.md` |

## 1. Purpose and boundary

Translate owner-confirmed R10 decisions into a controlled implementation plan and record FreeBuff / source-gap status. This document is **not** permission to edit code, SQL, Web.config, database objects, permissions, publish profiles, or deployment artifacts.

**Provenance.** Initial planning text was supplied as owner upload `itsm-r10-consolidated-implementation-delta-20261211.md` (chat attachment). This repository copy folds that text and adds the later 2026-12-11 refinements (D1, QUEUE-1, CR-ELIG-1, Parent Category → Team Leader routing, TAX-DISP-1, and **final owner decisions C1–C6**), FreeBuff GAP status, prioritized workstreams, open design questions, and required tests.

Confirmed owner decisions do **not** mean implementation is complete.

## 2. Binding owner decisions (summary)

### 2.1 Approval authority

| Request type / condition | Required approval rows |
| :--- | :--- |
| SR, active same-company Reporting Manager | Manager + deployment-wide IT Head |
| SR, RM missing / inactive / cross-company / requester is own RM | Exactly one IT Head row; no Manager row; IT Head alone satisfies SR |
| CR | One IT Head row; no Manager row |
| IR / other | Existing flag-driven behaviour |

Mandatory SR/CR approvals cannot be disabled by configuration flags. Same-employee normal SR path retains two distinct rows with Manager-first processing. Missing/inactive global IT Head fails closed (full rollback).

`TicketApprovals.ApproverCode` remains the approval identity. `CanApproveTicket` remains the gate. `ITSM_Manager` never grants approval authority.

### 2.2 D1 / C1 — IT Head scope and cross-company authorization

**Deployment-wide** single IT Head Approver for the entire ITSM deployment. No company-, branch-, or plant-specific IT Head configuration.

**C1 — cross-company authorization exception (narrow):**

- Global IT Head may process only Pending `ItHead` rows assigned to that employee.
- Cross-company access is limited to that specific ticket and approval.
- No general cross-company ticket visibility.
- Self-approval prohibited.
- Every ticket / approval / audit mutation retains the ticket's original `CompanyID`.
- All other CompanyID restrictions unchanged.
- BLL has no `System.Web` dependency.
- CompanyID isolation remains mandatory except this narrowly scoped global IT Head approval authorization.

### 2.3 Role, create-ticket, and CR eligibility (UI-1 / CR-ELIG-1 / C2 / C6)

- `RoleKey`: `ITSM_Manager`; `RoleName`: `ITSM Manager`; `IsSystem`: `1`.
- Grant `UI.ITSM_CreateTicket.View` to this role.
- **C2 / C6:** CR availability requires active Company-Wide IT Team membership (dedicated mapping; multiple employees per company). `ITSM_Manager` alone does not grant CR. Support Group membership does not grant CR. Enforce in BLL/service; UI and BLL must be consistent. Controlled ITSM config page required. Schema pending source inspection.
- IR/SR retain existing `IsVisibleOnCreate` behaviour.
- Live schema lengths and permission keys require DBA verification before provisioning (GAP-08).

### 2.3a C3 — Global IT Head self-service restrictions

- Global IT Head raises **SR:** Manager approval **only** (active, same-company, not requester). Invalid RM → **fail closed** (no IT Head–only fallback for this requester).
- Global IT Head raises **CR:** **prohibited**.
- Other employees retain normal SR/CR rules (including QUEUE-1 fallback).

**Additive notice (2026-12-14, commit f990746).** The bullets in §2.3 and §2.3a stay, including "Schema pending source inspection." The user later executed `Database/Deployments/ITSM_CompanyItTeamMember_20261214.sql` and `Database/Deployments/ITSM_CompanyItTeamMember_Seed_20261214.sql` on AnmolDristiDev. Commit `f990746` reads `itsm.MST_CompanyItTeamMember` for Change Request eligibility and applies the Service Request fallback in §4 when the reporting manager is not an active employee of the requester's company. The go/no-go row in §9 stays. This notice does not authorize deployment.

**Additive conflict notice (2026-12-23), decision pending.** The C3 bullet "Global IT Head raises **CR:** **prohibited**" stays as written. On 2026-12-23 at about 11:32 IST the requester stated in chat a baseline under which the IT HOD may raise a Change Request and the IT HOD's Reporting Manager approves it. The same chat confirmed the SR half of C3 and QUEUE-1 unchanged. Neither side is selected here; see `docs/INDEX.md` conflict C-12. HEAD still refuses the create, and no code has been changed.

### 2.4 Approval View (AUTH-1 / C1)

Available to every employee who receives an approval request (not ITSM_Manager-only). Tagged-row filter by effective employee identity; `CanApproveTicket` on every mutate.

Under C1, the global IT Head may act on assigned Pending `ItHead` rows across companies **only** for those tagged rows — no unrelated ticket exposure, no general cross-company access.

### 2.5 Routing versus approval (R10-SCOPE / C4)

**C4 precedence:** `Parent Category → Support Group → Team Leader → Individual Agent`

1. Parent Category mapping determines initial Support Group.
2. Assign that group's active Team Leader as initial `AssigneeCode`; set `SupportGroupId` and `AssigneeCode`.
3. Missing/invalid mapping or inactive Team Leader → Company Default IT-HOD Group + its active Team Leader.
4. Invalid fallback Group or Team Leader → **transaction rollback** (fail closed; no silent unassigned create).
5. Existing individual Agent mappings must **not** override initial Parent Category routing; preserve them for subsequent assignment; do not delete/disable.
6. Team Leader assignment confers **no** approval authority. Approval and routing authority remain separate. No branch/plant routing mapping.

### 2.6 Switch User and audit (IMP-1 / R10-7)

- Approvals allowed under impersonated identity (`WORKMAN`).
- `Original_WORKMAN` identifies the administrator (subject to source verification).
- Authorization uses effective employee identity; audit preserves both identities.
- BLL receives explicit identity context; no `System.Web` in BLL.
- Do **not** add role names to `TicketAuditLog.Detail` (R10-7 declined). Inspect whether existing `Detail` or another existing field can hold both identities before proposing schema changes.

### 2.7 TAX-DISP-1 / C5 — Request Type-dependent taxonomy display (UI configuration only)

**Confirmed (TAX-DISP-1 + C5).** Shared taxonomy master records with Request Type-specific availability for IR/SR/CR.

Hierarchy: `Request Type → Parent Category → Category → Sub-Category / Line Item`.

Rules: cascade load/clear; server-side validate complete hierarchy; do not duplicate masters; existing tickets keep historical taxonomy values.

**C5 additions:** If a Request Type has no configured Parent Categories, **hide it** from ticket creation. **Never** fall back to another Request Type's taxonomy.

**Scope boundary.** UI/configuration availability only. Must **not** replace Support Group routing, approval authority, or CR eligibility. Parent Category may still feed existing routing; TAX-DISP-1/C5 must not override that routing.

**Schema.** Exact mapping structure pending source inspection — do not invent table or column names.

**Additive notice (2026-12-14).** The sentence above is unchanged. After that planning text, the user executed `Database/Deployments/ITSM_RequestTypeTaxonomyAvailability_20261214.sql` on AnmolDristiDev (reported TableObjectId 1024058734) and `Database/Deployments/ITSM_RequestTypeTaxonomyAvailability_ItemUnique_20261214.sql` on the same database. Commit `8015a07` reads and writes `itsm.MST_RequestTypeTaxonomyAvailability` from Category Config and Create Ticket. A parent row with no narrower rows keeps the shared category and sub-category list. A narrower active row limits that request type to the recorded category or sub-category. Support group routing and approval are not written by that commit. This notice does not authorize a further deployment, and it does not close C1–C6 or the Company IT team schema.

## 3. FreeBuff / source-gap status (current assessment)

| Gap | Current assessment | Notes |
| :--- | :--- | :--- |
| GAP-01 QUEUE-1 fallback | **Missing** | Expanded fallback (missing/inactive/cross-company/self RM → IT Head only) not implemented; create still fails closed on missing RM in current WT summary |
| GAP-02 deterministic Reject attribution | **Partially satisfied** | Approve/detail use Manager-first selection; Reject must reuse `ApprovalPendingSelectionRules.SelectPendingRow` |
| GAP-03 Approval View tagged-only | **Satisfied** | Preserve tagged-approver behaviour |
| GAP-04 Switch User dual-identity audit | **Partially satisfied** | Effective identity path exists; dual-identity audit retention incomplete |
| GAP-05 IT Head scope | **Reassess under D1** | Deployment-wide global configuration is intentional |
| GAP-06 taxonomy routing | **Partially satisfied** | Parent Category → Team Leader assignment / fail-closed fallback needs implementation |
| GAP-07 CR eligibility | **Missing** | Separate Company-Wide IT Team mapping required; schema TBD |
| GAP-08 RBAC readiness | **DBA verification required** | Role/permission provisioning not authorized by decisions alone |

Do **not** state that implementation is complete because owner decisions are confirmed.

**Additive notice (2026-12-14).** The GAP-01 and GAP-07 rows stay **Missing** as written. Commit `f990746` later limits a hidden Change Request to an active same-company IT team member who is not the Global IT Head, and it seeds only the IT Head approval for a Service Request when manager approval is required and the reporting manager is inactive or outside the requester's company. On AnmolDristiDev, SR26120040 and SR26120041 each had that single ItHead row and were then Cancelled. This notice does not mark either gap satisfied.

## 4. Implementation workstreams

### P0 — Approval fallback (QUEUE-1 + C3)

- Active same-company RM (non–Global-IT-Head requester): Manager + IT Head.
- Missing / inactive / cross-company / self RM (non–Global-IT-Head requester): IT Head only.
- **C3:** Global IT Head raises SR → Manager only; invalid RM → fail closed (no ItHead self-row). Global IT Head raises CR → prohibited.
- Missing/inactive IT Head: fail closed.
- CR (other requesters): IT Head only.
- IR: existing flag-driven behaviour.
- Preserve same-person dual approval rows in the normal path.
- Preserve transaction atomicity and approval-level audit attribution (fallback vs two-level).

### P0 — Ticket routing (C4)

- Precedence: Parent Category → Support Group → Team Leader → Individual Agent.
- Parent Category mapping resolves Support Group; assign active Team Leader; set `SupportGroupId` and `AssigneeCode`.
- Invalid mapping / inactive Team Leader → Company Default IT-HOD Group + Team Leader.
- Invalid/missing fallback group or inactive/missing fallback Team Leader → transaction rollback.
- Existing individual Agent mappings must not override initial Parent Category routing; preserve for subsequent assignment.
- Do not silently leave tickets unassigned.
- Keep routing authority separate from approval authority.

### P0 — Cross-company global approver authorization (C1)

- Allow Global IT Head to act only on Pending `ItHead` rows tagged to that employee, across companies when required.
- Limit access to the specific ticket/approval; no general cross-company queues.
- Retain ticket original `CompanyID` on all mutations; self-approval prohibited.

### P1 — Switch User audit

- `WORKMAN` = effective impersonated employee.
- `Original_WORKMAN` = actual administrator (verify in source).
- Authorization uses effective employee identity.
- Audit preserves both identities.
- BLL receives explicit identity context; independent of `System.Web`.
- Do not add role names.
- Prefer existing audit `Detail` / field conventions before schema change.

### P1 — Reject attribution

- Reuse `ApprovalPendingSelectionRules.SelectPendingRow` for rejection.
- Same-employee Manager/IT Head case rejects the correct pending level.
- Preserve mandatory rejection reason.

### P1 — Company-Wide IT Team CR eligibility (C2 / C6)

- Dedicated Company-Wide IT Team membership mapping; multiple employees per company.
- Separate from `ITSM_Manager` and Support Group membership.
- Enforce in BLL/service; UI visibility consistent with BLL (C2).
- Controlled ITSM configuration page; reuse employee master + CompanyID.
- No branch/plant distinctions.
- Exact data source and schema must be established before implementation (do not invent).

### P2 — Approval View and RBAC (AUTH-1 / C1 / GAP-08)

- Preserve satisfied tagged-approver behaviour (GAP-03).
- Global IT Head: only Pending `ItHead` rows for that employee (C1); no general cross-company ticket visibility.
- Maintain strict `CompanyID` scoping on each ticket and mutation (ticket's original CompanyID).
- Do not broaden other ticket queues.
- RBAC provisioning remains a separate DBA-approved task (GAP-08).

### P2 — Request Type-dependent Taxonomy Display Mapping (TAX-DISP-1 / C5)

- Inspect current taxonomy master tables and mappings.
- Determine the smallest compatible mapping structure for Request Type-specific availability (**schema design pending**; do not invent table/column names).
- Inspect current dependent dropdown implementation (Create Ticket / master-data services).
- Define UI refresh and dependent-selection reset behaviour (Request Type / Parent / Category changes).
- Hide Request Types with zero mapped Parent Categories; never fall back to another Request Type's taxonomy (C5).
- Validate the complete hierarchy server-side in BLL/service.
- Preserve existing ticket taxonomy values and historical behaviour.
- Verify that the new mapping does **not** affect Support Group routing or approval logic (including CR-ELIG-1/C6 and D1/C1/C3).
- Identify migration/backfill requirements, if any, without preparing or executing SQL.

**Additive notice (2026-12-14).** The workstream bullets above are unchanged, including the instruction not to invent names or execute SQL from this document. Commit `8015a07` is the later implementation against the table the user created on AnmolDristiDev. The inspection row in §5 that says the availability mapping is not yet designed is unchanged and is the earlier planning statement.

## 5. Existing implementation evidence to verify (inspection targets)

Treat as inspection targets against the live working tree; do not treat prior summaries as proof:

| Area | Known target | Previously reported behaviour |
| :--- | :--- | :--- |
| Approval rules | `ApprovalAuthorityRules.cs` | SR Manager + ItHead; CR ItHead only; mandatory flags normalized |
| Approval seeding | `TicketService.cs` | Creates approval rows; missing RM previously fail-closed (conflicts with confirmed QUEUE-1) |
| Approval execution | `TicketUpdateService.cs` | Manager-first approve; Reject may still use non-deterministic selection |
| Shared pending selection | `ApprovalPendingSelectionRules.cs` | Manager-first for same employee |
| Queue/detail | `TicketDetailService.cs` | Shared selection rules for detail |
| Approval configuration | `ApprovalConfigurationService.cs`, `ApprovalConfig.aspx(.cs)` | Mandatory controls + single IT Head row |
| Dispatch / routing | `DispatchService` / Support Group mapping | Phase E company-wide routing; Team Leader assign/fail-closed per D1/R10-SCOPE refinement needs delta |
| Taxonomy masters / Create Ticket dropdowns | CategoryConfig / `TicketMasterDataService` / CreateTicket UI | Shared masters today; TAX-DISP-1 Request Type availability mapping not yet designed |
| Switch User | Session / impersonation helpers | `WORKMAN` effective; `Original_WORKMAN` / audit dual-identity to verify |
| Audit | `TicketAuditLog` / `AddAudit` | Employee-code shape; no role name |

## 6. Technical design questions that remain open

Do not silently invent answers. These are **pending technical design items**, not owner decisions. C1–C6 already determine the business rules.

| # | Question | Source evidence | Recommended minimal design |
| ---: | :--- | :--- | :--- |
| 1 | Global IT Head cross-company query/mutation design | C1; `GetApprovalQueue` / `CanApproveTicket` / ticket load paths | Tagged Pending `ItHead` only; mutations keep ticket CompanyID; no general cross-company visibility |
| 2 | Existing schema support for Company-Wide IT Team mapping | C2 / C6; CR-ELIG-1 | Inventory existing tables; if none, stop for schema approval — do not invent names |
| 3 | Existing taxonomy schema and minimum compatible Request Type mapping | TAX-DISP-1 / C5 | Inspect masters; propose smallest availability mapping after inspection |
| 4 | CategoryConfig extension versus separate administration page | C5 / C6 admin surfaces | Prefer reuse if source supports; else separate controlled ITSM config page proposal |
| 5 | Existing audit schema support for dual Switch User identities | IMP-1; R10-7 | Prefer existing `Detail`/`ActorCode` conventions before schema change |
| 6 | Exact transaction rollback boundaries for routing fallback failures | C4 fail-closed | CreateTicket single transaction: no ticket/approval/audit if fallback TL missing/inactive |
| 7 | Regression impact on Phase E and R1–R9 | Phase E routing packs; R1–R9 closure docs | Explicit regression matrix before implementation; Agent mappings preserved (C4) |
| 8 | Inactive mapped TL and same inactive Company Default TL | C4 / R10-SCOPE | **Fail closed** (already owner-confirmed) |

## 7. Required tests (minimum)

| # | Case |
| ---: | :--- |
| 1 | SR active RM → two approval rows |
| 2 | SR missing RM → one IT Head row |
| 3 | SR inactive RM → one IT Head row |
| 4 | SR cross-company RM → one IT Head row |
| 5 | SR requester is own RM → one IT Head row |
| 6 | Missing/inactive IT Head → full rollback |
| 7 | Same employee RM and IT Head → two rows, Manager-first |
| 8 | CR → IT Head only |
| 9 | IR → existing flag-driven behaviour |
| 10 | Reject same-employee case → Manager-first deterministic rejection |
| 11 | Switch User approval → both identities retained |
| 12 | Global IT Head → assigned approvals across companies, without unrelated ticket exposure |
| 13 | CR eligible mapped IT Team member → allowed |
| 14 | CR non-member → rejected server-side |
| 15 | `ITSM_Manager` without IT Team mapping → CR denied |
| 16 | Parent Category mapping → correct Group and Team Leader assignment |
| 17 | Missing/invalid mapping → Company Default Group and Team Leader |
| 18 | Inactive mapped Team Leader → fallback Team Leader |
| 19 | Inactive/missing fallback Team Leader → transaction rollback |
| 20 | Company isolation and stale RowVersion protections |
| 21 | IR displays only IR-mapped Parent Categories |
| 22 | SR displays only SR-mapped Parent Categories |
| 23 | CR displays only CR-mapped Parent Categories |
| 24 | Parent Category filters Category correctly |
| 25 | Category filters Sub-Category / Line Item correctly |
| 26 | Changing Request Type clears all dependent values |
| 27 | Changing Parent Category clears Category and Sub-Category |
| 28 | Changing Category clears Sub-Category |
| 29 | Invalid Request Type/Parent Category combination rejected server-side |
| 30 | Invalid Parent Category/Category combination rejected server-side |
| 31 | Invalid Category/Sub-Category combination rejected server-side |
| 32 | Existing tickets retain historical taxonomy values |
| 33 | Existing Support Group routing behaviour remains unchanged under TAX-DISP-1 |
| 34 | Existing approval and CR eligibility rules remain unchanged under TAX-DISP-1 |
| 35 | C1: Global IT Head processes only own Pending ItHead rows across companies |
| 36 | C1: No general cross-company ticket visibility for Global IT Head |
| 37 | C1: Ticket/approval/audit mutations retain original CompanyID |
| 38 | C1: Self-approval prohibited |
| 39 | C2/C6: Active IT Team member may create CR; non-member denied server-side |
| 40 | C2: ITSM_Manager without IT Team mapping → CR denied; UI matches BLL |
| 41 | C3: Global IT Head SR → Manager-only when RM valid |
| 42 | C3: Global IT Head SR with invalid RM → full rollback |
| 43 | C3: Global IT Head CR create → prohibited |
| 44 | C4: Parent Category routing sets Group + Team Leader; Agent mapping does not override initial route |
| 45 | C4: Existing Agent mappings still available for subsequent assignment |
| 46 | C4: Invalid fallback Group/TL → transaction rollback; no silent unassigned ticket |
| 47 | C5: Request Type with no Parent Categories hidden from create |
| 48 | C5: Never fall back to another Request Type's taxonomy |
| 49 | Tenant isolation / RowVersion / transactional consistency regression (Phase E / R1–R9 matrix) |

Tests must use disposable LocalDB only, with catalog guards. Do not use UAT/LIVE for automated tests unless separately authorized.

## 8. Non-negotiable architecture and safety constraints

- UI `~/ITSM/UI/`: zero inline SQL.
- BLL: no `System.Web` dependency.
- DAL: EF6 boundary.
- CompanyID isolation remains mandatory except the narrowly scoped Global IT Head approval authorization (C1).
- No general cross-company access.
- Approval and routing authority remain separate.
- Existing individual Agent mappings are preserved (C4); existing tickets retain historical taxonomy values (C5).
- Every ticket / approval / audit mutation retains the ticket's original CompanyID.
- Ticket, approval, and audit mutations remain transactionally consistent.
- Do not weaken `CanApproveTicket`, `ApproverCode`, RowVersion, requester, status, or company checks.
- Preserve unrelated dirty/untracked files, local `Web.config`, publish profiles, and build outputs.
- No reset, clean, stash, checkout, branch switch, commit, push, merge, SQL execution, database mutation, permission grant, publish, or deployment under this documentation task.
- No broad try/catch, placeholder code, speculative wrappers, or unrelated refactoring.

## 9. Go / no-go

| Gate | Status |
| :--- | :--- |
| Owner decisions WHO-1…TAX-DISP-1 and **C1–C6** | Confirmed in register |
| Source-gap GAP-01…GAP-08 closed in code | **No** — see §3 |
| C1–C6 / TAX-DISP-1 / IT Team schema | **Not implemented**; design Qs pending source inspection |
| Implementation authorization | **Not granted** by this document |
| Role provisioning / SQL / UAT-LIVE / commit / deploy | Each requires separate authorization |

Implementation may proceed only under a separate explicit implementation authorization after review of this delta and the register addenda.

**Additive notice (2026-12-14).** The go/no-go row “C1–C6 / TAX-DISP-1 / IT Team schema — Not implemented” stays as written. TAX-DISP-1 availability later landed in commit `8015a07` after the user executed the two AnmolDristiDev scripts named in §2.7. C1–C6 and the Company IT team schema remain on that row.

**Additive notice (2026-12-14, commit f990746).** That same "Not implemented" row stays. Company IT membership and the Service Request invalid-manager fallback later landed in commit `f990746` after the user executed the Company IT table and seed scripts on AnmolDristiDev. C1–C6 remain on the row. This notice does not authorize deployment.
