# ITSM Phase 1B – Final Snapshot/Calendar Consistency Correction

## Tip recorded

| Item | Value |
|------|-------|
| Worktree | `D:\PersonalRnD\AminrupWorks\Anmol_ITSM_R6_FinalApproval` |
| Branch | `cursor/itsm-r6-final-approval-status-22da` |
| HEAD | `677a87c51098bfe0386686bb191fe31570a86f30` |
| Ops | No commit / push / merge / deploy / SQL / migration |

## Evidence files

| Artifact | Filename |
|----------|----------|
| Package | `itsm-phase1b-snapshot-calendar-consistency-package.md` |
| Diff | `itsm-phase1b-snapshot-calendar-consistency.diff` |
| Verify log | `itsm-phase1b-snapshot-calendar-consistency-verify.log` |

## SHA-256 verification

| Field | Value |
|-------|-------|
| Diff filename | `itsm-phase1b-snapshot-calendar-consistency.diff` |
| Byte size | 214327 |
| Line count | 4634 |
| SHA-256 | `02B0D3CD93D69892921F8D2CAB249F05AFB62DB033D54F4DA96D7976C005EA01` |
| Prior multi-clock SHA-256 | `C5A5298AFA7B43448212CCF214A8C23528161154CFCFEC8D98547C32F1203F18` |
| Differs from prior | **Yes** (True) |

Diff includes: `TryValidateClockSnapshotCalendarConsistency`, `TryValidateClockBinding`, `SnapshotCalendarVersionId`, `LoadValidatedPauseNamesByPolicy`.

## Correction

1. **TAT** — `LoadAllClockReferences` projects `SlaPolicySnapshot.CalendarVersionId`. `ValidateTatClockSet` / `TryValidateClockBinding` require `clock.CalendarVersionId == snapshot.CalendarVersionId` for every clock, plus existing ownership and Response/Resolution shared-binding invariants. Failure → both hour metrics unavailable.
2. **Lifecycle** — `LoadValidatedPauseNamesByPolicy` projects and validates the same calendar-version consistency; invalid chain aborts non-terminal status / approval transactions.
3. **Tenant isolation** — pause-status reads filter through `SlaPolicy.CompanyId == ticket company`.
4. Preserved: empty pause configs, stopped clocks, rejection finalisation, calendar ownership, approval Response-clock preservation.

## Validation

| Suite | Exit | PASS |
|-------|------|------|
| ApprovalRulesTests | 0 | 23 |
| SupportGroupTests | 0 | 42 |
| SlaTests | 0 | 130 |
| Combined | | 195 |
| AnmolDristi Release | 0 | build |
| `git diff --check HEAD` | 0 | clean |

SC-1…SC-6 are **PURE-RULE** (not live EF6).

## Confirmation

No SQL, migration, commit, push, merge, or deployment.