# ITSM Phase 1B – Final R6/R7/TAT Review Package

| | |
| :--- | :--- |
| **When** | 3 December 2026 (Asia/Calcutta) |
| **Worktree** | `D:\PersonalRnD\AminrupWorks\Anmol_ITSM_R6_FinalApproval` |
| **Branch** | `cursor/itsm-r6-final-approval-status-22da` |
| **HEAD / Base** | `677a87c51098bfe0386686bb191fe31570a86f30` — Fix mapped approver queue visibility |
| **Disposition** | **Uncommitted working tree only.** No commit, push, merge, deploy, SQL, or migration. |
| **Full diff artifact** | `docs/itsm-phase1b-r6-r7-tat-final-review.diff` (86 314 bytes, 1 852 lines; tracked + untracked) |
| **Verify log** | `docs/itsm-phase1b-r6-r7-tat-final-review-verify.log` |

This package is **read-only evidence**. No source in the worktree was modified while assembling it.

---

## 1. Branch / HEAD / working tree

```text
branch: cursor/itsm-r6-final-approval-status-22da
HEAD:   677a87c51098bfe0386686bb191fe31570a86f30
subject: Fix mapped approver queue visibility
commits ahead of base: none (HEAD == base)
```

### Modified (13)

| Path |
| :--- |
| `AnmolDristi/AnmolDristi.csproj` |
| `AnmolDristi/ITSM/BLL/SlaClockService.cs` |
| `AnmolDristi/ITSM/BLL/SupportGroupRules.cs` |
| `AnmolDristi/ITSM/BLL/TicketDetailService.cs` |
| `AnmolDristi/ITSM/BLL/TicketUpdateService.cs` |
| `AnmolDristi/ITSM/UI/TicketDetail.aspx` |
| `AnmolDristi/ITSM/UI/TicketDetail.aspx.cs` |
| `tests/ITSM.ApprovalRulesTests/ItsmApprovalRulesTests.csproj` |
| `tests/ITSM.ApprovalRulesTests/Program.cs` |
| `tests/ITSM.SlaTests/ItsmSlaTests.csproj` |
| `tests/ITSM.SlaTests/Program.cs` |
| `tests/ITSM.SupportGroupTests/ItsmSupportGroupTests.csproj` |
| `tests/ITSM.SupportGroupTests/Program.cs` |

### Untracked (5)

| Path |
| :--- |
| `AnmolDristi/ITSM/BLL/FinalApprovalStatusRules.cs` |
| `AnmolDristi/ITSM/BLL/SlaRejectionClockRules.cs` |
| `AnmolDristi/ITSM/BLL/TicketTatRules.cs` |
| `AnmolDristi/ITSM/BLL/TicketTatService.cs` |
| `docs/itsm-r7-tat-metrics-completion.md` |

### Diffstat vs `677a87c` (tracked only)

```text
 13 files changed, 758 insertions(+), 41 deletions(-)
```

Plus 5 untracked new files in the full review diff.

---

## 2. Scope map vs requested topics

| Requested topic | Present in this tip? | Evidence |
| :--- | :--- | :--- |
| R6 final approval status | **Yes** | `FinalApprovalStatusRules.cs`; `ApproveTicket` uses `ShouldApplyFinalLifecycleStatus` / `ResolvePostApprovalStatusName` |
| R6 Support Group claim/assign | **Yes** | `CanClaimAsGroupMember` / `CanGroupMemberAssignMember`; `TakeOwnership`/`ReassignTicket`/`TicketDetailService` use `IsActiveGroupMember` |
| R7 approval Response-clock correction | **No dedicated correction in this tip** | `SlaClockTransitionRules.cs` **absent**; `ApproveTicket` does **not** call `OnStatusChanged`. Response stop remains only on `ChangeStatus` / `OnCommentAdded`. Because approval never invokes the status-clock hook, approver-driven `In Progress` does not stop Response via that path. |
| R7 rejection clock-stop | **Yes** | `OnTicketRejected` + `SlaRejectionClockRules`; wired from `RejectTicket` |
| R7 Closure TAT | **Yes** | `TicketTatRules` / `TicketTatService`; UI Closure TAT |
| R7 Resolution TAT | **Yes** | same; UI Resolution TAT |
| Ticket Detail UI | **Yes** | labels + `BindSlaClocks` |
| Related tests / csproj | **Yes** | ApprovalRules, SupportGroup, SlaTests (+ TAT) |

---

## 3. New file sources

Complete contents are in the worktree and embedded in  
`itsm-phase1b-r6-r7-tat-final-review.diff`. Summaries:

### `FinalApprovalStatusRules.cs` (49 lines)
- Assigned → `In Progress`; blank/whitespace assignee → `New`
- Final transition only when no Pending approvals remain

### `SlaRejectionClockRules.cs` (136 lines)
- `ResolveStopReason` = terminal status (`Rejected` / `Cancelled`)
- `TryApplyRejectionStop`: finalise pause, set `StoppedAt`/`StopReason`, preserve `ClockStart`
- Skip already-stopped; monitor ineligibility helper

### `TicketTatRules.cs` (321 lines)
- Assignment start, processing start (reopen-aware), pause intervals, BH elapsed via `SlaBusinessTimeCalculator.BusinessHoursBetween`
- `Measure(...)` returns Closure + Resolution hours without mutating clocks

### `TicketTatService.cs` (153 lines)
- Company-scoped ticket + audit load
- Pause names from ticket’s SLA policy; calendar from ticket clock `CalendarVersionId`

### `docs/itsm-r7-tat-metrics-completion.md`
- Timestamp sources, schema gaps (`AssignedOn`), before/after display

---

## 4. Test commands and results (re-run for this package)

MSBuild: `C:\Program Files (x86)\MSBuild\14.0\Bin\MSBuild.exe`

```text
msbuild tests\ITSM.ApprovalRulesTests\ItsmApprovalRulesTests.csproj /p:Configuration=Release /p:OutputPath=bin\Release\ /p:DefineConstants=TRACE /v:m /nologo
tests\ITSM.ApprovalRulesTests\bin\Release\ItsmApprovalRulesTests.exe
→ BUILD 0 / RUN 0 — All ITSM approval-rule tests passed. (22 PASS)

msbuild tests\ITSM.SupportGroupTests\ItsmSupportGroupTests.csproj /p:Configuration=Release /p:OutputPath=bin\Release\ /p:DefineConstants=TRACE /v:m /nologo
tests\ITSM.SupportGroupTests\bin\Release\ItsmSupportGroupTests.exe
→ BUILD 0 / RUN 0 — All ITSM R6 support-group tests passed.

msbuild tests\ITSM.SlaTests\ItsmSlaTests.csproj /p:Configuration=Release /p:OutputPath=bin\Release\ /p:DefineConstants=TRACE /v:m /nologo
tests\ITSM.SlaTests\bin\Release\ItsmSlaTests.exe
→ BUILD 0 / RUN 0 — All ITSM R7 SLA / WHO-1 tests passed.
   includes R7-R1…R8 and TAT-1…TAT-8
```

---

## 5. Full .NET Framework 4.8 Release build

```text
msbuild AnmolDristi\AnmolDristi.csproj /p:Configuration=Release /t:Build /v:m /nologo
→ EXIT 0
→ AnmolDristi -> ...\AnmolDristi\bin\AnmolDristi.dll
```

(Pre-existing CS0168/CS0219/CS1998 warnings only; no errors.)

---

## 6. `git diff --check`

```text
git diff --check
DIFF_CHECK_EXIT=0
```

---

## 7. Constraint confirmation

| Action | Occurred? |
| :--- | :--- |
| Database / migration execute | **No** (no migration files in WT status) |
| Commit | **No** (HEAD still `677a87c`; changes unstaged/untracked) |
| Push | **No** (no remote branch tip advance for this branch name on origin in prior checks; HEAD uncommitted) |
| Deploy | **No** |
| Modify PRs #257/#258/#259 | **No** |
| Worktree source edited during this review package turn | **No** |

---

## 8. Specific review explanations

### 8.1 Create-time vs first manual assignment

- **Create-time assignee** (individual dispatch): `AssigneeCode` set at insert; audit is `Created` only (no `Reassignment`).  
  `TicketTatService` sets `createdWithAssignee=true` when there is **no** `Reassignment` with `OldValue=Unassigned` and the ticket shows assignee evidence → `ResolveAssignmentStart` returns **`CreatedOn`**.
- **First manual claim**: earliest `TicketAuditLog` with `ActionType=Reassignment`, `OldValue=Unassigned`, non-blank NewValue → that **`ActionedOn`**.

There is **no** `Tickets.AssignedOn` column (documented gap).

### 8.2 Subsequent reassignment preserves Closure start

`ResolveAssignmentStart` takes the **earliest** Unassigned→assignee claim (or CreatedOn). Later `Reassignment` A→B is ignored for the start. Pure test TAT-4 / TAT-4b.

### 8.3 Processing start after reopen

`ResolveProcessingStart`:
1. Scan StatusChange audits in order.
2. If any `Resolved` → `In Progress` (reopen), use the **latest** such `ActionedOn`.
3. Else use the **first** StatusChange whose `NewValue` is `In Progress`.

End remains `Tickets.ResolvedOn` (last resolve overwrites the column).

### 8.4 Multiple configured pause intervals

`BuildPauseIntervals`:
- Pause set = configured policy status names (e.g. On Hold, Pending Approval).
- Entering a pause status opens an interval; leaving closes it.
- Open pause at window end closes at `windowEnd`.
- `ComputeElapsedBusinessHours` sums `BusinessHoursBetween` over **active** (non-pause) segments only — supports multiple disjoint pauses.

### 8.5 Company-scoped calendar

`TicketTatService.LoadCalendarForTicket`:
1. Load `TicketSlaClocks` for `(ticketId, companyId)` → `CalendarVersionId`.
2. Load that `SlaCalendarVersions` (+ hours/holidays/calendar TZ).
3. Missing clock/calendar → `calendar=null` → hours null (timestamps may still surface).

Pause names from the same ticket’s `PolicyId` → `SlaPolicyPauseStatuses`.

### 8.6 Missing / incomplete audit history

- Never assigned + no Unassigned claim → `AssignmentStart=null` → no Closure hours.  
- Never entered In Progress → `ProcessingStart=null` → no Resolution hours.  
- Missing calendar → hours null; UI shows window text without BH when possible.  
- Empty audits / wrong company id on service → null measurement or null starts (TAT-7).

### 8.7 Why SLA clock records remain unchanged

- TAT path is **read-only** (`AsNoTracking` + pure `TicketTatRules.Measure`).
- It does not call stop/pause/bind on `TicketSlaClock`.
- Rejection stop (`OnTicketRejected`) only updates still-running clocks; already-stopped skipped; `ClockStart` preserved.
- UI appends SLA due/stop text as secondary lines; does not rewrite clock rows.

### 8.8 Where Closure / Resolution TAT are displayed

- **Ticket Detail** meta cards (`TicketDetail.aspx`): labels **Closure TAT** / **Resolution TAT**.
- Bound in `TicketDetail.aspx.cs` → `BindSlaClocks` → `TicketTatService.MeasureForTicket` → `FormatClosureTat` / `FormatResolutionTat`.
- Ticket List still shows Resolution **SLA** due/state only (not Closure TAT hours).

---

## 9. Fixed-timestamp TAT expected values (suite)

| ID | Scenario | Expected |
| :--- | :--- | :--- |
| TAT-1 | Assign 10:00 → Closed 17:00 | 7.0 bh |
| TAT-2 | In Progress 11:00 → Resolved 16:00 | 5.0 bh |
| TAT-3 | + On Hold 12:00–14:00 | 3.0 bh |
| TAT-3b | Closure + Pending Approval 11:00–13:00 | 5.0 bh |
| TAT-4 | Reassign after first assign | start unchanged |
| TAT-5 | Reopen Tue 10:00 → Resolved 12:00 | 2.0 bh |

Calendar: weekday 09:00–18:00 (test helper).

---

## 10. Open gaps for independent reviewers

1. **`AssignedOn` column** not present — assignment start is audit/create heuristic.  
2. **Approval Response-clock correction** (`SlaClockTransitionRules` / `isApprovalDriven`) **not in this tip**; ApproveTicket does not call `OnStatusChanged`.  
3. No live EF6/SQL execution of `RejectTicket` / `MeasureForTicket` in this evidence run.  
4. Ticket List does not show Closure TAT.  
5. Optional Closure SLA metric seed not added (calculated display only).

---

**End of package.** Stopped without commit, push, merge, deploy, or source modification.
