# ITSM Phase 1B – Targeted R6/R7/TAT Corrections

## Tip recorded

| Item | Value |
|------|-------|
| Worktree | `D:\PersonalRnD\AminrupWorks\Anmol_ITSM_R6_FinalApproval` |
| Branch | `cursor/itsm-r6-final-approval-status-22da` |
| HEAD | `677a87c51098bfe0386686bb191fe31570a86f30` |
| Ops | No commit / push / merge / deploy / SQL / migration / schema |

Artifacts:

- `itsm-phase1b-r6-r7-tat-corrections.diff` (tracked diff + source untracked BLL/docs; excludes this folder’s prior review blobs)
- `itsm-phase1b-r6-r7-tat-corrections-verify.log`

## 1. Changed-file list

### Modified (vs HEAD)

- `AnmolDristi/AnmolDristi.csproj`
- `AnmolDristi/ITSM/BLL/SlaClockService.cs`
- `AnmolDristi/ITSM/BLL/SupportGroupRules.cs`
- `AnmolDristi/ITSM/BLL/TicketDetailService.cs`
- `AnmolDristi/ITSM/BLL/TicketUpdateService.cs`
- `AnmolDristi/ITSM/UI/TicketDetail.aspx`
- `AnmolDristi/ITSM/UI/TicketDetail.aspx.cs`
- `tests/ITSM.ApprovalRulesTests/ItsmApprovalRulesTests.csproj`
- `tests/ITSM.ApprovalRulesTests/Program.cs`
- `tests/ITSM.SlaTests/ItsmSlaTests.csproj`
- `tests/ITSM.SlaTests/Program.cs`
- `tests/ITSM.SupportGroupTests/ItsmSupportGroupTests.csproj`
- `tests/ITSM.SupportGroupTests/Program.cs`

### Untracked (source)

- `AnmolDristi/ITSM/BLL/FinalApprovalStatusRules.cs`
- `AnmolDristi/ITSM/BLL/SlaApprovalCompletionRules.cs` *(new this pass)*
- `AnmolDristi/ITSM/BLL/SlaRejectionClockRules.cs`
- `AnmolDristi/ITSM/BLL/TicketTatRules.cs`
- `AnmolDristi/ITSM/BLL/TicketTatService.cs`
- `docs/itsm-r7-tat-metrics-completion.md`

## 2. Approval pause handling (updated)

1. **Partial approval** — Approval audit only (`Approved (partial)`); status stays `Pending Approval`; no StatusChange; no SLA hook.
2. **Final approval** — same EF6 transaction:
   - Approval audit (`Approved`)
   - Separate **StatusChange** audit: `Pending Approval` → `In Progress` (assignee populated) or `New` (unassigned)
   - `SlaClockService.OnApprovalCompleted` resumes clocks paused under configured pause statuses (typically Pending Approval)
   - Notifications enqueued
3. **Why not `OnStatusChanged`** — that hook stops Response on qualifying `In Progress`. Approvers are not requesters, so a blind reuse would stop Response at approval. `OnApprovalCompleted` resumes only; Response/Resolution stops are omitted.
4. **Rejection** — still `OnTicketRejected` (stop all running clocks).
5. **TAT** — StatusChange into/out of Pending Approval is visible to `TicketTatRules.BuildPauseIntervals`.

## 3. Reopen-aware Resolution TAT (updated)

1. Processing start = latest `Resolved → In Progress`, else first entry to `In Progress`.
2. Current-cycle end = `ResolveCurrentCycleResolvedOn`: latest StatusChange to `Resolved` at/after processing start; else `Ticket.ResolvedOn` only if `≥` processing start.
3. Reopen retains `Ticket.ResolvedOn` in schema/UI path; Measure rejects that stale end → `ResolvedOn` null → UI “awaiting Resolved”.
4. `end ≤ start` → null hours (never completed 0h).
5. Multiple reopen cycles use the latest processing start.
6. Control IDs `lblSlaResponse` / `lblSlaResolution` unchanged.

## 4. Tenant scope + DTO projection

`TicketTatService` reads:

| Source | Scope |
|--------|--------|
| Ticket / TicketAuditLog | `CompanyId == companyId` |
| TicketSlaClock | `CompanyId == companyId` |
| SlaPolicySnapshot | snapshot `CompanyId` must match |
| SlaPolicy (+ pause statuses) | policy `CompanyId` must match |
| SlaCalendarVersion | via parent `SlaCalendar.CompanyId` |

Uses `.AsNoTracking().Select(...)` DTO projections (hours, holidays, timezone). No Include-then-map. Cross-company / missing config → null calendar / empty pauses → unavailable hour metrics.

## 5. Validation (observed)

| Command | Exit |
|---------|------|
| MSBuild 14 ApprovalRulesTests Release + run | 0 (23 PASS) |
| MSBuild 14 SupportGroupTests Release + run | 0 (42 PASS) |
| MSBuild 14 SlaTests Release + run | 0 (85 PASS) |
| MSBuild 14 AnmolDristi.csproj Release | 0 |
| `git diff --check HEAD` | 0 |

## 6. Gaps / limitations

- No EF6 integration tests for ApproveTicket transaction rollback under a live DbContext.
- `OnStatusChanged` (manual ChangeStatus) still stops Response on qualifying In Progress — intentional; only approval uses the dedicated path.
- Admin/Manager RoleKey claim gap unchanged (documented in SupportGroup tests).
- `Tickets.AssignedOn` not introduced.
- Hour metrics unavailable when calendar/policy ownership fails (by design).

## 7. Confirmation

No database mutation, migration, commit, push, merge, or deployment was performed.
