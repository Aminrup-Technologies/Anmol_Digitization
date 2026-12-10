# ITSM Phase 1B – Final R6/R7/TAT Correction Pass

## Tip recorded

| Item | Value |
|------|-------|
| Worktree | `D:\PersonalRnD\AminrupWorks\Anmol_ITSM_R6_FinalApproval` |
| Branch | `cursor/itsm-r6-final-approval-status-22da` |
| HEAD | `677a87c51098bfe0386686bb191fe31570a86f30` |
| Ops | No commit / push / merge / deploy / SQL / migration / schema |
| PR touch | None (#257 / #258 / #259 untouched) |

## Evidence files (this pass)

| Artifact | Filename |
|----------|----------|
| Package | `itsm-phase1b-final-r6-r7-tat-correction-pass-package.md` |
| Diff | `itsm-phase1b-final-r6-r7-tat-correction-pass.diff` |
| Verify log | `itsm-phase1b-final-r6-r7-tat-correction-pass-verify.log` |

## SHA-256 verification

| Field | Value |
|-------|-------|
| Diff filename | `itsm-phase1b-final-r6-r7-tat-correction-pass.diff` |
| Byte size | 175575 |
| Line count | 3775 |
| SHA-256 | `5AEEF96DDEE5F0B5E4482F4CFD354757942157770D7CE8BC77005D70DC1B7A74` |
| Prior package SHA-256 | `58577CD0B9FE20C23344176201F3811E7413D8042DCC2E7B01A1CFF2C12BBC55` |
| Differs from prior | **Yes** |

Diff contents verified to include: `TatPauseConfiguration`, `LoadPauseConfiguration`, `TryValidateClockPolicyReferences`, `ResumeClock`, `RequireResumeClock`, `OnApprovalCompleted`, `OnTicketRejected`, `SlaClockResumeRules`.

## 1. Changed-file inventory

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

### Untracked (implementation)

- `AnmolDristi/ITSM/BLL/FinalApprovalStatusRules.cs`
- `AnmolDristi/ITSM/BLL/SlaApprovalCompletionRules.cs`
- `AnmolDristi/ITSM/BLL/SlaClockResumeRules.cs`
- `AnmolDristi/ITSM/BLL/SlaRejectionClockRules.cs`
- `AnmolDristi/ITSM/BLL/TicketTatRules.cs`
- `AnmolDristi/ITSM/BLL/TicketTatService.cs`
- `docs/itsm-r7-tat-metrics-completion.md`

## 2. Finding A – TAT fail-closed handling

1. `TatPauseConfiguration` distinguishes **Valid** (including zero pause names), **NoClockBound**, and **Invalid**.
2. `TicketTatRules.TryValidateClockPolicyReferences` requires same-company snapshot + policy and `clock.PolicyId == snapshot.PolicyId`.
3. `TicketTatRules.TryValidateCalendarOwnership` gates `SlaCalendar.CompanyId`.
4. `TicketTatService.LoadPauseConfiguration` uses EF6 `AsNoTracking().Select()` projections; invalid chain → `Invalid()` — never an empty-list substitute.
5. `TicketTatRules.Measure(..., TatPauseConfiguration, calendar)` nulls the effective calendar when configuration is invalid → **both** Closure and Resolution hours unavailable (timestamps may still show).
6. `MakesHourMetricsUnavailable` documents the fail-closed predicate for tests.

## 3. Finding B – tenant-safe ResumeClock

1. `ResumeClock` loads via `LoadOwnedCalendarDto`: EF6 `AsNoTracking().Select()`, requires `version.Id == clock.CalendarVersionId` and `SlaCalendar.CompanyId == clock.CompanyId`.
2. On failure: returns `CalendarUnavailable`; **does not** clear `PausedAt` or mutate dues.
3. `RequireResumeClock` throws with an explicit message for approval / status-change resume.
4. `ResumeOrFinalizePauseForStop` (rejection / Response stop / Resolution stop): tenant gate still blocks foreign due calc; wall-clock pause finalisation then stop at the event timestamp.
5. `OnStatusChanged` / `OnApprovalCompleted` now company-filter snapshots and policies; paused clock + missing/cross-company snapshot → abort.
6. `ChangeStatus` and `ApproveTicket` catch `InvalidOperationException`, roll back the ambient transaction, return Fail.

## 4. Approval rollback and rejection finalisation

| Path | Behaviour |
|------|-----------|
| Final approval, resume fails | `ApproveTicket` Rollback → Fail; approval/status/audit not committed |
| Status leave-pause, resume fails | `ChangeStatus` Rollback → Fail |
| Rejection + invalid calendar | Clock still stops at reject time; pause minutes accumulated; PausedAt cleared; dues **not** recalculated from foreign calendar; StopReason preserved; monitor-ineligible |

## 5. Tests (PURE-RULE vs EF6)

All SlaTests in this suite are **pure-rule** (no live SQL / DbContext). They prove decision contracts that production catch/rollback paths implement. They do **not** claim observed EF6 transaction commit/rollback against a database.

Notable additions this pass: TAT-P1c (valid empty pauses), TAT-P5a/b (missing snapshot vs policy), RC-C1–C5 (status leave-pause, multi-clock approval, post-reject monitor).

## 6. Validation (observed)

MSBuild 14.0.25420.1, Configuration=Release, Platform=AnyCPU:

| Command | Exit | Count |
|---------|------|-------|
| ApprovalRulesTests build+run | 0 | 23 PASS |
| SupportGroupTests build+run | 0 | 42 PASS |
| SlaTests build+run | 0 | 106 PASS |
| AnmolDristi.csproj Release | 0 | build OK (pre-existing warnings only) |
| `git diff --check HEAD` | 0 | clean |

Exact commands and full console: `itsm-phase1b-final-r6-r7-tat-correction-pass-verify.log`.

## 7. Remaining limitations

- No live EF6 integration test against SQL Server was executed (AGENTS.md read-only default; task did not authorize a named environment).
- Pure-rule abort contracts mirror production `catch (InvalidOperationException)` + `Rollback`; database transaction behaviour is therefore **not** claimed as observed.
- Admin/Manager RoleKey claim gap unchanged.
- `Tickets.AssignedOn` not introduced.
- No new RoleKeys or PermissionKeys.

## 8. Confirmation

No SQL, migration, commit, push, merge, or deployment. Branch remains uncommitted at HEAD `677a87c51098bfe0386686bb191fe31570a86f30`.
