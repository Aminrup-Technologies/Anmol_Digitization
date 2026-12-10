# Final UAT gap notes — R7 / R9 / R10 (2026-11-30)

Observation record only. Not a PASS claim. No DB/timestamp manipulation.

## R7 — Two-session capability check

| Field | Value |
| :--- | :--- |
| When | 2026-11-30 ~12:54–12:56 Asia/Calcutta |
| Tool | Cursor integrated browser (`cursor-ide-browser`) |
| Tabs | viewId `8a8afb` + new tab `06c860` |

### Procedure

1. Confirmed both tabs authenticated as AHO445 (shared ASP.NET session cookie).
2. On tab `06c860`: Switch User → AHO464.
3. Tab `06c860` → `CreateTicket.aspx`: identity **Abhijit Chakraborty (AHO464)** with Return to My Account.
4. Tab `8a8afb` → `SlaConfig.aspx`: **AccessDenied** `ITSM.SlaConfig.Manage` (same impersonated session).

### Conclusion

Additional tabs in the integrated browser **do not** create independent authenticated sessions. Admin SLA Config work and ticket-create cannot run concurrently under this harness. Sequential Switch User is not concurrency.

### Required test environment for C-05A / C-05B

Two independent browsers or profiles (separate cookie jars), each logged in:

- Session A: user with `ITSM.SlaConfig.Manage` (e.g. AHO445 / ITSMAdmin).
- Session B: ticket creator for the same company (e.g. AHO464).

Then execute `docs/itsm-r7-concurrency-uat-procedures.md` Runs A/B for calendar and applicability.

**Verdict this pass:** LUAT-R7-C05A / C-05B remain **NOT TESTED**.

---

## R9 — Auto-close / scheduler inspection

| Source | Finding |
| :--- | :--- |
| `AnmolDristi/Global.asax.cs` | Timer only for `SessionHelper.CleanupStaleSessions` (5 min). Not ticket closure. |
| `TicketDetail.aspx.cs` comment | “Page-load monitor pass (background scheduler still deferred).” |
| `AnmolDristi/ITSM/BLL/AutoCloseRules.cs` | Pure evaluation helper present. |
| `TicketClosureService` | **No type** in repository (`Glob **/TicketClosure*.cs` → 0 files). |
| `AutoCloseDue` in DAL | **No matches** under `ITSM/DAL`. |
| SQL Agent / Hangfire / Quartz / Windows Service registration | **Not found** for ITSM closure. |
| Owner register | SCHED-1, ACTOR-1, LATE-1, EQ-1, MANUAL-1, BACKFILL-1, RUNREC-1 still **Pending**. |

### Approved test mechanism (recommended; not executed)

Per R9 plan §4.4 / SCHED-1 and §8 matrix: after owner decides host + LATE-1 expression:

1. Deploy `TicketClosureService` (or equivalent) on the **named** host (SQL Agent preferred in guidelines citation — not selected here).
2. Use a **test clock** injected into the service API (plan: production passes `DateTime.Now`; tests pass fixed instants at 71:59 / 72:00 / 72:01) — **not** DB timestamp edits on live tickets.
3. Prove close while **no browser is open**; capture run record (RUNREC-1).
4. Do not use page-load as the auto-close host (plan rejects that).

**Verdict this pass:** LUAT-R9-02 **BLOCKED** (no executable host + pending SCHED-1 / LATE-1). No PASS.

---

## R10 — Manager approval path

| Source | Finding |
| :--- | :--- |
| Approved text (R10 plan §1) | Add ITSM Manager; manager approves SR/CR; configurable rules. |
| WHO-1 (owner register) | **Pending.** A = role RBAC only, `ReportingManagerCode` approves. B = role holders approve (not designed). |
| Live UI `ApprovalConfig.aspx` | Columns **Manager Approval** + **IT Head Approval**; IT Head employee picker. **No** ITSM Manager role create/grant UI. |
| Runtime (inspected, not changed) | `TicketService` seeds Manager approval with `requester.ReportingManagerCode`. `ApprovalAuthorityRules.RoleGrantsApproval` returns **false**; `CanApproveTicket` uses pending `TicketApprovals.ApproverCode`. |
| Prior Local UAT | LUAT-R10-02 PASS: SR26110016 Pending Approval with Manager Ankit Choudhary — proves **reporting-manager** path, not ITSM Manager **role**. |

### Classification

Not scored as application FAIL: WHO-1 is unresolved, so absence of a role-holder approval UI is not a confirmed defect against a decided requirement. Option B is explicitly undesigned. Option A is **not** recorded as owner acceptance.

**Verdict this pass:** LUAT-R10-05 remains **BLOCKED**.

### Closure criteria

1. Owner records **WHO-1** (and dependent KEY-1 / UI-1 / AUTH-1 as applicable) in `docs/itsm-r8-r10-owner-decision-register.md`.
2. If **A**: business acceptance that reporting-manager routing + Manager Approval flag is the Manager path; optional RBAC role grant evidence if KEY-1/UI-1 require it (role still does not approve).
3. If **B**: new design/UAT script required before any PASS claim.
