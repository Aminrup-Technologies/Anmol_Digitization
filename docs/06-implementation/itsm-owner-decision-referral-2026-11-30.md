# ITSM UAT — Owner Decision Referral Pack

| | |
| :--- | :--- |
| **Date** | 2026-11-30 |
| **Context** | Local UAT R1–R10 after report §§12–13 |
| **Authority** | Referral only. Does **not** record owner answers. Does **not** select options. |
| **Register** | `docs/itsm-r8-r10-owner-decision-register.md` (all entries still Pending) |
| **UAT report** | `docs/06-implementation/itsm-r1-r10-local-uat-results.md` |

Please respond in the owner register (Owner response + Decision date). Until then, Local UAT remains **INCOMPLETE**.

---

## A. R9 — Auto-close after 72 hours

### Questions for the requirement owner

1. **Is automatic closure after 72 elapsed hours in Resolved mandatory for Phase 1 acceptance?** (Yes / No / Deferred)
2. **SCHED-1:** Name the scheduler host (SQL Server Agent / Windows Service / other named host), cadence, per-run cap, drain behaviour (loop until empty vs continue next run), and run-record content.
3. **LATE-1:** State the single eligibility expression for reopen refusal and job selection (including null-`AutoCloseDue` behaviour).
4. Confirm expected audit: `ActionType = AutoClose`, Closed status, `ClosedOn` = deadline instant (per plan), actor from **ACTOR-1**.

### Local UAT observation (quoted technical fact — not a decision)

- `TicketClosureService` type: **absent** from the repository.
- `AutoCloseDue` column: **absent** from ITSM DAL entities searched.
- `Global.asax` timer: session cleanup only; not ticket closure.
- Page-load SLA monitor is not an approved auto-close host (R9 plan §4.4).

### If owner answers “mandatory = Yes” and SCHED-1 / LATE-1 are set

Raise a **separate implementation task** (do not treat this referral as that task’s approval to code):

| Field | Draft for owner/PM |
| :--- | :--- |
| Suggested title | ITSM R9 — TicketClosureService + AutoCloseDue + SCHED-1 host |
| Depends on | SCHED-1, LATE-1, ACTOR-1, RUNREC-1 (and BACKFILL-1 / EQ-1 / MANUAL-1 as sequenced in the register) |
| Out of scope for UAT manufacture | DB timestamp edits; forcing Closed in the UI to fake job evidence |
| UAT retest | LUAT-R9-02 with injected test clock or authorized real wait; browser closed during job |

### If owner answers “mandatory = No” or “Deferred”

Record that in the register and update LUAT-R9-02 closure criteria (waive or move out of Phase 1 mandatory set). Do not invent the waive.

---

## B. R10 — Manager approval (WHO-1)

### Answered 2026-11-30 (business-owner clarification)

Recorded in `docs/itsm-r8-r10-owner-decision-register.md` WHO-1 dated entry:

| Route | Approver |
| :--- | :--- |
| **SR** | Requester’s **Reporting Manager** |
| **CR** | **IT Head / HOD** |

- No separate **ITSM Manager** approval authority for these two paths on this clarification.
- Role membership alone still does **not** grant approval.
- Status: **decision confirmed; implementation / UAT verification pending**.
- Do **not** mark SR/CR routing UAT PASS without fresh evidence under this rule (baseline `SR26110016` is SR-only historical evidence).

### Still open after WHO-1 routing clarification

- KEY-1, R10-6, UI-1, AUTH-1, QUEUE-1, R10-SCOPE, HEAD-1 (schema vs single IT Head row), IMP-1, conditional R10-7 — remain **Pending** unless separately confirmed.
- Option B (role holders approve) remains **not** selected / not designed.

### Historical questions (superseded for routing)

The A-vs-B wording that treated both SR and CR Manager-level approval as `ReportingManagerCode` is superseded for **CR** by the clarification above. Prior Local UAT observation (`SR26110016`, Approval Config UI) remains valid as **SR** evidence only.

---

## C. R7 — Operator action (not an owner product decision)

C-05A / C-05B still need **human** execution with two independent browsers/profiles (separate cookies), admin retaining `ITSM.SlaConfig.Manage`, per `docs/itsm-r7-concurrency-uat-procedures.md`. Agent/integrated-browser cannot supply that concurrency. Results belong in a new UAT report section only after those runs complete.

---

## Response template (copy into register)

```
Decision ID:
Owner response: (chosen option / Yes-No / host name / expression text)
Decision date:
Responder name / role:
Notes:
```
