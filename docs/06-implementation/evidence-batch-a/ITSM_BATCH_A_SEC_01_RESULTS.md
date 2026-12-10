# ITSM Batch A — SEC-01 Results

**Report date:** 2026-12-09 (~10:15 IST)  
**Environment:** AppSuat UAT; owner-confirmed DB `MUMANMOAPP01\SQLEXPRESS` / `AnmolDristiDev`  
**Own CompanyId:** **1094**  
**Branch / HEAD:** `cursor/itsm-phase1b-controlled-uat-consolidated` / `de8de545571e9fee990ce987ce51723b2514adfc`  
**Mode:** Pre-execution verification only. **SEC-01 UI access attempt not started.**  
**Not started this task:** AUTH-06, AUTH-04. AUTH1-03 remains separately blocked.

---

## 1. Exact acceptance criterion (preserved)

| Source | Value |
|---|---|
| Register Test ID | **SEC-01** |
| Requirement | SECURITY |
| Scenario | **Cross-company/branch deny matrix** |
| Expected result (verbatim) | **Deny unauthorized access** |
| Register status (historical) | NOT TESTED |
| Administrator / effective | AHO445 / various |

### Batch A sheet scoped procedure (quoted intent)

| Item | Sheet value |
|---|---|
| Objective (scoped) | Deny unauthorized access to a **non-permitted / out-of-branch** ticket for a Corp East agent |
| Actor | AHO445 → Switch User **AHO523** (Corp East) |
| Pass (scoped) | Unauthorized access denied (no detail **or** detail without unauthorized mutating controls) |
| Partial | Same-company branch deny done; **cross-company not run** |
| Full matrix | Deferred until other-company identity + optional DBA proof |
| Company context | Scoped path stays **same-company** unless owner supplies second-company identity |

### This task’s additional gate (§4)

Before testing, the authorized task requires verification that the **target resource belongs to a different company**, and stops if no suitable target exists (no ticket creation / access-config changes).

---

## 2. Controlled identity / target selection

### 2.1 Minimum company-boundary probe (read-only)

| Query intent | Result |
|---|---|
| Tickets grouped by `CompanyId` | **Only CompanyId 1094** — **138** tickets |
| Tickets with `CompanyId <> 1094` | **None** |

No second-company ticket/resource exists in the confirmed AppSuat UAT database. Establishing that fact used only the aggregate `CompanyId` distribution — **no** enumeration of other-company ticket numbers (none present).

### 2.2 Candidate actor (sheet-named; not used)

| Code | Status | CompanyId | Notes |
|---|---|---|---|
| AHO523 | Active | 1094 | Corp East agent named for **scoped same-company** branch deny in Batch A sheet |

Not switched / not used — this run’s §4 different-company target prerequisite failed first.

### 2.3 Same-company non-permitted ticket (sheet pattern; **not** a different-company target)

| Ticket | Id | CompanyId | BranchId | Status | Why noted |
|---|---|---|---|---|---|
| IR26120011 | 94 | **1094** | 11 (`Sales East` per `MST_Branch.Branch_Description`) | New | Prior pack Sales East IR for **same-company** branch-scoped deny — **same CompanyId as actor** |

This ticket **does not** satisfy “target belongs to a different company.”

### 2.4 Exclusions

| Item | Disposition |
|---|---|
| AHO445 / AHO364 as AUTH1-03 substitutes | Not used (AUTH1-03 remains blocked separately) |
| Create other-company ticket / alter access | Forbidden — not done |
| Explore unrelated companies/users/attachments | Not done |

---

## 3. Selected identity and target

| Selection | Result |
|---|---|
| Acting identity for SEC-01 this run | **None selected** |
| Target resource (different company) | **None available** |

**Hard stop:** Missing prerequisite — no approved different-company target resource in AppSuat UAT DB.

---

## 4. Steps performed

1. Read register SEC-01, post–Gate 1 plan, Batch A execution sheet §7.4.  
2. Read-only confirm ticket `CompanyId` population = **1094 only**.  
3. Confirm AHO523 Active / 1094 (sheet actor).  
4. Confirm IR26120011 exists but is **same company** (BranchId 11 Sales East).  
5. **Stop** — no Switch User, no TicketDetail open for SEC-01, no cross-company URL probe.

---

## 5. Expected versus actual

| | |
|---|---|
| **Expected (register)** | Deny unauthorized access |
| **Actual this run** | Prerequisite unmet; documented SEC-01 action path **not executed** |
| **Status** | **BLOCKED** |

**Conflict notice (additive, unresolved):**  
- Batch A sheet allows a **same-company** out-of-branch scoped attempt (would score PARTIAL vs full cross-company matrix).  
- This task §4 requires a **different-company** target before execution.  
- Both remain recorded; **this run follows the stricter task gate** and does not substitute the branch-only path without owner re-authorization that waives §4.3.

---

## 6. Unauthorized access / state change

| Check | Result |
|---|---|
| Other-company ticket detail opened | **No** (none exist) |
| Same-company ticket opened for SEC-01 | **No** |
| Resource modified | **No** |
| Roles / permissions / groups / config | **No** |
| Tickets created | **No** |
| Direct SQL writes | **No** |
| Register / source edits | **No** |

---

## 7. Evidence

| Artefact | Content |
|---|---|
| This report | Full blocker + verification tables |
| UI screenshots | **None** — no SEC-01 UI attempt (avoids unnecessary ticket disclosure) |
| Read-only DB | CompanyId distribution; AHO523; IR26120011 existence check |

Folder: `docs/06-implementation/evidence-batch-a/`

---

## 8. Owner unblock options (decision pending — not inferred)

1. **Authorize Batch A sheet scoped path only** (AHO523 → existing same-company non-permitted ticket e.g. IR26120011): expect PARTIAL vs full cross-company matrix.  
2. **Supply / approve** a genuine other-company ticket or identity fixture in AppSuat UAT (without this agent creating it under prior forbid).  
3. **Waive** SEC-01 cross-company portion and close scoped branch deny under a separate authorized run.

---

## 9. Git status

| | Before | After |
|---|---|---|
| Branch | `cursor/itsm-phase1b-controlled-uat-consolidated` | same |
| HEAD | `de8de545571e9fee990ce987ce51723b2514adfc` | same |
| Working tree | Pre-existing M/?? preserved | + this results file (untracked) |

**No commit. No push.**

---

*End of SEC-01 results. AUTH-06 / AUTH-04 not started.*
