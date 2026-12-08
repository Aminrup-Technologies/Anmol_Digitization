# ITSM Phase 1B – Controlled Authenticated UAT Results

**Date observed:** 03-Dec-2026 (session ~22:31–22:43 IST)  
**Environment:** `https://ailqaqc.aminruptechnologies.co.in` (hostname verified; not production)  
**Expected candidate SHA:** `783846816e7c4b8617c743f97be82e576ab73843`  
**Build SHA in UI:** **Not available** (no SHA marker in page HTML/footer)  
**Operator / Administrator:** AHO445 — Kaushik Kumar Majhi  
**Method:** Controlled Switch User only; no SQL; no source/config/deploy changes; no credentials captured  

## Approved identities used

| Code | Owner-stated role | Observed display name |
|---|---|---|
| AHO445 | Operator / admin session | Kaushik Kumar Majhi |
| AHS1312 | Requestor | Pralay Kumar Bhowmick |
| AHO523 | Mapped Approver | Dinabandhu Adhikary |
| AHO085 | Agent | Swarup Ghosh |
| AHO540 | ADMIN / IT Mapped Approver (SR & CR) | Subrat Kumar Patra |

## Synthetic UAT tickets created

| Ticket | Id | Type | Requester | Status at end | Purpose |
|---|---|---|---|---|---|
| IR26120004 | 83 | IR Network/VPN | AHS1312 | New / Unassigned | R2/R3; R7 display sample |
| IR26120005 | 84 | IR Software/Password Reset | AHS1312 | New / Unassigned | R4/R5 agent-claim attempt |
| SR26120006 | 85 | SR Software/Password Reset | AHS1312 | Pending Approval | R10/AUTH-1 |

**Not acted on:** business tickets visible in agent/approver queues (e.g. CR26110010, SR26110019). No approve/reject executed on any ticket.

---

## Phase 1 – Administrator authentication

| Check | Result |
|---|---|
| Hostname exact UAT | **PASS** |
| Login handoff / no password capture | **PASS** |
| Landing `home.aspx` as AHO445 | **PASS** |

## Phase 2 – Test controls

| Check | Result |
|---|---|
| Admin code recorded | AHO445 |
| Switch User available | **PASS** |
| Approved identity list from owner | **PASS** (codes above) |
| Dedicated tickets | Synthetic tickets created (above) |
| Deployed build SHA | **NOT VERIFIED** in-app |
| Production isolation | **PASS** (host remained UAT) |

## Phase 3 – Switch User identity checks

| Effective user | Banner / identity | Exit via Return to My Account | Notes |
|---|---|---|---|
| AHS1312 | Impersonating Pralay… / Original AHO445 | **PASS** | Requester menu: Ticket Queue, Create Ticket |
| AHO085 | Impersonating Swarup… / Original AHO445 | **PASS** | Agent queue tabs present |
| AHO523 | Impersonating Dinabandhu… / Original AHO445 | **PASS** | Agent-style queue; no Pending Approvals tab |
| AHO540 | Impersonating Subrat… / Original AHO445 | **PASS** | Pending Approvals + config menus visible |

Audit on ticket create recorded **effective** actor only (e.g. Created → Pralay Kumar Bhowmick). Dual actor (admin + effective) **not observed** on Created audit rows.

## Phase 4 – Matrix

### Summary

| Test ID | Status | Defect / blocker notes |
|---|---|---|
| R1 | **BLOCKED** | All ITSM `*Config.aspx` return **IIS 403 Forbidden** |
| R2 | **PASS** | Title auto-build + edit; IR/SR create persisted |
| R3 | **PASS** | Upload + download `phase1b-uat-r3.txt` (attachment id 32, HTTP 200, 48 bytes) |
| R4 | **PARTIAL / BLOCKED** | Queue columns/filters/tabs OK for AHO085; **concerned-agent mapping miss** for Sales East synthetics |
| R5 | **BLOCKED** | No Take Ownership / status actions for AHO085 on synthetic unassigned tickets |
| R6 | **BLOCKED** | SupportGroupConfig IIS 403; no claim/group-assign path exercised on synthetic tickets |
| R7 | **PARTIAL** | Response/Resolution/Closure panels visible on New/Pending Approval tickets; pause/approve/reject/reopen clock proofs **NOT TESTED** (no safe status transitions completed) |
| R8 | **NOT TESTED** | No resolution workflow executed |
| R9 | **NOT TESTED** | No reopen executed |
| R10 | **PARTIAL** | Routing + negative checks observed; Manager approve not runnable with approved identities |
| AUTH-1 | **PARTIAL** | AHO540 Pending Approvals includes SR26120006; AHO523 has no Pending Approvals tab / cannot approve SR26120006 |
| MOBILE | **PASS** (usability) | TicketList / TicketDetail / CreateTicket usable at 360px; desktop restored |

### Detailed records

| Test ID | Administrator | Effective user | Ticket | Expected | Actual | Evidence | Status |
|---|---|---|---|---|---|---|---|
| R1 | AHO445 | AHO445 | — | Category create/order/inactive rules | `CategoryConfig.aspx` → IIS **403 Forbidden** (also Approval/Sla/SupportGroup Config) | Direct URL + menu href fetch status 403 | **BLOCKED** |
| R1 (create visibility) | AHO445 | AHS1312 | create form | Inactive categories hidden per business rule | Parents offered: Non-SAP Apps, Network, Software, Server, Punch, Storage (no inactive SAP parent observed) | CreateTicket parent tiles | **PARTIAL** (create-side only) |
| R2 | AHO445 | AHS1312 | IR26120004 | Title auto-pop + editable; required fields; create | Title `IR - Incident Request / Network / VPN` then edited; ticket New P4 Low; branch Sales East; audit Created | TicketDetail id=83 | **PASS** |
| R2 (SR routing) | AHO445 | AHS1312 | SR26120006 | SR enters approval routing | Status **Pending Approval**; Manager Ram Kumar Sinha Pending; ItHead Subrat Kumar Patra Pending | TicketDetail id=85 Approval History | **PASS** (routing) |
| R3 | AHO445 | AHS1312 | IR26120004 | Upload at create; retrieve on detail | Download link `/DownloadAttachment.ashx?id=32`; HTTP 200; filename `phase1b-uat-r3.txt` | Detail + fetch status | **PASS** |
| R4 | AHO445 | AHO085 | IR26120004 / IR26120005 | Concerned agent sees/claims mapped unassigned | Direct detail view OK; Unassigned queue for AHO085 showed Corporate East tickets only; Sales East synthetics **absent**; no Take Ownership | Unassigned tab; TicketDetail | **BLOCKED** (mapping/branch) |
| R5 | AHO445 | AHO085 | IR26120005 | Authorised action + audit | No Actions / Take Ownership panel for unassigned non-mapped agent | TicketDetail id=84 | **BLOCKED** |
| R6 | AHO445 | — | — | Group queue / claim / assign / cross-group deny | SupportGroupConfig 403; claim path unavailable on synthetics | Config fetch 403 | **BLOCKED** |
| R7 | AHO445 | AHS1312 / AHO540 | IR26120004, SR26120006 | TAT panels; pause on Pending Approval | Closure + Resolution TAT shown On track with due/warning; Pending Approval ticket still shows TAT panels; pause/resume/reject/reopen **not executed** | Detail screenshots | **PARTIAL** |
| R8 | — | — | — | Resolution summary + closure | Not executed | — | **NOT TESTED** |
| R9 | — | — | — | Reopen within/after 72h | Not executed | — | **NOT TESTED** |
| R10 requester self | AHO445 | AHS1312 | SR26120006 | Requester cannot approve/reject own | No Approve/Reject; only Cancelled action | Detail Actions | **PASS** |
| R10 wrong mapped | AHO445 | AHO523 | SR26120006 | Only mapped approver can act | AHO523 sees ticket but **no** Approve/Reject; history names Ram Kumar Sinha (Manager), not AHO523 | Detail | **PASS** (negative) / **BLOCKED** (positive Manager path — identity not on approved list) |
| R10 IT Head before Manager | AHO445 | AHO540 | SR26120006 | IT Head cannot approve while Manager pending | **Reject** control present; **Approve** absent | Detail Actions | **PASS** (UI gate) |
| AUTH-1 AHO540 | AHO445 | AHO540 | SR26120006 | Mapped IT approver sees Pending Approvals | Pending Approvals tab present; SR26120006 listed among pending | TicketList | **PASS** (visibility) |
| AUTH-1 AHO523 | AHO445 | AHO523 | SR26120006 | Unrelated/non-mapped cannot see as own pending | No Pending Approvals tab; no approve controls | TicketList / Detail | **PASS** (negative for this SR) |
| AUTH-1 pure non-agent approver | — | — | — | Approver without ITSM Agent access | AHO523 presents as agent (My Queue assignments); pure AUTH-1 persona **not available** in approved list | Observation | **BLOCKED** |
| MOBILE | AHO445 | AHO445 | IR26120004 | 360px TicketList/Detail/Create usable; desktop OK | Hamburger nav; stacked filters; Create type/category tiles; Back/Download/Conversation present; desktop home restored | Emulation 360 then clear | **PASS** |

---

## Defects / blockers

1. **DEF-P1B-001 — IIS 403 on ITSM config pages**  
   `CategoryConfig`, `ApprovalConfig`, `SlaConfig`, `SupportGroupConfig` all return HTTP 403. Blocks R1 admin category management and R6/R7/R10 config surfaces.

2. **DEF-P1B-002 — Agent mapping / branch mismatch for AHO085 vs AHS1312**  
   AHS1312 tickets land on **Sales East**. AHO085 Unassigned visibility observed for **Corporate East** tickets. Synthetic IRs not claimable; Take Ownership hidden. Blocks R4 concerned-agent and R5 authorised actions.

3. **DEF-P1B-003 — Approved “Mapped Approver” AHO523 is not Manager on SR26120006**  
   Approval History Manager = **Ram Kumar Sinha**; AHO523 cannot approve. Positive Manager-approve path needs owner-approved Manager identity (or remapped test requester).

4. **Build SHA unverified**  
   Cannot confirm deployed candidate `7838468…` from application UI.

5. **DEF-P1B-004 — ItsmDbContext model mismatch (observed late session ~23:13 IST)**  
   TicketList / TicketDetail / CreateTicket throw `InvalidOperationException` via `CreateDatabaseIfNotExists` (“model backing ItsmDbContext has changed”). Stops all further ticket UAT. Full session record: `docs/06-implementation/itsm-phase1b-controlled-uat-session-2026-12-03-late.md`.  
   **Conflict notice (additive):** Same-day earlier session (~22:31–22:47 IST) recorded PASS/PARTIAL on those pages; late session recorded hard failure. Both observations stand; decision on deploy/DB alignment is **pending owner**.  
   **Re-test (~23:15 IST):** TicketList / TicketDetail / CreateTicket **PASS** again — DEF-P1B-004 **cleared on re-test** (transient). Evidence: `itsm-phase1b-controlled-uat-session-2026-12-03-retest.md`. SC-D/E completed on Corporate East IR26120006.

---

## Outstanding business / owner decisions

1. Confirm UAT deploy SHA independently against `783846816e7c4b8617c743f97be82e576ab73843`.
2. Fix or explain IIS 403 on ITSM `*Config.aspx` in UAT.
3. Provide agent identity mapped to **Sales East** + Software/Network (or Corporate East requester) to finish R4–R6.
4. Provide employee code for Manager **Ram Kumar Sinha** (or remapped requestor) to finish R10 positive approve and R7 pause/resume proofs — **only if owner authorises Switch User to that identity**.
5. Confirm whether Switch User audit must show both admin and effective actor (currently Created shows effective only).
6. Resolve DEF-P1B-004 (EF model vs `itsm.__MigrationHistory` / schema) before resuming controlled ticket UAT.

---

## Phase 7 – Restoration

| Step | Result |
|---|---|
| Exit Switch User | **PASS** — final identity AHO445 on `home.aspx` |
| Effective identity admin | **PASS** — Employee Code AHO445, Kaushik Kumar Majhi |
| Logout | **Not executed** — left authenticated for owner; no credentials handled |
| Source/config/SQL/deploy | **Unchanged** by this UAT |

---

## Counts

| Status | Count (matrix rows) |
|---|---|
| PASS | 8 |
| PARTIAL | 4 |
| BLOCKED | 7 |
| NOT TESTED | 2 |

*Counts include sub-rows in the detailed table.*
