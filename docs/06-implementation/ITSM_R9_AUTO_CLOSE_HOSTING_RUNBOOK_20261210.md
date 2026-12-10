# ITSM R9 automatic closure — hosting and deployment runbook (2026-12-10)

**Status:** operational readiness for owner review. **Do not install or activate on LIVE** as part of Batch 2 / corrections.  
**Host binary:** `tools/ItsmTicketClosureHost` → `ItsmTicketClosureHost.exe`  
**BLL:** `AnmolDristi.ITSM.BLL.TicketClosureService`

**LIVE SQL target (documented):** `MUMANMOAPP01\SQLEXPRESS` — SQL Server **Express** 2019. Express does **not** include SQL Server Agent.

---

## 1. Production host (current LIVE environment)

| Option | Use on LIVE Express |
| :--- | :--- |
| **Windows Task Scheduler** | **Production hosting approach.** Schedule `ItsmTicketClosureHost.exe` on the application/job server. |
| SQL Server Agent `CmdExec` | **Not available** on SQL Server Express. Do not present or configure Agent jobs against `MUMANMOAPP01\SQLEXPRESS`. |
| Windows Service wrapper | Not required; one-shot scheduled EXE is enough. |
| IIS / `Global.asax` timer | **Forbidden.** Session cleanup only; not an R9 scheduler. |

This runbook describes how to host the process. It is **not** evidence that LIVE installation or verification has been performed.

---

## 2. Task Scheduler layout

| Item | Requirement |
| :--- | :--- |
| Program/script | Full path to `ItsmTicketClosureHost.exe` |
| Start in (working directory) | Folder that contains the EXE **and** its deployed `ItsmTicketClosureHost.exe.config` / `App.config` transform output |
| Arguments | Optional only: `--take=N`, `--companyId=N`, `--drain`, `--maxDrainRounds=N`, `--actor=CODE`. **Never** put connection strings or passwords on the command line |
| Run as | Dedicated least-privilege service identity (ops-chosen name, e.g. `svc_itsm_autoclose`) |
| Trigger | Provisional SCHED-1: every **15 minutes** (owner must confirm) |
| “Run whether user is logged on or not” | Yes |
| Highest privileges | Not required unless policy forces it |

---

## 3. Execution identity and least privilege

- SQL permissions (target ITSM database only):
  - `SELECT` on `itsm.Tickets`, `itsm.MST_TicketStatus`, and SLA clock tables touched by `OnStatusChanged`
  - `UPDATE` on `itsm.Tickets`
  - `INSERT` on `itsm.TicketAuditLog`
  - No `db_owner`; no rights on unrelated databases
- File system: read/execute on the host folder; write only if ops redirect traces to a local log
- Do not use an interactive admin login for the schedule

---

## 4. Configuration (App.config beside the EXE)

| Key | Purpose | Provisional default |
| :--- | :--- | :--- |
| `connectionStrings/DbConn` | Environment database; same name as the web app | Must be set per environment; repo sample points at LocalDB only |
| `ItsmAutoCloseActorCode` | ACTOR-1 sentinel → audit + `ModifiedByCode` | `ITSM_AUTO_CLOSE` |
| `ItsmAutoCloseTake` | Per-run cap | `100` |
| `ItsmAutoCloseCompanyId` | Optional single-tenant filter | omitted = all tenants |
| `ItsmAutoCloseMaxDrainRounds` | Bound for `--drain` | `50` |

Connection string and credentials live **only** in the config file protected by ACLs for the service identity.

---

## 5. Clock semantics (not UTC)

- Resolve writes `ResolvedOn` with **server-local** `DateTime.Now` (`TicketUpdateService.ChangeStatus`).
- The host passes the same **server-local** `DateTime.Now` into `CloseExpired`.
- The 72-hour rule is **elapsed wall hours** on that clock (`ResolvedOn.AddHours(72)`), not business hours and **not UTC**.
- UTC conversion is a **separate owner decision** and is out of scope for this host.

---

## 6. Schedule frequency and drain

- Default (no `--drain`): one `CloseExpired` per Task Scheduler tick; if exit code 4, the next tick continues the backlog.
- Optional `--drain`: continue while `CapStoppedEarly` is true, stop when the backlog for this eligibility set is empty, when any ticket `Failed`, or when `MaxDrainRounds` is reached (unbounded loop prevented).

---

## 7. Logging, exit codes, and Task Scheduler monitoring

Stdout/stderr: one summary line per round (`capStoppedEarly=…`) plus per-ticket outcomes. `CapStoppedEarly` also emits a **WARNING** on stderr.

| Exit code | Meaning | Task Scheduler reading |
| ---: | :--- | :--- |
| **0** | Completed; no ticket failures; backlog for this take window drained (`CapStoppedEarly=false`) | Success |
| **1** | Configuration / argument error | Failure — fix config |
| **2** | One or more ticket rows failed | Failure — inspect poison rows / Closed status |
| **3** | Unhandled exception | Failure — inspect stderr/Trace |
| **4** | No ticket failures, but **due Resolved rows remain** (`CapStoppedEarly=true`) | Incomplete backlog — not a full success; alert if sustained |

Do not treat exit **4** as an ordinary fully completed drain. Prefer alerting on 1/2/3 always and on repeated 4.

---

## 8. Recovery and restart

- Each ticket is its own transaction. A killed process leaves uncommitted tickets `Resolved`.
- The next tick re-selects due rows.
- Concurrent host instances: `RowVersion` + status re-check → at most one AutoClose audit per ticket.

---

## 9. Health verification (post-install only; not Batch 2)

1. Use a disposable or owner-approved non-LIVE database.
2. Run the EXE from its working directory (config must resolve `DbConn`).
3. Expect `Closed`, `ClosedOn = ResolvedOn + 72 hours` (server-local), one `AutoClose` audit.
4. Re-run; expect exit 0 and zero closes for that ticket.
5. Confirm reopen to In Progress before the job is not closed.

---

## 10. Deployment and rollback (owner-authorized only)

**Deploy:** build Release host → copy EXE/DLLs/config → create Task Scheduler task **disabled** → enable only after dry run.

**Rollback:** disable the task. No SQL down-migration (no `AutoCloseDue` column). Do not delete historical `AutoClose` audits.

---

## 11. Limitations

- ACTOR-1 / SCHED-1 / LATE-1 / BACKFILL-1 remain owner documentation decisions.
- Host is **not** installed on LIVE by this work.
- Auto-close does not enqueue notifications (intentional).
