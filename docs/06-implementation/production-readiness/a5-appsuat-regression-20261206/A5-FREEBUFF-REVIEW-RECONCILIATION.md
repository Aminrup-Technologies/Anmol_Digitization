# A5 — FreeBuff review reconciliation

| Field | Value |
|---|---|
| Date | 2026-12-06 |
| Branch / HEAD | `cursor/itsm-phase1b-controlled-uat-consolidated` / `1b577ef358626d77d7779505ed24cb8ad627433a` (verified) |
| Scope | Documentation and evidence verification only. No application fix. |
| Source of conditions | FreeBuff conditions as relayed in the owner's reconciliation brief of 2026-12-06. No FreeBuff A5 review file exists under `docs/06-implementation/production-readiness/`, so the conditions are cited from the brief. |
| DB access | the least-privilege UAT read-only reader, read-only. No `sa`/`dbo`. |

## 1. Conditions, actions and evidence

| # | FreeBuff condition | Action taken | Evidence | Result |
|---|---|---|---|---|
| U5 | Created audit rows 334/336 shown as Detail "(none)", but source sets `Detail = ticket.TicketNumber` | Source inspected; rows 334 and 336 re-read (Id, TicketId, ActionType, Detail, ActionedOn only); evidence transcription corrected; "verbatim" wording removed; original kept as a quoted record | `TicketService.cs` lines 270–285; DB: 334 = "SR26120023; IT Head row skipped because that employee is already the Manager approver." (ActionedOn 09:29:11.717, IST app-local); 336 = "IR26120027" (ActionedOn 09:30:05.447, IST app-local). Quoted original record: these times were first written with a `Z` suffix; see "Timestamp basis" in `A5-TEST-EVIDENCE.md` | **Verified by agent read-only re-read against committed source; not independently verified by a second party.** The database re-read was performed by the agent. FreeBuff independently reviewed the source and the internal consistency of the reported values; the database evidence itself was not independently verified by a second party. Detail is non-NULL, so this was a transcription error, not a deployment mismatch. U5 does not establish A3 runtime build identity; G-15 remains open. |
| BC-2 | Case-level statuses | Register and detail split into A5-01a/b, A5-02a/b/c, A5-08a/b; family headings state that a sub-case PASS does not imply a family PASS | `A5-REGRESSION-REPORT.md` §2; `A5-TEST-EVIDENCE.md` §2 | Done. Execution outcomes unchanged. |
| BC-3 | A5-04 composite P-3 should be PARTIAL | Reclassified PASS → PARTIAL; branch table added; unverified branches listed | `ReopenOwnershipRules.Resolve` (four outcomes); live audit 339 covers `RetainAssignee` group-less only | Done |
| BC-4 | G-02 divergence claim (test line 646) | Test and production re-read; claim withdrawn and quoted; IsActive/CompanyId gap retained | Test `Program.cs` line 646 (actor M2, target M2, assignee TL1); production `TicketUpdateService.cs` line 522 compares assignee TL1 vs target M2, so no rejection; pure `IsActiveGroupMember` lines 306–324 vs EF `ItsmTicketAccess.cs` lines 107–128 | **Withdrawn** (divergence 2); **retained** (group-level checks) |
| BC-5 | G-01/G-02 remediation approach | Direct `ReassignTicket` test suggestion withdrawn; shared-predicate workstream recorded with separate reassignment and claim acceptance criteria | `ItsmSupportGroupTests.csproj` and `ItsmReopenTests.csproj`: `<Compile Include>` of pure BLL files; references only `System`, `System.Core` | Done (not implemented) |
| A-1 | Add N-1 | Added | `TicketUpdateService.cs`: guarded at lines 260–274 and 775–788; unguarded at 939 (`RejectTicket`) and 1036 (`AddComment`) | Added (Source). Reachability of a throw not established. |
| A-2 | Add N-3 | Added | Audit row 335 (no status context); `ReassignTicket` `AddAudit` lines 533–541 | Added (Live + Source) |
| A-3 | P-2 residual risk: `ResolveCompanyId` / `EmployeeCode` uniqueness | Added R-P2-1 | `ItsmTenantContext.cs` lines 22–39 (unordered `FirstOrDefault`) | Added. Uniqueness **not established**. |
| A-4 | Move G-10 to a separate security action | G-10 replaced by a pointer; SEC-A5-01 opened (§3); no content reproduced | — | Done |
| A-5 | Clarify A5-07 scope | Scope limited to an unassigned PA ticket; already-assigned PA refusal path noted from source | `TicketUpdateService.cs` lines 481–485 | Done |
| A-6 | Label A5-10 | "PASS — deliberate exception page observed; see G-18" | — | Done |
| A-7 | Retain G-18 | Marked confirmed live disclosure, retained | N1 observation | Done |
| A-8 | G-15 needs loaded-module identity | Requirement added | — | Done; remains open |
| A-9 | Preserve A5-05 / A5-08 | A5-05 BLOCKED; A5-08b BLOCKED; no identities or fixtures manufactured | — | Unchanged |

## 2. Corrected case-level statuses

| Case | Status |
|---|---|
| A5-01a eligible target assignment | PASS |
| A5-01b ineligible target denial | NOT TESTED |
| A5-02a eligible claim | PASS |
| A5-02b non-member claim denial | PARTIAL (UI denial live; service denial not tested) |
| A5-02c mapped-only bypass | BLOCKED |
| A5-03 picker tenant isolation | PARTIAL (count-level) |
| A5-04 reopen ownership | PARTIAL (group-less `RetainAssignee` only) |
| A5-05 reopen ineligible assignee | BLOCKED |
| A5-06 PA self-assign denial | PASS |
| A5-07 PA peer assignment | PASS (unassigned PA ticket only) |
| A5-08a same-company assignment | PASS |
| A5-08b cross-company denial | BLOCKED |
| A5-09 audit and transactions | PARTIAL |
| A5-10 smoke | PASS — deliberate exception page observed; see G-18 |

## 3. Separately tracked security action

**SEC-A5-01** (formerly G-10): an operator-workstation hygiene observation made during the A5 session. Owner: workstation owner. Action: review the exposure and rotate any affected credentials as needed. This record intentionally contains no content from the observation. It is outside the application defect register.

## 4. Unresolved items

1. G-15: loaded-module identity for the `qaqcuat` worker process. U5 agreement with source does not establish A3 build identity.
2. G-01/G-02 workstream: approval and implementation (outside this task). A5-01b and A5-02b remain open.
3. A5-04 unverified branches (clearing, company-default fallback, fail-closed) and A5-05: fixtures or owner acceptance of source plus unit coverage as not live.
4. A5-08b and A5-02c: owner-provided identities.
5. R-P2-1 / G-05: constraint-level `EmployeeCode` uniqueness. A point-in-time duplicate count of 0 was observed; the metadata query was outside the authorized read scope and was not run.
6. N-1: whether an exception is reachable on `RejectTicket` / `AddComment`, and the owner decision on guarding.
7. N-3, G-19, G-06 to G-09: owner decisions.
8. G-18: owner check of the `qaqcuat` error-page configuration (without exposing `Web.config` values).
9. SEC-A5-01.
10. A5-03 name-level picker extract: owner decision on whether to authorize a name-level extract, or a tester-supplied complete picker extract, because the count-level match (2601) is not enough to prove cross-company exclusion (`A5-REGRESSION-REPORT.md` §8 item 4; §6 row A5-03). Open; not resolved.

Reconciliation with `A5-REGRESSION-REPORT.md` §8 (eleven items). This §4 groups items differently, so the numbers do not align one to one. The mapping is: report §8 item 1 = §4 item 2; item 2 = §4 item 3; item 3 = §4 item 4; item 4 = §4 item 10 (added in the final baseline corrections); item 5 = §4 item 7; item 6 = §4 item 9; item 7 = §4 item 8; item 8 = §4 item 7 (N-3 and G-19); item 9 = §4 item 6; item 10 = §4 item 1; item 11 = §4 item 5. §4 item 4 also names A5-02c, which report §6 lists separately from §8. The complete owner-decision list is `A5-REGRESSION-REPORT.md` §8. No item here is resolved, and no owner decision was made or changed.

## 5. Writes

No source, configuration, project, publish-profile or schema file was modified. No SQL write, migration or `Update-Database` was run. No deployment or IIS recycle. No commit, push, reset, clean or stash. DB activity was limited to read-only `SELECT` statements through the least-privilege reader: the U5 re-read of rows 334/336, plus one aggregate count of duplicate `EmployeeCode` values. A read-only index-metadata query was refused by the tool's scope check and not retried.

Files changed by this reconciliation: `A5-REGRESSION-REPORT.md`, `A5-TEST-EVIDENCE.md`, `A5-DEFECTS-AND-GAPS.md`, `A5-SOURCE-WIRING-REVIEW.md` (corrections only), and this file (new).

## 6. Final baseline corrections C1–C4 (2026-12-07)

Documentation-only. No case status, severity, owner decision or conclusion changed.

| # | Correction | Where |
|---|---|---|
| C1 | Timestamp labels corrected from "UTC" to application-host local time, IST (+05:30), corroborated rather than directly measured; `Z` notation removed from the two re-read values with the original quoted; basis recorded | `A5-TEST-EVIDENCE.md` (session row, "Timestamp basis" note, §1 header, §4 re-read table); §1 row U5 of this file |
| C2 | Reader terminology made plain text (backticks removed; redundant "(least-privilege)" removed in the baseline) | `A5-TEST-EVIDENCE.md` (session table database row, §4 U5 re-read line); `baselines/A5-ticket-baseline-pre-session.md` (Reader row) |
| C3 | Appsuat reachability classified Live in the evidence-class table, matching report §1 and the A5-00 screenshot; build identity stays unestablished | `A5-REGRESSION-REPORT.md` §5 |
| C4 | A5-03 name-level picker-extract decision added as §4 item 10 and a mapping to report §8 added | §4 of this file |