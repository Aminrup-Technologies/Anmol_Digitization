# ITSM Phase 1B – Final Review Corrections

## Tip recorded

| Item | Value |
|------|-------|
| Worktree | `D:\PersonalRnD\AminrupWorks\Anmol_ITSM_R6_FinalApproval` |
| Branch | `cursor/itsm-r6-final-approval-status-22da` |
| HEAD | `677a87c51098bfe0386686bb191fe31570a86f30` |
| Ops | No commit / push / merge / deploy / SQL / migration / schema |

Artifacts:

- `itsm-phase1b-r6-r7-tat-corrections.diff` (tracked diff + untracked BLL/docs; excludes regenerating this folder’s self-reference loop)
- `itsm-phase1b-r6-r7-tat-corrections-verify.log`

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

### Untracked (source)

- `AnmolDristi/ITSM/BLL/FinalApprovalStatusRules.cs`
- `AnmolDristi/ITSM/BLL/SlaApprovalCompletionRules.cs`
- `AnmolDristi/ITSM/BLL/SlaClockResumeRules.cs` *(new this pass)*
- `AnmolDristi/ITSM/BLL/SlaRejectionClockRules.cs`
- `AnmolDristi/ITSM/BLL/TicketTatRules.cs`
- `AnmolDristi/ITSM/BLL/TicketTatService.cs`
- `docs/itsm-r7-tat-metrics-completion.md`

## 2. Finding A – Fail-closed TAT policy validation

### Problem

`LoadPauseStatusNames` returned an empty pause list on cross-company / missing
policy or snapshot failure. Combined with a valid company calendar,
`TicketTatRules.Measure` still produced Closure/Resolution hours — silently
ignoring configured pause periods.

### Correction

1. `TatPauseConfiguration` distinguishes:
   - **Valid** (including zero configured pause names)
   - **NoClockBound** (no TicketSlaClock; hours still gated by calendar)
   - **Invalid** (missing / cross-company / PolicyId mismatch)
2. `TicketTatRules.TryValidateClockPolicyReferences` requires:
   - snapshot present and `snapshot.CompanyId == ticket company`
   - `snapshot.PolicyId == TicketSlaClock.PolicyId`
   - policy present and `policy.CompanyId == ticket company`
3. `TicketTatService.LoadPauseConfiguration` uses EF6 `AsNoTracking().Select()`
   projections for clock, snapshot, policy, and pause names.
4. `TicketTatRules.Measure(..., TatPauseConfiguration, calendar)` forces
   `effectiveCalendar = null` when configuration is invalid → hour metrics
   unavailable even if the calendar DTO is otherwise valid.
5. Timestamps (assignment / processing / resolved / closed) remain populated
   from audits when known.

### Tests (pure rules)

- TAT-P1 / P1b same-company valid policy + snapshot → hours with pauses excluded
- TAT-P2 cross-company snapshot rejected
- TAT-P3 cross-company policy rejected
- TAT-P4 mismatched clock/snapshot PolicyId rejected
- TAT-P5 missing policy/snapshot invalid; empty pause list remains valid
- TAT-P6 valid calendar + invalid policy → unavailable TAT hours

## 3. Finding B – Tenant-safe ResumeClock

### Problem

`ResumeClock` loaded any calendar version by id (Include graph), and on missing
version cleared `PausedAt` while leaving stale `TargetDue` / `WarningDue`.

### Correction

1. `SlaClockResumeRules` — pure tenant gate + resume/finalize helpers.
2. `SlaClockService.ResumeClock` returns `ResumeOutcome`; loads calendar via
   EF6 `AsNoTracking().Select()` DTO projection filtered by
   `SlaCalendar.CompanyId == clock.CompanyId`.
3. On missing / cross-company calendar: **does not** clear `PausedAt` or mutate dues;
   returns `CalendarUnavailable`.
4. Callers:
   - **OnApprovalCompleted / OnStatusChanged** → `RequireResumeClock` throws
     `InvalidOperationException` with an explicit message.
   - **ApproveTicket** catches that exception, rolls back the ambient transaction,
     returns `TicketUpdateResult.Fail` (approval/status/audit not committed).
   - **OnTicketRejected / StopResponse / StopResolution** →
     `ResumeOrFinalizePauseForStop`: tenant gate still blocks foreign due calc;
     wall-clock pause finalisation then stop at the event timestamp (rejection
     stop semantics preserved).
5. Rejection with a foreign calendar still sets `StoppedAt` / `StopReason` and
   clears `PausedAt` without adjusting dues.

### Tests (pure rules)

- RC-1 same-company resume; ClockStart preserved; dues adjusted
- RC-2 cross-company calendar rejected; clock untouched
- RC-3 missing calendar → CalendarUnavailable; fields unchanged
- RC-4 remaining-BH due-date adjustment (wraps past close)
- RC-5 approval transaction abort when resume fails
- RC-6 rejection still stops without cross-company due adjustment

## 4. Regression preserved

- Partial approval does not change ticket status
- Final approval writes StatusChange audit and resumes configured pauses
- Approval does not stop Response or Resolution
- Rejection stops all running clocks
- Reopened Resolution TAT uses the latest cycle
- Multiple pause/reopen cycles remain correct
- No automatic group assignment; no new permission keys or roles

## 5. Validation (observed)

Exact commands (MSBuild 14.0.25420.1, Configuration=Release, Platform=AnyCPU):

```text
"C:\Program Files (x86)\MSBuild\14.0\Bin\MSBuild.exe" tests\ITSM.ApprovalRulesTests\ItsmApprovalRulesTests.csproj /p:Configuration=Release /p:Platform=AnyCPU /v:minimal
tests\ITSM.ApprovalRulesTests\bin\Release\ItsmApprovalRulesTests.exe
→ EXIT=0 ; PASS count=23

"C:\Program Files (x86)\MSBuild\14.0\Bin\MSBuild.exe" tests\ITSM.SupportGroupTests\ItsmSupportGroupTests.csproj /p:Configuration=Release /p:Platform=AnyCPU /v:minimal
tests\ITSM.SupportGroupTests\bin\Release\ItsmSupportGroupTests.exe
→ EXIT=0 ; PASS count=42

"C:\Program Files (x86)\MSBuild\14.0\Bin\MSBuild.exe" tests\ITSM.SlaTests\ItsmSlaTests.csproj /p:Configuration=Release /p:Platform=AnyCPU /v:minimal
tests\ITSM.SlaTests\bin\Release\ItsmSlaTests.exe
→ EXIT=0 ; PASS count=98

"C:\Program Files (x86)\MSBuild\14.0\Bin\MSBuild.exe" AnmolDristi\AnmolDristi.csproj /p:Configuration=Release /p:Platform=AnyCPU /v:minimal
→ EXIT=0

git diff --check HEAD
→ EXIT=0
```

| Suite | Exit | PASS count |
|-------|------|------------|
| ApprovalRulesTests | 0 | 23 |
| SupportGroupTests | 0 | 42 |
| SlaTests | 0 | 98 |
| AnmolDristi Release | 0 | (build) |
| `git diff --check HEAD` | 0 | (clean) |

Full console capture: `itsm-phase1b-r6-r7-tat-corrections-verify.log`.

## 6. Gaps / limitations

- No live EF6 DbContext integration test for ApproveTicket rollback (pure-rule
  abort contract + production catch/rollback path covered).
- `OnStatusChanged` still stops Response on qualifying In Progress — intentional;
  approval uses `OnApprovalCompleted` only.
- Admin/Manager RoleKey claim gap unchanged.
- `Tickets.AssignedOn` not introduced.

## 7. Confirmation

No database mutation, migration, commit, push, merge, or deployment was performed.
Working tree remains on `cursor/itsm-r6-final-approval-status-22da` at
`677a87c51098bfe0386686bb191fe31570a86f30` with all prior modifications preserved.
