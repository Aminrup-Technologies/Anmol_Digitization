# Independent review — ITSM R7 configurable TAT analysis and SLA monitoring

| | |
| :--- | :--- |
| **Worktree reviewed** | `D:\PersonalRnD\AminrupWorks\Anmol_Digitization` |
| **Branch** | `cursor/itsm-category-order-filters` |
| **HEAD** | `fdb3cf64a07ce7256b96def765d2e81a4e357d5d` — `fix(itsm): pass SupportGroupId for attachment downloads` |
| **Tip context** | R6 support groups merged (`c6d9c8b`); no R7 commit exists |
| **When** | 26 November 2026 |
| **Method** | Read-only review of the ITSM worktree at `HEAD`; source, EF6 migration chain, and `docs/` specifications compared line by line; no build, no SQL, no database contact |
| **Boundaries observed** | No commit, push, tag, deploy; no SQL executed; no migration applied; no `Web.config` read; Cursor's overlapping sources not modified; pre-existing working-tree changes left in place |

---

## 0. Scope finding — there is no R7 artifact in this worktree to review

> **SUPERSEDED 26 November 2026.** This section described the tree before Cursor's
> R7 work landed. An implementation is now present (24 new files: 5 BLL services,
> 12 entities, 1 migration, 1 admin page with code-behind and designer, 1
> permission script). The current verdict is in **§9 (Stage 2)**. This
> section is kept as the record of what the baseline review could and could not
> see; it is not the current state.

This must be stated before any verdict, because it changes what this document is.

| Check | Result |
| :--- | :--- |
| `glob **/*TAT*` | **0 files** |
| `glob **/*SLA*` | **0 files** |
| `glob docs/**/*R7*` | **0 files** |
| `git log --oneline` at `HEAD` | Tip is R6 (`c6d9c8b`, `fdb3cf6`). No R7 commit, branch, or plan document |
| R7 configuration tables / entities / services | None. `ItsmDbContext` (`AnmolDristi/ITSM/DAL/ItsmDbContext.cs`) exposes no TAT/SLA policy `DbSet` |
| R7 admin UI | None. `AnmolDristi/ITSM/UI/` holds `CreateTicket`, `TicketList`, `TicketDetail`, `CategoryConfig`, `ApprovalConfig`, `SupportGroupConfig`, `DownloadAttachment` only |

**Consequence.** Tasks 2 and 8 of the brief ("validate Cursor's proposed R7 configuration schema and service boundaries", "review implementation changes as Cursor progresses") have **no artifact in this repository to validate**. Cursor's R7 work either has not started, or lives in a different worktree that this session cannot see. This review therefore delivers:

1. a verified **as-is audit** of the SLA, lifecycle, priority, audit, and calendar dependencies R7 must build on (§2);
2. **hard constraints** that any R7 proposal has to satisfy, expressed as pass/fail gates (§3), so the proposal can be reviewed the moment it appears;
3. **findings already provable at `HEAD`** that will block R7 if carried forward unchanged (§2);
4. an **R7 UAT matrix** written against the current data model (§4).

A green gate in §3 must not be read as approval of Cursor's design. No design was present to approve.

---

## 1. Final disposition

| Gate | Status |
| :--- | :--- |
| R7 implementation present in this worktree | **No — absent** |
| As-is SLA calculation audited | **Done — 4 Blocker-class defects** |
| Ticket lifecycle / reopen / reassignment audited | **Done** |
| Priority target model audited | **Done — single scalar, no history** |
| Audit-event and calendar dependencies audited | **Done** |
| CompanyID / BranchID isolation on existing paths | **Sound on read and mutate paths; 1 key-mismatch hazard (B3)** |
| Historical preservation / backfill position | **Defined — cannot be backfilled truthfully (§5)** |
| R7 UAT matrix | **Delivered (§4, 36 cases)** |
| Build / compile / runtime / database verification | **Not run — out of scope for a read-only review; no R7 code existed to compile** |
| Ready to declare R7 review-complete | **No** — nothing to sign off yet |

**Verdict:** the existing SLA subsystem is **not a viable foundation** for configurable TAT monitoring without the four Blocker fixes in §2. It computes a due date inside a single code path, prints it once in an email, and discards it. The repository has no stored SLA state, no breach engine, and no working-hours arithmetic that matches the specification it cites.

---

## 2. Findings

Classification: **Blocker** — R7 cannot be correct until fixed; **Major** — R7 will be wrong or unauditable in a named scenario; **Minor** — defect with contained blast radius; **Advisory** — repository hygiene or documentation, no code change implied.

### R7-B1 · Blocker · SLA start and due date are computed and then discarded

**Facts (evidence).**

- `AnmolDristi/ITSM/BLL/TicketService.cs` L153–157 computes the window:
  `resolutionHours` from `priority.SlaResolutionHours`; `createdOn = DateTime.Now`; `_slaService.CalculateSla(requester.BranchId, createdOn, resolutionHours)`.
- L229–250 constructs the `Ticket` and persists it. **No SLA value is assigned.** The object exposes `CreatedOn`, `ResolvedOn`, `ClosedOn` only.
- `AnmolDristi/ITSM/DAL/Entities/Ticket.cs` has no SLA property.
- `AnmolDristi/ITSM/DAL/Migrations/202608120550515_InitialItsmSchema.cs` L79–120 defines `itsm.Tickets` with no SLA column. The full chain (`InitialItsmSchema` → `AddTicketAuditLog` → `AddTicketCompanyId` → `AddBranchLegacyId` → `AddApprovalConfiguration` → `CatalogDisplayOrder` → `AddSupportGroups`) adds only `CompanyId` (`202608210700000_AddTicketCompanyId.cs` L20) and `SupportGroupId` (`202611261430000_AddSupportGroups.cs` L72).
- The only consumer of `SlaResult` outside creation is the email body: `TicketService.cs` L546 `"<strong>SLA Due:</strong> " … slaDueDate`.

**Impact.** There is no ticket-level SLA state anywhere in the system. R7's "configurable TAT analysis and SLA monitoring" has no anchor to monitor, no value to pause, no baseline to reset on reopen, and no target to snapshot for historical reporting. Every monitoring requirement in the brief currently has nowhere to read from.

**Remediation.**
1. Add immutable snapshot columns on `itsm.Tickets`, written in the **same** `SaveChanges`/transaction as the row (the create path already opens a transaction at `TicketService.cs` L102):
   `SlaPolicyRevisionId` (nullable, FK), `SlaClockType` (`Business`|`Calendar`), `SlaTargetMinutes` (INT — store minutes, not hours; `SlaResolutionHours` is whole-hour only), `SlaStartUtc`, `SlaDueUtc`, `SlaPausedSeconds`, `SlaState` (`Pending`|`Running`|`Paused`|`Met`|`Breached`|`Cancelled`), `SlaStoppedUtc`.
2. Do **not** compute due dates on the fly in list/detail queries. A stored value is the only thing that can be paused, audited, and reconciled.
3. Emit the snapshot to the email from the stored row, not from a local variable.

---

### R7-B2 · Blocker · "Business hours" arithmetic is actually wall-clock-until-midnight

**Facts (evidence).** `AnmolDristi/ITSM/BLL/SlaService.cs`:

- L123–163 `AddBusinessHoursSkippingWeekends` consumes `Math.Min(remaining, hoursUntilMidnight)` (L157) and only skips whole weekend days (L142). `dbo.VMS_PlantTimings` is **never consulted** for the duration.
- Working hours are used only to choose a *start*: `ResolveSlaStartTime` L56–89 → `GetPlantTiming` L165–172.
- L112–119: a non-weekend day whose timing row **exists** but has `OpenTime == null` returns `candidateDate` — midnight — i.e. a closed day is treated as open from 00:00.
- L64–67: a branch with **no** timing row is treated as "always open", so a missing configuration silently yields a 24×7 SLA instead of an error.

**Worked example (fact, derived from the code).** Branch open 09:00–18:00, 8-hour target, ticket created 14:00 Wednesday.
Start = 14:00; consume 8 hours to midnight = due **22:00 Wednesday** — four hours after the facility closes. Under real business-hours arithmetic the answer is 13:00 Thursday.

**Impact.** The class of tickets whose target window crosses a close-of-business boundary — the normal case for P1/P2 — gets a wrong due date. R7 "configurable TAT" would make the error configurable rather than remove it.

**Remediation.** One calculator that walks **open intervals**: resolve the branch's open/close for the day, consume only within those intervals, advance to the next open interval when exhausted. Distinguish three states explicitly — *open interval*, *closed day*, *configuration missing* — and make *missing* a hard failure (or an explicit `24x7` policy flag), never a silent fallback. Cover with the boundary cases in §4.

---

### R7-B3 · Blocker · Branch key mismatch: the calendar is keyed by legacy `Branch_ID`, tickets by identity `Id`

**Facts (evidence).**

- `TicketService.cs` L156–157 passes **`requester.BranchId`** — the legacy business key stored on `MST_UserMaster` — into `CalculateSla`.
- `SlaService.GetPlantTiming` L165–172 matches `t.Branch_ID == branchId` on `PlantTimings.Branch_ID`.
- `dbo.VMS_PlantTimings.Branch_ID` is written by VMS from its branch id: `AnmolDristi/VMS_OrganizationDetails.aspx.cs` L694 `INSERT INTO VMS_PlantTimings (Branch_ID, …) VALUES (@BranchID, …)`, and read by `VmsHelper.cs` L261 `WHERE Branch_ID = @BranchID`.
- **`Tickets.BranchId` is a different number.** `TicketService.cs` L110–122 resolves `MST_Branch.Branch_ID` → `MST_Branch.Id` and stores `branch.Id`. `Branch.cs` documents exactly this: `Branch_ID` is legacy ("e.g. 1966"), `Id` is identity ("e.g. 4"); `Tickets.BranchId` references `MST_Branch.Id`.
- The migration confirms the FK: `InitialItsmSchema.cs` L104 `.ForeignKey("dbo.MST_Branch", t => t.BranchId)`.

**Impact.** Any R7 recalculation, poller, or admin preview that passes `ticket.BranchId` to `CalculateSla` will match **no** `VMS_PlantTimings` row and, by L64–67, silently fall into the always-open branch. The result is a plausible-looking but wrong due date, with no exception and no log line. This is the single most likely R7 defect because the ticket row is the obvious input and it carries the wrong key.

**Remediation.** Add an explicit resolver (`ToLegacyBranchId(int branchId)` / `ToBranchId(int legacyBranchId)`) in the ITSM BLL, use it at every boundary, and unit-test both directions. Better: store the legacy branch key on the ticket as `SlaBranchKey` at create so the SLA snapshot is self-describing. Never rely on a bare `int branchId` parameter meaning one or the other.

---

### R7-B4 · Blocker (for R7 scope) · No SLA evaluation engine and no idempotent alert state exist

**Facts (evidence).**

- `docs/06-implementation/technical-guidelines.md` L13–54 requires a scheduled `SlaPollingService` every 15 minutes, an 80% warning, a 100% breach, and `itsm.TicketSlaAlerts` for idempotency.
- Repository search for `SlaPollingService`, `TicketSlaAlerts`, `TicketClosureService`: **0 matches in source**. They appear only inside `docs/`.
- `AnmolDristi/Global.asax.cs` L16 runs only a cleanup timer; there is no SLA job.
- `ItsmNotification.Enqueue` (`AnmolDristi/ITSM/BLL/ItsmNotification.cs` L92–105) writes `SourceModule 'ITSM'` with **no** `EventType` column in its INSERT list — the guidelines' `EventType = 'SlaWarning80' | 'SlaBreach100'` contract is not implemented.

**Impact.** R7's monitoring half does not partially exist; it does not exist. There is also no scheduler ownership decision on record in the repo (SQL Agent vs Windows Service), and no idempotency key, so a naive first implementation will re-notify on every poll.

**Remediation.**
1. Decide and record the scheduler owner (Agent job recommended by the same guidelines, L23) — this is an environment/IT decision, not a code choice to make silently.
2. Create `itsm.TicketSlaAlert` with `UNIQUE (TicketId, SlaPolicyRevisionId, ThresholdCode)` so re-polling is a no-op; insert and ticket-state update in one transaction.
3. Record every alert with the policy revision and threshold used, so a later configuration change does not rewrite the audit trail.
4. Add `EventType` (or an equivalent discriminator) to the queue insert before claiming threshold notifications.

---

### R7-M1 · Major · `Resolved` is non-terminal, so `!IsTerminal` is not an SLA-open predicate

**Facts.** `AnmolDristi/ITSM/DAL/Migrations/Configuration.cs` L27–36 seeds `Resolved` with `IsTerminal = false` (only `Closed`, `Cancelled`, `Rejected` are terminal). `TicketListService.cs` L386–390 uses `filter.OpenOnly → !t.Status.IsTerminal`. The guidelines' polling predicate (L30–34) is *not terminal* **and** `ResolvedOn IS NULL`.

**Impact.** An R7 poller that copies the queue's `!IsTerminal` predicate keeps counting resolved tickets against the clock and will raise breach alerts for work already completed. Because `IsTerminal` is **data**, not code, this also differs per environment.

**Remediation.** Define SLA applicability on an explicit lifecycle class (`SlaRunning`, `SlaStopped`, `SlaNotApplicable`) mapped from status name, or key off `ResolvedOn`/`SlaStoppedUtc`. Do not infer it from `IsTerminal`, and do not add a status row without updating the map. Verify seeded values per environment before UAT.

---

### R7-M2 · Major · Priority override changes the target with no recalculation rule, and priority doubles as the queue sort key

**Facts.**

- `TicketUpdateService.OverridePriority` (L466–540) sets `ticket.PriorityId = newPriorityId` (L518) and writes one audit row. No SLA recompute, no snapshot, no policy revision.
- `TicketListService.cs` L454 `PrioritySortOrder = t.Priority.SlaResolutionHours`, used by `SortQueue` L466–471 and a duplicate sort at L225–227. **SLA hours are the queue ordering key.**
- `PriorityCalculationService.cs` L31–54 falls back matrix → `P4` → "longest `SlaResolutionHours`", silently, when the matrix has no row.

**Impact.** (a) R7 must decide whether a priority change *recomputes* the remaining target or *preserves* the original commitment. Today neither happens, so behaviour is undefined. (b) If R7 allows per-category or per-matrix-cell targets, two tickets can share a priority but have different SLA hours — the queue sort then orders by an attribute that no longer means "priority rank", and ordering changes silently. (c) The fallback chain hides missing matrix rows and would invent a target instead of reporting the gap.

**Remediation.** Choose and document one rule (recommend: **preserve the original snapshot**, record a new segment with the new target). Store the applied `SlaPolicyRevisionId` on every change. Add a real `SortOrder`/`Rank` to `itsm.MST_Priority` and sort on that instead of SLA hours. Make the matrix fallback fail-closed at administration time and log at runtime.

---

### R7-M3 · Major · Reassignment, take-ownership, and group assignment have no clock semantics

**Facts.** Three write paths change the assignee without touching any clock: `ReassignTicket` (L329), `TakeOwnership` (L229), and the group-TL branch inside `ReassignTicket` (L380–400). The audit row carries `OldValue`/`NewValue` (≤200 chars, `TicketAuditLog.cs` L55–65) and a reason (≤1000). There is no ownership-segment table.

**Impact.** R7 cannot answer "was the delay caused by the vendor, the previous agent, or the receiving group?" from the current model. Per-assignee TAT analysis — implied by "configurable TAT analysis" — is impossible without segments.

**Remediation.** Add `itsm.TicketSlaSegment` (`TicketId`, `AssigneeCode`/`SupportGroupId`, `FromUtc`, `ToUtc`, `Cause`, `PolicyRevisionId`) written on every ownership change in the same transaction. Recommend the clock does **not** reset on reassignment (the requester's commitment is unchanged), and state that in the UAT expected results.

---

### R7-M4 · Major · Reopen leaves `ResolvedOn` set and has no SLA restart

**Facts.** `TicketUpdateService.cs` L142 sets `ticket.ResolvedOn = now` on Resolved. The reopen branch (Resolved → In Progress) at L180–206 explicitly comments at L205: *"ResolutionText and ResolvedOn stay. There is no stored SLA to restart."* It does not clear `ResolvedOn`.

**Impact.** After reopen, the ticket is simultaneously "resolved" and "open". Any metric or poller keyed on `ResolvedOn IS NULL` (the guidelines' own predicate) excludes a live ticket; any "resolved within SLA" metric counts a stale resolution time. R7 must not inherit this ambiguity.

**Remediation.** Either clear `ResolvedOn` on reopen and keep history in the audit log / a resolution-episode table, or keep it and add `ReopenedOn` + `ResolutionAttemptNo` with an explicitly documented metric rule. Decide once; apply to the poller, the list, and every report.

---

### R7-M5 · Major · The business calendar has no holiday concept, and the fallback contradicts it

**Facts.** `AnmolDristi/ITSM/DAL/Entities/Calendar.cs` L15–27 exposes exactly `CalendarDate`, `IsWeekend`, `FinancialYear`, `FinancialQuarter`, `IsMonthEnd`, `IsQuarterEnd` — **no** `IsHoliday`/`IsWorkingDay`. `docs/05-data-architecture/phase-1-schema.md` L27 documents the same column set. The `dbo.MST_Calendar` DDL is **not in this repository** (RC-018 packaging was removed from `HEAD`; `docs/INDEX.md` §9 records the absence). `SlaService.IsWeekend` L172–178 falls back to Sat/Sun when no row exists for a date.

**Impact.** "Calendar-time" with declared holidays cannot be expressed without a schema decision — this is not a configuration row. The Sat/Sun fallback also contradicts a data-driven calendar for any six-day branch.

**Remediation.** Raise this as a **schema decision for the owner**, not an implementation detail: add `IsHoliday` (and/or `IsWorkingDay`) to `dbo.MST_Calendar`, confirm who maintains it, and obtain the DDL from the environment rather than reconstructing it from documentation. Until then, R7 must declare holiday handling out of scope in writing, and the fallback must be a named policy (`WeekendFallback = SatSun`) recorded in the snapshot.

---

### R7-M6 · Major · Every timestamp is server-local `DateTime.Now`, and the audit column is documented as "UTC or local"

**Facts.** `TicketService.cs` L154 `var createdOn = DateTime.Now;`; `TicketUpdateService` uses `var now = DateTime.Now;` in `ChangeStatus`, `TakeOwnership`, `ReassignTicket`, `OverridePriority`, `ApproveTicket`, `RejectTicket`. `TicketAuditLog.cs` L83 comments the timestamp as *"UTC or local timestamp"*. No conversion exists anywhere in `AnmolDristi/ITSM/`.

**Impact.** Pause/resume duration arithmetic, DST transitions, and any cross-timezone reporting are ambiguous. A 25-hour DST day silently adds an hour of "paused" or "running" time depending on where the subtraction happens. If R7 stores UTC while the rest of the module stores local, the two cannot be joined without a documented rule.

**Remediation.** Pick one storage rule and apply it to new columns only (recommend UTC via `DateTime.UtcNow` / `SYSUTCDATETIME()` for SLA columns), display in branch timezone, and state the rule in the R7 design. Do not retro-fit existing local columns in the same change — that would rewrite history.

---

### R7-M7 · Major · The current target model cannot express configuration history

**Facts.** The only target is one scalar: `Priority.cs` L25 `public int SlaResolutionHours`, migrated at `InitialItsmSchema.cs` L219 `c.Int(nullable: false)`. There is no effective date, no revision, no company/branch scope, no applicability matrix, and no seed for priority rows (`Configuration.cs` seeds **statuses only**, L21–37).

**Impact.** If R7 configures TAT by editing `MST_Priority.SlaResolutionHours` in place, every historical ticket's target silently becomes whatever today's value is. That is precisely the "historical configuration preservation" failure the brief asks about, and it is unauditable.

**Remediation.** Immutable, effective-dated policy tables — suggested shape (recommendation, not fact):
`itsm.SlaPolicy` (`Id`, `CompanyId`, `BranchId NULL`, `Name`, `ClockType`, `Revision`, `EffectiveFromUtc`, `EffectiveToUtc NULL`, `IsActive`, audit columns) and `itsm.SlaPolicyRule` (`SlaPolicyId`, `ScopeLevel` ∈ Company/Branch/Category/SubCategory/Item/Priority, `ScopeId`, `PriorityId NULL`, `TargetMinutes`, `PauseOnHold`, `IsActive`). `Tickets.SlaPolicyRevisionId` snapshots the resolved revision. Never update a rule row that a ticket references; add a revision.

---

### R7-M8 · Major · Applicability precedence and conflict detection are undefined, and the existing cascade is a trap

**Facts.** The only precedence rule in the module is dispatch, not SLA: `AnmolDristi/ITSM/BLL/SupportGroupRules.cs` `ResolveDispatch` resolves category group → parent category group → individual mapping, and R6's own review records the accepted limitation that a stale individual row is still overridden by the group. R7 has no analogous rule.

**Impact.** "Configurable TAT" without a stated precedence produces environment-dependent answers. Copying the dispatch cascade would import its group-wins wart into a financial/compliance metric.

**Remediation.** Specify in the design, and enforce in one resolver:
1. Most specific scope wins: Item > SubCategory > Category > Branch > Company > Priority default.
2. Ties at the same scope resolve by explicit `PriorityId` over wildcard, then by highest `Revision`, then fail the configuration as ambiguous — do not pick by `Id`.
3. Enforce with filtered unique indexes on (`SlaPolicyId`, `ScopeLevel`, `ScopeId`, `PriorityId`) where `IsActive = 1`, plus an overlap check on `EffectiveFromUtc`/`EffectiveToUtc` per policy.
4. Publish a read-only admin "conflicts" panel listing overlapping/gapped rules, because a unique index cannot express time-range overlap on its own.

---

### R7-M9 · Major · Tenant isolation is correct today; R7 configuration must not regress it

**Facts (positive — the model to copy).** `TicketDetailService.cs` L146–147 filters `t.Id == ticketId && t.CompanyId == actorCompanyId` before the relationship check; `TicketUpdateService.LoadMutableTicket` L982–993 resolves the actor's company and filters on it, then `RequireRecordedTenant` L1010–1020 refuses tickets with a null `CompanyId`; `TicketListService.cs` L383–384 scopes every queue to `t.CompanyId == actorCompanyId`; `ItsmTenantContext.ResolveCompanyId` returns 0 and callers fail closed.

**Facts (risk).** Branch scoping is **not** uniformly applied: `TicketListFilter.BranchId`/`BranchIds` are optional filters supplied by the UI, and admin screens in R6 reuse `ITSM.ApprovalConfig.Manage` rather than a dedicated key (`SupportGroupConfig.aspx.cs` L31 and the R6 review's "Accepted limits").

**Impact.** An R7 policy table without `CompanyId` would become the first cross-tenant read in the module. A branch-scoped policy resolved from a branch the actor is not assigned to would leak another plant's targets.

**Remediation.** Every new policy table carries `CompanyId` (non-null) and resolves the actor's company server-side — never from a query string or session key. Branch-scoped rows are validated against the actor's authorized branches on write and on resolve. Register a dedicated permission key (e.g. `ITSM.SlaConfig.Manage`) with its own `dbo.Permission` row, role grant, and navigation row; reusing `ITSM.ApprovalConfig.Manage` must be an explicit owner decision recorded in the review, not a copy-paste.

---

### R7-M10 · Major · Scheduler work must be concurrency-safe or it will double-notify

**Facts.** `itsm.Tickets.RowVersion` exists and is used for optimistic concurrency on every mutation path (`Ticket.cs` L160–163; `LoadMutableTicket` L997 sets `OriginalValue`); `TicketUpdateService.ConcurrencyMessage` L45 is the user-facing conflict text. There is **no** equivalent for a background job, and no uniqueness constraint on alert rows because the alert table does not exist.

**Impact.** Two overlapping poll runs (15-minute schedule, slow run, manual re-run, or an IIS recycle) will each see the same qualifying ticket and each enqueue a notification. RowVersion does not help: the poller is not competing with a user, it is competing with itself.

**Remediation.** Idempotency at the database, not in code: the unique key from B4 plus `INSERT … WHERE NOT EXISTS` (or `MERGE` with a holdlock) inside the same transaction that advances `SlaState`. Bound each run and record a run ledger (start, end, scanned, alerted, failed) so a missed run is visible.

---

### R7-M11 · Major · Both calculation guards fail silently

**Facts.** `SlaService.cs` L95–119: the `FindNextOpenTime` search is bounded to 14 days, and on exhaustion returns `fromDate.Date.AddDays(1)` — an arbitrary date. L132–137: the accumulate loop is bounded by `guard < 10000` and returns whatever `cursor` reached.

**Impact.** A misconfigured priority (e.g. `SlaResolutionHours = 999`), an all-weekend calendar, or sparse timings produce a wrong due date with **no** error. R7 makes such configurations reachable through a UI, so the failure mode moves from "impossible" to "one admin mistake".

**Remediation.** Replace silent fallbacks with a typed failure (`SlaCalculationException` with the branch, policy revision, and reason) surfaced to the creator, and validate configuration on save (target ≤ max horizon, calendar coverage ≥ horizon, at least one open interval per week).

---

### R7-A1 · Advisory · `itsm_phase1b_migration.sql` at the repository root is a 0-byte file

**Fact.** `wc -c itsm_phase1b_migration.sql` → **0**.

**Impact.** Any instruction to "run the phase-1b migration" executes nothing and looks successful. If R7 paperwork points at this file as a prerequisite, the gate is fictitious.

**Recommendation.** Record the fact; do not add content silently, and do not delete the file (it may be referenced by release records). Trace the real script set to `AnmolDristi/Database/itsm_*.sql` and name the actual file in R7 documentation.

---

### R7-A2 · Advisory · Specification says priority may not be overridden; the code provides an audited override

**Facts.** `docs/05-data-architecture/phase-1-schema.md` §5.4 states agents may not override `PriorityId` directly and that a change requires editing Impact/Urgency, audited in `TicketHistory` (a table that does not exist in the model). `TicketUpdateService.OverridePriority` L466 implements a direct, ITGC-justified override recorded in `TicketAuditLog`.

**Recommendation.** Per `AGENTS.md` §7, add an **additive** conflict notice citing both sources and mark it pending. Do not reconcile by editing either text. R7 transfers / target changes must cite whichever rule the owner confirms.

---

### R7-A3 · Advisory · Documentation asserts closure services that do not exist

**Facts.** `phase-1-schema.md` L422–428 specifies a 72-hour auto-close via `TicketClosureService`, and L439 a calendar-driven maintenance-ticket job. Neither type exists in source (0 matches).

**Recommendation.** State explicitly in the R7 design that SLA monitoring does **not** include auto-closure, so UAT does not expect a Closed transition that no code performs.

---

### R7-A4 · Advisory · `_merge_tmp/` contains stale duplicate service copies

**Facts.** `_merge_tmp/base_TicketService.cs`, `_merge_tmp/r6_TicketService.cs`, `_merge_tmp/dig_TicketService.cs`, and equivalents for `TicketUpdateService`, `TicketListService`, `TicketDetailService`, `ItsmTicketAccess`, `DispatchService` and the four UI pages are untracked working-tree copies. They differ from the live files (e.g. `_merge_tmp/r6_TicketService.cs` L148 vs `TicketService.cs` L153).

**Recommendation.** R7 edits must target `AnmolDristi/ITSM/**` only. Reviewers should reject any R7 diff that touches `_merge_tmp/`, and the folder should not be treated as a source of truth.

---

### R7-A5 · Advisory · Priority targets cannot be verified from the repository

**Facts.** `Configuration.cs` seeds ticket statuses only. No SQL in the repository inserts `itsm.MST_Priority` or `itsm.MST_PriorityMatrix` (searches for `MST_Priority` in `*.sql` → 0 matches).

**Recommendation.** UAT must **capture** the live priority/matrix values (read-only) before asserting any expected due date, and must not assume the documented matrix (P1–P4 with documented hours) is what an environment holds. This is also why §5 concludes backfill cannot be truthful.

---

## 3. Gates for Cursor's R7 proposal

Once a proposal exists, it should be reviewed against these gates. Each is binary; "partly" is a fail.

| Gate | Pass condition | Tied finding |
| :--- | :--- | :--- |
| G-1 Stored state | Due/start/target/policy revision persist on the ticket in the create transaction; no monitoring value derived on read | B1 |
| G-2 Clock correctness | Business clock consumes only open intervals; calendar clock skips weekends **and** declared holidays; missing config fails loudly | B2, M5, M11 |
| G-3 Key safety | Branch resolution is explicit at every SLA boundary; no bare `branchId`; test proves identity ≠ legacy handling | B3 |
| G-4 Engine | Poller + 80%/100% thresholds + idempotent alert rows + scheduler owner recorded | B4, M10 |
| G-5 Applicability | Written precedence order, specificity resolution, tie-break, and a conflict panel; no reliance on `Id` ordering | M8 |
| G-6 Priority changes | Explicit snapshot-vs-recompute rule; applied revision recorded; queue sort no longer depends on SLA hours | M2 |
| G-7 Ownership changes | Reassignment semantics stated and segmented; clock reset policy explicit | M3 |
| G-8 Reopen | `ResolvedOn`/`SlaStoppedUtc` semantics defined; metrics consistent across list, poller, and reports | M4 |
| G-9 Pause/resume | Hold class → pause; resume recomputes remaining; paused time stored; no double subtraction on repeat transitions | M1, M4 |
| G-10 History | Effective-dated policy revisions; tickets reference the revision; no in-place edit of referenced rules | M7 |
| G-11 Tenant | `CompanyId` on every policy table; server-side resolution; branch authorization on write and resolve | M9 |
| G-12 Authorization | Dedicated permission key + role grant + nav row; admin writes validated server-side and CSRF-protected | M9 |
| G-13 Audit | Every config change, pause, resume, priority override, and alert is audited with actor, before/after, revision | M7, M10 |
| G-14 Time zone | One stated rule for new columns; DST boundary covered by a test | M6 |
| G-15 Migration | Script is idempotent (`IF OBJECT_ID`/`COL_LENGTH` guards), reversible, and reconciled with `__MigrationHistory`; EF **or** SQL per environment, never both | B1, A1 |
| G-16 No regression | R6 group dispatch, tenant isolation, and existing `RowVersion` conflict behaviour unchanged; tests still pass | M9, M10 |

---

## 4. R7 UAT test matrix

Read-only by default. Every case names the fact it protects. "Expected" is stated as an observable outcome, not as an implementation detail. Cases marked **[setup]** require an authorized, named environment; none were executed in this review.

### 4.1 Functional — calculation

| ID | Scenario | Precondition | Steps | Expected |
| :--- | :--- | :--- | :--- | :--- |
| F-01 | Business-clock target inside working hours | Branch 09:00–18:00, P2 = 8h | Create at 10:00 Wed | Start 10:00; due 18:00 Wed (exactly 8 open hours) |
| F-02 | Target crossing close of business | Same branch/target | Create at 14:00 Wed | Due **13:00 Thu**, not 22:00 Wed (protects B2) |
| F-03 | Create before opening | Same branch | Create at 07:30 Wed | Start 09:00 Wed; due 17:00 Wed |
| F-04 | Create after closing | Same branch | Create at 19:00 Wed | Start 09:00 Thu; due 17:00 Thu |
| F-05 | Target spans weekend | Sat/Sun weekend | 8h target created Fri 15:00 | Due Mon 16:00; zero hours consumed Sat/Sun |
| F-06 | Declared holiday | `MST_Calendar` holiday row exists | 8h target spanning the holiday | Holiday contributes zero hours; due shifts by one working day (out of scope if M5 unresolved — record as N/A with reason) |
| F-07 | No calendar row for a date | Gap in `MST_Calendar` | Create spanning the gap | Behaviour equals the documented fallback policy and is logged; no silent variance |
| F-08 | No `VMS_PlantTimings` row | Branch with no timings | Create any ticket | Fails loudly (or applies the explicit 24×7 policy) — **never** silently 24×7 (protects B2) |
| F-09 | Timing row present, `OpenTime` NULL | Closed day configured | Create landing on that day | Day treated as closed; not "open at 00:00" (protects B2 L112–119) |
| F-10 | Six-day branch | Works Saturday, calendar marks it working | Create Friday 17:00, 4h target | Due Saturday, not Monday |
| F-11 | Minutes-precision target | Target 90 minutes | Create at 09:00 | Due 10:30 (protects the minutes-not-hours recommendation, B1) |

### 4.2 Functional — applicability, precedence, conflicts

| ID | Scenario | Precondition | Steps | Expected |
| :--- | :--- | :--- | :--- | :--- |
| F-12 | Most-specific rule wins | Company 8h; Category 4h | Create in that category | 4h target applied and recorded in the snapshot |
| F-13 | Priority-specific beats wildcard at same scope | Category rule 4h wildcard; 2h for P1 | Create P1 in category | 2h applied |
| F-14 | Branch overrides company | Company 8h; Branch 6h | Create at that branch | 6h applied |
| F-15 | Genuine tie | Two active rules, same scope, same specificity | Save the second rule | Save **rejected** as ambiguous; no rule picked by `Id` |
| F-16 | Overlapping effective ranges | Two revisions overlapping in time | Save the overlap | Rejected with both revisions named |
| F-17 | Gap in effective range | Revision ends, next starts later | Create inside the gap | Explicit "no applicable policy" failure; no inherited default |
| F-18 | Matrix gap | Impact×Urgency pair absent | Create that combination | Rejected or flagged, not silently defaulted to P4 (protects M2) |
| F-19 | Conflict panel | Deliberately overlap two categories | Open the panel | Both rules listed with the overlap window |
| F-20 | Disabled rule | Rule `IsActive = 0` | Create | Rule ignored; lower-specificity rule applies |

### 4.3 Functional — lifecycle, pause/resume, reopen

| ID | Scenario | Precondition | Steps | Expected |
| :--- | :--- | :--- | :--- | :--- |
| F-21 | Hold pauses the clock | In Progress, 3h elapsed of 8h | On Hold (class `Vendor`) | `SlaState = Paused`; paused seconds accrue; due date unchanged while paused |
| F-22 | Resume continues remaining | Paused 2h | In Progress | Due extends by exactly the paused duration; no double subtraction |
| F-23 | Repeat pause/resume | Two pause cycles | Pause→resume→pause→resume | Accumulated pause equals the sum of intervals within ±1s |
| F-24 | Resolve stops the clock | 5h of 8h elapsed | Mark Resolved with text | `SlaState = Met` (or the documented rule); stopped time frozen; no further alerts |
| F-25 | Resolve after target | 10h elapsed of 8h | Mark Resolved | Recorded as breached-at-resolve; a breach alert already exists and is not duplicated |
| F-26 | Reopen semantics | Resolved→In Progress | Reopen with a reason | `ResolvedOn` cleared (or episode recorded) per the chosen rule; poller re-includes the ticket; metric does not double-count the first resolution (protects M4) |
| F-27 | Close | Resolved→Closed | Requester closes | `ClosedOn` set; SLA state terminal; excluded from all open/breach counts |
| F-28 | Cancel before work | New | Cancelled with reason | `SlaState = Cancelled`; no alerts; excluded from breach metrics |
| F-29 | Pending Approval | Requires manager approval | Wait past 80% | Clock runs (documented) or is paused (documented) — but the rule is explicit and identical in poller and UI |
| F-30 | Reassignment does not reset | 4h elapsed | Reassign to another agent | Original due preserved; a new segment recorded with from/to and actor (protects M3) |

### 4.4 Functional — alerts

| ID | Scenario | Precondition | Steps | Expected |
| :--- | :--- | :--- | :--- | :--- |
| F-31 | 80% warning | Target 8h | Advance to 6h24m | Exactly one warning queued to assignee (+ supervisor per policy) |
| F-32 | 100% breach | Target 8h | Advance past 8h | Exactly one breach notification; recipients per policy |
| F-33 | Idempotency across polls | Already warned | Run the poller three times | Still exactly one warning row (protects B4, M10) |
| F-34 | Retarget at 90% | Warned at 80% | Change policy revision | New revision alerts independently; the old revision's row retained |

### 4.5 Regression

| ID | Scenario | Precondition | Steps | Expected |
| :--- | :--- | :--- | :--- | :--- |
| R-01 | Queue ordering unchanged | Mixed priorities | Open the queue | Ordered by the documented key; if SLA hours are still the key, R7 must state it explicitly (protects M2) |
| R-02 | R6 group dispatch | Active group mapping | Create in that category | Group queue selected as before |
| R-03 | Tenant isolation | Two companies | Company A user opens a Company B ticket by `?id=` | Access denied, not found (protects M9) |
| R-04 | Branch authorization | User limited to one branch | Open a queue for another branch | No rows / denied |
| R-05 | Concurrency | Two agents, same ticket | Both submit status changes | One succeeds; the other gets the existing `ConcurrencyMessage` |
| R-06 | Existing ticket with no SLA snapshot | Pre-R7 ticket | Open detail / queue | Renders without error; shows "not tracked" rather than a fabricated due date |
| R-07 | Approval workflow | Manager approval enabled | Approve | Transition unchanged; SLA columns not disturbed |
| R-08 | Permission gate | User without the SLA admin key | Browse the admin URL directly | Denied (protects M9) |

### 4.6 Boundary

| ID | Scenario | Precondition | Steps | Expected |
| :--- | :--- | :--- | :--- | :--- |
| B-01 | Target = 0 | Target 0 configured | Create | Immediate due; defined, not negative |
| B-02 | Negative target | Target < 0 | Save | Rejected by validation |
| B-03 | Very large target | 999h | Create | Accepted only if within the documented horizon; otherwise rejected loudly (protects M11) |
| B-04 | DST spring-forward | Region with DST | Create spanning the gap | Duration matches the documented time rule (protects M6) |
| B-05 | DST fall-back | Same | Create spanning the repeated hour | No double-counted hour |
| B-06 | Exactly at closing time | 09:00–18:00 | Create at 18:00:00 | Start = next open interval (defined, not "0 hours left today") |
| B-07 | Exactly at due time | Target reached precisely | Poll at due | Breach fires once, not zero times and not twice |
| B-08 | Midnight crossing | 8h target at 17:00 | Create | Stops at close, resumes next open interval |
| B-09 | Year boundary | Dec 31 → Jan 1 | Create | Calendar/holiday rows for the new year honored |
| B-10 | Audit field limit | Reason > 1000 chars | Pause/reassign | Rejected with the existing message; state unchanged (protects audit integrity) |

### 4.7 Concurrency and data integrity

| ID | Scenario | Precondition | Steps | Expected |
| :--- | :--- | :--- | :--- | :--- |
| C-01 | Two pollers | Overlapping runs | Start two instances | One alert row; the other run is a no-op |
| C-02 | Poller vs agent resolve | Ticket at 95% | Poller runs while agent resolves | Either breach-then-resolve or resolve-then-no-breach, consistently; no lost state |
| C-03 | Pause vs poller | Ticket at 99% | Pause while polling | No breach after pause; paused time recorded once |
| C-04 | Concurrent policy edit | Two admins edit the same rule | Save both | One wins; the other is rejected by revision/optimistic check; no silent overwrite |
| C-05 | Policy edit vs create | Admin saves a new revision during create | Create concurrently | Ticket snapshots exactly one complete revision (old or new), never a mixture |
| C-06 | Reassign vs status change | Two agents | Reassign and Resolve concurrently | RowVersion conflict on one; no orphan segment |

---

## 5. Historical preservation and backfill position

**Facts on which this section rests.** No SLA value was ever stored (B1). The only target that existed historically is the mutable scalar `MST_Priority.SlaResolutionHours` (M7), seeded outside the repository (`Configuration.cs`; no SQL seed in-repo). Nothing records what that scalar held on any past date.

**Conclusion — three statements, separated deliberately.**

1. **Nothing can be migrated.** There is no source column to copy. A "backfill" is therefore a **derived calculation**, and per `AGENTS.md` §5 it must be labelled as such, never as migrated data.
2. **A derived backfill cannot be truthful for history.** Recomputing a past due date from today's `SlaResolutionHours` attributes today's policy to yesterday's ticket. Any compliance or TAT report built on it would be unfounded.
3. **Recommendation (not a decision).** Leave pre-R7 tickets with a **null** SLA snapshot and exclude them from breach/compliance metrics; if a baseline is business-required, populate it into a separate, clearly labelled `DerivedBaseline` column set stamped with the derivation date and the policy revision used, and show it as derived in every report. The owner must choose between "null" and "derived-baseline"; this review does not choose.

**Migration safety requirements (regardless of the choice).**
- Idempotent guards (`IF OBJECT_ID`, `COL_LENGTH`) and a reversible `Down`/rollback script per environment.
- One apply path per environment — EF migration **or** SQL script — plus `__MigrationHistory` reconciliation if SQL is used. The R6 review records this exact hazard; do not repeat it.
- No assumption about Dev schema state: capture `__MigrationHistory` and the actual `itsm.Tickets` shape read-only **before** any script is authorized.
- Nullable new columns, no default that implies a target for old rows, and no change to `Web.config` or the environment target.

---

## 6. Verification performed, and what was not

| Performed | Result |
| :--- | :--- |
| Read every ITSM BLL/DAL/UI file relevant to SLA, lifecycle, priority, audit, calendar | Done |
| Full EF6 migration chain inspected for SLA columns | Done — none exist |
| Repository-wide search for SLA/polling/alert/closure types | Done — docs only |
| Specification vs implementation comparison (`phase-1-schema.md`, `technical-guidelines.md`) | Done — conflicts recorded (M5, A2, A3) |
| Working-tree status captured before and after | Done — §7 |

| Not performed | Reason |
| :--- | :--- |
| Build / MSBuild / compile | No R7 code exists to compile; a build would prove nothing about the review |
| SQL execution, schema inspection of any environment | Forbidden by the brief and `AGENTS.md` §3.1 |
| Migration apply or `__MigrationHistory` read | Forbidden; Dev state deliberately not assumed |
| Runtime / browser UAT of any case in §4 | No R7 implementation exists; matrix is a plan, not an execution record |
| Reading `AnmolDristi/Web.config` | Security boundary (`AGENTS.md` §3.4); never opened |

No PASS is claimed for any runtime behaviour in this document. The §4 matrix is a **designed** test plan.

---

## 7. Working-tree proof

`git status --porcelain` before and after this review is identical, and this review added exactly one path (`docs/itsm-r7-independent-review.md`).

Pre-existing, untouched:

```
 M AnmolDristi/Properties/PublishProfiles/ailqaqc.aminruptechnologies.co.in - Web Deploy.pubxml.user
 M AnmolDristi/Web.config
?? AnmolDristi/ITSM/DAL/Migrations/202611260458188_AddCatalogDisplayOrder.{cs,Designer.cs,resx}
?? AnmolDristi/UploadedFiles/ITSM/51/, /52/
?? _agent_build_obj/, _agent_build_out/, _merge_tmp/
?? tests/ITSM.AttachmentTests/{bin,obj}/, tests/ITSM.SupportGroupTests/{bin,obj}/
```

`git diff --stat` (tracked, at `HEAD`) remains 2 files, +3/−3 — the publish-profile user file and `Web.config` (not read). `HEAD` is `fdb3cf6` with no new commit. No source file, migration file, upload folder, or build output was modified, deleted, or staged.

---

## 8. Summary for the owner

- **R7 is not in this worktree.** There is no schema, service, UI, migration, or plan to validate. Tasks 2 and 8 of the brief are **blocked on Cursor delivering an artifact**, not on reviewer capacity.
- **The foundation is weaker than the documentation implies.** `SlaService` produces a due date that is stored nowhere (B1), computed with wall-clock rather than working-hour arithmetic (B2), keyed by a branch identifier that will not match when called from a ticket (B3), and never evaluated again by any poller or alert store (B4).
- **Four Blocker fixes precede any R7 configuration work.** Building a configurable TAT UI on this base would make incorrect due dates configurable.
- **Isolation and authorization are the strongest existing assets** — tenant-scoped detail, mutation, and queue queries all fail closed (M9). R7's new tables must adopt that pattern rather than invent one.
- **History cannot be backfilled truthfully** (§5). The owner must choose between null historical SLA and an explicitly labelled derived baseline.
- **Next step:** have Cursor produce the R7 design and schema in this worktree; review it against gates G-1…G-16, then run §4 in a named environment under owner authorization.

---

## 9. Stage 2 — review of Cursor's R7 implementation (26 November 2026)

### 9.1 What was available, and the one thing that was not

Cursor's R7 work **appeared in this worktree during this review session**. Files
were still being written between reads, so this is a **point-in-time snapshot**,
not a stable commit. Everything below cites files as read at that moment.

**Snapshot present at review time (uncommitted):**

| Kind | Files |
| :--- | :--- |
| New BLL | `SlaBusinessTimeCalculator.cs`, `SlaPolicyRules.cs`, `SlaClockService.cs`, `SlaMonitorService.cs`, `SlaPolicyAdminService.cs` |
| New entities (12) | `SlaCalendar`, `SlaCalendarVersion`, `SlaBusinessHours`, `SlaCalendarHoliday`, `SlaMetricDefinition`, `SlaPolicy`, `SlaPolicyTarget`, `SlaPolicyPauseStatus`, `SlaApplicability`, `SlaPolicySnapshot`, `TicketSlaClock`, `TicketSlaMonitorEvent` |
| Migration | `202611262145000_AddSlaTatMonitoring` (`.cs`, `.Designer.cs`, `.resx`) |
| Admin UI | `ITSM/UI/SlaConfig.aspx` (+ `.cs`, `.designer.cs`), menu item in `Dristi.Master` |
| Permission SQL | `AnmolDristi/Database/itsm_r7_sla_tat.sql` |
| Modified | `ItsmDbContext.cs`, `TicketService.cs`, `TicketUpdateService.cs`, `Dristi.Master(.cs)` (comment), `AnmolDristi.csproj` |

**The eight owner decisions are still not in this repository or in any message I
was given.** No `docs/itsm-r7-*` decision record exists, and nothing in the tree
states the eight decisions, their IDs, owners, or dates. Per `AGENTS.md` §3.5 and
§3.6, this review **does not invent them**. Consequences:

- Brief tasks 4 and 5 (*validate the eight decisions*, *identify a decision that
  conflicts*) **cannot return a verdict**. They are recorded as **BLOCKED —
  decisions not supplied**.
- What follows reviews the **implementation as written**, which is the only
  artifact that exists. Where the implementation appears to encode a policy
  choice, §9.4 lists it against the repository facts so the owner can confirm or
  overturn it. Those rows are *review observations*, not transcriptions of the
  owner's decisions.

### 9.2 Gate verdicts against §3

| Gate | Verdict | Evidence |
| :--- | :--- | :--- |
| G-1 Stored state | **Partial** | `itsm.TicketSlaClock` persists start/due/warning/pause/stop/state (migration L~250–290) — real progress on B1. But `GetClocksForTicket` has **no caller** and `TicketDetail.aspx` was not changed: nothing in the UI shows a clock. |
| G-2 Clock correctness | **Fail** | Holiday-aware interval walk exists (`SlaBusinessTimeCalculator` L38–120) — good. But pause/resume recomputes wrongly (§9.3 S-B3), a zero-hour calendar returns a date ~20 000 days out with no error (S-M9), and duplicate weekday windows are not prevented (S-M3). |
| G-3 Key safety | **Partial** | R7 uses `Ticket.BranchId` (identity `Id`) for `MST_SlaApplicability.BranchId` — internally consistent. The legacy `SlaService` is still called with the **legacy** `requester.BranchId` and still feeds the create email (S-B4). Two key conventions now coexist in one create path. |
| G-4 Engine | **Partial** | `TicketSlaMonitorEvent` + unique `(ClockId, EventType)` gives real idempotency (S-B4 of §2 is partly closed). But `EvaluateOpenClocks(companyId, …)` has **no caller and no scheduler**; no notification is emitted (S-M4, S-M6). |
| G-5 Applicability | **Fail** | Admin validation and runtime tie-breaking use different rules, so a configuration can pass validation and then bind no clocks silently (S-M1). |
| G-6 Priority changes | **Partial** | Clocks snapshot policy per ticket (good). No `OnPriorityChanged` hook: a priority override leaves the original clock unchanged, and `TicketListService` L454 still sorts queues by `MST_Priority.SlaResolutionHours`. Rule is still unstated. |
| G-7 Ownership changes | **Fail** | No segment table and no hook in `ReassignTicket`/`TakeOwnership`. The earlier M3 is untouched. |
| G-8 Reopen | **Fail** | No reopen handling. `ChangeStatus` still keeps `ResolvedOn` (L205) and the resolution clock stays `StoppedAt`, so a reopened ticket is never re-tracked (earlier M4). |
| G-9 Pause/resume | **Partial** | Pause is driven by configured status names (`MST_SlaPolicyPauseStatus`) — clean design. But the resume arithmetic is wrong (S-B3) and pause is minute-truncated (S-m3). |
| G-10 History | **Partial** | `MST_SlaPolicySnapshot.PayloadJson` + `CalendarVersionId` + policy/calendar versions give genuine per-ticket history. But effective-dated policy revision is **blocked by validation** (S-M2), so the mechanism cannot be used as designed. |
| G-11 Tenant | **Pass** | `SlaPolicyAdminService` scopes every read/write by `CompanyId`; `SlaConfig.aspx.cs` L183–197 resolves the actor's company server-side and blocks on null. `MST_SlaApplicability` carries `CompanyId`. |
| G-12 Authorization | **Partial** | Dedicated `ITSM.SlaConfig.Manage` (page constant L20; `RequirePermission` L30/40/64/112) and `UI.ITSM_SlaConfig.View` registered + granted to `ITSMAdmin` in `itsm_r7_sla_tat.sql`; menu id `ITSM_SlaConfig` maps to `UI.ITSM_SlaConfig.View` via `BasePage.ApplyUiPermissions` L268. No CSRF token — same posture as every existing ITSM page. |
| G-13 Audit | **Fail** | Config changes write only `CreatedBy/ModifiedBy`; applicability, pause-status, and target edits produce no audit rows (S-M11). |
| G-14 Time zone | **Fail** | `MST_SlaCalendar.TimeZoneId` is stored and listed but **never used** in any calculation; all clock timestamps are server-local `DateTime` (S-M8). |
| G-15 Migration | **Fail** | The migration `Target` is a byte-identical copy of `AddSupportGroups` (S-B2) — the one remaining migration blocker. Project registration was fixed during review (S-B1, now resolved). |
| G-16 No regression | **Cannot assess** | The `.csproj` registration was fixed mid-review, but **no build was run** and **no R7 tests exist**; earlier R6/attachment test executables are stale binaries. |

**Score: 1 Pass, 7 Partial, 7 Fail, 1 Cannot assess.** The design shape is sound and
meaningfully answers B1/B4; the arithmetic and the operational wiring are not yet
review-complete.

#### 9.2.1 Status of the four baseline blockers (B1–B4)

Direct answer to the brief’s item 3, using the §2 numbering.

| Baseline blocker | Status in Cursor’s R7 | Evidence | Gap that remains |
| :--- | :--- | :--- | :--- |
| **B1** persisted clocks | **Addressed** | New `itsm.TicketSlaClock` with `ClockStart`, `TargetDue`, `WarningDue`, `PausedAt`, `AccumulatedPauseMinutes`, `StoppedAt`, `StopReason`, `BreachState`; unique `(TicketId, MetricCode)`; immutable `MST_SlaPolicySnapshot.PayloadJson` per bind. Bound inside the create transaction (`TicketService.cs` L345). | Not shown in any UI (S-M5); no backfill, so pre-R7 tickets are permanently untracked (S-M10). |
| **B2** business-time calculation | **Substantially addressed, then partly undone** | `SlaBusinessTimeCalculator.AddBusinessHours` walks real open windows and skips a holiday set — this is the correct model, unlike `SlaService`. | Pause/resume restarts the whole target (S-B3, Blocker); a calendar with no hours returns ~20 000 days silently (S-M9); duplicate weekday windows double-count (S-M3). |
| **B3** branch/calendar key mapping | **Resolved for the R7 path; legacy path still live** | R7 matches `MST_SlaApplicability.BranchId` against `Tickets.BranchId` (identity `Id`) and uses its **own** calendar, so `VMS_PlantTimings.Branch_ID` (legacy) is no longer needed for new tickets. | `TicketService.cs` L153–157 still calls `SlaService` with the legacy `requester.BranchId`, and still supplies the email due date when no clock binds (S-B4, Blocker; S-M12). |
| **B4** breach/warning persistence | **Addressed at storage level only** | `itsm.TicketSlaMonitorEvent` with unique `(ClockId, EventType)` and a `DbUpdateException` guard — genuine idempotency, which the docs only asked for in prose (`technical-guidelines.md` L54). State machine `Ok → Warning → Breached`. | No scheduler and no cross-company entry point (S-M4); no notification emitted (S-M6); no `rowversion` so a poller/agent race can lose state (S-M7). |

Read together: the **data model** now supports B1–B4; the **behaviour** does not yet.

### 9.3 Findings

#### Blockers

**S-B1 · Resolved during review (was Blocker) · `.csproj` registration was missing, now present**

*Evidence, first state (facts).* At the first pass, `grep -n "Sla"
AnmolDristi/AnmolDristi.csproj` returned only `SlaService.cs` (L1588) — none of the
12 entities, 5 BLL files, the migration, or `SlaConfig.aspx`. Compiled sources
already called them (`TicketService.cs` L345; `TicketUpdateService.cs` L225, L872),
and this is an old-style project with explicit includes, so the build would have
failed with **CS0246** and the admin page would have been excluded from publish.

*Evidence, second state (facts).* Later in the same session the project file was
updated by Cursor and now registers every file: `SlaConfig.aspx` (L261), the
migration `.cs`/`.Designer.cs`/`.resx` (L890–892, L1892–1893), the 12 entities
(L1575–1586), and the 5 BLL files (L1605–1609), with `SlaConfig.aspx.cs` and its
designer at L1676–1681. `grep -c "Sla"` → 33.

*Status.* **Closed** — the blocker no longer exists in the current snapshot. A
Debug build has still not been run (see §9.6); the fix is verified by project-file
inspection only, which is not the same as a passing compile.

*Lesson for this review.* The tree was being written while it was read. Any
verdict in §9 is a statement about a moment, and each blocker must be re-checked
against the current file before it is acted on. This one was caught and corrected
in-session; the same could happen to any other finding here.

---

**S-B2 · Blocker · The migration `Target` is a copy of the previous migration**

*Evidence (facts).* `202611262145000_AddSlaTatMonitoring.resx` `Target` value is
**byte-identical** to `202611261430000_AddSupportGroups.resx`: length 14172, MD5
`8d41d1de1ee2c6f73e1a8f6c161a0389` for both. The migration's own header admits it:
*"Target/resx: placeholder copied from prior migration until Ef6SnapshotRefresh
before any authorized apply"* (`.cs` L8–10), and the Designer says the same at L2.

*Why it blocks.* EF6 stores that `Target` blob in `__MigrationHistory.Model` when
the migration is applied. A SupportGroups-era model recorded for a migration that
created eleven more tables means (a) the model-compatibility check can fail with
"the model backing the context has changed", and (b) the next `migrations add`
scaffolds its diff from the wrong snapshot, silently mis-describing the schema.

*Remediation.* Run `tools/Ef6SnapshotRefresh` (already in this repo, used for R6)
against the model **including** the R7 entities, write the real `Target`, and
confirm the value differs from `AddSupportGroups` (length and hash) before any
authorized apply. Never hand-edit or copy a `Target`. If the R7 schema also ships
as raw SQL, pick one path per environment and reconcile `__MigrationHistory`.

---

**S-B3 · Blocker · Pause/resume restarts the whole target — every pause inflates the due date**

*Evidence (code).* `SlaClockService.ResumeClock` (L~330–380):

```
var effectiveStart = clock.ClockStart.AddMinutes(clock.AccumulatedPauseMinutes);
clock.TargetDue = SlaBusinessTimeCalculator.AddBusinessHours(effectiveStart, targetHours.Value, calendarDto);
```

It re-adds the **full** target from a shifted start. The business time already
consumed before the pause is never subtracted.

*Worked example.* Mon 09:00 start, 8 h target, 09:00–18:00 calendar. Agent works
4 h, pauses Mon 13:00, resumes Tue 09:00. 1 200 pause minutes are added to the
start → `effectiveStart` Tue 05:00 → due Tue 17:00. Correct answer: 4 h remain →
**Tue 13:00**. Every pause cycle pushes the deadline further out, and pausing over
a weekend inflates it by whole days that consumed no business time.

*Remediation.* Track the clock as **remaining business minutes** (or persist
`ConsumedBusinessMinutes`) and, on resume, add only the remaining target from
`now`. Pause accounting must be expressed in business time, not wall-clock
minutes added to the start. Recompute `WarningDue` from the same remaining value.
Add the §4 cases F-22/F-23 plus a weekend-pause case.

---

**S-B4 · Blocker · The legacy `SlaService` still runs and still supplies the create email**

*Evidence.* `TicketService.cs` L153–157 still computes `sla` through the old
`SlaService` (legacy `requester.BranchId`, wall-clock-until-midnight math), and
L348–366 falls back to `sla.SlaStartTime` / `sla.DueDate` for the notification
whenever no clock was bound. So the two defects of §2 (B2 wrong arithmetic, B3
wrong branch key) remain **user-visible** in email for every ticket that does not
match an R7 policy — which, at launch, is every ticket until policies are
configured.

*Remediation.* Either delete the legacy computation and send the email only from
a bound clock (stating "SLA not configured" otherwise), or keep it and mark the
fallback explicitly in the email. Do not leave two calculators producing
different dates for the same ticket.

---

#### Major

**S-M1 · Major · Admin validation and runtime tie-breaking disagree — validation can pass, then no clock binds**

*Evidence.* `SlaPolicyAdminService.ValidateNoAmbiguity` groups by the **full
fingerprint plus specificity score** (all seven dimensions + score) and only
rejects when two *different* policies share an *identical* fingerprint.
`SlaPolicyRules.ResolvePolicyId` instead declares ambiguity on **equal score**
regardless of which dimensions produced it, and `BindClocksForNewTicket` then
`return`s quietly (L~150, "Fail-closed on ambiguous policy match (no clocks)").

Concrete: policy A applies at {Priority=1, RequestType=2} (score 6), policy B at
{BranchId=3, SupportGroupId=4} (score 6). Both can match one ticket; scores tie;
runtime returns `null` → **no clocks, no error, no log, no UI signal**. Validation
accepts both because their fingerprints differ.

*Remediation.* Use one resolver for validation and binding. Either promote
`ResolvePolicyId` into the validator (simulate each active ticket dimension
combination, or at minimum reject equal-score overlaps), or give the validator
the same tie rule. Surface a bound/no-clock outcome on the ticket (state column or
monitor event) so a silent miss is visible.

---

**S-M2 · Major · Effective-dated policy revisions are rejected as ambiguous**

*Evidence.* `ValidateNoAmbiguity` filters only on `IsActive` and **ignores
`EffectiveFrom`/`EffectiveTo`** (and the same for `SlaApplicability`). Two policy
revisions with the same applicability fingerprint — the intended way to change a
target from January without rewriting history — are therefore rejected: *"two
active policies share the same specificity fingerprint"*.

*Remediation.* Include effective-window overlap in the validation (reject only
when windows **overlap** and fingerprints tie), and add a unique/among-active
constraint strategy for `(PolicyId, EffectiveFrom)`. This is the blocker for G-10
being usable at all.

---

**S-M3 · Major · Duplicate weekday windows are allowed and double-count**

*Evidence.* `CreateTable("itsm.MST_SlaBusinessHours")` (migration L~75–95) creates
only a non-unique index on `CalendarVersionId`; there is no unique
`(CalendarVersionId, DayOfWeek, OpenTime)` and no `OpenTime < CloseTime` check.
`SlaBusinessTimeCalculator` iterates **all** windows for the day
(`hoursByDay … foreach (var window in windows)`), so two Monday rows consume the
target twice as fast; an inverted window is skipped silently (`CloseTime <=
OpenTime → continue`).

*Remediation.* Add a filtered unique index on
`(CalendarVersionId, DayOfWeek, OpenTime)` and a `CHECK (CloseTime > OpenTime)`;
validate in the admin BLL before save. Keep multi-window days (split shifts) —
they are legitimate — but make overlaps impossible.

---

**S-M4 · Major · Nothing runs the monitor**

*Evidence.* `SlaMonitorService.EvaluateOpenClocks(int companyId, DateTime now, int take)`
requires a company id and has **no caller** anywhere in the solution; no Agent
job, service, or `Global.asax` timer was added. `EvaluateTicketClocks` only runs
as a side effect of a status change or comment (`SlaClockService.OnStatusChanged`
L~250, `OnCommentAdded` L~270). A ticket that nobody touches after creation never
breaches in the database.

*Remediation.* Add an idempotent per-company batch entry point (loop companies
inside one job, not per-company parameters), decide and record the scheduler
owner (Agent job preferred per `technical-guidelines.md` L23), and add a run
ledger so a missed run is visible. Add the index the poller needs
(`(CompanyId, BreachState, TargetDue)`), which the current migration lacks.

---

**S-M5 · Major · Clocks are invisible in the product**

*Evidence.* `SlaClockService.GetClocksForTicket` (L277) and
`SlaMonitorService.ListEventsForTicket` (L88) have **no callers**;
`ITSM/UI/TicketDetail.aspx(.cs)` is unmodified, and `TicketListService` shows no
SLA column. An agent cannot see the due date, the warning state, or a breach.

*Remediation.* Surface clocks on `TicketDetail` (and a queue column/indicator),
reusing `TicketDetailService`'s tenant-scoped load. Until then R7 produces data
nobody can act on and the §4 UI expectations cannot be tested.

---

**S-M6 · Major · No warning or breach notification exists**

*Evidence.* `SlaMonitorService` header: *"Idempotent Warning/Breached SLA monitor
events (email deferred)"*. It writes `TicketSlaMonitorEvent` rows only; there is
no `ItsmNotification.Enqueue` call in R7 code, and `dbo.NotificationQueue` receives
nothing.

*Remediation.* Enqueue from the monitor in the same transaction that inserts the
event (the unique key already makes this safe), with `EventType` distinguishable;
note that `ItsmNotification.Enqueue` (L92–105) currently has **no `EventType`
column** in its INSERT list, so either extend it or add an equivalent insert.

---

**S-M7 · Major · Clock rows have no optimistic concurrency**

*Evidence.* `TicketSlaClock` has no `RowVersion`/`[Timestamp]` (entity L1–80,
migration L~250). The poller (`EvaluateOpenClocks`) loads and updates clocks with
no lock; an agent's simultaneous resolve writes `StoppedAt` on the same row. The
only protection is `EnsureEvent`'s `catch (DbUpdateException)`, which covers a
duplicate **event insert**, not a lost `BreachState`/`StoppedAt` update.

*Remediation.* Add `rowversion` to `TicketSlaClock` and handle
`DbUpdateConcurrencyException` by re-reading; or make the poller update through a
single guarded `UPDATE … WHERE BreachState = 'Ok'` so the state machine cannot
regress. Add §4 C-01…C-03.

---

**S-M8 · Major · Time zone is decorative; all clock times are server-local**

*Evidence.* `MST_SlaCalendar.TimeZoneId` is written by `CreateCalendar`, listed by
`ListCalendars`, and **never referenced in any calculation** (the only R7 hits are
the DTO, the entity, and the migration column). `ClockStart`, `TargetDue`,
`WarningDue`, `PausedAt`, `DetectedOn` are all plain `DateTime` filled from
`DateTime.Now`. No `TimeZoneInfo` conversion exists in R7 code.

*Remediation.* Either use the calendar's time zone when converting between stored
instants and calendar days, or drop the column and state that ITSM is single-zone
(IST). Storing a field that implies a guarantee the code does not provide is worse
than not storing it. Add the DST cases B-04/B-05.

---

**S-M9 · Major · The new calculator also truncates silently**

*Evidence.* `SlaBusinessTimeCalculator.AddBusinessHours` runs
`while (remaining > 0.0001 && guard < 20000)` and then **returns `cursor`** — no
exception. A calendar version with no `BusinessHours` rows (possible after an
admin edit, a partial version, or a direct insert) yields `start + 20 000 days`
as a "due date", presented as fact. This is the same class as §2's M11, now in the
R7 path.

*Remediation.* Throw a typed failure (`SlaCalendarUnusableException`) when no
window can consume any hour within a bounded horizon (e.g. 366 days), and validate
on save: at least one open window per week, targets within the horizon.

---

**S-M10 · Major · Existing tickets are permanently untracked, and no decision is recorded**

*Evidence.* `MST_SlaTatMonitoring.Up()` creates tables and seeds two metric rows
only — no backfill. `UX_TicketSlaClock_Ticket_Metric` means one clock per
metric per ticket, created only by `BindClocksForNewTicket` at create time. Every
pre-R7 ticket therefore has zero clocks, forever.

*Remediation.* Record the decision explicitly (null = not tracked, versus a
labelled derived baseline — §5 of this document already frames the choice). If
null, say so in the UI (R-06) and exclude those tickets from breach metrics rather
than showing them as compliant.

---

**S-M11 · Major · Configuration changes are not audited**

*Evidence.* `MST_SlaPolicy`/`MST_SlaCalendar` carry only `CreatedByCode`,
`ModifiedByCode`, `ModifiedOn`. `SlaPolicyAdminService.SetPauseStatuses` deletes
and re-inserts pause rows with no audit; `AddApplicability` adds a row with no
audit; `CreatePolicy` can deactivate a policy on ambiguity with no audit. There is
no `SlaConfigAudit` table and no `TicketAuditLog` write (correctly — that table is
ticket-scoped).

*Remediation.* Add a small config audit table (actor, UTC, entity, entity id,
before/after JSON, revision) written in the same transaction as each admin
mutation. TAT configuration is an ITGC-relevant control; "who changed P1 from 4 h
to 8 h" must be answerable.

---

**S-M12 · Major · Two branch-key conventions now coexist**

*Evidence.* R7 matches `MST_SlaApplicability.BranchId` against `Ticket.BranchId`,
which is `MST_Branch.Id` (identity). `VMS_PlantTimings.Branch_ID` — the key
`SlaService` still uses at create (S-B4) — is the **legacy** `Branch_ID`
(`VmsHelper.cs` L261, written from `VMS_OrganizationDetails.aspx.cs` L694).
`Branch.cs` documents the difference ("e.g. 1966" vs "e.g. 4").

*Remediation.* Name the R7 dimension explicitly (`BranchId` = identity) in the
admin UI and schema comment, and never cross-check R7 applicability against
`VMS_PlantTimings` or `MST_Calendar`. Add a resolver + unit test if any future
code must convert between them.

---

#### Minor

| ID | Finding | Evidence | Remediation |
| :--- | :--- | :--- | :--- |
| S-m1 | Metric codes are free text with no referential integrity | `MST_SlaPolicyTarget.MetricCode` (`c.String(40)`) and `TicketSlaClock.MetricCode`; `MST_SlaMetricDefinition` is not an FK target | Add FK on `(MetricCode)` → `MST_SlaMetricDefinition.Code`, or validate in BLL; a typo currently produces a target that never matches and binds nothing |
| S-m2 | Targets are whole hours only | `TargetHours = c.Int(nullable: false)` | Use minutes (`TargetMinutes`) if sub-hour TAT is ever required (§4 F-11) |
| S-m3 | Sub-minute pause time is lost | `(int)Math.Max(0, (now - PausedAt).TotalMinutes)` in `ResumeClock` | Store seconds or a `DateTime` pause total |
| S-m4 | Clock has no FK/index on `PolicyId`/`CalendarVersionId` | Migration: only `TicketId`/`SnapshotId` indexes | Add FKs; `ResumeClock` currently no-ops silently when the version is missing, leaving a stale due date |
| S-m5 | Global metric uniqueness relies on NULL-equality | `UX_MST_SlaMetricDefinition_Co_Code` on `(CompanyId, Code)` with nullable `CompanyId` | Document the one-global-row-per-code consequence, or use a filtered index |
| S-m6 | Version and policy effective timestamps differ in granularity | `CreateCalendar` → `EffectiveFrom = now.Date`; `CreatePolicy` → `EffectiveFrom = now` | Pick one; document the boundary semantics |
| S-m7 | Permission `PagePath` omits `~/` | `itsm_r7_sla_tat.sql` uses `N'ITSM/UI/SlaConfig.aspx'`; existing rows use `'~/ITSM/UI/TicketDetail.aspx'` | Match the existing convention |

#### Advisory

- **S-a1.** `AnmolDristi/Database/itsm_r7_sla_tat.sql` is named like a schema
  script but contains **only** permission rows and role grants (`grep -c "CREATE
  TABLE"` → 0, 57 lines). That is the right separation — the header says DDL lives
  in the EF migration — but the name invites the same mistake as the 0-byte
  `itsm_phase1b_migration.sql` (A1). Rename or add one line at the top: *"no DDL
  in this file"*.
- **S-a2.** `202611260458188_AddCatalogDisplayOrder` remains untracked, absent from
  the `.csproj`, and has an **empty `Up()`/`Down()`**; the `SortOrder` columns it
  would describe are created only by raw SQL
  (`AnmolDristi/Database/itsm_catalog_display_order.sql`), while the entities map
  them (`Category.cs` L30, `SubCategory.cs` L33, `Item.cs` L33). Consequence for
  R7: the model EF will snapshot for `AddSlaTatMonitoring` already contains
  `SortOrder`, so the R7 `Target` will assert columns that no committed migration
  creates. Decide the catalog migration's fate before refreshing the R7 `Target`,
  or the refreshed snapshot will encode an uncommitted schema change.
- **S-a3.** `MST_SlaBusinessHours.DayOfWeek` is a `byte` (Sunday = 0) while the
  only other calendar model uses day **names** (`VMS_PlantTimings.DayOfWeek
  NVARCHAR(20)`, matched by `requestTime.ToString("dddd")`). Two encodings for one
  concept; document the R7 convention in the entity and the admin page.

### 9.4 Apparent policy in the implementation, tested against repository facts

These rows exist so the owner can check the eight decisions against what was
actually built. **They are not the owner's decisions** — no decision text was
available (§9.1).

| # | What the code appears to decide | Repository fact | Verdict |
| :--- | :--- | :--- | :--- |
| 1 | Clocks live in `itsm.TicketSlaClock`, not on `itsm.Tickets` | `itsm.Tickets` has no SLA columns (7-migration chain) | **Consistent** — satisfies B1 without altering a hot table |
| 2 | Business time = configured open windows + holidays, own R7 calendar | `dbo.MST_Calendar` has no holiday column (`Calendar.cs` L15–27); its DDL is absent from the repo | **Consistent and better** — R7 no longer depends on the missing table. But the old `MST_Calendar`/`VMS_PlantTimings` path still runs (S-B4) |
| 3 | Branch dimension = `Tickets.BranchId` (identity) | `Branch.cs`: `Id` identity vs `Branch_ID` legacy; `VmsHelper.cs` L261 uses legacy | **Consistent internally**, incompatible with the legacy calendar key (S-M12) |
| 4 | Warning/breach persisted as `TicketSlaMonitorEvent` with unique `(ClockId, EventType)` | `technical-guidelines.md` L54 asks for `itsm.TicketSlaAlerts` "or equivalent flag columns" | **Consistent** — an equivalent, with real idempotency |
| 5 | Pause is driven by configured status **names** | `TicketWorkflow` and `TicketActionPolicy` hard-code the status set; `Resolved` is seeded non-terminal (`Configuration.cs` L27–36) | **Consistent** — names must exist in the workflow map; configuring a name outside it is a silent no-op |
| 6 | Two metrics only (Response, Resolution) seeded globally | `MST_Priority.SlaResolutionHours` remains the old single target; `TicketListService` L454 still sorts by it | **Conflict candidate** — queue ordering and priority semantics still depend on the legacy column. Owner must confirm whether `MST_Priority.SlaResolutionHours` is retired, deprecated, or kept as a fallback |
| 7 | No backfill; pre-R7 tickets untracked | Nothing stored historically (§5) | **Consistent with the facts**, but the *decision* to leave them untracked must be recorded (S-M10) |
| 8 | Config admin is company-scoped, dedicated permission, no per-branch scoping of the admin actor | `SlaConfig.aspx.cs` L183–197 resolves company from session; `BranchId` is only a policy dimension | **Consistent** with `ItsmTenantContext` precedent; branch authorization for admins is not enforced and should be stated |

### 9.5 What must happen before this is reviewable as complete

Ordered; each item maps to a gate.

1. ~~Add all R7 files to `AnmolDristi.csproj`~~ — **done during review**; now build
   Debug to exit 0 and record the result (G-15, G-16) — S-B1.
2. Fix `ResumeClock` to consume remaining business minutes (G-9) — S-B3.
3. Replace the copied `Target` via `Ef6SnapshotRefresh`; verify hash ≠ `AddSupportGroups` (G-15) — S-B2.
4. Align validation with the runtime resolver; make effective-window overlap the criterion (G-5, G-10) — S-M1, S-M2.
5. Add the business-hours uniqueness/CHECK constraints (G-2) — S-M3.
6. Add a monitor entry point + scheduler decision + notification + the poller index (G-4) — S-M4, S-M6.
7. Surface clocks on `TicketDetail` and the queue (G-1) — S-M5.
8. Add `rowversion` to `TicketSlaClock` and conflict handling (G-16) — S-M7.
9. Decide legacy `SlaService` fate and `MST_Priority.SlaResolutionHours` fate (G-6) — S-B4, decision 6.
10. Record the no-backfill decision and the eight owner decisions in `docs/` (G-10, G-15) — S-M10, §9.1.
11. Add config audit (G-13) — S-M11.
12. Re-run §4 UAT in a named environment after an authorized apply.

### 9.6 Verification limits of this stage

- **Not built.** `MSBuild` was not run: the tree was being written during review,
  and the missing-`.csproj` defect is decidable statically (a compiled source calls
  a type with no `<Compile>` entry). A build is the first item Cursor must run.
- **No SQL, no database, no migration applied.** The migration, its `Target`, and
  the permission script were read only.
- **No browser or IIS check.**
- **No R7 tests exist**; the §4 matrix remains a plan.
- **Snapshot, not a commit.** HEAD is still `fdb3cf6`; all R7 work is uncommitted.
  Re-verify before acting — several files changed between reads during this review.

### 9.7 Preserved state

No repository file was modified by this stage except this review document. No
commit, stage, push, deploy, SQL, or migration. `AnmolDristi/Web.config` was not
opened. Pre-existing working-tree changes (publish profile, `Web.config`, upload
folders 51/52, `_merge_tmp/`, `_agent_build_*`, test `bin`/`obj`) are untouched,
and Cursor's R7 files were read but never written by this review.
