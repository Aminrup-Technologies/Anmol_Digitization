# ITSM Batch A — AUTH1-03 Results

**Report date:** 2026-12-09 (~10:24 IST)  
**Environment:** AppSuat UAT; DB `MUMANMOAPP01\SQLEXPRESS` / `AnmolDristiDev` / CompanyId **1094**  
**Branch / HEAD:** `cursor/itsm-phase1b-controlled-uat-consolidated` / `de8de545571e9fee990ce987ce51723b2514adfc`  
**Candidate (owner-named):** **AHO526**  
**Mode:** Mandatory pre-test verification → **hard stop**. Documented AUTH1-03 UI matrix **not executed**.  
**Not started:** AUTH-04, SEC-01. No identity substitution.

**Additive notice:** An earlier 2026-12-09 attempt with AHO445/AHO364 was also BLOCKED (no qualifying persona). This report supersedes that attempt for the AHO526 candidate.

---

## 1. Exact acceptance criterion

| Source | Value |
|---|---|
| Test ID | **AUTH1-03** |
| Scenario | **Pure non-agent approver persona** |
| Expected result (verbatim) | **Approver without Agent menus** |
| Sheet Pass | Approver surfaces present as mapped; **Agent** menus/actions absent |
| Sheet Fail | Agent menus/actions present while claiming pure non-agent |
| Sheet steps | Switch User → capture Home/ITSM menus → Ticket Queue/Create → open mapped Pending Approval SR read-only if available (Approve if mapped) → screenshot → return host |

Owner named replacement identity for this run: **AHO526** (not AHO450).

---

## 2. Candidate identity and verified eligibility — AHO526

| # | Prerequisite | Result | Evidence |
|---|---|---|---|
| 1 | Active + CompanyId 1094 | **PASS** | `MST_UserMaster`: Rituparna Chakraborty; Active; CompanyId **1094** |
| 2 | Required **approver mapping** for AUTH1-03 | **FAIL** | See §2.1 |
| 3 | Does **not** hold `ITSM_Agent` | **PASS** | HoldsItsmAgent = **N** |
| 4 | Does **not** hold `ITSMAdmin` or SuperAdmin | **PASS** | HoldsItsmAdminOrSuper = **N** |
| 5 | No other role invalidating pure non-Agent / non-Admin ITSM persona | **PASS** (ITSM surface) | Roles only: `QualityDataSubmitter`, `QualityDataViewer`, `VMS_Host` — no ITSM Agent/Admin |
| 6 | Criterion/procedure located | **PASS** | Register + Batch A sheet §7.3 |

### 2.1 Approver mapping detail (prerequisite 2)

| Check | Result |
|---|---|
| Rows in `itsm.TicketApprovals` where `ApproverCode = AHO526` | **0** |
| Active employees with `ReportingManagerCode = AHO526` (CompanyId 1094) | **0** |
| Active `MST_ApprovalConfiguration.ItHeadApproverCode` | **AHO540** (not AHO526) |
| Can be Manager approver on a new SR via reporting line | **No** (nobody reports to AHO526) |
| Can be ItHead via config | **No** |

Without Manager/ItHead mapping, AUTH1-03 cannot demonstrate “**Approver** surfaces present as mapped” / Approve on a mapped Pending Approval SR. Role shape alone is insufficient (owner instruction: do not PASS on role config alone; UI test required — but UI test is not entered when mapping prerequisite fails).

---

## 3. Selected identity

**None for execution.** AHO526 fails prerequisite 2. No substitute used.

---

## 4. Steps performed

1. Read register AUTH1-03 + Batch A sheet §7.3.  
2. Read-only verified AHO526 Active / 1094 / roles / Agent+Admin absence.  
3. Read-only verified TicketApprovals, reporting subordinates, ItHead config.  
4. **Stopped** — no Switch User to AHO526; no ITSM menu capture; no ticket open; no Approve attempt.

---

## 5. Expected versus actual

| | |
|---|---|
| **Expected (criterion)** | Approver without Agent menus |
| **Actual this run** | Eligibility incomplete; documented UI test **not run** |
| **Status** | **BLOCKED** |

---

## 6. Screenshots

| File | Content |
|---|---|
| *(none this run)* | UI matrix not started after mapping failure |

Prior unrelated AUTH1-03 screenshots (`10`–`11`) remain from the AHO445/AHO364 blocker run and are **not** evidence for AHO526.

---

## 7. Unauthorized / unrelated changes

| Check | Result |
|---|---|
| Roles / permissions / approver mapping / groups | **No** |
| Tickets created/modified | **No** |
| Direct SQL writes | **No** |
| Source / config / register | **No** |
| Commit / push | **No** |

---

## 8. Owner unblock (pending — not inferred)

Provide a CompanyId 1094 Active identity that:

1. Has **no** `ITSM_Agent` / `ITSMAdmin` / SuperAdmin, and  
2. Has a real ITSM **approver mapping** (Manager via reporting line and/or pending TicketApprovals / ItHead config),  

then re-authorize AUTH1-03 UI execution. Do not ask this agent to grant roles or invent mappings.

---

## 9. Git status

| | Before | After |
|---|---|---|
| Branch | `cursor/itsm-phase1b-controlled-uat-consolidated` | same |
| HEAD | `de8de545571e9fee990ce987ce51723b2514adfc` | same |
| Working tree | Pre-existing M/?? preserved | This results file updated (untracked under `evidence-batch-a/`) |

**No commit. No push.**

---

*End of AUTH1-03 results (AHO526 BLOCKED on missing approver mapping).*
