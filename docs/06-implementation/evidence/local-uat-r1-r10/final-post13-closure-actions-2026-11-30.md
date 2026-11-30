# Post-§13 closure actions — 2026-11-30

Additive to `final-r7-r9-r10-gap-notes.md`. Does not overwrite §13 evidence.

## 1. R7 concurrency — execution status (prior)

| Field | Value |
| :--- | :--- |
| Attempted | Prepare two independent authenticated browsers and run C-05A / C-05B |
| Desktop second-browser launch | Not available in this documentation/agent workflow (desktop Run/browser control blocked for this scoped pass) |
| Credentials for a second Forms login | Not available to the agent; passwords not read from `Web.config` or any store |
| Integrated browser | Still a **single** ASP.NET session across tabs (§13 proof stands) |
| C-05A executed | **No** |
| C-05B executed | **No** |
| Ticket IDs / SLA binding captured | **None** (no concurrent run) |
| Status | **NOT TESTED** (unchanged) |

---

## 1b. R7 operator instructions (prepared 2026-11-30 — not executed)

**Prerequisite:** two **genuinely independent** browsers or browser profiles (separate cookie jars). Two tabs in the same ASP.NET session are **not** sufficient.

Also follow: `docs/itsm-r7-concurrency-uat-procedures.md`.

### Shared setup

| Item | Operator fills |
| :--- | :--- |
| Environment | Local / named UAT: `http://localhost:53713` (or authorized host) |
| Browser A identity | ITSM Admin with `ITSM.SlaConfig.Manage` (e.g. AHO445) |
| Browser B identity | Ticket creator, **different** login session (e.g. AHO464) — **not** Switch User inside Browser A’s cookie jar alone |
| Company / policy / calendar | Prefer active Generic TAT + Generic Business Hours if already seeded |
| Pre-check | Browser A opens `ITSM/UI/SlaConfig.aspx` successfully (not Access Denied) |

### C-05A — SLA calendar update vs ticket creation

| Step | Browser A (Admin) | Browser B (Creator) |
| ---: | :--- | :--- |
| 1 | Open SLA Config → select the policy’s calendar → prepare a **Save working hours** edit (e.g. Mon open 09:00→09:15). **Do not save yet.** | Open Create Ticket; select dimensions that resolve to that policy/calendar; fill required fields. **Do not submit yet.** |
| 2 | **Run A — calendar first:** Save hours; note wall-clock start/end. | Immediately submit create; note wall-clock start/end. |
| 3 | Record calendar name, pre/post `VersionNumber` / version id if shown. | Record ticket # / id; open detail; record Response/Resolution TAT panel (due times / “On track” / policy name if shown). |
| 4 | Reset or use successor edit if latest version is immutable. | — |
| 5 | **Run B — ticket first:** Ready to save hours again. | Ready to submit a **new** ticket. |
| 6 | Immediately after B submits: Save hours. Capture timestamps. | Capture new ticket # / id and SLA snapshot. |

**Verify:** each ticket is bound to a **valid, consistent** calendar version (no partial/corrupt snapshot; no unhandled app error). Deadlock → document retry/fail-closed outcome.

**Results (leave blank until executed):**

| Run | Wall-clock start | Wall-clock end | Calendar version after | Ticket # / Id | SLA / CalendarVersion binding observed | Errors | Verdict |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| C-05A calendar first | | | | | | | |
| C-05A ticket first | | | | | | | |

Evidence paths (operator adds): ________________________________

### C-05B — SLA policy applicability update vs ticket creation

| Step | Browser A (Admin) | Browser B (Creator) |
| ---: | :--- | :--- |
| 1 | Open SLA Config → active policy → prepare **Add** or **remove** applicability (prefer a change that still matches the test ticket, or document expected unbound/`SlaNoPolicy`). **Do not save yet.** | Create Ticket ready with matching dimensions. **Do not submit yet.** |
| 2 | **Run A — applicability first:** Save; note timestamps. | Immediately create; note timestamps. |
| 3 | Record policy id/name and applicability after save. | Record ticket # / id and SLA snapshot / PolicyId if visible. |
| 4 | Revert or complementary rule so policy remains valid for Run B. | — |
| 5 | **Run B — ticket first:** Ready to save applicability. | Ready to create another ticket. |
| 6 | Immediately after create: Save applicability. Capture timestamps. | Capture ticket # / id and SLA binding. |

**Verify:** ticket has a **consistent, valid** policy binding (or documented fail-closed unbound outcome).

**Results (leave blank until executed):**

| Run | Wall-clock start | Wall-clock end | Policy / applicability after | Ticket # / Id | SLA / Policy binding observed | Errors | Verdict |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| C-05B applicability first | | | | | | | |
| C-05B ticket first | | | | | | | |

Evidence paths (operator adds): ________________________________

### Compact run card (optional summary)

| Run | Wall-clock start | Wall-clock end | Ticket # / Id | CalendarVersionId / PolicyId | Errors | Verdict |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| C-05A calendar first | | | | | | |
| C-05A ticket first | | | | | | |
| C-05B applicability first | | | | | | |
| C-05B ticket first | | | | | | |

Confirm before Run A: admin session still opens `SlaConfig.aspx` (not Access Denied).

---

## 2. R9 auto-close — owner referral (preserved)

Formal pack: `docs/06-implementation/itsm-owner-decision-referral-2026-11-30.md` §A.

| Decision | Status after this pass |
| :--- | :--- |
| Mandatory 72h auto-close? | **Awaiting owner** |
| SCHED-1 (host, cadence, cap, drain) | **Pending** |
| ACTOR-1 (audit actor) | **Pending** |
| RUNREC-1 (run-record storage) | **Pending** |
| LATE-1 / EQ-1 | **Pending** |
| MANUAL-1 / R9-8 (manual close / post-deadline UI) | **Pending** |
| NOTE-1 (notifications) | **Pending** |
| BACKFILL-1 | **Pending** |
| Implementation task raised as authorized work? | **No** — draft only |
| Timestamps / forced Closed used? | **No** |

### Draft implementation task (not opened; not authorized to code)

**Title:** ITSM R9 — Auto-close job (`TicketClosureService` + `AutoCloseDue` + named SCHED-1 host)  
**Trigger:** Owner confirms mandatory + records SCHED-1 and LATE-1 (plus sequenced ACTOR-1 / RUNREC-1).  
**UAT:** LUAT-R9-02 with injected clock or authorized wait; no DB timestamp manufacture.

---

## 3. R10 Manager — update 2026-11-30

| Question | Status |
| :--- | :--- |
| WHO-1 routing | **Confirmed** in register: SR → Reporting Manager; CR → IT Head/HOD; no separate ITSM Manager approval authority for these paths |
| Role membership grants approval? | **No** (preserved) |
| Implementation / UAT verification of SR + CR routes | **Pending** — do **not** mark PASS without evidence |
| Retest performed this documentation pass | **No** |

Register: `docs/itsm-r8-r10-owner-decision-register.md` WHO-1 dated entry.

---

## 4. Business acceptance

| Item | Status |
| :--- | :--- |
| Authorized business acceptance of R1–R10 Local UAT | **Not recorded** |
| UAT complete declaration | **Forbidden** while mandatory AC / owner decisions open |
