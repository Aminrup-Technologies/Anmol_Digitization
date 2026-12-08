# A5 — Appsuat focused regression report (P-1, P-2, P-3, PA)

| Field | Value |
|---|---|
| Report date | 2026-12-06 |
| Status of this report | **Partial.** Live execution is complete for the cases the controlled fixtures allow. Case-level statuses are in §2; open cases are in §6. Revised 2026-12-06 after the FreeBuff review (see §11 and `A5-FREEBUFF-REVIEW-RECONCILIATION.md`). |
| Repository | `D:\PersonalRnD\AminrupWorks\Anmol_Digitization` |
| Branch | `cursor/itsm-phase1b-controlled-uat-consolidated` |
| Certified commit | `1b577ef358626d77d7779505ed24cb8ad627433a` — `fix(itsm): enforce group and tenant ownership rules` |
| HEAD verified | Before and after the session: `1b577ef…` |
| Environment | Appsuat — `https://appsuat.anmolindustries.com` |
| IIS server / app pool / folder | `MUMANMOAPP01` / `qaqcuat` / `D:\anmolapps\qaqcuat` (owner-provided) |
| Database | `AnmolDristiDev` on `MUMANMOAPP01\SQLEXPRESS` |
| CompanyId | 1094 |
| Base test identity | `AHO445` (Kaushik Kumar Majhi), Group 3 member, requester on several tickets. |
| Impersonation | `AHO523` via Switch User, once, for the resolve step (owner-authorized, banners recorded). Returned to `AHO445`. |
| Reader for DB evidence | the least-privilege UAT read-only reader. `sa`/`dbo` not used. |

## 1. Deployed build — provenance

| Item | Value | Basis |
|---|---|---|
| A3 package path | `D:\DeployPackages\PhaseE-1b577ef-a3-clean-publish-20261205-230136` | Path recorded |
| A3 package `bin\AnmolDristi.dll` SHA-256 | `1B4A968CE507D373F5BA9272F8AFC8A5358CBC734634272AD19A15B9382B9307` | **Verified locally** this session (`Get-FileHash`) |
| Owner-stated deployed DLL SHA-256 | `1B4A968CE507D373F5BA9272F8AFC8A5358CBC734634272AD19A15B9382B9307` | **Owner-provided** |
| Deployed `qaqcuat` DLL hash | Not read by the agent | **Owner-provided only** |
| Application pool recycled | Yes | **Owner-provided** |
| Worker-process module load (the DLL in memory) | **Not verified** | Not obtained; not claimed |
| Appsuat reachable | Yes — login works; authenticated sessions and switch-user work | **Live** |

The owner's deployment confirmation is recorded as owner-provided evidence. This report does not claim independent verification of the worker process.

## 2. Test register

Status key: PASS · FAIL · PARTIAL · NOT TESTED · BLOCKED.

| Test | Preconditions | Ticket (UAT) | Action | Expected | Actual | Status |
|---|---|---|---|---|---|---|
| **A5-01a** eligible target assignment | IR26120020 New, unassigned, Group 3; AHO523 active Group 3 member | IR26120020 (`TicketId` 110) | AHO445 reassigns to AHO523 with reason | Success; owner AHO523; Reassignment audit | Success; owner AHO523; audit 332 | **PASS** |
| **A5-01b** ineligible target denial | Ineligible same-company employee (`S522`) | IR26120020 | Replay of reassign with `S522` (authorized replay, N1) | Rejected by service; no change | Rejected by ASP.NET event validation before the service; exception page displayed (G-18); DB unchanged | **NOT TESTED** (service path not reached) |
| **A5-02a** eligible claim | IR26120016 New, unassigned, Group 3; AHO445 Group 3 member | IR26120016 (`TicketId` 105) | AHO445 takes ownership | Success; owner AHO445; audit | Success; audit 333 | **PASS** |
| **A5-02b** non-member claim denial | AHO445 not a Group 1 member; unassigned, Group 1 | IR26120009 (`TicketId` 92) | Observe claim path as AHO445 | No claim; no change | No claim control shown; DB unchanged | **PARTIAL** — UI denial live; service denial not exercised (G-01) |
| **A5-02c** mapped-only bypass | Mapped-but-non-member actor | — | — | Denied | No such identity available | **BLOCKED** |
| **A5-03** picker isolation | Company-scoped picker on a group-less ticket | IR26120027 (`TicketId` 126), as AHO523 | Read agent picker (read-only) | Only CompanyId 1094 active employees | Picker: 2601 agents (2602 entries incl. placeholder). DB: CompanyId 1094 active = 2601. Count match; names not compared; 196 active NULL-company employees absent. | **PARTIAL** (count-level) |
| **A5-04** reopen eligible | Resolved ticket requested by AHO445; assignee same-company active | IR26120027 (`TicketId` 126) | Requester reopens Resolved → In Progress | Assignee kept; audit with reason | Success; assignee AHO523 kept; audit 339 with reason. Only the group-less eligible-assignee `RetainAssignee` branch ran. | **PARTIAL** (reclassified; quoted original: "PASS (group-less variant)") |
| **A5-05** reopen ineligible | Resolved ticket whose assignee is inactive, out of company, or out of group | — | — | Assignee cleared or routed | No such Resolved ticket exists; creating one requires membership or status changes that the task forbids | **BLOCKED** |
| **A5-06** PA self-assign | Pending Approval, unassigned, AHO445 an eligible Group 3 member | SR26120023 (`TicketId` 125) | AHO445 self-assigns | Denied; no change; no audit | Denied: "Cannot self-assign a ticket while it is Pending Approval."; DB unchanged; no audit | **PASS** |
| **A5-07** PA peer assign | Pending Approval, unassigned; actor a Group 3 member; target another member | SR26120023 (`TicketId` 125) | AHO445 assigns peer AHO523 | Allowed; audit | Success; assignee AHO523; status Pending Approval; audit 335. Proves peer assignment on an **unassigned** PA ticket only. | **PASS** (unassigned PA scope) |
| **A5-08a** same-company assignment | Eligible same-company assignment | IR26120020, IR26120016, SR26120023, IR26120027 | As above | Allowed | All within CompanyId 1094 | **PASS** |
| **A5-08b** cross-company denial | Active employee in another company; controlled ticket | — | — | Denied; no change | No active employee in any other company (DB: 0) | **BLOCKED** |
| **A5-09** audit & transactions | Each executed transition has an audit row with correct fields | Multiple | DB read after each action | Audit correct; no partial mutation | Audit rows 332–339 correct; denied and rejected attempts left no rows | **PARTIAL** — service rollback on a failed EF6 transaction not exercised |
| **A5-10** smoke | IR/SR list, detail, create, assign, status, reopen | Multiple | See evidence §2 | Loads; flows work; no workflow errors | All executed flows worked; one unhandled exception page on N1 (G-18) | **PASS — deliberate exception page observed; see G-18** (smoke scope) |

## 3. Audit verification

| Audit Id | TicketId | Ticket | ActionType | Old | New | Actor | Detail | Verified |
|---|---|---|---|---|---|---|---|---|
| 332 | 110 | IR26120020 | Reassignment | Unassigned | AHO523 | AHO445 | A5-01 reason text | Yes (DB) |
| 333 | 105 | IR26120016 | Reassignment | Unassigned | AHO445 | AHO445 | Accepted | Yes (DB) |
| 334 | 125 | SR26120023 | Created | NULL | Pending Approval | AHO445 | `SR26120023; IT Head row skipped because that employee is already the Manager approver.` (corrected, U5) | Yes (DB re-read) |
| 335 | 125 | SR26120023 | Reassignment | Unassigned | AHO523 | AHO445 | A5-07 peer assignment reason | Yes (DB) |
| 336 | 126 | IR26120027 | Created | NULL | New | AHO445 | `IR26120027` (corrected, U5) | Yes (DB re-read) |
| 337 | 126 | IR26120027 | StatusChange | New | In Progress | AHO523 | — | Yes (DB) |
| 338 | 126 | IR26120027 | StatusChange | In Progress | Resolved | AHO523 | A5-04 resolution summary | Yes (DB) |
| 339 | 126 | IR26120027 | StatusChange | Resolved | In Progress | AHO445 | A5-04 requester reopen reason | Yes (DB) |

U5 correction: the first version of this table showed "—" for the Detail of 334 and 336. That was a transcription error; Detail had not been selected for those rows. The values above come from a read-only re-read and match `TicketService.cs` lines 270–285 at `1b577ef` (`Detail = ticket.TicketNumber`, plus the IT-Head-skip suffix). This match does not establish A3 build identity (see G-15).

Pre-existing audit counts for the candidate tickets were captured before and after the session. No other ticket's audit count changed (see `A5-TEST-EVIDENCE.md` §4).

Limitation: `TicketAuditLog` has no column for the displayed actor name, so the UI shows names; actor codes were checked in the database.

## 4. Evidence references

| Evidence | Location |
|---|---|
| Appsuat login reachable | `screenshots/A5-00-appsuat-login-reachable.png` |
| IR26120020 before reassign | `screenshots/A5-01-IR26120020-pre-reassign-form.png` |
| IR26120020 after reassign | `screenshots/A5-01-IR26120020-post-reassign.png` |
| IR26120016 after claim | `screenshots/A5-02-IR26120016-post-claim.png` |
| Pre-session ticket baseline | `baselines/A5-ticket-baseline-pre-session.md` |
| Full test evidence and session log | `A5-TEST-EVIDENCE.md` |
| Source wiring | `A5-SOURCE-WIRING-REVIEW.md` |
| Defects and gaps | `A5-DEFECTS-AND-GAPS.md` |
| FreeBuff reconciliation | `A5-FREEBUFF-REVIEW-RECONCILIATION.md` |

## 5. Evidence classes — what this report does and does not prove

| Class | What it covers here | Status |
|---|---|---|
| **Live Appsuat behaviour** | Appsuat reachability (login page loads, per `screenshots/A5-00-appsuat-login-reachable.png`; authenticated sessions and Switch User work, per the recorded S1–S8 execution, as in §1), S1–S8 actions, D1 PA denial, N1 event-validation rejection, picker read, Switch User and return, Ticket Queue and Detail, Create Ticket | Observed this session. The Live classification of reachability does not extend to deployed or loaded build identity, which is not established (see §1 and G-15). |
| **Live DB read** | Ticket state, audit rows, group membership, tenant population counts | Observed this session (least-privilege reader) |
| **Source-level verification** | Service call chains for TicketUpdateService, DispatchService, TicketListService.GetActiveAgents, TicketDetailService, reopen/PA/active-agent/group rules | Read at `1b577ef`; see wiring review. **Not runtime-proven** beyond the live cases above. |
| **Unit tests** | Pure rule tests in `ItsmSupportGroupTests` and `ItsmReopenTests` (per earlier records) | **Not re-run in this A5 session.** Not counted as A5 evidence. Cover pure helpers only (see G-02). |
| **Owner-provided** | Deployed DLL SHA-256 and pool recycle | Recorded as owner-provided. Not independently verified. |

No case is marked PASS on source inspection or unit-test evidence alone. Every PASS above has live evidence.

## 6. NOT TESTED, PARTIAL and BLOCKED — reasons and missing preconditions

| Test | Status | Reason | What would unblock it |
|---|---|---|---|
| A5-01b ineligible target denial | NOT TESTED | Event validation rejects any option the server did not render (N1). Bypassing it would defeat a security control, so it was not done. | G-01/G-02 remediation workstream (shared pure predicates called by production and tests; see `A5-DEFECTS-AND-GAPS.md` G-01/G-02). A direct test of `TicketUpdateService.ReassignTicket` is **not** possible in the current console test harness, which compiles pure rule files only and has no EF6 or application project reference. |
| A5-02b non-member claim denial (service) | PARTIAL (UI denial live; service NOT TESTED) | Same constraint as above. | Same workstream, claim acceptance criteria. |
| A5-04 reopen ownership (composite P-3) | PARTIAL | Only the group-less eligible-assignee `RetainAssignee` branch ran live. Not verified live: group-owned ineligible-assignee clearing; group-less company-default fallback; fail-closed when no company-default group exists. | Owner-authorized fixtures for each branch, or owner decision to accept source plus unit coverage as not live. |
| A5-03 agent picker | PARTIAL | Count-level match only; names not compared; cross-company not proven. | Owner-authorized name-level extract, or a tester with a complete picker extract. |
| A5-05 reopen ineligible | BLOCKED | No Resolved ticket with an ineligible assignee; creating one needs membership or status manipulation the task forbids. | Owner decision that A5-05 is covered by source plus unit tests only (keep as not live), or an owner-authorized fixture plan. |
| A5-08b cross-company denial | BLOCKED | No active employee outside CompanyId 1094. | Owner-provided cross-company test identity (active, company ≠ 1094) and controlled ticket. |
| A5-02c mapped-only bypass | BLOCKED | No mapped-but-non-member identity. | Owner-provided test identity. |
| A5-09 service rollback | PARTIAL | No failed write reached the service. | Owner-authorized controlled failure, or a test-environment fault injection. Not in scope for A5. |
| A5-03 / A5-06 / A5-07 — NULL-company accounts | Observation | 196 active accounts have NULL CompanyId. | Owner to confirm whether they should be excluded by the picker and whether they are test fixtures. |

## 7. Defects, gaps and severity

Full detail is in `A5-DEFECTS-AND-GAPS.md`. Summary:

| ID | Severity | Summary | Basis |
|---|---|---|---|
| G-18 | Medium | Unhandled ASP.NET exception page with full exception details shown to the user on N1 (confirmed live disclosure) | Live |
| G-01 + G-02 | Medium (one remediation workstream) | Service-level rejection not exercised live; P-1 pure helpers are not the production path and omit `SupportGroup.IsActive` / `SupportGroup.CompanyId`. The earlier "test expectation diverges" claim is **withdrawn**. | Process / Source |
| N-1 | Low–Medium (proposed) | `RejectTicket` and `AddComment` call `SlaClockService` without the local `InvalidOperationException` guard used by `ChangeStatus` and `ApproveTicket` | Source |
| N-3 | Low | Pending Approval peer-assignment audit row does not retain status context | Live (audit 335) + Source |
| R-P2-1 | Low (residual risk) | `ItsmTenantContext.ResolveCompanyId` uses `FirstOrDefault` on `EmployeeCode`; uniqueness not established | Source |
| G-03 | Low | PA reassign panel offers the self option; service denies it | Live (reproduced on SR26120023) |
| G-04, G-05 | Low | `LoadMutableTicket` actor Active not checked; `EmployeeCode` uniqueness unverified | Source |
| G-19 | Info | Auto-dispatch assignment at creation is not written as its own audit row | Live |
| G-06, G-07, G-08, G-09 | Info / owner decisions | Claim stays New; reopen state; reopen notice; default-group staffing | Live / Source |
| G-15 | Process | Build identity needs loaded-module evidence, not only package or deployed-file hash | Process |

G-10 (operator-workstation hygiene) is now tracked as a separate security action, SEC-A5-01, outside this defect register. See `A5-FREEBUFF-REVIEW-RECONCILIATION.md`. Its content is not reproduced here.

**Live runtime defects:** one (G-18, information disclosure on an unhandled error). N-3 is a live audit-content observation. Everything else is source-level, test-gap, or owner decision.

## 8. Owner decisions and authorizations needed

1. Approve the G-01/G-02 remediation workstream: shared pure authorization predicates called by both production (`ReassignTicket`, `TakeOwnership`) and the existing tests. The UI-replay path is blocked by event validation by design, and the current harness cannot test the EF6 service directly.
2. Decide whether A5-05 and the unexercised A5-04 branches stay not-live (source plus unit only) or whether an owner-authorized fixture plan is needed.
3. Provide a cross-company test identity and controlled ticket for A5-08b, or accept A5-08b as BLOCKED/NOT TESTED.
4. Approve a name-level picker extract for A5-03 if the count-level match is not enough.
5. Owner decisions on G-06, G-07, G-08 and G-09 (workflow state on claim/reopen, notices, default-group staffing).
6. Security action SEC-A5-01 (formerly G-10), tracked separately: review the workstation exposure and rotate as needed.
7. Review the unhandled exception page on Appsuat (G-18). Confirm the custom-error setting for `qaqcuat` without reading `Web.config` values in this pack.
8. Decide whether assignment at creation should write its own audit row (G-19), and whether PA peer-assignment audit should record status context (N-3).
9. Decide on SLA exception handling in `RejectTicket` and `AddComment` (N-1).
10. Provide loaded-module identity evidence for the `qaqcuat` worker process (G-15). A package or deployed-file hash alone does not establish what is loaded.
11. Establish `EmployeeCode` uniqueness at the database-constraint level for `dbo.MST_UserMaster` (R-P2-1, G-05).

## 9. Overall outcome

| Area | Outcome |
|---|---|
| P-1 (group membership) | A5-01a and A5-02a **PASS** (positive). A5-01b **NOT TESTED**; A5-02b **PARTIAL** (UI denial only); A5-02c **BLOCKED**. Remediation workstream G-01/G-02 open. |
| P-2 (agent picker tenant isolation) | **PARTIAL.** Count-level live match with the tenant population (2601). Name-level and cross-company not completed. Residual risk R-P2-1 (`EmployeeCode` uniqueness). |
| P-3 (reopen ownership) | **PARTIAL.** Only the group-less eligible-assignee `RetainAssignee` branch ran live (A5-04). Clearing, company-default fallback and fail-closed not verified live. A5-05 **BLOCKED**. |
| PA (Pending Approval) | A5-06 **PASS** (self-assign denial). A5-07 **PASS** for peer assignment of an **unassigned** PA ticket only. Self option visible in the UI (G-03); PA status not in the peer-assign audit (N-3). |
| Tenant isolation (A5-08) | A5-08a **PASS**; A5-08b **BLOCKED**. |
| Audit and transactions (A5-09) | **PARTIAL** — every executed transition audited correctly (Created details corrected under U5); service-level rollback not exercised. |
| Smoke (A5-10) | **PASS — deliberate exception page observed; see G-18** (smoke scope). |
| Build identity | **Not established.** A3 package hash verified locally; deployed and loaded-module identity owner-provided or open (G-15). U5 rows agree with `1b577ef` source but do not prove identity. |

A5 supports the live positive paths for P-1, the group-less retain branch of P-3, PA self-assign denial, and PA peer assignment on unassigned tickets. It does **not** support a production-readiness claim for P-2 (name-level and cross-company), for the other P-3 branches, for service-level negative rejection (G-01), or for build identity (G-15).

## 10. Restrictions followed in this session

- No source, config, project file, or schema change.
- No EF migration, SQL script, seed, or rollback.
- No production access. Appsuat only.
- No `sa` or `dbo` use. The reader was used read-only.
- No credential was read, typed, stored, or recorded by the agent. The operator signed in personally.
- Event validation was respected: the negative replay was not bypassed beyond the single authorized replay attempt.
- State-changing actions were limited to the authorized set: two base-session actions (S1, S2), two created A5 test tickets (S3, S5), and their listed transitions (S4, S6–S8). Failed attempts (N1, D1) produced no write.
- Switch User used only for AHO523 (named test identity), with banners checked and return to AHO445 confirmed.
- No commit, push, tag, reset, stash, or clean. Working-tree entries: 79 at the end of the session (78 pre-existing plus the new A5 evidence folder). Pre-existing dirty and untracked files were not changed by A5.

## 11. Revision after FreeBuff review (2026-12-06)

Documentation and evidence corrections only. Execution outcomes are unchanged. Full mapping is in `A5-FREEBUFF-REVIEW-RECONCILIATION.md`.

| Item | Change |
|---|---|
| U5 | Created audit Detail for 334/336 corrected from "—"/"(none)" to the re-read DB values; "verbatim" wording removed. |
| Case IDs | Register split into A5-01a/b, A5-02a/b/c, A5-08a/b. |
| A5-04 | PASS → PARTIAL (one branch of four live). |
| A5-07 | Scope limited to unassigned Pending Approval tickets. |
| A5-10 | Label: "PASS — deliberate exception page observed; see G-18". |
| G-01/G-02 | One workstream; divergence claim withdrawn; test strategy revised. |
| New items | N-1, N-3, R-P2-1. |
| G-10 | Moved to security action SEC-A5-01. |
| G-15 | Requires loaded-module identity. |

The revision made no source, config, schema, or database writes. DB activity was read-only through the least-privilege UAT read-only reader.
