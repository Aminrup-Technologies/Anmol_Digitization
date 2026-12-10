# ITSM Phase E — Remediation Verification Notes

| Field | Value |
|---|---|
| Prepared | 2026-12-05 |
| Branch | `cursor/itsm-phase1b-controlled-uat-consolidated` |
| HEAD | `c61f1e867331678d4f12b7831d06cd7bfa526064` |
| FreeBuff | APPROVE WITH CONDITIONS — focused corrections applied |
| Scope | P-1 / P-2 / P-3 / Pending Approval remediation + condition fixes |

## 1. Evidence classification (mandatory)

| Class | What it covers | Status |
|---|---|---|
| **A. Production-rule tests executed** | Console tests that compile and invoke the same pure production helpers used by BLL (`SupportGroupRules`, `ReopenOwnershipRules`, `PendingApprovalAssignmentRules`, `ActiveAgentLookupRules`, `TicketTatRules`, `ReopenWindowRules`, …) | **Executed** — `ItsmSupportGroupTests` (Release), `ItsmReopenTests` (Debug; no Release OutputPath) |
| **B. Service call-site wiring verified by source review only** | `TicketUpdateService.ReassignTicket` / `TakeOwnership` / `ChangeStatus` + `ApplyReopenOwnership`; `TicketListService.GetActiveAgents` → `ActiveAgentLookupRules.IncludeEmployee`; `TicketDetail.aspx.cs` caller; `TicketDetailService.CanTakeOwnership` | **Source review only** — not runtime-invoked against EF6 |
| **C. EF6 / database-backed mutation paths** | Full `TicketUpdateService` / `TicketListService` transactions against a live `DbConn` | **Not executed** — no dedicated test database authorized; Appsuat/LIVE not used |

Do not treat class A PASS as proof of class C behaviour.

## 2. Condition fixes (this pass)

1. **`GetActiveAgents`** resolves company from authenticated `actorCode` via `ItsmTenantContext.ResolveCompanyId`, then includes rows only when `ActiveAgentLookupRules.IncludeEmployee(companyId, u.CompanyId, u.EmployeeStatus)` is true (shared production predicate; unit tests exercise that method).
2. **`AllowGroupOwnedAssigneeTarget`** removed as a no-op wrapper. Group-owned reassignment uses unconditional `ItsmTicketAccess.IsActiveGroupMember` when `SupportGroupId` is set.
3. This document distinguishes executed rule tests vs source-reviewed wiring vs unexecuted EF paths.

## 3. Web.config working-tree note (no secrets)

| Check | Result |
|---|---|
| Modified before remediation implementation? | **Yes** — already `M` in pre-flight `git status` on 2026-12-05 before code edits |
| Edited by this remediation / condition pass? | **No** |
| Environment target change in working tree vs HEAD? | **Yes (local dirty only)** — active `DbConn` `Initial Catalog` at HEAD is `AnmolDristi`; working tree comments that entry and activates `AnmolDristiDev`. Connection credentials are not reproduced here. |
| Remediation impact | None — treat as pre-existing local configuration drift; do not commit with this change unless separately authorized |

## 4. Commands re-run after condition fixes (observed)

| Command | Exit |
|---|---|
| MSBuild `ItsmSupportGroupTests.csproj` Release Rebuild + `ItsmSupportGroupTests.exe` | **0** PASS |
| MSBuild `ItsmReopenTests.csproj` Debug Rebuild + `ItsmReopenTests.exe` | **0** PASS |
| MSBuild `AnmolDristi.csproj` Release Build | **0** (pre-existing warnings only) |
| `git diff --check` | **0** PASS |

## 5. Explicit non-actions

No SQL execution, database mutation, Appsuat access, IIS change, deploy, publish, stage, commit, push, reset, clean, or stash.
