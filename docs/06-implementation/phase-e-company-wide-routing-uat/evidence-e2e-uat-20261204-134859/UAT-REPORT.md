# ITSM Phase E — End-to-End Controlled UAT Report

## A. Executive Summary

| Field | Value |
|---|---|
| Environment tested | https://appsuat.anmolindustries.com (quoted deploy: IIS `qaqcuat`, path `D:\anmolapps\qaqcuat`, host `MUMANMOAPP01`, approved DLL SHA-256 `6D91AA3F55E6E559DB70055FEE5E1B417A66FEEA2E12948931791B385336D51B`) |
| Test period | 2026-12-04 13:48:59 +05:30 → 2026-12-04 13:52:59 +05:30 |
| Overall result | **FAIL** |
| IR status | **FAIL / BLOCKED** — Create Ticket and Ticket Queue throw unhandled server errors; no IR created |
| SR status | **FAIL / BLOCKED** — same Create Ticket failure; no SR created |
| CR exclusion | Confirmed — CR not tested |

Critical blocker: every exercised ITSM page that uses `ItsmDbContext` returns:

`System.InvalidOperationException: The model backing the 'ItsmDbContext' context has changed since the database was created.`

Login, home, and Switch User work. Functional IR/SR/routing/queue/workflow UAT cannot proceed until this exception is resolved by an authorised owner (out of scope for this UAT agent).

---

## B. Account Validation

| User ID | Intended role | Authenticated identity observed | Observed access | Result |
|---|---|---|---|---|
| AHO445 | ITSM Admin / Switch User | AHO445 : Kaushik Kumar Majhi | Home, Switch User, ITSM admin menu items visible | PASS (login/menu); ITSM pages FAIL |
| AHO526 | Requester (via Switch User) | AHO526 : Rituparna Chakraborty; banner Original=AHO445 | ITSM Ticket Queue + Create Ticket only; admin menus hidden | PASS (switch/identity); create/queue FAIL |
| AHO540 | IT HOD / Admin | — | — | NOT PERFORMED |
| AHO523 | CyberSecurity Agent | — | — | NOT PERFORMED |
| B0704 | Infrastructure Lead | — | — | NOT PERFORMED |
| AHO085 | Infra team member | — | — | NOT PERFORMED |
| S522 | Infra team member | — | — | NOT PERFORMED |
| B0718 | Infra team member | — | — | NOT PERFORMED |
| M2119 | Requester | — | — | NOT PERFORMED (create blocked) |
| AHO416 | Requester | — | — | NOT PERFORMED (create blocked) |

---

## C. Test Execution Matrix

| Test ID | Module | Account | Scenario | Expected | Actual | Result | Evidence |
|---|---|---|---|---|---|---|---|
| A-01 | Access | none | Login page loads | Usable UAT login | Title Apps - Anmol Industries; form usable | PASS | A-01 |
| H-01 | Admin | AHO445 | Login + identity | Correct identity + admin ITSM | AHO445 Kaushik; ITSM admin links present | PASS | H-01 |
| H-02 | Switch User | AHO445 | Switch User available | Search UI | Search Employee page | PASS | H-02 |
| H-03 | Switch User | AHO445→AHO526 | Search designated requester | Find Active AHO526 | Rituparna Chakraborty Active | PASS | H-03 |
| H-04 | Switch User | AHO445→AHO526 | Effective identity + menu | Impersonation clear; requester nav | Banner Impersonating AHO526 / Original AHO445; admin menus absent | PASS | H-04 |
| H-05 | Switch User | return | Restore original admin | AHO445 restored | AHO445 + admin menus restored | PASS | H-05 |
| B-01 | IR/SR Create | AHO526 (switched) | Open Create Ticket | Form loads | ItsmDbContext model exception | FAIL | B-01 |
| B-02 | Ticket Queue | AHO526 (switched) | Open TicketList.aspx | Queue loads | Same ItsmDbContext exception | FAIL | B-02 |
| B-03 | IR create | AHO526 | Create UAT IR | Ticket number | Not executed | BLOCKED | — |
| B-04 | SR create | AHO526 | Create UAT SR | Ticket number | Not executed | BLOCKED | — |
| B-05 | Requesters M2119/AHO416 | — | Direct or Switch User create | IR+SR each | Not executed | BLOCKED | — |
| C-* | Routing | — | Assignment/group on new tickets | Company-wide rules | No tickets | BLOCKED | — |
| D-* | CyberSecurity | AHO523 | Queue/process | Process UAT tickets | Not executed | BLOCKED | — |
| E-* | Infra Lead | B0704 | Assign/reassign | Lead actions | Not executed | BLOCKED | — |
| F-* | Infra members | AHO085/S522/B0718 | Process assigned | Member actions | Not executed | BLOCKED | — |
| G-01 | Category Config | AHO445 | Open config | Page loads | ItsmDbContext exception | FAIL | G-02 |
| G-02 | Support Group Config | AHO445 | Open config | Page loads | ItsmDbContext exception | FAIL | G-01 |
| G-03 | IT HOD AHO540 | AHO540 | HOD queue | HOD access | Not executed | NOT PERFORMED | — |
| I-* | Transitions / rejection | — | Workflow | Valid transitions + reason required | Not executed | BLOCKED | — |
| J-* | Reassignment | — | Reassign within company | UI reassignment | Not executed | BLOCKED | — |
| K-UI | Audit UI | — | History on tickets | Events visible | Not executed | BLOCKED | — |
| K-DB | TicketAuditLog | read-only | DB audit verify | Rows for UAT tickets | No UAT tickets; not run | BLOCKED | — |
| L-* | Negatives | — | Authz / invalid transitions | Denials | Partially N/A; create path unavailable | BLOCKED | — |

---

## D. Ticket Register

| Ticket Number | Type | Requester | Category | Assigned Group | Assigned Agent | Current State |
|---|---|---|---|---|---|---|
| *(none)* | — | — | — | — | — | No UAT tickets created |

---

## E. Routing Results

No new tickets. Routing validation **BLOCKED**.

Independent read-only schema observation (not a routing PASS):

- `itsm.MST_SupportMapping.CompanyId` exists and is NOT NULL
- `itsm.MST_SupportGroup.IsCompanyDefault` exists (default 0)
- Company-wide unique indexes referencing `CompanyId` are present on SupportMapping
- `itsm.__MigrationHistory` latest row is `202611271610000_AddResolutionAttachmentPurpose` — no EF migration entry for Phase E company-wide routing was observed

UI verification of agent precedence / group fallback / HOD default / cross-company prohibition: **not performed** (requires working Create Ticket).

---

## F. Workflow Results

| Area | Result |
|---|---|
| Valid state transitions | NOT PERFORMED |
| Invalid transition denial | NOT PERFORMED |
| Rejection without reason | NOT PERFORMED |
| Rejection with reason + history | NOT PERFORMED |
| Reassignment | NOT PERFORMED |

---

## G. Switch User Results

| Item | Observed |
|---|---|
| Acting administrator | AHO445 : Kaushik Kumar Majhi |
| Effective switched user | AHO526 : Rituparna Chakraborty |
| Banner | `Impersonating: Rituparna Chakraborty (AHO526) \| Original User: Kaushik Kumar Majhi (AHO445)` |
| Switched nav | Ticket Queue, Create Ticket; no ADMIN Control / Category Config / Switch User |
| Return | `Return to My Account` → AHO445 restored with admin menus |
| Logout / re-login switch retention | NOT PERFORMED (stop after ITSM page failures) |
| Audit log acting vs effective user | NOT VERIFIED (no ticket actions; DB audit blocked) |

Result: **PASS** for Switch User search → switch → identity banner → menu reduction → return.

---

## H. Audit Results

### UI-visible history
Not validated — no tickets created/processed.

### Database-side `itsm.TicketAuditLog`
**BLOCKED** — no UAT ticket events to inspect; ticket create path unavailable. No SQL writes performed.

### Unverified / blocked
- Acting vs effective user in audit rows for Switch User ticket actions
- Assignment / rejection / transition history

---

## I. Defects and Observations

### DEF-001 — Critical — ItsmDbContext model mismatch crashes ITSM pages

| Field | Detail |
|---|---|
| Severity | **Critical** — blocks IR/SR create, queues, category/support-group config |
| Account | AHO445 (admin), AHO526 (switched requester) |
| Ticket | n/a |
| Reproduction | 1) Login as AHO445. 2) Open `/ITSM/UI/CreateTicket.aspx` or `/ITSM/UI/TicketList.aspx` or `/ITSM/UI/CategoryConfig.aspx` or `/ITSM/UI/SupportGroupConfig.aspx`. |
| Expected | Page loads for authorised user |
| Actual | Yellow ASP.NET error: model backing `ItsmDbContext` has changed; stack includes `CreateDatabaseIfNotExists.InitializeDatabase` and `ItsmTenantContext.ResolveCompanyId` / page `Page_Load` |
| Evidence | B-01, G-01, G-02 |
| Blocks UAT sign-off | **Yes** |

Observation (read-only, diagnostic only): Phase E columns such as `MST_SupportMapping.CompanyId` and `MST_SupportGroup.IsCompanyDefault` **are present** in UAT. The failure is therefore not explained by absence of those columns alone; it is consistent with EF6 model-hash / `__MigrationHistory` mismatch after schema applied outside the recorded EF migration set. **No fix was applied during UAT.**

### DEF-002 — Low / informational — Wrong TicketQueue URL 404

| Field | Detail |
|---|---|
| Severity | Low (tester URL mistake vs menu) |
| Reproduction | Navigate to `/ITSM/UI/TicketQueue.aspx` |
| Expected | If using menu: TicketList.aspx |
| Actual | HTTP 404 for TicketQueue.aspx; menu correctly links TicketList.aspx |
| Blocks sign-off | No |

### OBS-001 — Switch User works for AHO445 → AHO526
Non-defect. Evidence H-02–H-05.

---

## J. Overall UAT Recommendation

**FAIL**

Mandatory IR/SR creation, queue, routing, workflow, rejection, reassignment, and audit tests could not be completed because ITSM data pages are unavailable. Switch User and login checks are insufficient for a PASS or CONDITIONAL PASS under the UAT instruction.

---

## K. Outstanding Actions

1. Owner resolves DEF-001 on UAT (authorised remediator only — EF initializer / migration history alignment / approved deploy fix). Re-verify CreateTicket, TicketList, CategoryConfig, SupportGroupConfig load without exception.
2. Re-run Phase B for AHO526, M2119, AHO416 (IR + SR with distinctive titles).
3. Complete Phases C–F, I–L with designated accounts (direct login or Switch User as appropriate).
4. Complete Phase G with AHO540 session (do not assume equivalence to AHO445).
5. Complete Switch User logout/re-login retention check.
6. UI audit history + authorised read-only `itsm.TicketAuditLog` verification for created UAT tickets.
7. Update this evidence pack with new results; do not overwrite prior screenshots.

---

## Counts

| Category | Count |
|---|---|
| Tests actually executed | 11 (A-01, H-01–H-05, B-01, B-02, G-01, G-02, plus diagnostic URL 404) |
| Passed | 6 (A-01, H-01–H-05) |
| Failed | 4 (B-01, B-02, G-01, G-02) |
| Blocked | Majority of B–F, I–L functional cases |
| Require independent DB verification | Routing outcome per ticket; TicketAuditLog (after create works) |
| Not performed | AHO540/AHO523/B0704/AHO085/S522/B0718 direct logins; M2119/AHO416 creates; all workflow/negatives |

CR: excluded as instructed.
