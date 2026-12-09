# ITSM Batch A — Synthetic SR Fixture (R10-04 / R10-05)

**Report date:** 2026-12-09  
**Mode:** Owner-authorized creation of **exactly one** synthetic Service Request via AppSuat UI.  
**R10-04 / R10-05 test execution:** **Not performed** in this task.  
**Branch:** `cursor/itsm-phase1b-controlled-uat-consolidated`  
**HEAD:** `de8de545571e9fee990ce987ce51723b2514adfc`

---

## 1. Environment confirmation

| Item | Observed |
|---|---|
| Application | `https://appsuat.anmolindustries.com` |
| Host session | AHO445 (Kaushik Kumar Majhi) |
| SQL (read-only MCP `user-AnmolDristi-UAT-Reader`) | `MUMANMOAPP01\SQLEXPRESS` |
| Database | `AnmolDristiDev` |
| CompanyId | **1094** |
| Creation path | UI only — `ITSM/UI/CreateTicket.aspx` (no SQL INSERT/UPDATE; no forced status) |

---

## 2. Pre-creation verification

### 2.1 R10-04 / R10-05 (register, preserved)

| Test ID | Scenario | Expected result |
|---|---|---|
| R10-04 | Requester cannot approve own SR | **No Approve for requester** |
| R10-05 | Unmapped approver deny AHO523 on SR | **No Approve for unmapped** |

### 2.2 Identities (read-only DB + UI)

| Code | Name | Status | CompanyId | Role in fixture |
|---|---|---|---|---|
| AHS1312 | Pralay Kumar Bhowmick | Active | 1094 | **Requester** (Switch User create) |
| AHO450 | Ram Kumar Sinha | Active | 1094 | Manager approver via `ReportingManagerCode` of AHS1312 |
| AHO540 | Subrat Kumar Patra | Active | 1094 | IT Head from `itsm.MST_ApprovalConfiguration` (`IsActive=1`) |
| AHO523 | Dinabandhu Adhikary | Active | 1094 | R10-05 unmapped actor (not Manager / not ItHead on this SR) |
| AHO445 | Kaushik Kumar Majhi | Active | 1094 | Switch User host |

**Workflow config:** `MST_RequestType` Service Request requires Manager + IT Head approval → normal create seeds **Pending Approval**.

### 2.3 SR26120007

| Ticket | Id | Status | Action |
|---|---|---|---|
| SR26120007 | 90 | **New** | **Not modified** (invalid approval fixture) |

### 2.4 Existing Pending Approval SRs / duplication check

Read-only search found several Pending Approval SRs (including aged `SR26110012` with requester AHS1312 / Manager AHO450 / ItHead AHO540 still Pending).  

**No** ticket with title containing `BATCH-A R10` existed.

**Disposition:** Owner authorized a **controlled** Batch A fixture with title `BATCH-A R10 Approval UAT Test`. Existing leftovers were **not** reused so R10-04/R10-05 run against a clearly labeled, newly created Pending Approval SR. One new SR only.

---

## 3. Fixture creation (UI)

| Step | Action | Result |
|---|---|---|
| 1 | Switch User → AHS1312 (Active) | Impersonation banner confirmed |
| 2 | Open Create Ticket | Form loaded |
| 3 | Request type **SR - Service Request** | Selected (`RequestTypeId=2`) |
| 4 | Category **Software** → **Other Applications** → **Password Reset** | Selected |
| 5 | Impact **Low** / Urgency **Low** | Selected (`ImpactId=1`, `UrgencyId=1`) |
| 6 | Title | `BATCH-A R10 Approval UAT Test` |
| 7 | Description | Non-confidential Batch A UAT note (see ticket) |
| 8 | Submit Create Ticket | Redirect to detail `id=141` |

**Not done:** Approve / Reject / Cancel / Resolve / Close / Delete. No second ticket. No role/group/permission changes.

---

## 4. Fixture identity

| Field | Value |
|---|---|
| **Ticket number** | **SR26120029** |
| **Database Id** | **141** |
| **Title** | BATCH-A R10 Approval UAT Test |
| **Request type** | SR - Service Request |
| **Requester** | AHS1312 — Pralay Kumar Bhowmick |
| **Branch (UI)** | Sales East |
| **CompanyId** | 1094 |
| **Category path** | Software > Other Applications > Password Reset |
| **Assignee** | Unassigned |
| **Initial / current status** | **Pending Approval** |
| **Created** | 09-Dec-2026 09:25 (UI) |

---

## 5. Approval routing evidence

| Level | Approver (UI) | Code (DB) | ApprovalStatus |
|---|---|---|---|
| Manager | Ram Kumar Sinha | **AHO450** | **Pending** |
| ItHead | Subrat Kumar Patra | **AHO540** | **Pending** |

Reached Pending Approval via normal create workflow (audit `Created` → `Pending Approval`). No manual status write.

**R10 readiness:**

| Test | Identity | Why ready |
|---|---|---|
| R10-04 | AHS1312 | Requester of this SR; must show **no Approve** |
| R10-05 | AHO523 | Not in approval rows; must show **no Approve** |

---

## 6. Audit evidence (UI)

| When | Action | Actor | From | To | Detail |
|---|---|---|---|---|---|
| 09-Dec-2026 09:25 | Created | Pralay Kumar Bhowmick | (blank) | Pending Approval | SR26120029 |

---

## 7. Screenshots

| File | Content |
|---|---|
| `01-switch-user-search-AHS1312.png` | Switch User search AHS1312 Active |
| `02-SR26120029-detail-pending-approval.png` | Detail header: SR26120029, Pending Approval, title, requester |
| `03-SR26120029-approval-history-audit.png` | Approval History (Manager/ItHead Pending) + Audit Trail Created |

Folder: `docs/06-implementation/evidence-batch-a/`

---

## 8. Final state

| Item | State |
|---|---|
| SR26120029 / id 141 | **Pending Approval** — ready for controlled R10-04 / R10-05 |
| Approvals | Manager AHO450 Pending; ItHead AHO540 Pending |
| SR26120007 | Still **New** (untouched) |
| Operator session | Returned to **AHO445** after create |
| Tickets created this task | **Exactly one** |

---

## 9. Boundaries / non-changes

| Boundary | Confirmed |
|---|---|
| Exactly one synthetic SR | Yes |
| No change to SR26120007 | Yes |
| No production changes | Yes (AppSuat UAT only) |
| No role / permission / group membership changes | Yes |
| No direct SQL writes | Yes (SELECT verification only) |
| No source / config / register edits | Yes |
| No R10-04 / R10-05 execution | Yes |
| No approve/reject/cancel/resolve/close/delete on fixture | Yes |
| No commit / push | Yes |
| Pre-existing dirty/untracked preserved | Yes |

---

## 10. Deviations / blockers

| Item | Note |
|---|---|
| Aged Pending SRs exist | Documented; not reused (no `BATCH-A R10` title; owner authorized dedicated fixture) |
| Blockers preventing create | **None** |
| R10 execution | Deferred to separately authorized Batch A run |

---

## 11. Git status (this task)

| | Before | After |
|---|---|---|
| Branch | `cursor/itsm-phase1b-controlled-uat-consolidated` | same |
| HEAD | `de8de545571e9fee990ce987ce51723b2514adfc` | same |
| Working tree | Pre-existing M/?? preserved | + `docs/06-implementation/evidence-batch-a/` (untracked) |

---

*End of Batch A synthetic SR fixture report. Next authorized step: execute R10-04 / R10-05 against **SR26120029** (id 141) only — do not approve the fixture during those negatives.*
