# ITSM R7 — Concurrency UAT procedures (C-05A / C-05B)

| | |
| :--- | :--- |
| **When** | 2026-11-30 |
| **Status** | Prepared for execution — **not executed**; no PASS claimed |
| **Branch tip observed** | `cursor/itsm-category-order-filters` @ `babcdcb` (+ working-tree R7 corrections) |
| **Related** | `docs/itsm-r7-sla-config-deployment-checklist.md`; independent-review matrix C-05 |
| **Authority** | Tester must use a **named, authorized UAT** environment. This file does not authorize SQL, deploy, or IIS actions. |

## Scope

Executable procedures for:

- **C-05A** — Calendar hours update concurrent with ticket creation (`SlaCalendarConcurrency.LockCalendarVersionRange`)
- **C-05B** — Policy applicability update concurrent with ticket creation (`SlaCalendarConcurrency.LockCompanyPolicies`)

Database concurrency behaviour is **UAT-verified only after** these cases are run against the authorized UAT database with evidence attached. Source inspection and local Release builds are **not** verification.

## Shared prerequisites

Complete deployment checklist environment gates first (schema, `ITSMAdmin` grants, app-pool recycle, packaged DLL deployed, UAT config via approved process). Then prepare:

| Item | Requirement | Recorded value (tester fills) |
| :--- | :--- | :--- |
| Environment name | Operator-named UAT host/DB | _pending_ |
| Packaged DLL identity | File path + timestamp of deployed `AnmolDristi.dll` | _pending_ |
| Company | One ITSM company with SLA config rights | _pending_ |
| Admin user | Holds `ITSM.SlaConfig.Manage` (via `ITSMAdmin` or equivalent) | _pending_ |
| Ticket user | Can create tickets for that company | _pending_ |
| Policy | Active company policy with Response + Resolution targets | _pending_ |
| Calendar | Policy’s calendar with at least one business-hours version | _pending_ |
| Catalog dims | Known Category / Priority / Request Type for a creatable ticket | _pending_ |

Suggested seed (if none exists): admin runs **Create generic example** on SLA Config for the company, then confirm a company-wide policy and calendar appear.

Evidence to capture for every run: wall-clock start/end for each actor, ticket number / id, `TicketSlaClock` / snapshot ids (or UI clock panel), calendar `VersionNumber` / `CalendarVersionId`, SQL session outcome (success / wait / deadlock victim), application error text if any.

---

## C-05A — Calendar update concurrent with ticket creation

### Purpose

Verify calendar version locking and ticket calendar binding under concurrent activity.

### Test data

| Field | Value |
| :--- | :--- |
| CompanyId | |
| CalendarId / name | |
| PolicyId / name | |
| Pre-run latest VersionNumber | |
| Hours change (e.g. Mon open 09:00→09:15) | |

### Procedure

1. Sign in as **admin** (Manage) and **ticket user** in two browsers/sessions.
2. Admin: open SLA Config → select the calendar → prepare a **Save working hours** change (do not save yet).
3. Ticket user: open Create Ticket with dimensions that resolve to the policy using that calendar; ready to submit (do not submit yet).
4. **Run A — calendar commits first:** Admin saves hours; immediately ticket user submits create. Record timestamps and outcomes.
5. Reset hours or use a fresh successor edit if the version is now immutable.
6. **Run B — ticket commits first:** Ticket user submits create; immediately admin saves hours. Record timestamps and outcomes.

### Expected result

- No partial/inconsistent calendar snapshot on the ticket.
- Ticket binding uses a **valid committed** calendar version per implemented locking (bind takes `LockCalendarVersionRange` inside the create transaction).
- No unhandled application error; any deadlock is retried or fails closed without corrupt rows.
- Admin save either updates the mutable latest version or creates a successor version when snapshots exist.

### Actual result

| Run | Started | Ended | Calendar version after | TicketId / clocks / snapshot CalendarVersionId | Errors / deadlocks | Verdict |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| A (calendar first) | | | | | | _not run_ |
| B (ticket first) | | | | | | _not run_ |

**UAT verification status:** NOT EXECUTED.

---

## C-05B — Policy applicability update concurrent with ticket creation

### Purpose

Verify policy locking and ticket policy binding under concurrent activity.

### Test data

| Field | Value |
| :--- | :--- |
| CompanyId | |
| PolicyId / name (active) | |
| Applicability change (e.g. add Priority filter) | |
| Ticket dimensions (must still match after/before as designed) | |

Use a **controlled** applicability change: prefer adding a dimension that still matches the test ticket, or document if create is expected to go unbound (`SlaNoPolicy` audit).

### Procedure

1. Admin and ticket user in two sessions.
2. Admin: open SLA Config → prepare **Add applicability** (or remove) on the active policy; do not save yet.
3. Ticket user: ready to create a ticket that currently matches the policy.
4. **Run A — applicability commits first:** Admin saves; immediately create ticket.
5. Revert or use a complementary rule so the policy remains valid for Run B.
6. **Run B — ticket commits first:** Create ticket; immediately admin saves applicability.

### Expected result

- Ticket observes a **consistent committed** policy/applicability state (create/add paths take `LockCompanyPolicies`).
- No partially applied applicability row is visible mid-transaction to bind.
- Outcomes follow locking/validation rules; ambiguity fail-closed yields unbound clocks + `SlaNoPolicy` audit (document if that is the intentional setup).

### Actual result

| Run | Started | Ended | Applicability after | TicketId / PolicyId on clocks | Errors / deadlocks | Verdict |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| A (applicability first) | | | | | | _not run_ |
| B (ticket first) | | | | | | _not run_ |

**UAT verification status:** NOT EXECUTED.

---

## Sign-off (after execution only)

| Role | Name | Date | Result |
| :--- | :--- | :--- | :--- |
| Tester | | | |
| Reviewer | | | |

Do not mark C-05A/C-05B **PASS** without attached UAT evidence from the named environment.
