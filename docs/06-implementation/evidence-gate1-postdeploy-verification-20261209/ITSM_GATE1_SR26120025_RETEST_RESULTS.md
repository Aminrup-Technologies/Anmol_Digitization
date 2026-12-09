# ITSM Gate 1 — G1-SR25 Retest Results (SR26120025)

**Execution window (IST):** 2026-12-09 ~08:47–08:53  
**Application:** AppSuat UAT — `https://appsuat.anmolindustries.com`  
**Owner-confirmed SQL:** `MUMANMOAPP01\SQLEXPRESS` / `AnmolDristiDev` / CompanyId **1094**  
**Operator host:** AHO445 (Kaushik Kumar Majhi) via interactive login  
**Mode:** Controlled UI workflow only for mutations. Identity/tenant reads via SELECT. No role/membership/schema/source/register changes. No commit/push.

**Overall:** G1-SR25-01…07 executed under owner authorization. Results below use **PASS / FAIL / BLOCKED / NOT TESTED** from observed evidence only.

---

## 1. Pre-execution verification

Source: `g1-sr25-preexecution-verification.md` + live SELECT refresh before mutation.

| Check | Result |
|---|---|
| SR26120025 exists, Id=133, CompanyId=1094 | **PASS** |
| Pre state | In Progress (StatusId 3), P1 - Critical, Assignee **AHO456**, Requester AHO343, SupportGroupId **NULL** |
| AHO489 Active + Company 1094 + `ITSM_Agent` | **PASS** |
| AHO445 Active + Company 1094 + **no** `ITSM_Agent` (has ITSMAdmin) | **PASS** |
| AHO523 Active TL of Local UAT Gap R6 Group (company 1094) | **PASS** |
| AHO450 not used as negative | Honoured (holds `ITSM_Agent`) |
| AppSuat UI reachable; session AHO445 | **PASS** (after operator login) |

### Pre-execution audit (TicketId 133) — 5 rows

| AuditId | ActionType | Old → New | Actor | When |
|---|---|---|---|---|
| 380 | Created | → Pending Approval | AHO343 | 08-Dec 14:42 |
| 381 | Approval | Pending → Approved (partial) | AHO305 | 08-Dec 14:44 |
| 382 | Approval | Pending → Approved | AHO540 | 08-Dec 14:45 |
| 383 | StatusChange | Pending Approval → In Progress | AHO540 | 08-Dec 14:45 |
| 384 | Reassignment | AHO489 → AHO456 | AHO489 | 08-Dec 14:47 |

---

## 2. Actions performed

| # | Action | Actor (effective) | Outcome |
|---|---|---|---|
| 1 | Login AppSuat | AHO445 | Session established (operator) |
| 2 | Switch User → AHO456 | Host AHO445 | Impersonation banner confirmed |
| 3 | Open `TicketDetail.aspx?id=133` | AHO456 | Pre-baseline: Assignee Nabarun Basu |
| 4 | UI Reassign → **AHO489** reason `G1-SR25 re-baseline…` | AHO456 | Succeeded; audit **417** |
| 5 | Return → Switch User → AHO489 | Host AHO445 | Impersonation confirmed |
| 6 | Inspect reassign picker | AHO489 | **AHO445 / AHO364 absent** (11 eligible agents only) |
| 7 | Forged postback attempt assign **AHO445** | AHO489 | Page **Request not accepted**; no DB change |
| 8 | My Queue as AHO489 | AHO489 | SR26120025 visible (5 tickets) |
| 9 | Ticket Detail Actions as AHO489 | AHO489 | Status / Reassign / Override present |
| 10 | My Queue as AHO445 | AHO445 | SR26120025 **not** listed |
| 11 | Switch User → AHO523; open ticket | AHO523 | Detail visible; **no** Actions / Take ownership / Reassign |

No direct SQL `UPDATE` of tickets. No role or support-group membership changes. No unrelated tickets mutated.

---

## 3. Before / after ticket state

| Field | Before | After |
|---|---|---|
| AssigneeCode | AHO456 | **AHO489** |
| SupportGroupId | NULL | NULL |
| StatusId | 3 (In Progress) | 3 (In Progress) |
| CompanyId | 1094 | 1094 |
| RequesterCode | AHO343 | AHO343 |
| Audit rows | 5 | **6** (added Id 417 only) |

---

## 4. Audit verification

| AuditId | ActionType | Old → New | Detail | Actor | When (observed) |
|---|---|---|---|---|---|
| 380–384 | (historical) | unchanged | preserved | — | 08-Dec-2026 |
| **417** | Reassignment | AHO456 → AHO489 | G1-SR25 re-baseline to eligible ITSM Agent AHO489 | AHO456 | 09-Dec-2026 08:50:28 |

- Historical rows **not** deleted or rewritten.  
- **No** audit row for the rejected/forged AHO445 attempt (implementation limitation; rejection still evidenced by UI + unchanged assignee).

UI Audit Trail (as AHO489) matched DB: newest row Reassignment AHO456→AHO489 with G1-SR25 detail.

---

## 5. Test-by-test results

| Test ID | Expected (brief) | Actual | Result |
|---|---|---|---|
| **G1-SR25-01** | Assign / confirm eligible Agent | Re-baseline UI reassignment AHO456→AHO489 succeeded; assignee Anindita Dam; group-less preserved; audit 417 | **PASS** |
| **G1-SR25-02** | Reject reassignment to ineligible (no `ITSM_Agent`) | (a) Picker excludes AHO445/AHO364; (b) forged AHO445 submit → title `ITSM \| Request not accepted`, text “No changes were made” | **PASS** |
| **G1-SR25-03** | Eligible assignee unchanged after 02 | DB AssigneeCode remains AHO489; AuditCount remains 6; latest audit still 417 | **PASS** |
| **G1-SR25-04** | My Queue shows ticket for eligible assignee | As AHO489, My Queue lists **SR26120025** (5 ticket(s)) | **PASS** |
| **G1-SR25-05** | Detail + agent actions | As AHO489, detail opens; Actions: Status / Reassign / Override Priority | **PASS** |
| **G1-SR25-06** | Group Lead on group-less ticket: no group claim / group-assign | As AHO523, detail opens; **no** Actions panel, **no** Take ownership, **no** Reassign | **PASS** |
| **G1-SR25-07** | Audit trail for successful transitions; rejection per implementation | Successful reassignment audited (417); rejection **not** audited — recorded as limitation | **PASS** (with limitation note) |

### Phase 4 supplementary observations

| Check | Actual | Classification |
|---|---|---|
| AHO445 My Queue lacks SR26120025 | True (2 tickets: IR26120016, IR26120028 only) | Supports ineligible non-assignee isolation |
| AHO445 has other My Queue tickets despite no `ITSM_Agent` | Observed (separate tickets) | Out of G1-SR25 scope; not used to weaken 02 |
| Business toast “Target must be an eligible ITSM Agent” | **Not observed** on forged attempt (ASP.NET invalid page data path instead) | Deviation — see §7 |

---

## 6. Screenshots and evidence paths

Folder: `docs/06-implementation/evidence-gate1-postdeploy-verification-20261209/screenshots-g1-sr25/`

| File | Content |
|---|---|
| `01-home-AHO445.png` | Operator home AHO445 |
| `02-pre-rebaseline-AHO456-SR26120025.png` | Impersonating AHO456; assignee Nabarun Basu |
| `03-post-rebaseline-assignee-check.png` | Post-return / session evidence |
| `04-AHO489-assignee-detail.png` | Impersonating AHO489; assignee Anindita Dam |
| `05-negative-reassign-rejected.png` | Capture around negative attempt (see §7 if UI race) |
| `06-AHO489-MyQueue-SR26120025.png` | My Queue with SR26120025 |
| `07-AHO445-MyQueue-no-SR26120025.png` | AHO445 My Queue without SR26120025 |
| `08-AHO523-Lead-no-actions.png` | AHO523 detail; no Actions |

Also: `g1-sr25-preexecution-verification.md`

---

## 7. Deviations / limitations

1. **Negative rejection UX:** Primary Gate 1 control observed is **picker exclusion** of non-agents. Forged option postback was rejected via **“Request not accepted / page data was not valid / No changes were made”**, not the BLL message `Target must be an eligible ITSM Agent.`  
2. **Rejected attempt not audited** — expected possible per preflight; recorded as implementation limitation under G1-SR25-07.  
3. **Environment pairing:** Owner confirmed AppSuat UI uses `MUMANMOAPP01\SQLEXPRESS` / `AnmolDristiDev`. Results are for that pairing; do not re-label as a different production SQL host without owner confirmation.  
4. Screenshot `05` may have raced with reload navigation; authoritative rejection evidence is the live accessibility snapshot (page title + “No changes were made”) plus DB assignee/audit unchanged.

---

## 8. Change-control confirmation

| Check | Result |
|---|---|
| Production changes | No |
| Unrelated tickets changed | No |
| Roles / support-group memberships | No |
| Synthetic incident created | No |
| Schema / migrations / source | No |
| Historical audit deleted/rewritten | No |
| Master UAT register | No |
| Commit / push | No |
| Pre-existing dirty/untracked files | Preserved |
| Ticket mutation | **Only** authorized UI reassignment SR26120025 AHO456→AHO489 |

---

## 9. Git status

| Item | Value |
|---|---|
| Branch | `cursor/itsm-phase1b-controlled-uat-consolidated` |
| HEAD | `de8de545571e9fee990ce987ce51723b2514adfc` |
| Working tree | Pre-existing M/?? retained; new untracked evidence under `docs/06-implementation/evidence-gate1-postdeploy-verification-20261209/` |

---

*End of G1-SR25 retest results. No Phase 1B / UAT-complete declaration. G1-IR29 not executed in this run.*
