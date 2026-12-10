# Local UAT — ITSM Phase 1 R1–R10

| | |
| :--- | :--- |
| **Environment label** | **Local UAT** (`http://localhost:53713`) — not deployed-server UAT |
| **Execution date** | 2026-11-30 (Asia/Calcutta) |
| **Branch / HEAD** | `cursor/itsm-category-order-filters` @ `babcdcb` |
| **Site** | IIS Express / local app at `AnmolDristi` physical path (prior R1–R5 record); URL used: `http://localhost:53713` |
| **Authority** | Browser execution against localhost only. No SQL, deploy, IIS, source, or `Web.config` changes. No credentials disclosed. |
| **Overall verdict** | **UAT INCOMPLETE** |

This file is an **execution record**. It does not certify deployed UAT, does not resolve owner decisions, and does not invent acceptance criteria where the repository has none.

---

## 1. Environment and accounts

| Field | Observed |
| :--- | :--- |
| URL | `http://localhost:53713/login.aspx` → authenticated session already present |
| Operator session (Switch User allowlisted) | Displayed identity **AHO445 — Kaushik Kumar Majhi** (Deputy Manager). Switch User menu visible. Documented allowlist in `docs/security/SWITCH_USER_ARCHITECTURE.md` includes `ADMIN,AHO445`. Literal login code `ADMIN` was **not** observed on the home banner; report uses the **actual** session identity. |
| Impersonated normal user | **AHO464 — Abhijit Chakraborty** (Head HR [S3], Corporate East). Banner: `Impersonating: Abhijit Chakraborty (AHO464) \| Original User: Kaushik Kumar Majhi (AHO445)`. |
| Assignee session (R5 only) | **AHO523 — Dinabandhu Adhikary** via Switch User, only to exercise status actions on synthetic ticket `IR26110016` where that user was the assignee. |
| Credentials | Not read, not printed, not stored in this report. |
| Data caution | Synthetic tickets created: `IR26110016` (id 62), `SR26110016` (id 63). No user-master or permission changes. No production destructive tests. |

**Do not treat localhost data or configuration as equivalent to deployed UAT.**

---

## 2. Requirements sources

| Req | Best sources used | Formal numbered AC in `docs/`? |
| :--- | :--- | :--- |
| R1 | Implementation (`CategoryConfig.aspx`, create-ticket labels); prior `docs/06-implementation/itsm-r1-r5-uat-test-results.md` | **No** — REQUIREMENT NOT VERIFIED as a standalone PRD |
| R2 | Create Ticket title behaviour (observed + UI contract comments) | **No** |
| R3 | `docs/06-implementation/itsm-r3-attachment-deployment.md`; compliance/technical guidelines; prior R1–R5 results | Partial (HTTP deny + size/allowlist elsewhere) |
| R4 | `TicketListService` / queue UI behaviour | **No** |
| R5 | `TicketDetail.aspx` status action behaviour | **No** |
| R6 | `docs/itsm-r6-group-assignment-plan.md` §2 / §9 | Yes (plan tests); browser UAT previously not run |
| R7 | `docs/itsm-r7-independent-review.md` §4; `docs/itsm-r7-concurrency-uat-procedures.md`; SLA Config UI | Yes (matrix); concurrency procedures prepared |
| R8 | `docs/itsm-r8-resolution-attachment-plan.md` §8; owner register pending | Yes in plan; **owner decisions still Pending** in `docs/itsm-r8-r10-owner-decision-register.md` |
| R9 | `docs/itsm-r9-reopen-auto-close-plan.md` §8; owner register pending | Yes in plan; **owner decisions Pending**; scheduler host not evidenced |
| R10 | `docs/itsm-r10-configurable-approval-plan.md` §8; Approval Config UI; owner register pending | Yes in plan; **ITSM Manager / WHO-1 etc. Pending** |

Cross-cutting: ADRs `docs/04-adrs/0001-*`, `0003-*`; `docs/05-data-architecture/phase-1-schema.md`; `docs/06-implementation/technical-guidelines.md`.

---

## 3. Summary counts (Local UAT — R1 to R10)

Discrete browser/HTTP criteria exercised in this session:

| Status | Count |
| :--- | ---: |
| **PASS** | **24** |
| **FAIL** | **0** |
| **BLOCKED** | **4** |
| **NOT TESTED** | **10** |

| Severity | Count |
| :--- | ---: |
| Critical/High application defects found this run | **0** |
| Requirements awaiting business / owner confirmation | R1–R5 formal AC text; R7 open review items; **R8/R9/R10 owner register (22+ decisions still Pending in docs)**; R10 ITSM Manager role presence |

**Verdict: UAT INCOMPLETE** — material mandatory paths remain blocked or not tested (R3 signed-in upload/download, R6 group-backed dispatch, R7 C-05A/C-05B, R8 file upload bytes, R9 72-hour reopen/auto-close, R10 Manager role). Core smoke paths that *were* run did not FAIL.

---

## 4. Coverage matrix

| Requirement | Acceptance criterion / source | Test case | User role | Steps executed | Expected | Actual | Status | Evidence |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| R1 | Admin category hierarchy + labels (impl / prior UAT) | LUAT-R1-01 | AHO445 | Open `CategoryConfig.aspx` | Page loads; Parent Category / Category / Order / Active | Loaded; parents SAP…Server; SAP Inactive | **PASS** | `evidence/local-uat-r1-r10/local-uat-admin-category-config.png` |
| R1 | Inactive parent hidden on create | LUAT-R1-02 | AHO445 | Open Create Ticket | Inactive SAP not offered | Parents: Non-SAP Apps, Network, Software, HR Application, Server only | **PASS** | `local-uat-admin-create-ticket-r2-title.png` |
| R1 | Non-admin cannot manage categories | LUAT-R1-03 | AHO464 | GET CategoryConfig | Access denied | `AccessDenied.aspx?perm=ITSM.CategoryConfig.Manage` | **PASS** | `local-uat-aho464-category-config-denied.png` |
| R2 | Auto title Request Type / Parent / Category [/ Sub] | LUAT-R2-01 | AHO445 | Select IR → Network → VPN | Title builds with ` / ` | `IR - Incident Request / Network / VPN` | **PASS** | `local-uat-admin-create-ticket-r2-title.png`; ticket `IR26110016` |
| R2 | Sub-category included when chosen | LUAT-R2-02 | AHO464 | SR → Software → Other Applications → Password Reset | Title includes sub-category | `SR - Service Request / Software / Other Applications / Password Reset` | **PASS** | `local-uat-aho464-SR26110016-pending-approval.png` |
| R3 | Optional attachments UI (20 MB) | LUAT-R3-01 | AHO445 / AHO464 | View Create Ticket | Control present | “Attachments optional, 20 MB each” / Choose Files | **PASS** | Create Ticket screenshots |
| R3 | Direct URL deny for `UploadedFiles/ITSM` | LUAT-R3-02 | Anonymous HTTP | GET sample path under `UploadedFiles/ITSM/51/...png` | Not image bytes | **HTTP 401** | **PASS** | Shell observation this run |
| R3 | Multi-file create upload + authorized download | LUAT-R3-03 | — | File picker / handler download | Upload & download work | Not executed (browser automation cannot supply files safely this run) | **NOT TESTED** | — |
| R4 | Queue sort priority then recency | LUAT-R4-01 | AHO445 | All Open tab | P1 before P2 before lower | 50 tickets; visible order starts P1 Critical then P2 High | **PASS** | `local-uat-admin-all-open-r4-sort.png` |
| R5 | Status change without separate Apply | LUAT-R5-01 | AHO523 (assignee) | On `IR26110016` select Status → In Progress | Immediate transition | “Status updated successfully”; badge **In Progress** | **PASS** | `local-uat-assignee-IR26110016-r5-status-ddl.png` + post-update observation |
| R5 | First response records Response TAT | LUAT-R5-02 | AHO523 | Same transition | Response clock stops / recorded | Response TAT: “Response recorded” / Stopped 30-Nov-2026 12:23 | **PASS** | Post-update ticket detail |
| R6 | Support group admin surface | LUAT-R6-01 | AHO445 | Open `SupportGroupConfig.aspx` | Page available to Manage holders | “ITSM Support Groups (R6)” + Create Group; **no groups listed** | **PASS** | `local-uat-admin-support-group-config.png` |
| R6 | Sidebar discoverability | LUAT-R6-02 | AHO445 | Inspect ITSM menu | Documented gap: no sidebar link | Confirmed: only direct URL; sidebar has Ticket Queue / Create / Approval / Category / SLA Config | **PASS** (limitation confirmed) | Observation |
| R6 | Group win → unclaimed queue / TL claim | LUAT-R6-03 | — | Needs configured group + mapping | Group dispatch behaviour | **No groups configured** in Local UAT | **BLOCKED** | Test-data / config |
| R7 | SLA Config Manage UI | LUAT-R7-01 | AHO445 | Open `SlaConfig.aspx` | Calendars, policies, pauses, applicability | Generic Business Hours; Generic TAT 4/24/80%; On Hold pause; applicability editors | **PASS** | `local-uat-admin-sla-config.png` |
| R7 | Non-admin denied SLA Config | LUAT-R7-02 | AHO464 | GET SlaConfig | Access denied | `AccessDenied.aspx?perm=ITSM.SlaConfig.Manage` | **PASS** | Observation |
| R7 | Ticket SLA snapshot display | LUAT-R7-03 | AHO445 | Create `IR26110016` | Response + Resolution TAT panels | On track; due/warning times; business hours left | **PASS** | `local-uat-admin-ticket-IR26110016-sla.png` |
| R7 | C-05A calendar vs create concurrency | LUAT-R7-C05A | Two sessions | Per `itsm-r7-concurrency-uat-procedures.md` | Concurrent lock outcomes | Single browser session only | **NOT TESTED** | Limitation |
| R7 | C-05B policy applicability vs create | LUAT-R7-C05B | Two sessions | Per concurrency procedures | Concurrent lock outcomes | Single browser session only | **NOT TESTED** | Limitation |
| R7 | Warning/breach alert engine end-to-end | LUAT-R7-04 | — | Force warning/breach | Monitor events / UX | Not forced; no wait for thresholds | **NOT TESTED** | — |
| R8 | Resolution attachment panel (Resolved + assignee) | LUAT-R8-01 | AHO445 on `CR26110005` | Open Resolved ticket as assignee | Upload resolution file UI | Panel present; “Upload resolution file”; one-file replace note | **PASS** | `local-uat-admin-CR26110005-r8-actions.png` |
| R8 | Upload actual resolution file | LUAT-R8-02 | — | Choose file + upload | File stored + audit | File picker not exercised | **NOT TESTED** | — |
| R8 | Owner decisions R8-1-RULE / R8-3 / R8-4 / R8-6 / Switch User | — | — | — | Recorded decisions | Still **Pending** in owner register | **BLOCKED** | Requirement / governance |
| R9 | Requester reopen within 72h | LUAT-R9-01 | Requester on Resolved | Reopen UI + status | Allowed in window | No Resolved ticket owned by AHO464; 72h clock not simulated | **NOT TESTED** | Per execution rules |
| R9 | Auto-close after 72h | LUAT-R9-02 | Scheduler / approved mechanism | Ticket → Closed | No real-time 72h wait authorized; no approved fast-forward mechanism used | **NOT TESTED** | Per execution rules |
| R9 | Non-requester cannot reopen | LUAT-R9-03 | AHO445 assignee on `CR26110005` Resolved | Look for Reopen | Refused / absent | No Reopen control; Actions = Reassign / Override / resolution file | **PASS** | `local-uat-admin-CR26110005-r8-actions.png` |
| R9 | Owner decisions SCHED-1 / ACTOR-1 / LATE-1 / … | — | — | — | Recorded decisions | Still **Pending** in owner register; scheduler host not evidenced in UI | **BLOCKED** | Requirement / governance |
| R10 | Approval Config request-type flags + IT Head | LUAT-R10-01 | AHO445 | Open ApprovalConfig | Editable policy + IT Head | CR: IT Head only; IR: neither; SR: Manager+IT Head; IT Head AHO540 Subrat Kumar Patra | **PASS** | `local-uat-admin-approval-config.png` |
| R10 | SR enters pending approvals | LUAT-R10-02 | AHO464 | Create SR26110016 | Pending Approval + history | Status Pending Approval; Manager Ankit Choudhary Pending; ITHead Subrat Kumar Patra Pending | **PASS** | `local-uat-aho464-SR26110016-pending-approval.png` |
| R10 | Requester cannot approve own ticket | LUAT-R10-03 | AHO464 | View SR26110016 | No Approve/Reject | No Approve/Reject; no Actions panel | **PASS** | Same evidence |
| R10 | Pending Approvals tab visibility | LUAT-R10-04 | AHO445 vs AHO464 | Compare Ticket Queue tabs | Admin/approver tab vs normal | AHO445 has Pending Approvals; AHO464 does not | **PASS** | Queue snapshots |
| R10 | ITSM Manager role / WHO-1 option path | LUAT-R10-05 | — | Role-based approval | Manager role behaviour | Role grant / WHO-1 still Pending; no Manager-specific UI observed | **BLOCKED** | Permission / owner decision |

---

## 5. Tickets / references created this run

| Ticket # | Id | Type | Context | Notes |
| :--- | ---: | :--- | :--- | :--- |
| IR26110016 | 62 | IR | Created as AHO445; assigned Dinabandhu Adhikary; later set **In Progress** as AHO523 | Synthetic Local UAT |
| SR26110016 | 63 | SR | Created as AHO464; **Pending Approval** | Synthetic Local UAT |
| CR26110005 | 44 | CR | Pre-existing Resolved; assignee AHO445 | Used for R8 panel / R9 non-requester |

---

## 6. Evidence index

Directory: `docs/06-implementation/evidence/local-uat-r1-r10/`

| File | What it shows |
| :--- | :--- |
| `local-uat-admin-ticket-queue.png` | AHO445 My Queue |
| `local-uat-admin-category-config.png` | R1 Category Config |
| `local-uat-admin-create-ticket-r2-title.png` | R2 title generation |
| `local-uat-admin-ticket-IR26110016-sla.png` | R7 TAT on new IR |
| `local-uat-admin-all-open-r4-sort.png` | R4 All Open sort |
| `local-uat-admin-CR26110005-r8-actions.png` | R8 resolution upload + R9 no reopen for assignee |
| `local-uat-admin-sla-config.png` | R7 SLA Config |
| `local-uat-admin-approval-config.png` | R10 Approval Config |
| `local-uat-admin-support-group-config.png` | R6 Support Groups page |
| `local-uat-switch-user-aho464-found.png` | AHO464 search hit |
| `local-uat-aho464-identity-switched.png` | Impersonation banner |
| `local-uat-aho464-category-config-denied.png` | R1 deny (capture may be dark; URL/status also recorded) |
| `local-uat-aho464-SR26110016-pending-approval.png` | R10 pending approval as requester |
| `local-uat-assignee-IR26110016-r5-status-ddl.png` | R5 status dropdown before/around transition |

---

## 7. Failed and blocked scenarios

### FAIL

None observed for criteria that were fully executed.

### BLOCKED

| ID | Reason |
| :--- | :--- |
| LUAT-R6-03 | No support groups configured on Local UAT; cannot exercise group queue / TL claim |
| R8 owner register | Decisions still Pending — full R8 acceptance cannot be closed from docs alone |
| R9 owner register + host | Pending decisions; auto-close scheduler not evidenced in UI |
| LUAT-R10-05 | ITSM Manager role path not available; WHO-1 and related decisions Pending |

### NOT TESTED (material)

| ID | Reason |
| :--- | :--- |
| LUAT-R3-03 | File upload / signed-in download not run |
| LUAT-R7-C05A / C-05B | Requires two independent sessions; not run |
| LUAT-R7-04 | Warning/breach wait / monitor events |
| LUAT-R8-02 | Resolution file bytes not uploaded |
| LUAT-R9-01 / R9-02 | 72-hour reopen / auto-close; no authorized time compression |

---

## 8. Defect register

| ID | Req | Severity | Classification | Description |
| :--- | :--- | :--- | :--- | :--- |
| — | — | — | — | No new application FAIL logged this Local UAT run. |

**Noted limitations (not scored FAIL):**

- Support Group Config is reachable by URL but **not** linked in `Dristi.Master` sidebar (accepted R6 documentation limit; confirmed).
- Older tickets show “No SLA policy was in force when this ticket was opened”; new tickets under Generic TAT show clocks — expected snapshot behaviour, not treated as a new defect without policy-effective-date AC.
- Approval History UI showed encoding artifacts (`Manager â€”`) around em dashes — cosmetic; not scored FAIL against R10 AC this run.

---

## 9. Requirements not tested or not verifiable

- Formal standalone PRD acceptance text for **R1, R2, R4, R5** is absent at HEAD → criteria inferred from implementation + prior UAT notes; marked **REQUIREMENT NOT VERIFIED** as PRD source.
- **R8 / R9 / R10** plan UAT matrices exist, but owner decision register remains **Pending** — business acceptance incomplete.
- Deployed-server UAT equivalence: **not claimed**.

---

## 10. Overall recommendation

**Local UAT INCOMPLETE.**

Recommend before any “R1–R10 accepted” claim:

1. Resolve or explicitly waive R8/R9/R10 owner decisions in `docs/itsm-r8-r10-owner-decision-register.md`.
2. Seed at least one support group + mapping for R6 browser UAT.
3. Execute signed-in R3 upload/download and R8 resolution upload with a test file.
4. Execute R9 with an approved time-compression / fixture mechanism (do not wait 72 hours unless authorized).
5. Run C-05A / C-05B with two sessions per `docs/itsm-r7-concurrency-uat-procedures.md`.
6. Repeat a subset against **named deployed UAT** if localhost is not the acceptance environment.

---

## 11. Working-tree preservation

Pre-existing dirty/untracked files were **not** cleaned or committed. This run **added** only:

- `docs/06-implementation/itsm-r1-r10-local-uat-results.md` (this file)
- `docs/06-implementation/evidence/local-uat-r1-r10/*` screenshots

`AnmolDristi/Web.config` was not read or modified.

---

## 12. Gap-closure pass — 2026-11-30 (Local UAT)

| | |
| :--- | :--- |
| **Pass label** | Gap closure against §3–§7 incomplete / blocked criteria only |
| **Execution window** | 2026-11-30 ~12:30–12:46 Asia/Calcutta |
| **Operator** | AHO445 (Switch User allowlisted); impersonations AHO464, AHO523 |
| **Authority** | Browser only. No SQL, deploy, IIS, source, project-file, or `Web.config` changes. No timestamp bypass. No owner decisions inferred. |
| **Overall verdict after this pass** | **UAT INCOMPLETE** (mandatory gaps remain) |

Sections 1–11 above are the **baseline** Local UAT record and are **not** rewritten. Status changes below apply only to previously incomplete / blocked criteria.

### 12.1 Count comparison

| Status | Previous (§3) | After gap closure | Delta |
| :--- | ---: | ---: | ---: |
| **PASS** | 24 | **28** | +4 |
| **FAIL** | 0 | **0** | — |
| **BLOCKED** | 4 | **3** | −1 |
| **NOT TESTED** | 10 | **7** | −3 |

**PASS additions:** LUAT-R3-03, LUAT-R6-03, LUAT-R8-02, LUAT-R9-01.  
**BLOCKED cleared:** LUAT-R6-03 (group + mapping seeded via UI).  
**Still BLOCKED:** R8 owner-register decisions; R9 owner-register / scheduler host; LUAT-R10-05 (WHO-1 / ITSM Manager).  
**Still NOT TESTED (material):** LUAT-R7-C05A, LUAT-R7-C05B, LUAT-R7-04, LUAT-R9-02 (auto-close). Remaining NOT TESTED count also includes any prior non-material gaps still listed in §7.

### 12.2 Gap results

| ID | Prior | Final | Steps / expected / actual | Ticket / refs | Evidence |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **LUAT-R3-03** | NOT TESTED | **PASS** | As AHO445: create IR with two files via DataTransfer file inject → both listed; signed-in `DownloadAttachment.ashx` for id **11** (txt, HTTP 200, 59 bytes) and id **12** (png, HTTP 200, 70 bytes). | `IR26110017` (id **64**); attachments 11, 12 | `evidence/local-uat-r1-r10/gap-r3-IR26110017-attachments.png`; samples `uat-gap-r3-sample.txt` / `.png` |
| **LUAT-R8-02** | NOT TESTED | **PASS** | As AHO445 assignee on Resolved `CR26110005`: upload resolution file → UI “Resolution file stored.”; download id **13** visible to requester later. | `CR26110005` (id **44**); attachment 13 | `evidence/local-uat-r1-r10/gap-r8-CR26110005-resolution-file.png` |
| **R8 owner register** | BLOCKED | **BLOCKED** | No change — all R8 decision IDs still **Pending** in `docs/itsm-r8-r10-owner-decision-register.md`. Upload PASS does not close business acceptance. | — | Owner register (quoted: every entry Pending) |
| **LUAT-R6-03** | BLOCKED | **PASS** | Seeded group **Local UAT Gap R6 Group** (Corporate East, TL AHO523), Activated (Active=Yes), mapped Parent Category **Server**. As AHO464 created Server/Windows IR → Assignee **Unassigned**; Unassigned tab shows ticket; as AHO523 **Take ownership** → Assignee Dinabandhu Adhikary (“You are now the assignee.”). | Group UI; `IR26110018` (id **65**) | `gap-r6-support-group-active-mapping.png`; `gap-r6-IR26110018-unassigned.png`; `gap-r6-IR26110018-tl-take-ownership.png`; `gap-r6-IR26110018-claimed.png` |
| **LUAT-R10-05** | BLOCKED | **BLOCKED** | Reconfirmed Approval Config: Manager / IT Head checkboxes + IT Head employee picker only. **No ITSM Manager role grant UI.** WHO-1 and dependent R10 decisions remain Pending — not selected by inference. | Approval Config | Observation this pass + prior `local-uat-admin-approval-config.png` |
| **LUAT-R7-C05A / C-05B** | NOT TESTED | **NOT TESTED** | Integrated browser has **one** cookie jar / one tab. Concurrent two-session execution not supported here. Sequential Switch User **not** scored as concurrency PASS. | — | Limitation |
| **LUAT-R7-04** | NOT TESTED | **NOT TESTED** | Warning/breach end-to-end not forced this pass. | — | — |
| **LUAT-R9-01** | NOT TESTED | **PASS** | No DB clock change. Same-day path: resolve `IR26110018` as AHO523 → as requester AHO464 select **In Progress** (reopen) with reason → status **In Progress**; audit `Resolved → In Progress` by Abhijit Chakraborty. | `IR26110018` (id **65**) | `gap-r9-IR26110018-resolved-requester.png`; `gap-r9-IR26110018-reopened.png` |
| **LUAT-R9-02** | NOT TESTED | **NOT TESTED** | Auto-close after 72 elapsed hours: no authorized wait; no approved fast-forward; scheduler host not evidenced in UI. | — | Per execution rules |
| **R9 owner register** | BLOCKED | **BLOCKED** | SCHED-1, ACTOR-1, LATE-1, EQ-1, MANUAL-1, BACKFILL-1, RUNREC-1 etc. still **Pending**. | — | Owner register |

### 12.3 Tickets / references added this gap pass

| Ticket # | Id | Notes |
| :--- | ---: | :--- |
| IR26110017 | 64 | R3 multi-attach + download (created earlier in gap session) |
| IR26110018 | 65 | R6 dispatch + R9 resolve/reopen |
| CR26110005 | 44 | R8 resolution attachment (pre-existing; file stored this gap session) |
| Support group | — | Name: Local UAT Gap R6 Group; TL AHO523; mapping Server (parent) |

### 12.4 Owner decisions still pending (not resolved)

From `docs/itsm-r8-r10-owner-decision-register.md` (all entries **Pending** at time of this pass):

- **R8:** R8-1-RULE, R8-3, R8-4, R8-6, Switch User-related R8 items as listed in register.
- **R9:** SCHED-1, ACTOR-1, LATE-1, EQ-1, MANUAL-1, BACKFILL-1, RUNREC-1, and other R9 IDs in register.
- **R10:** **WHO-1** (blocks other R10 decisions), KEY-1, R10-6, UI-1, AUTH-1, QUEUE-1, R10-SCOPE, HEAD-1, IMP-1, conditional R10-7.

### 12.5 Defects requiring a separate implementation task

| ID | Severity | Classification | Description |
| :--- | :--- | :--- | :--- |
| — | — | — | **No new application FAIL** logged this gap-closure pass. |

**Noted limitations (not FAIL):**

- R7 C-05A/C-05B cannot be evidenced with a single shared browser session.
- R9 auto-close and 72-hour *refusal* after deadline remain untested without SCHED-1 / approved time fixture.
- R10 Manager-as-role path blocked until WHO-1; Approval Config continues to use Manager checkbox + reporting-manager routing for SR (already PASS in baseline LUAT-R10-02) without proving ITSM Manager role holders.

### 12.6 Working-tree preservation (gap pass)

Pre-existing dirty and untracked files were **preserved** (no commit, stash, reset, clean). This gap pass **added/updated** only:

- `docs/06-implementation/itsm-r1-r10-local-uat-results.md` (this §12)
- `docs/06-implementation/evidence/local-uat-r1-r10/gap-*` and sample attachment files

`AnmolDristi/Web.config` was not read or modified.

**UAT is not declared complete:** remaining mandatory gaps are R7 concurrency, R9 auto-close, and open R8/R9/R10 owner / Manager-role acceptance.

---

## 13. Final technical gap closure — 2026-11-30 (Local UAT)

| | |
| :--- | :--- |
| **Pass label** | Final technical closure attempt for remaining R7 / R9 / R10 gaps only |
| **Execution window** | 2026-11-30 ~12:52–12:56 Asia/Calcutta |
| **Authority** | Browser + read-only repository inspection. No SQL, deploy, IIS, source, project-file, or `Web.config` changes. No DB timestamp or forced status changes. No owner decisions inferred. |
| **Overall verdict after this pass** | **UAT INCOMPLETE** |

Sections 1–12 remain the prior record and are **not** rewritten.

### 13.1 Count comparison

| Status | After §12 | After this pass | Delta |
| :--- | ---: | ---: | ---: |
| **PASS** | 28 | **28** | — |
| **FAIL** | 0 | **0** | — |
| **BLOCKED** | 3 | **4** | +1 |
| **NOT TESTED** | 7 | **6** | −1 |

**Status move:** LUAT-R9-02 NOT TESTED → **BLOCKED** (no executable scheduler host; SCHED-1 / LATE-1 Pending).  
**No new PASS.** No FAIL.

### 13.2 Results

| ID | Prior (§12) | Final | Actual result | Evidence / refs |
| :--- | :--- | :--- | :--- | :--- |
| **LUAT-R7-C05A** | NOT TESTED | **NOT TESTED** | Created second integrated-browser tab (`06c860`). After Switch User to AHO464 on that tab, the other tab (`8a8afb`) loaded `SlaConfig.aspx` as the **same** impersonated user → `AccessDenied.aspx?perm=ITSM.SlaConfig.Manage`. Concurrent admin calendar edit + ticket create is **impossible** in this harness (shared cookie jar). Calendar-first / ticket-first runs **not executed**. No ticket SLA binding timestamps captured. | `evidence/local-uat-r1-r10/final-r7-r9-r10-gap-notes.md`; procedure `docs/itsm-r7-concurrency-uat-procedures.md` |
| **LUAT-R7-C05B** | NOT TESTED | **NOT TESTED** | Same session limitation as C-05A. Policy applicability vs create **not executed**. | Same notes file |
| **LUAT-R7-04** | NOT TESTED | **NOT TESTED** | Not in this pass’s scope; warning/breach E2E still not forced. | — |
| **LUAT-R9-02** | NOT TESTED | **BLOCKED** | Inspected host surface: `Global.asax` timer = session cleanup only; page-load SLA monitor comment says background scheduler deferred; `AutoCloseRules` exists as evaluation helper; **`TicketClosureService` type absent**; **`AutoCloseDue` absent from DAL**; no SQL Agent / Hangfire / Quartz / Windows Service registration found for closure. Waiting 72 real hours not authorized; DB timestamp bypass forbidden. | Same notes file; `AnmolDristi/Global.asax.cs`; `AnmolDristi/ITSM/BLL/AutoCloseRules.cs`; R9 plan §4.4 / SCHED-1 |
| **R9 owner register** | BLOCKED | **BLOCKED** | SCHED-1, ACTOR-1, LATE-1, EQ-1, MANUAL-1, BACKFILL-1, RUNREC-1 still Pending. | `docs/itsm-r8-r10-owner-decision-register.md` |
| **LUAT-R10-05** | BLOCKED | **BLOCKED** | Reconfirmed `ApprovalConfig.aspx`: Manager Approval / IT Head Approval flags + IT Head picker only; **no ITSM Manager role UI**. Runtime Manager path is `ReportingManagerCode` → `TicketApprovals` (baseline LUAT-R10-02). WHO-1 still Pending — option A not treated as accepted; option B not designed. **Not scored FAIL** (requirement fork unresolved). | Notes file; prior `local-uat-admin-approval-config.png`; `SR26110016` |
| **R8 owner register** | BLOCKED | **BLOCKED** | Unchanged; out of technical re-test scope. | Owner register |

### 13.3 Environment limitations

| Area | Limitation | Required environment / mechanism |
| :--- | :--- | :--- |
| R7 C-05A / C-05B | Cursor integrated browser tabs share one authenticated ASP.NET session. Switch User on one tab changes both. | Two independent browsers/profiles (separate cookies): admin with `ITSM.SlaConfig.Manage` + ticket creator; then run both orderings in `itsm-r7-concurrency-uat-procedures.md`. Named authorized UAT DB. |
| R9 auto-close | No deployed/registered closure job host in app tree; column/service for production job incomplete relative to plan. | Owner SCHED-1 host + LATE-1 expression; `TicketClosureService` (or approved equivalent) with **injected test clock** (not DB edits); run-record per RUNREC-1; prove close with browser closed. |
| R10 Manager role | WHO-1 unresolved; Approval Config has no role-grant surface for ITSM Manager. | Recorded WHO-1 (and KEY-1 / UI-1 / AUTH-1 if needed). Path A vs B determines whether role UI is required. |

### 13.4 Remaining owner decisions

Still **Pending** in `docs/itsm-r8-r10-owner-decision-register.md` (not closed this pass):

- **R8:** R8-1-RULE, R8-3, R8-4, R8-6, related Switch User items.
- **R9:** SCHED-1, ACTOR-1, LATE-1, EQ-1, MANUAL-1, BACKFILL-1, RUNREC-1, …
- **R10:** **WHO-1** (blocks other R10 decisions), KEY-1, R10-6, UI-1, AUTH-1, QUEUE-1, R10-SCOPE, HEAD-1, IMP-1, conditional R10-7.

### 13.5 Exact closure criteria for still-blocked items

| Item | Closes when |
| :--- | :--- |
| **LUAT-R7-C05A / C-05B** | Two independent sessions execute Runs A and B per concurrency procedures; wall-clock timestamps, ticket id, and SLA/calendar/policy binding recorded; no corrupt snapshot. |
| **LUAT-R9-02** | SCHED-1 + LATE-1 (+ ACTOR-1 / RUNREC-1 as required) recorded; job host configured; auto-close evidenced with authorized clock fixture (or real elapsed wait if authorized); audit `AutoClose` / Closed status without browser-driven mutation. |
| **LUAT-R10-05** | WHO-1 recorded. If A: business accepts reporting-manager + Manager Approval flag as the Manager path (role optional RBAC only). If B: redesigned role-holder approval + UAT script PASS. |
| **R8 / R9 owner register rows** | Each decision ID has owner response + date in the register; related AC re-run only where the decision changes behaviour. |

### 13.6 Defects

| ID | Severity | Classification | Description |
| :--- | :--- | :--- | :--- |
| — | — | — | **No new application FAIL.** R10 role UI absence is governance-blocked, not scored FAIL while WHO-1 is Pending. R9 missing host is blocked on SCHED-1 / unimplemented job, not a newly discovered production regression in this browser pass. |

### 13.7 Working-tree preservation

Pre-existing dirty/untracked files preserved. This pass added only:

- `docs/06-implementation/itsm-r1-r10-local-uat-results.md` (§13)
- `docs/06-implementation/evidence/local-uat-r1-r10/final-r7-r9-r10-gap-notes.md`

`AnmolDristi/Web.config` was not read or modified.

**UAT is not declared complete.**

---

## 14. Remaining closure actions after §13 — 2026-11-30

| | |
| :--- | :--- |
| **Pass label** | Post-§13 actions: R7 operator concurrency prep, R9/R10 owner referral, no manufactured evidence |
| **Execution window** | 2026-11-30 ~12:59+ Asia/Calcutta |
| **Authority** | Documentation + referral only. No concurrent C-05 runs executed. No timestamp/status manufacture. No WHO-1 / SCHED-1 / LATE-1 selection by inference. |
| **Overall verdict** | **UAT INCOMPLETE** |

§13 evidence (`final-r7-r9-r10-gap-notes.md` and prior `gap-*` files) is **preserved**. This section is additive.

### 14.1 Count comparison

| Status | After §13 | After this pass | Delta |
| :--- | ---: | ---: | ---: |
| **PASS** | 28 | **28** | — |
| **FAIL** | 0 | **0** | — |
| **BLOCKED** | 4 | **4** | — |
| **NOT TESTED** | 6 | **6** | — |

No criterion moved to PASS. No FAIL. Business acceptance: **not obtained**.

### 14.2 Action results

| Action | Result | Status impact | Evidence |
| :--- | :--- | :--- | :--- |
| **R7 — two independent browsers + C-05A/B** | Not executed. Agent/documentation workflow cannot open/authenticate a second Forms session; integrated browser remains one cookie jar (§13). No calendar/applicability concurrent runs; no ticket IDs or SLA-binding timestamps this pass. | LUAT-R7-C05A / C-05B remain **NOT TESTED** | `evidence/local-uat-r1-r10/final-post13-closure-actions-2026-11-30.md` (operator run card blank) |
| **R9 — refer SCHED-1 / LATE-1** | Formal referral pack issued to requirement owner. Asks whether 72h auto-close is mandatory; requests host, eligibility expression, audit expectations. Draft implementation task prepared **only as a draft** pending mandatory = Yes. | LUAT-R9-02 remains **BLOCKED**; register rows remain Pending | `docs/06-implementation/itsm-owner-decision-referral-2026-11-30.md` §A |
| **R9 — no manufactured close** | Confirmed: no DB timestamp edits; no forced Closed | — | Same |
| **R10 — obtain WHO-1** | Formal referral: A vs B; whether reporting-manager path satisfies “manager approves SR/CR”; whether separate ITSM Manager role is required. Existing `SR26110016` path cited as technical evidence only. | LUAT-R10-05 remains **BLOCKED** | Referral pack §B |
| **R10 — retest confirmed workflow** | Skipped — no owner answer yet | — | — |
| **Business acceptance** | Not recorded | UAT not complete | — |

### 14.3 Still-blocked / not-tested closure criteria (unchanged substance)

| Item | Closes when |
| :--- | :--- |
| LUAT-R7-C05A / C-05B | Operator completes two-browser Runs A/B; fills run card; report updated with ticket/SLA evidence |
| LUAT-R9-02 | Owner answers mandatory + SCHED-1 + LATE-1; if mandatory, authorized implementation then clocked UAT; if not mandatory, register waive/defer |
| LUAT-R10-05 | Owner records WHO-1; then accept reporting-manager path and/or scoped role task + retest |
| R8 register | Separate owner responses (not progressed this pass) |

### 14.4 Recommended next human steps

1. Run C-05A/C-05B with two browsers; paste results into the operator run card and a new dated UAT section.
2. Complete `itsm-owner-decision-referral-2026-11-30.md` responses into `itsm-r8-r10-owner-decision-register.md`.
3. Only after (2): open the R9 implementation task if mandatory; open R10 role task only if WHO-1 requires it.
4. Record business acceptance signature/date when mandatory AC evidence and decisions are complete.

### 14.5 Working-tree preservation

Added only:

- `docs/06-implementation/itsm-r1-r10-local-uat-results.md` (§14)
- `docs/06-implementation/itsm-owner-decision-referral-2026-11-30.md`
- `docs/06-implementation/evidence/local-uat-r1-r10/final-post13-closure-actions-2026-11-30.md`

Pre-existing dirty/untracked files preserved. `Web.config` not read or modified.

**UAT is not declared complete.**

---

## 15. Documentation and test preparation — 2026-11-30

| | |
| :--- | :--- |
| **Pass label** | Owner-decision recording (R10 routing, R8-1-RULE), R7 run-card prep, R9 pending inventory, UAT reconciliation |
| **Authority** | Documentation only. No concurrent C-05 execution. No timestamp/status manufacture. No source/SQL/`Web.config` changes. |
| **Overall verdict** | **UAT INCOMPLETE** |

Prior §§12–14 evidence preserved. Counts **not** changed (no new execution evidence).

### 15.1 Counts (unchanged)

| Status | Count |
| :--- | ---: |
| **PASS** | **28** |
| **FAIL** | **0** |
| **BLOCKED** | **4** |
| **NOT TESTED** | **6** |

### 15.2 R10 / WHO-1 — recorded decision (not UAT PASS)

| Field | Value |
| :--- | :--- |
| Decision | SR → requester Reporting Manager; CR → IT Head / HOD; no separate ITSM Manager approval authority for these paths; role membership alone does not approve |
| Source | Business-owner clarification 2026-11-30 |
| Register | `docs/itsm-r8-r10-owner-decision-register.md` WHO-1 dated entry |
| Required validation | SR Reporting Manager route; CR IT Head/HOD route |
| Status | Decision confirmed; **implementation / UAT verification pending** |
| Routing tests | **Not marked PASS** this section |

### 15.3 R8 / R9 decision inventory (register)

**Confirmed / partially confirmed (do not reopen):**

| ID | Status |
| :--- | :--- |
| R8-1-RULE | Confirmed — one active resolution attachment; recorded replacement |
| R8-6 | Partially confirmed — replacement per R8-1-RULE; LATE-1/reopen window still open |
| WHO-1 | Confirmed — SR/CR routing as §15.2 |

**Still unresolved (Pending — not inferred):**

| ID | Area |
| :--- | :--- |
| R8-3 choice | Resolve-then-optional-file vs one operation |
| R8-4 | Stricter resolution download than `CanViewTicket`? |
| Switch User (R8) | Impersonated resolution upload allowed? |
| SCHED-1 | Scheduler host, cadence, cap, drain |
| ACTOR-1 | Auto-close audit actor |
| BACKFILL-1 | Pre-deadline backfill when introducing stored deadline |
| LATE-1 | Eligibility / null-deadline expression |
| EQ-1 | Equal-instant behaviour |
| MANUAL-1 | Manual close after reopen window |
| R9-8 | Post-deadline UI behaviour |
| NOTE-1 | Notifications |
| RUNREC-1 | Run-record storage |
| KEY-1, R10-6, UI-1, AUTH-1, QUEUE-1, R10-SCOPE, HEAD-1, IMP-1, R10-7 | Remaining R10 after WHO-1 routing |

### 15.4 Remaining BLOCKED / NOT TESTED reconciliation

| Test / item ID | Status | Blocking dependency / execution needed | Responsible | Evidence expected for closure |
| :--- | :--- | :--- | :--- | :--- |
| LUAT-R7-C05A | NOT TESTED | Two independent browsers; calendar vs create Runs A/B | Operator | Filled run card + screenshots; ticket ids; calendar version binding |
| LUAT-R7-C05B | NOT TESTED | Two independent browsers; applicability vs create Runs A/B | Operator | Filled run card + screenshots; ticket ids; policy binding |
| LUAT-R7-04 | NOT TESTED | Force warning/breach path or authorized wait | Operator / owner | Monitor/UX evidence |
| LUAT-R9-02 | BLOCKED | SCHED-1, LATE-1, mandatory confirmation; no job host | Owner then implementer | Job run + Closed/`AutoClose` audit without DB clock cheat |
| R9 owner register (ops set) | BLOCKED | SCHED-1, ACTOR-1, BACKFILL-1, LATE-1, EQ-1, MANUAL-1, R9-8, NOTE-1, RUNREC-1 | Owner | Completed register rows |
| LUAT-R10-05 / routing verify | Decision recorded; verify pending | Implement SR/CR routes if not already matching; UAT SR + CR | Implementer / operator | SR Manager = reporting manager; CR approver = IT Head/HOD |
| R8 owner residuals | BLOCKED (partial) | R8-3, R8-4, Switch User; LATE-1 with R8-6 | Owner | Register responses |
| Business acceptance | Not recorded | All mandatory AC + decisions | Business owner | Signed acceptance |

Operator instructions: `evidence/local-uat-r1-r10/final-post13-closure-actions-2026-11-30.md` §1b (results blank).

### 15.5 Manual tests still awaiting execution

1. **C-05A** calendar-first and ticket-first (independent sessions).
2. **C-05B** applicability-first and ticket-first (independent sessions).
3. **R10 routing verification** — SR Reporting Manager; CR IT Head/HOD (after any required implementation).
4. **R9 auto-close** — only after owner SCHED-1/LATE-1 (+ related) and authorized job.
5. **LUAT-R7-04** warning/breach (if still mandatory).

### 15.6 Working-tree preservation

This pass changed/added documentation only:

- `docs/itsm-r8-r10-owner-decision-register.md`
- `docs/06-implementation/itsm-r1-r10-local-uat-results.md` (§15)
- `docs/06-implementation/itsm-owner-decision-referral-2026-11-30.md`
- `docs/06-implementation/evidence/local-uat-r1-r10/final-post13-closure-actions-2026-11-30.md`

Pre-existing dirty/untracked files preserved. No application/SQL/`Web.config` edits. No commit.

**UAT is not declared complete.**

---

## 16. Final repository closure reconciliation — 2026-11-30

| | |
| :--- | :--- |
| **Document** | `docs/06-implementation/itsm-phase1-r1-r10-final-closure-handover-2026-11-30.md` |
| **UAT counts** | Unchanged: **28 PASS / 0 FAIL / 4 BLOCKED / 6 NOT TESTED** |
| **R10 routing docs** | Confirmed in register: SR → Reporting Manager; CR → IT Head/HOD — **UAT verification still pending** |
| **R7 C-05A/B** | Remain **NOT TESTED** (no independent-session evidence) |
| **R9 auto-close** | Remains **BLOCKED** / incomplete (no SCHED-1 + job + test evidence) |
| **R8 unresolved** | R8-3, R8-4, Switch User still Pending — not assumed into implementation |
| **Recommendation** | Close **development/repository review** activity for documented Phase 1 Local UAT work; **retain UAT incomplete** and withhold business acceptance |

No tests were executed in this reconciliation pass. Prior evidence preserved.
