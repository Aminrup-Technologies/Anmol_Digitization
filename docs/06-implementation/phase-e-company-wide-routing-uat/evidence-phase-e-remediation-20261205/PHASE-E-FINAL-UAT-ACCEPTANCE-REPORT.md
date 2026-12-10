# Phase E — Final UAT Acceptance Report (Consolidated)

| Field | Value |
|---|---|
| Prepared | 2026-12-05 |
| Updated | 2026-12-05 — owner **qualified acceptance** under FreeBuff conditions **C1–C5** |
| Mode | Read-only consolidation + recording of **owner decisions** |
| Branch | `cursor/itsm-phase1b-controlled-uat-consolidated` |
| HEAD | `c61f1e867331678d4f12b7831d06cd7bfa526064` |
| Formal checklist | `…/evidence-phase-e-formal-ir-sr-uat-prep-20261204-191813/TESTER-CHECKLIST-IR-SR.md` |
| Live session pack | `…/evidence-phase-e-appsuat-uat-session-20261205-043851/` |
| Remediation pack | This directory (`evidence-phase-e-remediation-20261205/`) |
| Owner decision register (C1–C5) | `OWNER-DECISION-QUALIFIED-UAT-ACCEPTANCE-C1-C5.md` |
| SQL / Appsuat / IIS / deploy this report | **None** |
| Historical evidence files | **Not modified** (additive updates only in this remediation pack) |

### Evidence-class legend (used throughout)

| Class | Meaning |
|---|---|
| **Live** | Observed Appsuat formal UAT execution (screenshots / case packs) |
| **Impl** | Implementation / unit-test / source verification (not Appsuat UAT PASS) |
| **Qualify** | Evidence-quality limitation that narrows what PASS means |
| **Owner** | Owner decision, waiver, or acceptance of qualified/PARTIAL scope |

Do **not** collapse **NOT TESTED**, **PARTIAL**, or **qualified PASS** into unqualified **PASS**.

---

## 1. Executive result (owner decision)

**Owner has approved qualified Phase E UAT acceptance under all five FreeBuff final-review conditions C1–C5.**

Overall status: **QUALIFIED UAT ACCEPTED** — **not** unqualified Phase E closure and **not** production Go-Live readiness (**C5**).

Supporting picture (unchanged case truths):

- Formal live IR/SR cases that were executed largely **PASS** (with UI qualifications on UAT-03/05 and review-artifact gaps on UAT-08/09).
- Owner waivers **D2 / D3 / D5** leave UAT-06 / UAT-04 / UAT-12 as **NOT TESTED** (**C2**) — not live PASS.
- **UAT-15** / **UAT-16** remain **qualified, owner-accepted PASS** with all documented limitations (**C3**).
- **UAT-14 remains PARTIAL** (**C1**) — audit attribution EmpCode UI gap; reopen unevidenced; dedicated capture set incomplete.
- FreeBuff **independent written sign-off artifacts** for live UAT remain largely **absent** from the repository (residual review debt; does not upgrade case statuses).
- FreeBuff remediation (P-1/P-2/P-3/PA) remains **local-only**, **uncommitted**, **undeployed**, **outside this UAT acceptance scope** (**C4**).
- FreeBuff finding **R-1** (deployment provenance): clean-publish SHA **`343BDBC4…`** retained locally and owner-verified for Appsuat bin per smoke/prep records; **independent agent re-hash** and **runtime worker-process load proof** remain gaps (not converted to Go-Live readiness).

Exact C1–C5 text and sign-off: `OWNER-DECISION-QUALIFIED-UAT-ACCEPTANCE-C1-C5.md`.

---

## 2. Owner decisions recorded in this report

| Decision | Status | Effect |
|---|---|---|
| **C1–C5 qualified UAT acceptance** | **ADOPTED** (2026-12-05) | Qualified Phase E UAT accepted; see register |
| **C1** | **ADOPTED** | UAT-14 stays **PARTIAL** |
| **C2** | **ADOPTED** | UAT-04 / 06 / 12 stay **NOT TESTED** (D3 / D2 / D5) |
| **C3** | **ADOPTED** | UAT-15 / UAT-16 stay **qualified, owner-accepted PASS** with all limitations |
| **C4** | **ADOPTED** | P-1/P-2/P-3 outside this UAT acceptance scope (local / uncommitted / undeployed) |
| **C5** | **ADOPTED** | No unqualified closure; no production Go-Live readiness claim |
| **D2** (Fail Create superseded; keep Group 3 default) | **ADOPTED** (prior) | Underpins C2 for UAT-06 |
| **D3** (accept OD-05 Option A + Option B tests; no live dual-map) | **ADOPTED** (prior) | Underpins C2 for UAT-04 |
| **D5 Option C** (code + unit tests; no live cross-company UI) | **ADOPTED** (prior) | Underpins C2 for UAT-12; feeds UAT-15 denial waiver under C3 |
| **D1 / D4 / D6** | **OPEN** (observational / doc hygiene) | Not decided by C1–C5 |

---

## 3. Consolidated UAT-01 … UAT-16 matrix

Statuses preserve live execution outcomes. Columns distinguish Live / Impl / Qualify / Owner.

| Case | Live execution status | Implementation / prior evidence | Qualification / limitation | Owner acceptance | Formal disposition for this report |
|---|---|---|---|---|---|
| **UAT-01** | **PASS** — IR26120018 → AHS1767 | — | EmpCode via Switch User search corroboration | — | **PASS** |
| **UAT-02** | **PASS** — IR26120019 → AHO523 | — | — | — | **PASS** |
| **UAT-03** | **PASS — UI evidence qualification** — SR26120014 Pending Approval / Unassigned; Group 1 queue | — | `SupportGroupId` numeric **not** on Ticket Detail UI | — | **PASS (UI-qualified)** |
| **UAT-04** | **NOT TESTED** | OD-05 Option A IR26120014 (localhost) + SupportGroupTests / 88 PASS quoted | Not Appsuat dual-map | **D3** | **NOT TESTED — D3** |
| **UAT-05** | **PASS — UI evidence qualification** — IR26120020 Unassigned; Group 3 path | Group 3 `IsCompanyDefault` retained (**D2**) | `SupportGroupId` **3** not on Detail UI | **D2** strategy | **PASS (UI-qualified)** |
| **UAT-06** | **NOT TESTED** | Superseded by UAT-05 while default active | True Fail Create out of scope | **D2** | **NOT TESTED — D2 superseded** |
| **UAT-07** | **PASS** — SR26120015 full approve→fulfil→close | — | SupportGroupId label UI-hidden | — | **PASS** |
| **UAT-08** | **PASS** — SR26120016 Rejected with reason | — | FreeBuff outcome artifact **not in repo** | — | **PASS (exec; FreeBuff artifact absent)** |
| **UAT-09** | **PASS** — empty reject blocked; remained Pending Approval | — | FreeBuff outcome artifact **not in repo** | — | **PASS (exec; FreeBuff artifact absent)** |
| **UAT-10** | **PASS — stopped at In Progress** — SR26120017 claim→IP | — | Resolve/Close not in this case | — | **PASS (scoped)** |
| **UAT-11** | **PASS** — IR26120021 AHO523→S522 with reason; remains New | Prior localhost IR26120013 historical only | Prefer-different-BranchId not proven | — | **PASS** |
| **UAT-12** | **NOT TESTED** | `ReassignTicket` company gate + CrossCompany* unit tests; FreeBuff cross-company pack | No Active `CompanyId ≠ 1094` fixture | **D5 Option C** | **NOT TESTED — D5** |
| **UAT-13** | **PASS** — IR26120022 Resolve→Close | — | — | — | **PASS** |
| **UAT-14** | Consolidation **PARTIAL** | Case-pack audits cover most executed transitions | Actor EmpCode UI gap; reopen unevidenced; dedicated UAT-14 set incomplete; no DB audit dump | **C1** owner acceptance of **PARTIAL** recorded (`OWNER-DECISION-QUALIFIED-UAT-ACCEPTANCE-C1-C5.md`) | **PARTIAL** |
| **UAT-15** | Positive UI banners + queues; live cross-tenant denial **absent** | Src/Unit under D5; baseline Other=0 quoted | Banner name-only (not numeric 1094); no live negative | **Owner-accepted PASS with limitations** (this task) | **PASS (owner-accepted, limited)** |
| **UAT-16** | Baseline **32** retained; after **32** conversation-reported | Predicates accepted equivalent per Track A | `sa`/`dbo`; no SQL log; Group 1 spot-check waived; **not** independently verified zero-change | **Track A accepted** (this task) | **PASS (qualified, owner-accepted)** |

Session tickets (formal): IR26120018–22, SR26120014–17 (nine). CR excluded. Session window ~2026-12-05 04:41–10:32 IST.

---

## 4. Case detail notes (high-signal)

### 4.1 Live PASS with qualifications (preserve wording)

- **UAT-03 / UAT-05:** PASS rests on taxonomy + unassigned + group-queue corroboration because SupportGroupId is not rendered on Ticket Detail.
- **UAT-08 / UAT-09:** Live execution PASS; independent FreeBuff written outcomes **not retained** in Git (`FREEBUFF-REVIEW-EVIDENCE-INDEX.md` §E).
- **UAT-10:** Intentionally stopped at In Progress.
- **UAT-11:** Reassignment completed; ticket left New.

### 4.2 NOT TESTED (owner waivers — do not relabel PASS)

| Case | Waiver | Accepted substitute (class) |
|---|---|---|
| UAT-04 | D3 | Impl: localhost OD-05 Option A + unit suite (quoted) |
| UAT-06 | D2 | Live UAT-05 covers unmapped leaf under active default |
| UAT-12 | D5 Option C | Impl: source + SupportGroupTests CrossCompany* |

---

## 5. UAT-14 / UAT-15 / UAT-16 — acceptance detail

### 5.1 UAT-14 — remains PARTIAL

Source: `UAT-14-AUDIT-EVIDENCE-ASSESSMENT.md`.

| Topic | Finding | Class |
|---|---|---|
| Executed transitions | Created / Approval / Rejection / claim & peer Reassignment / StatusChange (Resolve/Close) evidenced in UI + case packs | Live |
| Dedicated `UAT-14-*.png` set | Only IR26120018–20, SR26120014; other tickets use case-pack audits | Qualify |
| **Audit actor attribution** | UI binds **ActorName** only; EmpCode not on audit grid; codes via From/To, Switch User banner, or case packs | Qualify |
| Switch User | Audits attribute to impersonated `WORKMAN`; original admin not on `TicketAuditLog` | Src / Qualify |
| **Reopen evidence** | Resolved→In Progress **not** executed in formal UAT-01–13; no Appsuat reopen audit | Missing Live |
| DB audit extract | None for this consolidation | Missing |
| Disposition | **PARTIAL** — not upgraded to PASS by this acceptance task | — |

### 5.2 UAT-15 — owner-accepted PASS with documented limitations

Source: `UAT-15-TENANT-ISOLATION-ASSESSMENT.md` + owner confirmation in this task.

| Topic | Status |
|---|---|
| Same-company visibility / TENANT banners | Live positive evidence **accepted** |
| Cross-company live UI denial | **Not** live-proven; covered by **D5** Src/Unit (same standard as UAT-12) |
| Numeric CompanyId **1094** on UI badge | **Not** shown when company name resolves (`FormatTenantBadge`); case/DB quotes remain quoted |
| Queue screenshots | Branding / same-tenant queues — **not** standalone CompanyId-boundary proof |
| Formal disposition | **PASS (owner-accepted, limited)** |
| UAT-12 | Remains **NOT TESTED** live — **not** relabeled PASS |

### 5.3 UAT-16 — qualified, owner-accepted PASS (Track A)

Owner decision confirmed: **Track A accepted**. Formal disposition:

**PASS (qualified, owner-accepted)**

**Explicit limitations (mandatory — do not omit):**

1. After-count of **32** was reported using privileged **`sa` / `dbo`**, **not** the least-privilege UAT reader (`user-AnmolDristi-UAT-Reader`).
2. Baseline and after-count predicates are **accepted as equivalent** for this UAT (owner Track A).
3. After-count **SQL log** and exact execution **timestamp** are **unavailable**.
4. Group 1 historical-ticket after-count spot-check is **waived**.
5. Do **not** describe **32 → 32** as an **independently verified** zero-change result.

Baseline: `uat-db-baseline-snapshot.md` (2026-12-04 ~19:18 IST; server `MUMANMOAPP01\SQLEXPRESS`; DB `AnmolDristiDev`; reader MCP).  
After-count: conversation → `UAT-16-orphan-after-count.md` (CompanyId **1094**; blank-assignee + `SupportGroupId IS NULL`).

---

## 6. Deployment / R-1 provenance and runtime qualification

FreeBuff finding **R-1** here means **deployment DLL provenance** (not design decision “R-1 IT HOD default,” which was separately owner-confirmed earlier).

### 6.1 Retained hash chain (local / package)

| Step | Evidence | SHA-256 |
|---|---|---|
| Source commit | HEAD `c61f1e8…` | — |
| Clean isolated Release + publish | `evidence-phase-e-clean-publish-20261204-183747/` (`dll-comparison.txt`, artifacts) | **`343BDBC44D2FD512E3BFD8A5BC1DCDBCF63BF35A8D90BB1A7C4E5DD6AF7F297F`** |
| Byte-identical build↔publish | Same pack | Yes |
| Approved deployed (checklist / smoke / prep) | Owner-verified Appsuat bin claim | **Same `343BDBC4…`** |
| Agent live Appsuat bin re-hash | Smoke limitations | **NOT TESTED** (owner already verified) |

Other historical SHAs (`5576B73C…`, `121806AC…`, earlier deploy copies) are documented in provenance packs; they are **not** the owner-named Appsuat gate for this UAT.

### 6.2 Runtime worker-process qualification

| Check | Status |
|---|---|
| IIS site/pool named in evidence | `qaqcuat` on `MUMANMOAPP01`; path `D:\anmolapps\qaqcuat` |
| Post-deploy smoke ST-01–ST-09 | **PASS** (functional availability; 2026-12-04) |
| Pool recycle during smoke | **Not performed** (explicit non-modification) |
| Independent hash of `D:\anmolapps\qaqcuat\bin\AnmolDristi.dll` retained as agent artifact | **Absent** — owner-verified claim only |
| Proof that the **running worker process** loaded the `343BDBC4…` image (e.g. recycled pool + loaded-module / path hash after recycle) | **Not retained** in repository evidence |

**Qualification:** File-on-disk owner verification + smoke PASS support deploy readiness for the formal UAT session, but do **not** constitute a retained **runtime worker-process module identity** certificate. R-1 remains **partially closed**: local provenance **Confirmed**; live host independent hash + worker-load proof = **Evidence gap**.

---

## 7. Remediation (P-1 / P-2 / P-3 / PA) — separate from formal UAT

Source: `REMEDIATION-VERIFICATION.md`. Working tree at report time still contains dirty/untracked remediation files (not committed; not Appsuat-redeployed).

| Class | Content | Status |
|---|---|---|
| A — Production-rule tests | SupportGroupTests (Release), ReopenTests (Debug) | **Executed PASS** (local) |
| B — Call-site wiring | TicketUpdateService / TicketListService / TicketDetail* | **Source review** |
| C — Live EF/Appsuat mutation of remediation | — | **Not executed** |

FreeBuff “APPROVE WITH CONDITIONS” focused fixes are recorded in that verification note.  
**Do not treat remediation Impl PASS as formal UAT-01–16 Live PASS**, and do **not** claim Appsuat currently runs the dirty remediation binaries.  
Under **C4**, this remediation remains **outside** the qualified UAT acceptance scope until separately authorized commit / deploy / retest.

---

## 8. FreeBuff reviews — retained vs missing

| Item | In repository? |
|---|---|
| Cross-company enforcement review pack (D5 pointers) | **Yes** — `FREEBUFF-CROSS-COMPANY-ENFORCEMENT-REVIEW.md` |
| Stage 2A FreeBuff evidence index | **Yes** — session `FREEBUFF-REVIEW-EVIDENCE-INDEX.md` |
| Written FreeBuff outcomes for live UAT-01–13 / 08–09 | **No** |
| FreeBuff sign-off on UAT-14/15/16 consolidations | **No** |
| Conversation claims of FreeBuff PASS | **Insufficient** per index rule |

---

## 9. Outstanding items and remaining blockers

### 9.1 Still open for *unqualified* close / Go-Live (explicitly **not** claimed — C5)

1. **UAT-14 PARTIAL** (**C1**) — attribution EmpCode UI; reopen unevidenced; dedicated capture completeness.
2. Missing **FreeBuff retained outcome** artifacts for formal live cases (especially UAT-08/09).
3. **R-1** independent Appsuat bin re-hash + **worker-process load** proof not filed.
4. Remediation changes **uncommitted / undeployed** (**C4**) — separate release gate if required in certified Appsuat build.

### 9.2 Accepted residuals under C1–C5 (statuses preserved)

- UAT-04 / UAT-06 / UAT-12 **NOT TESTED** under D3 / D2 / D5 (**C2**).
- UAT-15 / UAT-16 **qualified** owner-accepted PASS with all limitations (**C3**).
- UAT-14 **PARTIAL** (**C1**).
- P-1/P-2/P-3 outside this UAT acceptance scope (**C4**).
- D1 / D4 / D6 remain **OPEN** observations.
- Supplementary `4-12-26UATITSM.docx` remains **outside Git** and is **not** merged into UAT-01–16.
- Dirty `Web.config` local catalog drift is **pre-existing**; not part of certified evidence (security boundary — values not reproduced here).

### 9.3 Qualified acceptance basis (owner)

- Successful live execution of UAT-01–03, 05, 07–11, 13 under owner-verified `343BDBC4…` deploy claim.
- Owner adoption of **C1–C5** in full (`OWNER-DECISION-QUALIFIED-UAT-ACCEPTANCE-C1-C5.md`).

---

## 10. Final disposition summary

| Bucket | Cases |
|---|---|
| Live **PASS** (incl. UI-/scope-/artifact-qualified where noted) | UAT-01, 02, 03, 05, 07, 08, 09, 10, 11, 13 |
| **NOT TESTED** (owner waiver; **C2**) | UAT-04, 06, 12 |
| **PARTIAL** (**C1**) | UAT-14 |
| **PASS (owner-accepted, limited)** (**C3**) | UAT-15 |
| **PASS (qualified, owner-accepted)** (**C3**) | UAT-16 |
| Overall Phase E UAT | **QUALIFIED UAT ACCEPTED under C1–C5** — **not** unqualified closed; **not** production Go-Live ready (**C5**) |

---

## 11. Repository state at this update

| Check | Value |
|---|---|
| Branch | `cursor/itsm-phase1b-controlled-uat-consolidated` |
| HEAD | `c61f1e867331678d4f12b7831d06cd7bfa526064` |
| Intentional change | Update this report; add `OWNER-DECISION-QUALIFIED-UAT-ACCEPTANCE-C1-C5.md` |
| Historical evidence packs | Untouched |
| Stage/commit/push/reset/clean/stash | None |

Pre-existing dirty/untracked remediation and docs trees are preserved; `AnmolDristi/Web.config` remains modified and is not edited by this update.
