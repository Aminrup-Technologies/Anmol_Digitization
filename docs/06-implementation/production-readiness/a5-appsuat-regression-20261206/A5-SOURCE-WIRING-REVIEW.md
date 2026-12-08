# A5 — Source wiring review (certified commit)

| Field | Value |
|---|---|
| Inspected | 2026-12-06 |
| Branch | `cursor/itsm-phase1b-controlled-uat-consolidated` |
| Certified commit | `1b577ef358626d77d7779505ed24cb8ad627433a` |
| Message | `fix(itsm): enforce group and tenant ownership rules` |
| Mode | Read-only source inspection |
| Live EF6 / Appsuat mutation | Covered separately by A5 live cases — **not** proven by this document alone |

## Evidence-class legend

| Class | Meaning |
|---|---|
| **Source** | Call-site and transaction structure verified in committed source |
| **Unit** | Pure-rule unit tests exist in repo (not re-run in this A5 pass unless separately recorded) |
| **Live** | Appsuat / EF6 runtime behaviour (see `A5-REGRESSION-REPORT.md`) |

Do **not** treat Source or Unit as Live PASS.

---

## 1. Wiring verdict matrix

| Rule / method | Production call site | Live EF6 path wired? |
|---|---|---|
| `PendingApprovalAssignmentRules.DenyTakeOwnership` | `TicketUpdateService.TakeOwnership` | **YES** (Source) |
| `PendingApprovalAssignmentRules.DenySelfAssign` | `TicketUpdateService.ReassignTicket` | **YES** (Source) |
| `PendingApprovalAssignmentRules.PendingApprovalStatus` | `TicketDetailService` (status constant / UI gate) | **PARTIAL** (same meaning; predicate not always called) |
| `ReopenOwnershipRules.IsPreviousAssigneeEligible` / `Resolve` / `SupportGroupChangeDetail` | `TicketUpdateService.ApplyReopenOwnership` ← `ChangeStatus` | **YES** (Source) |
| `ActiveAgentLookupRules.IncludeEmployee` | `TicketListService.GetActiveAgents` | **YES** (Source) |
| `SupportGroupRules.AllowTakeOwnership` | `TakeOwnership` + `TicketDetailService.CanTakeOwnership` | **YES** (Source) |
| `SupportGroupRules.ResolveDispatch` / `ResolveEligibleAgent` | `DispatchService` | **YES** (Source) |
| `SupportGroupRules.CanGroupMemberAssignMember` / `CanGroupMemberReassignMember` / `CanClaimAsGroupMember` / pure `IsActiveGroupMember` | **No production caller** — mirrored inline in `ReassignTicket` | **NO** (tests-only helpers) |

---

## 2. Remediation call chains

### P-1 — Group membership for claim and reassign targets

**Claim**

`TicketDetail.aspx.cs` `btnTakeOwnership_Click`
→ `TicketUpdateService.TakeOwnership`
→ `LoadMutableTicket` (tenant + RowVersion)
→ `PendingApprovalAssignmentRules.DenyTakeOwnership`
→ mapped-agent + `ItsmTicketAccess.IsActiveGroupMember`
→ **`SupportGroupRules.AllowTakeOwnership`**
→ audit `Reassignment` + notify + `Commit`

**Reassign**

`btnReassign_Click`
→ `TicketUpdateService.ReassignTicket`
→ actor authorisation branches (group assign / peer reassign / current assignee)
→ `DenySelfAssign` when Pending Approval
→ target Active + same `CompanyId`
→ **unconditional** `ItsmTicketAccess.IsActiveGroupMember` when `SupportGroupId` set
→ audit + notify + `Commit`

**Note:** Group reassign actor eligibility is re-implemented inline (mirrors `CanGroupMemberReassignMember`) rather than calling the pure helper. EF membership checks also enforce active group + company; the pure helper does not. Unit tests of the pure helpers therefore do **not** fully prove the production branch.

**Test harness constraint (added 2026-12-06):** `ItsmSupportGroupTests` and `ItsmReopenTests` compile pure BLL files directly and reference only `System` / `System.Core`. They cannot exercise `TicketUpdateService` (EF6) without architectural change or a database integration environment.

### P-2 — Agent picker tenant isolation

`TicketDetail.aspx.cs` `BindAgentDropdown`
→ group-owned: `GetGroupActiveMembers(SupportGroupId, CompanyId)`
→ group-less: `GetActiveAgents(GetActorCode())`
→ `ItsmTenantContext.ResolveCompanyId(actorCode)` from `MST_UserMaster`
→ empty list if company unresolved
→ SQL `CompanyId == companyId` then **`ActiveAgentLookupRules.IncludeEmployee`**

Service-layer reassign still re-checks Active + same company independently of the picker.

### P-3 — Reopen ownership

`ChangeStatus` (Resolved → In Progress)
→ reason + `ReopenWindowRules`
→ **`ApplyReopenOwnership`**
→ load prior assignee + group membership
→ `ReopenOwnershipRules.IsPreviousAssigneeEligible` / `Resolve`
→ ineligible + no group → `DispatchService.LoadCompanyDefaultGroupId` (fail closed if none)
→ clear assignee + `Reassignment` audit when required
→ `StatusChange` audit + SLA + `NotifyStatus` (skips assignee notify when cleared) + `Commit`

### PA — Pending Approval self-assignment

- **Take Ownership:** service `DenyTakeOwnership`; UI hides via `CanTakeOwnership`.
- **Self reassign:** service `DenySelfAssign`; UI still lists the actor in the group dropdown (service is the authority).
- **Peer assign:** allowed when actor ≠ target and other eligibility holds (group/company), **on an unassigned group ticket** (`isGroupMemberAssign`). Reassignment of an already-assigned Pending Approval ticket is refused (`!isGroupMemberAssign && currentStatus.Name == "Pending Approval"` → "Cannot reassign this ticket.", `TicketUpdateService.cs` lines 481–485). The Reassignment audit row does not record the Pending Approval status (N-3).

---

## 3. Tenant scoping and transactions

| Concern | Observation (Source) |
|---|---|
| Ticket mutation load | `t.CompanyId == actor CompanyId` + RowVersion |
| Group membership | Employee + SupportGroup company-scoped and group active |
| Reassign target | Active + `CompanyId == ticket.CompanyId` |
| Agent picker | Actor-resolved company only |
| Audit row | `CompanyId = ticket.CompanyId` |
| Transaction | One `BeginTransaction` per mutation; single `SaveChanges` immediately before `Commit` |
| Failure paths | Return `Fail` before `SaveChanges`; dispose rolls back. SLA calls in `ChangeStatus` and `ApproveTicket` are guarded for `InvalidOperationException`; those in `RejectTicket` (line 939) and `AddComment` (line 1036) are not (N-1). Unguarded exceptions roll back and rethrow. |
| Created audit | `TicketService.cs` lines 270–285: `Detail = ticket.TicketNumber`, plus "; IT Head row skipped because that employee is already the Manager approver." when `skipDuplicateItHead` (matches Appsuat rows 334/336, U5) |
| Notifications | `ExecuteSqlCommand` inside open transaction after validation; cleared-assignee reopen skips assignee notify |

---

## 4. Gaps observed at source (no code changes in A5)

| Id | Severity | Finding |
|---|---|---|
| W-1 | Medium | P-1 pure reassign helpers are not the production call path. Pure `IsActiveGroupMember` omits `SupportGroup.IsActive` and `SupportGroup.CompanyId`, which the EF version checks. No observed test-vs-production expectation divergence: the earlier claim about test line 646 is withdrawn (see G-02). Tracked with G-01 as one workstream. |
| W-5 | Low–Medium | `RejectTicket` / `AddComment` SLA calls lack the local `InvalidOperationException` guard (N-1) |
| W-6 | Low | `ItsmTenantContext.ResolveCompanyId` uses unordered `FirstOrDefault` on `EmployeeCode`; uniqueness not established (R-P2-1) |
| W-7 | Low | PA peer-assignment audit has no status context (N-3) |
| W-2 | Low / UX | Pending Approval still shows reassign UI (including self) that the service will refuse |
| W-3 | Info | Reopen may leave In Progress + unassigned after clearing ineligible assignee (owner product decision) |
| W-4 | Info | Duplicate Pending Approval string checks vs shared predicates in a few places |

---

## 5. What this document does **not** prove

- Deployed Appsuat DLL behaviour (owner SHA evidence + live A5 cases)
- Actual audit rows written under load
- Cross-company live denial when no other-company Active fixture exists
- Unit-test execution in this A5 session (unless separately recorded as observed)
