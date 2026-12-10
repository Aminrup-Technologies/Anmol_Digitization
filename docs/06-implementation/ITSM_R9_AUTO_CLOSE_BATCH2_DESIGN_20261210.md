# ITSM R9 automatic closure — Batch 2 design (2026-12-10)

**Workspace:** `Anmol_Digitization_ITSM_Integration`  
**Branch:** `release/itsm-primary-controlled-integration`  
**Base HEAD at design:** `2ed1849a3655f48fb8fc6c5e7c8af4625ff21b8a`  
**Status:** implementation design for owner review. Does not install or activate a LIVE host.

**Additive correction note (same day, independent review F1–F3/F5/F8):** hosting recommendation corrected for SQL Express; `--drain` / exit codes / company-filter reassert / clock wording updated. Transactional close design unchanged.

---

## 1. Architecture and execution-host assessment

| Facility | Assessment |
| :--- | :--- |
| `Global.asax` `CleanupTimer` | **Unsuitable / rejected.** Session cleanup only. |
| Page-load `SlaMonitorService.RunMonitorPass` | **Unsuitable for R9.** Viewer-scoped, capped, requires a browser. |
| Hangfire / Quartz / other third-party | **Not introduced.** |
| SQL Server Agent | **Not available on LIVE.** LIVE is `MUMANMOAPP01\SQLEXPRESS` (Express 2019). Express does not include SQL Server Agent. Do not schedule CmdExec Agent jobs there. |
| **Windows Task Scheduler + console host** | **Production hosting approach** for the current LIVE environment. |

**Decision:** ship `TicketClosureService` (BLL, no `System.Web`) plus `tools/ItsmTicketClosureHost`. Operators schedule the EXE with **Windows Task Scheduler**. Design recommendation ≠ LIVE installation; activation is a separate owner step (see runbook).

**Column choice:** shipped reopen/auto-close rules use `ResolvedOn + 72 elapsed hours`. Batch 2 does **not** add `AutoCloseDue` or migrations.

---

## 2. Design points

### 2.1 Eligibility query

- `.AsNoTracking()` projection; `Status.Name = Resolved`; `CompanyId` present and `> 0`; `ResolvedOn <= now - 72 hours`.
- Optional `companyId` narrows the scan; each write still uses the ticket’s own `CompanyId`.
- Order: `ResolvedOn`, then `Id`. Load `take + 1` so `CapStoppedEarly` / `NotExamined` are visible.

### 2.2 Seventy-two-hour boundary and clock (**not UTC**)

- Deadline = `ReopenWindowRules.Deadline(ResolvedOn)` = `ResolvedOn.AddHours(72)`.
- Auto-close eligible when `now >= deadline`; reopen refused when `now >= deadline` (EQ aligned).
- **Time source:** server-local / unspecified `DateTime.Now`, matching `TicketUpdateService.ChangeStatus` when it writes `ResolvedOn`. The host passes `DateTime.Now` into `CloseExpired`.
- **Not labelled UTC.** Elapsed wall hours, not business hours. A UTC migration is a separate owner decision and is out of this design.
- On success, `ClosedOn` = **deadline** (not host wall clock).

### 2.3 Reopen versus auto-close races

- One transaction per ticket; re-check Resolved + deadline; `RowVersion` optimistic concurrency.

### 2.4 Transactional status + audit

- Status Closed + `TicketAuditWriter` AutoClose + `OnStatusChanged` in one transaction; then `SaveChanges` / `Commit`.

### 2.5 Tenant isolation (F5)

- Candidate query filters `CompanyId`.
- Apply/load **re-asserts** optional `companyId` filter equality before mutation.
- Null/invalid company still excluded.
- Audit `CompanyId` remains the ticket’s authoritative value.

### 2.6 Idempotency and concurrency

Unchanged: conditional status + RowVersion; second run skips Closed.

### 2.7 Retry and failure logging

Per-ticket failures do not abort the batch; next schedule retries remaining Resolved rows.

### 2.8 Scheduling, drain (F2), and exit codes (F8)

- Provisional: Task Scheduler every **15 minutes**, `take = 100`.
- `--drain`: continue while `CapStoppedEarly` (more work remains); stop when backlog empty for the take window, when `Failed > 0`, or when `MaxDrainRounds` reached.
- Exit codes: `0` drained success; `1` config; `2` ticket failures; `3` unhandled; **`4` backlog remaining** (`CapStoppedEarly`).

### 2.9 Deployment / configuration / monitoring

See `ITSM_R9_AUTO_CLOSE_HOSTING_RUNBOOK_20261210.md`. No LIVE install in Batch 2.

---

## 3. Conflict notice (additive)

| Source | Says |
| :--- | :--- |
| `docs/itsm-r9-reopen-auto-close-plan.md` | Proposed `AutoCloseDue`; SQL Agent preferred in older guidelines. |
| Shipped BLL | Deadline from `ResolvedOn + 72`; no column. |
| This design (corrected) | Job against shipped expression; **Task Scheduler** for LIVE Express; Agent not available on Express. |

Register IDs ACTOR-1 / SCHED-1 / LATE-1 / BACKFILL-1 remain pending until the owner records confirmation.
