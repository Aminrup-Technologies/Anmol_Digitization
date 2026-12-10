# A5 — Test evidence (live Appsuat, read-then-act)

| Field | Value |
|---|---|
| Session | 2026-12-06. Times below are `itsm.TicketAuditLog.ActionedOn` values as recorded: application-host local clock time, **IST (+05:30), corroborated rather than directly measured**. They are not UTC and no conversion was applied. Basis: "Timestamp basis" note below. |
| Environment | `https://appsuat.anmolindustries.com` (Appsuat only; no UAT/Prod writes outside this site) |
| Database (read-only reader) | `AnmolDristiDev` on `MUMANMOAPP01\SQLEXPRESS` via the least-privilege UAT read-only reader |
| Base identity | `AHO445` (Kaushik Kumar Majhi), CompanyId 1094. Operator signed in personally. |
| Impersonation | Used once, under owner authorization `authorize_switch`: Switch User to `AHO523` (Dinabandhu Adhikary) for one resolve step, then "Return to My Account" to `AHO445`. Banners were checked before and after (see §1 S6–S8). |
| Credential handling | No password was read, typed, stored, or recorded by the agent. |
| Certified commit | `1b577ef358626d77d7779505ed24cb8ad627433a` (HEAD verified before and after) |
| Audit source | `itsm.TicketAuditLog` read via the least-privilege reader only |

**Timestamp basis (final baseline correction C1, 2026-12-07).** Built only from existing evidence and committed source; no database or Appsuat access was made for this correction. The earlier "UTC" labels in this file are superseded; the original wording is kept here as a quoted record: session row "times below are DB `ActionedOn` values, UTC"; §1 header "Time (UTC)"; §4 header "ActionedOn (UTC)"; and a `Z` suffix on the two re-read values.

| Question | Finding | Basis |
|---|---|---|
| What the stored value is | A zone-less `datetime` holding the application host's local clock time. It is not SQL-stored UTC. | `ActionedOn` is `c.DateTime(nullable: false)` with no offset (`AnmolDristi/ITSM/DAL/Migrations/202608201200000_AddTicketAuditLog.cs`). At `1b577ef` the audit timestamp is `DateTime.Now`: `TicketService.cs` line 157 (`createdOn`), and `TicketUpdateService.cs` line 527 (`now`) passed through `AddAudit` to `TicketAuditWriter` (`ActionedOn = actionedOn`). Source evidence, not runtime proof. |
| Whether the page converts it for display | No offset is visible between the stored values and what the application shows. | `screenshots/A5-01-IR26120020-post-reassign.png`: page footer "Time 9:21:09 AM" and "Assigned 06-Dec-2026 09:21", against S1 `ActionedOn` 09:21:03. `screenshots/A5-02-IR26120016-post-claim.png`: footer "9:22:04 AM" and "Assigned 06-Dec-2026 09:21", against S2 09:21:23. The digits agree with no 5 h 30 min shift. Not established: whether the footer clock is browser-side or server-side. |
| Which zone the local clock is in | **IST (+05:30), corroborated; the host time-zone setting itself was not read.** | `baselines/A5-ticket-baseline-pre-session.md` records the same-day pre-session capture as "~06:06 IST", earlier than the first session action at 09:21. For the same database environment, `phase-e-company-wide-routing-uat/11-approval-audit-baseline-comparison.md` lines 63–64 give "server local" times and equate `_migmeta_run` `2026-12-04T07:22:40.921Z` with "≈ 12:52 IST"; `09-phase-f1-3-independent-post-migration-verification.md` line 56 labels `MODIFIED_DATE` ≈ 12:52:41 as "local apply window". These are quoted records from earlier packs. They support IST for the server clock but are not a direct reading of the application host's zone. |
| The `Z` suffix | Not a UTC designation. It was present on the two re-read values (rows 334 and 336) in §4. The raw reader output was not retained, so whether the reader's serialization emitted it or it was added during transcription cannot be determined from this pack. | The column carries no offset (above). `09-phase-f1-3-independent-post-migration-verification.md` line 56 shows the same pattern, a `Z` beside a value its own text calls "local". The `Z` has been removed from §4 and the original is quoted there. |
| Conversion used | None. No value was converted, rounded or re-ordered. | Session actions in §1 keep the order S1 09:21:03, S2 09:21:23, S3 09:29:11, S4 09:29:41, S5 09:30:05, S6 09:30:45, S7 09:31:01, S8 09:31:12. Rows 334 and 336 keep their millisecond values (09:29:11.717, 09:30:05.447), which agree with the S3 and S5 times to the second. |

Residual limit: the IST attribution rests on corroborating records, not on a direct read of the host's time-zone setting. Treat the zone as **IST, corroborated**. The meaning (application-host local, not UTC) rests on source plus the screenshot agreement above.

## 0. Owner authorizations applied in this session

| Authorization | Used for |
|---|---|
| `authorize_replay` — controlled request-replay negative test on named UAT tickets | A5-01b attempt on IR26120020 (N1). Blocked by ASP.NET event validation; see §2 A5-01 (A5-01b) in this file. Remediation is tracked as the joint G-01/G-02 workstream: `A5-REGRESSION-REPORT.md` §6 (row A5-01b), §7 (row "G-01 + G-02") and §8 item 1; full text in `A5-DEFECTS-AND-GAPS.md`, "G-01 + G-02 — joint remediation workstream". |
| `authorize_create` — create clearly named A5 test tickets | SR26120023 (`TicketId` 125) and IR26120027 (`TicketId` 126). |
| `authorize_switch` — Switch User to named test identities only | AHO523 for the resolve step on IR26120027 (S6–S7). |

## 1. Session actions (state-changing and attempted) — complete list

| # | Time (IST, app-local) | Ticket | Action | Actor | Result | Audit row |
|---|---|---|---|---|---|---|
| S1 | 09:21:03 | IR26120020 (`TicketId` 110) | Reassign Unassigned → `AHO523`, reason recorded | AHO445 | Success | 332 |
| S2 | 09:21:23 | IR26120016 (`TicketId` 105) | Take ownership Unassigned → `AHO445` | AHO445 | Success | 333 |
| N1 | during replay phase | IR26120020 (`TicketId` 110) | Replay of reassign with injected option `S522` (not rendered by the server) | AHO445 | ASP.NET "Invalid postback or callback argument" (event validation). Service not reached. | none |
| S3 | 09:29:11 | SR26120023 (`TicketId` 125) | Create SR, Storage > NAS > Firmware Upgrade, title "A5 UAT SR26 Group3 PA test…" | AHO445 | Created; status Pending Approval; SupportGroupId 3; unassigned | 334 (Created) |
| D1 | between 09:29:11 and 09:29:41 (no audit row; exact time not recorded) | SR26120023 (`TicketId` 125) | **A5-06:** reassign to self `AHO445` with reason | AHO445 | Denied: "Cannot self-assign a ticket while it is Pending Approval." No change. | none |
| S4 | 09:29:41 | SR26120023 (`TicketId` 125) | **A5-07:** reassign peer `AHO523` with reason (Unassigned → AHO523) | AHO445 | Success; status stays Pending Approval | 335 |
| S5 | 09:30:05 | IR26120027 (`TicketId` 126) | Create IR, Network > Wi-Fi > Unable to Connect, title "A5 UAT IR - AHO445 requester reopen test (A5-04)…" | AHO445 | Created; New; auto-dispatched assignee `AHO523`; SupportGroupId NULL | 336 (Created) |
| — | — | — | Switch User: AHO445 → AHO523 via `/SwitchUser.aspx` (search by code; single result "AHO523 Dinabandhu Adhikary, Active") | AHO445 | Banner: "Impersonating: Dinabandhu Adhikary (AHO523) \| Original User: Kaushik Kumar Majhi (AHO445)" | none |
| S6 | 09:30:45 | IR26120027 (`TicketId` 126) | Status New → In Progress | AHO523 (impersonated) | Success | 337 |
| S7 | 09:31:01 | IR26120027 (`TicketId` 126) | Status In Progress → Resolved, resolution summary "A5-04 UAT controlled resolution (AHO523 assignee)…" | AHO523 (impersonated) | Success | 338 |
| — | — | — | "Return to My Account" → AHO445 | — | Banner back to Kaushik Kumar Majhi (AHO445) | none |
| S8 | 09:31:12 | IR26120027 (`TicketId` 126) | **A5-04:** requester reopen Resolved → In Progress, reason "A5-04 UAT requester reopen (AHO445)…" | AHO445 | Success; assignee `AHO523` retained | 339 |

Method note for S7 and S8: the status handler on the detail page asks for the resolution or reopen reason through `window.prompt` and asks for confirmation through `window.confirm`. Both were answered inside the page (the reason text was supplied and confirmation accepted). The page's own change handler then ran and the normal form path performed the write. No HTTP request was forged. Audit row 338 and 339 `Detail` columns contain the exact reason text, which confirms the reason path ran.

Failed or denied attempts that **did not** change data: N1 (event validation) and D1 (PA self-assign denial). Verified by DB after each: no new audit row and the ticket fields unchanged (see §4).

Tooling incident (not an application defect): the first Reassign click on IR26120020 returned a stale-reference error. The DB was read before any retry, showed no change, and one submission was made. Audit shows exactly one Reassignment row (332). Browser refs were also stale once on Take ownership and were handled the same way.

## 2. Test-by-test evidence

### A5-01 — Group-owned ticket assignment (P-1) → family **PARTIAL** (A5-01a PASS · A5-01b NOT TESTED)

**A5-01a — eligible target assignment — PASS (live).** Precondition (read-only, before S1): IR26120020 (`TicketId` 110): status New, `AssigneeCode` NULL, `SupportGroupId` 3, CompanyId 1094, 1 audit row (max Id 274). Group 3 active members: `AHO004`, `AHO445`, `AHO523`, `AHO540`, `B0704`.

| Step | Expected | Actual | Evidence |
|---|---|---|---|
| Eligible member `AHO523` selected in picker | Offered | Picker lists exactly the 5 active Group 3 members (matches DB) | Detail page snapshot; DB group query |
| Reassign with reason | Success, owner = AHO523 | UI banner "reassigned successfully."; ASSIGNEE shows Dinabandhu Adhikary | `screenshots/A5-01-IR26120020-post-reassign.png` |
| DB after | `AssigneeCode` AHO523, status New, +1 audit row | `AssigneeCode` AHO523; status New; AuditCount 2 | DB query (§4) |
| Audit row | Reassignment, Unassigned → AHO523, actor AHO445, reason | ActionType Reassignment; OldValue Unassigned; NewValue AHO523; ActorCode AHO445; Detail = reason text | DB query (§4) |

**A5-01b — ineligible target denial — NOT TESTED (service path not reached).**
- N1 (authorized replay): the value `S522` (an active same-company employee who is not a Group 3 member) was injected into `ContentPlaceHolder1_ddlReassignTo`, the reason was set, and the Reassign postback was submitted on IR26120020.
- Result: ASP.NET rejected the postback with "Invalid postback or callback argument" and displayed the full exception detail page (see defect G-18). The `ddlReassignTo` option was not rendered by the server, so event validation stopped the request before `TicketUpdateService` ran.
- DB after N1: `AssigneeCode` AHO523, status New, AuditCount 2, max audit 332 (unchanged).
- The event-validation control was **not** bypassed (no `__EVENTVALIDATION` manipulation, no `sa`/`dbo` access). Service-level rejection of `S522` therefore remains untested; see G-01.

**Case statuses:** A5-01a **PASS** · A5-01b **NOT TESTED**. The A5-01a PASS does not extend to the A5-01 family.

### A5-02 — Group-owned ticket claim (P-1) → family **PARTIAL** (A5-02a PASS · A5-02b PARTIAL · A5-02c BLOCKED)

**A5-02a — eligible claim — PASS (live).** IR26120016 (`TicketId` 105), New, unassigned, Group 3; AHO445 is a Group 3 member. "Take ownership" offered; S2 claim succeeded; assignee AHO445; status New; audit 333 (Unassigned → AHO445, Detail "Accepted").

**A5-02b — non-member claim denial — PARTIAL (IR26120009, `TicketId` 92, Group 1): UI denial observed, no mutation.** No "Take ownership" button or reassign panel shown to AHO445; DB unchanged (assignee NULL, status New, audit count 1, max 225).

Service-level denial of a crafted claim for a non-member was **NOT TESTED** (same event-validation constraint as A5-01 N1; the claim path has no rendered alternative for a non-member).

**A5-02c — mapped-only bypass — BLOCKED.** No identity is mapped to the category but not a member of the owning group, so a mapped-only claim on a group-owned ticket could not be attempted.

**Case statuses:** A5-02a **PASS** · A5-02b **PARTIAL** (UI denial live; service denial NOT TESTED) · A5-02c **BLOCKED**. The A5-02a PASS does not extend to the A5-02 family.

### A5-03 — Agent picker tenant isolation (P-2) → **PARTIAL (count-level)**

| Observation | Detail |
|---|---|
| Picker on a group-less ticket, as impersonated `AHO523` on IR26120027 (`TicketId` 126) | Agent dropdown lists **2602** entries including the placeholder, i.e. 2601 agents. (Read-only snapshot, no submission.) |
| Tenant population (DB, read-only) | `dbo.MST_UserMaster` CompanyId 1094: 4359 total, **2601 active**. NULL CompanyId: 227 total, **196 active**. No other non-NULL CompanyId. |
| Comparison | 2601 agents in the picker equals the 2601 active CompanyId 1094 employees. The 196 active NULL-company employees are not in the list. |
| AHO445 on group-less tickets | AHO445 has no reassign picker on IR26120011 (`TicketId` 94, group-less, unassigned); no picker is shown to a non-processing actor. |

**Limitation:** the match is count-level. Names were not compared one by one, because the picker list was read from the snapshot rather than extracted in full. Cross-company exclusion is therefore not independently proven (A5-08b cross-company denial is BLOCKED because no active other-company employee exists). Source of the filter: `ActiveAgentLookupRules.IncludeEmployee` in `TicketListService.GetActiveAgents` (see `A5-SOURCE-WIRING-REVIEW.md`); this is source, not runtime, evidence.

**Status: PARTIAL** — count-level live match; name-level and cross-company checks not completed.

### A5-04 — Reopen ownership (P-3, requester reopen) → **PARTIAL** (reclassified 2026-12-06 after FreeBuff review; quoted original heading: "PASS (group-less variant)")

| Step | Expected | Actual | Evidence |
|---|---|---|---|
| Fixture | Resolved ticket with requester AHO445, same-company active assignee | IR26120027 (`TicketId` 126) created by AHO445 (S5); resolved by AHO523 (S6–S7) | DB rows 336–338 |
| Requester reopen | Status Resolved → In Progress by requester; assignee retained | S8: Resolved → In Progress by AHO445; assignee `AHO523` retained | Audit 339; DB after: In Progress, AHO523 |
| Reason captured | Reason stored | Audit 339 `Detail` = "A5-04 UAT requester reopen (AHO445) - reopen reason test" | DB query |
| Banners | Impersonation banner correct for each identity | Recorded at AHO523 (impersonating) and AHO445 (returned) | Page banner read-back |

Scope note: this is the **group-less** variant (IR26120027 has no `SupportGroupId`). The group-owned Resolved variant (assignee in group, requester AHO445) was not run; it is not claimed.

Branch coverage against `ReopenOwnershipRules.Resolve` (source at `1b577ef`, four outcomes):

| Outcome | Live in A5? |
|---|---|
| `RetainAssignee`, group-less, eligible assignee | **Yes** — IR26120027, audit 339, assignee AHO523 kept |
| `RetainAssignee`, group-owned, eligible assignee | No |
| `ClearToExistingSupportGroup` (group-owned, ineligible assignee cleared) | **No** |
| `MoveToCompanyDefaultGroup` (group-less, ineligible assignee, company default exists) | **No** |
| `FailClosedNoCompanyDefault` (group-less, ineligible assignee, no company default) | **No** |

Source review and pure-rule unit tests for the unexercised outcomes are not converted into live results.

**Status: PARTIAL** — the live run proves only the group-less eligible-assignee `RetainAssignee` branch. Not verified live: group-owned ineligible-assignee clearing; group-less company-default fallback; fail-closed behaviour when no company-default group exists. (Quoted original status line: "PASS (group-less variant, live)".)

### A5-05 — Reopen with ineligible assignee (P-3) → **BLOCKED**

No natural controlled case exists. In the Company 1094 Resolved set (checked read-only earlier), each group-owned Resolved ticket's assignee is still an active member of that group (`SR26120011`, `IR26120024`), and each group-less Resolved ticket has an active same-company assignee. No Resolved ticket has an inactive, out-of-company, or out-of-group assignee. Creating one requires changing employee or group membership, which the task forbids. Source-level verification is in `A5-SOURCE-WIRING-REVIEW.md`.

### A5-06 — Pending Approval self-assignment (PA) → **PASS**

| Step | Expected | Actual | Evidence |
|---|---|---|---|
| Fixture | SR26120023 (`TicketId` 125), Pending Approval, unassigned, Group 3, AHO445 is a Group 3 member | Created by AHO445 (S3); DB: Pending Approval, `AssigneeCode` NULL, `SupportGroupId` 3 | DB query |
| UI | Reassign panel offers the self option | Panel offers AHO445 (`AHO445=Kaushik Kumar Majhi`) among the 5 group members | Page option read |
| Attempt D1 | Denied; no change; no audit | Alert: "Cannot self-assign a ticket while it is Pending Approval." | Page alert |
| DB after D1 | Unchanged | Pending Approval; assignee NULL; AuditCount 1; max 334 | DB query |

**Status: PASS** — live denial by the service with the PA message, no mutation, no audit row. The UI offering the self option during PA is recorded as G-03 (Low, now reproduced live).

### A5-07 — Pending Approval peer assignment (PA) → **PASS**

| Step | Expected | Actual | Evidence |
|---|---|---|---|
| Fixture | Same PA ticket; actor a Group 3 member; target a different Group 3 member | SR26120023; actor AHO445; target AHO523 (Group 3 member) | DB rows |
| Peer reassign S4 | Allowed; audit row | Success; `AssigneeCode` AHO523; status Pending Approval (unchanged); AuditCount 2 | DB query |
| Audit row 335 | Reassignment, Unassigned → AHO523, actor AHO445, reason | ActionType Reassignment; OldValue Unassigned; NewValue AHO523; ActorCode AHO445; Detail = reason text | DB query |

**Status: PASS** (live) — **scope: peer assignment of an unassigned Pending Approval ticket only.** Source at `1b577ef` (`TicketUpdateService.ReassignTicket`, the `!isGroupMemberAssign && currentStatus.Name == "Pending Approval"` check) refuses reassignment of an already-assigned Pending Approval ticket. That path was not exercised and is not covered by this PASS. The audit row for S4 does not record that the ticket was Pending Approval at the time (N-3).

### A5-08 — Tenant isolation → family **PARTIAL** (A5-08a PASS · A5-08b BLOCKED)

| Part | Result |
|---|---|
| A5-08a — same-company assignment | **PASS (live)** — S1 (AHO445 → AHO523), S2 (AHO445 claim), S4 (AHO445 → AHO523 on PA), S8 (reopen with same-company assignee) |
| A5-08b — cross-company denial | **BLOCKED** — DB shows no active employee in any company other than 1094 (0 rows); no valid cross-company target exists |
| Denied operation leaves ticket unchanged | Live denials observed: N1 (event validation, no change), D1 (PA self-assign, no change), A5-02 UI denial (no change) |
| No cross-company data via agent lookup | Not independently proven (see A5-03 limitation) |

The prior Phase E cross-company live test remains waived and is not represented as completed.

### A5-09 — Audit and transaction consistency → **PARTIAL**

| Transition | Ticket state after | Audit row | Actor / old / new / detail | Result |
|---|---|---|---|---|
| S1 reassign | Assignee AHO523; New | 332 | AHO445 / Unassigned / AHO523 / reason | PASS |
| S2 claim | Assignee AHO445; New | 333 | AHO445 / Unassigned / AHO445 / "Accepted" | PASS |
| S3 create SR (PA) | PA; unassigned; Group 3 | 334 | AHO445 / Created / Pending Approval | PASS |
| D1 PA self-assign denied | Unchanged | none | — | PASS (no partial mutation) |
| S4 PA peer assign | PA; AHO523; Group 3 | 335 | AHO445 / Unassigned / AHO523 / reason | PASS |
| S5 create IR | New; AHO523 (auto-dispatch); no group | 336 | AHO445 / Created / New | PASS for the creation row; see G-19 for the dispatch assignment |
| S6 status In Progress | In Progress; AHO523 | 337 | AHO523 / New / In Progress | PASS |
| S7 resolve | Resolved; AHO523 | 338 | AHO523 / In Progress / Resolved / resolution text | PASS |
| S8 requester reopen | In Progress; AHO523 retained | 339 | AHO445 / Resolved / In Progress / reopen reason | PASS |
| N1 event-validation rejected | Unchanged | none | — | PASS (no partial mutation) |

Not verified: rollback behaviour on a **failed** EF6 transaction in the service (no failed write reached the service; N1 stopped at event validation). EF6 unified-transaction behaviour is source-level only (see wiring review).

**Status: PARTIAL** — audit correctness verified for every executed transition; failure rollback at service level not exercised.

### A5-10 — Core IR/SR smoke regression → **PASS — deliberate exception page observed; see G-18** (smoke scope)

| Check | Result |
|---|---|
| Ticket Queue (`TicketList.aspx`) loads | PASS — no error text |
| Ticket Detail loads for IR and SR (IR26120020, IR26120016, IR26120009, IR26120011, SR26120014, SR26120023, IR26120027, IR26120024) | PASS — no error text other than the expected PA denial message on D1 |
| Create Ticket (IR and SR) | PASS — both created with correct category/sub-category/item hidden values |
| Assignment, reassignment, claim | PASS (S1, S2, S4) |
| Status change and requester reopen | PASS (S6, S7, S8) |
| Switch User and return | PASS — banners correct |
| Unexpected application errors | **One**: N1 showed the ASP.NET exception page with full details (G-18). Not a workflow failure. |

Scope note: Hold, Cancel, Close (requester), Approve and Reject flows were **not** executed. CR testing excluded as required.

Observation (not a failure): claim (S2) and peer assignment (S4) leave status unchanged. Recorded as G-06.

## 3. Not submitted (deliberate)

| Item | Why not submitted |
|---|---|
| Crafted request for ineligible target (`S522`) beyond the single N1 replay | Event validation blocks any value the server did not render. Bypassing it would circumvent a security control. Not attempted further. |
| Crafted claim for a non-member (A5-02 service denial) | Same constraint. |
| Switch User to any identity other than AHO523 | Not needed; not authorized beyond the named identity. |
| Group-less ticket picker read as AHO445 | Not available to AHO445 (no picker shown). |
| Creating further tickets | Not needed for the remaining tests. |

## 4. Audit and state queries (read-only)

**Post-session ticket state (all candidate and A5-created tickets):**

| Ticket | Id | Status | Assignee | SupportGroupId | Audit rows | Max audit Id | Changed this session? |
|---|---|---|---|---|---|---|---|
| IR26120009 | 92 | New | NULL | 1 | 1 | 225 | No (UI denial only) |
| IR26120011 | 94 | New | NULL | NULL | 1 | 228 | No (viewed only) |
| SR26120008 | 96 | Pending Approval | NULL | 1 | 1 | 230 | No |
| IR26120016 | 105 | New | AHO445 | 3 | 2 | 333 | **Yes — S2** |
| SR26120014 | 109 | Pending Approval | NULL | 1 | 1 | 273 | No |
| IR26120020 | 110 | New | AHO523 | 3 | 2 | 332 | **Yes — S1** (N1 no change) |
| IR26120024 | 122 | Resolved | AHO523 | 3 | 4 | 329 | No |
| SR26120023 (new) | 125 | Pending Approval | AHO523 | 3 | 2 | 335 | **Yes — created S3, peer assign S4** (D1 no change) |
| IR26120027 (new) | 126 | In Progress | AHO523 | NULL | 4 | 339 | **Yes — created S5, S6, S7, S8** |

**Audit rows written this session (transcribed from `itsm.TicketAuditLog`; the Detail values for 334 and 336 were corrected under U5 below):**

| Audit Id | TicketId | ActionType | Old | New | ActorCode | Detail |
|---|---|---|---|---|---|---|
| 332 | 110 | Reassignment | Unassigned | AHO523 | AHO445 | A5-01 reason text |
| 333 | 105 | Reassignment | Unassigned | AHO445 | AHO445 | Accepted |
| 334 | 125 | Created | NULL | Pending Approval | AHO445 | `SR26120023; IT Head row skipped because that employee is already the Manager approver.` (corrected, U5) |
| 335 | 125 | Reassignment | Unassigned | AHO523 | AHO445 | A5-07 UAT peer assignment test on PA ticket (AHO445 to AHO523) |
| 336 | 126 | Created | NULL | New | AHO445 | `IR26120027` (corrected, U5) |
| 337 | 126 | StatusChange | New | In Progress | AHO523 | NULL (observed in the session query for Id ≥ 337) |
| 338 | 126 | StatusChange | In Progress | Resolved | AHO523 | A5-04 UAT controlled resolution (AHO523 assignee) for requester reopen test |
| 339 | 126 | StatusChange | Resolved | In Progress | AHO445 | A5-04 UAT requester reopen (AHO445) - reopen reason test |

Note: the A5-06 denial (D1) and the N1 event-validation failure produced **no** audit rows (counts unchanged).

**Correction U5 (2026-12-06, after FreeBuff review).**
- Quoted original record (superseded): row 334 Detail "(none)"; row 336 Detail "(none)"; table described as "verbatim from `itsm.TicketAuditLog`".
- Cause: transcription error. The queries run during the session did not select the `Detail` column for rows 334 and 336 (the per-ticket query for 126 selected `Detail` only for Id ≥ 337). "(none)" was written without an observed value.
- Read-only re-read (reader: the least-privilege UAT read-only reader; `SELECT Id, TicketId, ActionType, Detail, ActionedOn … WHERE Id IN (334, 336)`):

| Id | TicketId | ActionType | Detail | ActionedOn (IST, app-local) |
|---|---|---|---|---|
| 334 | 125 | Created | SR26120023; IT Head row skipped because that employee is already the Manager approver. | 2026-12-06 09:29:11.717 |
| 336 | 126 | Created | IR26120027 | 2026-12-06 09:30:05.447 |

Timestamp labelling (C1): the values are unchanged. Quoted original record (superseded labelling): column "ActionedOn (UTC)" with values `2026-12-06T09:29:11.717Z` and `2026-12-06T09:30:05.447Z`. The `Z` is not a UTC designation; see "Timestamp basis" at the top of this file.

- Source at `1b577ef`, `AnmolDristi/ITSM/BLL/TicketService.cs` lines 270–285: `createDetail = ticket.TicketNumber`, with the suffix "; IT Head row skipped because that employee is already the Manager approver." when `skipDuplicateItHead` is true; then `Detail = createDetail`. Both rows match this code.
- This agreement shows the running build writes Created details in the form `1b577ef` defines. It does **not** establish A3 build identity: the same code may exist in other builds. Loaded-module identity remains open (G-15).

## 5. Screenshots

| File | Shows |
|---|---|
| `screenshots/A5-00-appsuat-login-reachable.png` | Appsuat login page reachable (pre-authentication) |
| `screenshots/A5-01-IR26120020-pre-reassign-form.png` | IR26120020 unassigned, Reassign controls, before S1 |
| `screenshots/A5-01-IR26120020-post-reassign.png` | "Ticket reassigned successfully", assignee Dinabandhu Adhikary |
| `screenshots/A5-02-IR26120016-post-claim.png` | IR26120016 assignee Kaushik Kumar Majhi after S2 |

Screenshots contain UAT ticket titles and employee names as displayed in the application. No credentials, cookies or session tokens appear in them. Screenshots for S3–S8 and N1 were not saved to the pack; evidence for them is the page read-back and the DB rows in §4.
