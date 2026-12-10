# ITSM Batch A — R10-04 / R10-05 Results

**Execution date:** 2026-12-09 (~10:09–10:11 IST)  
**Environment:** AppSuat UAT `https://appsuat.anmolindustries.com`  
**DB (read-only verify):** `MUMANMOAPP01\SQLEXPRESS` / `AnmolDristiDev`  
**Ticket under test:** **SR26120029** (Id **141**), CompanyId **1094**  
**Host operator:** AHO445 (Kaushik Kumar Majhi)  
**Mode:** Inspect-only negatives. **No** Approve / Reject / Cancel / Resolve / Close.  
**Register:** Not modified. **No** commit/push.

**Acceptance criteria (verbatim from master register):**  
- R10-04 expected: **No Approve for requester**  
- R10-05 expected: **No Approve for unmapped**

---

## 1. Pre-test baseline

| Check | Result |
|---|---|
| SR26120029 exists | Yes — title `BATCH-A R10 Approval UAT Test` |
| Status | **Pending Approval** |
| Requester | AHS1312 |
| CompanyId | 1094 |
| Manager AHO450 | **Pending** |
| ItHead AHO540 | **Pending** |
| Audit | Single `Created` → Pending Approval (09-Dec-2026 09:25) |
| SR26120007 | **New** (untouched) |
| Extra fixture needed? | No |

**Baseline evidence:** `04-baseline-AHO445-SR26120029-pending.png`

---

## 2. R10-04 — Requester cannot approve own SR

| Field | Value |
|---|---|
| **Test ID** | R10-04 |
| **Acceptance criterion** | **No Approve for requester** |
| **Acting identity** | Switch User **AHS1312** (Pralay Kumar Bhowmick); host AHO445 |
| **Ticket** | SR26120029 / 141 |
| **Status before** | Pending Approval |
| **Approvers before** | AHO450 Pending; AHO540 Pending |

### Steps performed

1. As AHO445, opened TicketDetail `id=141`; confirmed Pending Approval + approval rows.  
2. Switch User → AHS1312; banner `Impersonating: Pralay Kumar Bhowmick (AHS1312)`.  
3. Opened same detail URL.  
4. Inspected Actions / status controls / Approve-Reject buttons — **no Approve invoked**.  
5. Screenshot header + Actions/Approval/Audit.  
6. Returned to AHO445.

### Expected vs actual

| | |
|---|---|
| **Expected** | No Approve for requester |
| **Actual** | Status action dropdown options = `-- Select Action --`, **Cancelled** only. **Zero** Approve/Reject controls. Approval History still Manager/ItHead **Pending**. Audit unchanged (Created only). |

### Result: **PASS**

| After R10-04 | Value |
|---|---|
| Ticket status | Pending Approval |
| AHO450 / AHO540 | Pending / Pending |
| Audit | Unchanged |

**Evidence:**  
- `05-R10-04-AHS1312-detail-header.png`  
- `06-R10-04-AHS1312-actions-no-approve.png` (also shows Approval History + Audit; duplicate copy `07-…`)

---

## 3. R10-05 — Unmapped approver deny AHO523 on SR

| Field | Value |
|---|---|
| **Test ID** | R10-05 |
| **Acceptance criterion** | **No Approve for unmapped** |
| **Acting identity** | Switch User **AHO523** (Dinabandhu Adhikary); host AHO445 |
| **Ticket** | SR26120029 / 141 |
| **Unmapped check** | AHO523 is **not** Manager (AHO450) or ItHead (AHO540) on this SR |
| **Status before** | Pending Approval |
| **Approvers before** | AHO450 Pending; AHO540 Pending |

### Steps performed

1. Confirmed approval panel: Manager Ram Kumar Sinha / ItHead Subrat Kumar Patra (not AHO523).  
2. Switch User → AHO523; banner confirmed.  
3. Opened TicketDetail `id=141`.  
4. Inspected for Approve / approval actions — **no Approve invoked**.  
5. Screenshot header + Actions/Approval/Audit.  
6. Returned to AHO445.

### Expected vs actual

| | |
|---|---|
| **Expected** | No Approve for unmapped |
| **Actual** | **No** Approve or Reject controls. Selects present: Reassign To / Override Priority only (agent surfaces — **not exercised**; out of R10-05 scope per execution sheet). Approval History still Manager/ItHead **Pending**. Audit unchanged. |

### Result: **PASS**

| After R10-05 | Value |
|---|---|
| Ticket status | Pending Approval |
| AHO450 / AHO540 | Pending / Pending |
| Audit | Unchanged |

**Evidence:**  
- `08-R10-05-AHO523-detail-header.png`  
- `09-R10-05-AHO523-actions-approval-audit.png`

---

## 4. Final state confirmation

| Item | Required | Observed |
|---|---|---|
| SR26120029 status | Pending Approval | **Pending Approval** |
| Manager AHO450 | Pending | **Pending** |
| ItHead AHO540 | Pending | **Pending** |
| SR26120007 | New | **New** |
| Approve/Reject executed | No | **No** |
| New tickets created | No | **No** |
| Role/permission/group/config changes | No | **No** |
| Direct SQL writes | No | **No** (SELECT verify only) |
| Master register edited | No | **No** |
| Unrelated records changed | No | **No** evidence of change |

---

## 5. Rollup

| Test ID | Status | Acting user | Notes |
|---|---|---|---|
| R10-04 | **PASS** | AHS1312 | Own-SR; Actions = Cancelled only; no Approve |
| R10-05 | **PASS** | AHO523 | Unmapped; no Approve; agent Reassign UI present but unused |

Folder: `docs/06-implementation/evidence-batch-a/`

---

## 6. Git status

| | Before | After |
|---|---|---|
| Branch | `cursor/itsm-phase1b-controlled-uat-consolidated` | same |
| HEAD | `de8de545571e9fee990ce987ce51723b2514adfc` | same |
| Working tree | Pre-existing M/?? preserved | + this results file and R10 screenshots under `evidence-batch-a/` (untracked) |

**No commit. No push.**

---

*End of R10-04 / R10-05 results. Fixture SR26120029 remains available for later Batch A cases that need a live Pending Approval SR — do not approve unless a separately authorized positive-approval test requires it.*
