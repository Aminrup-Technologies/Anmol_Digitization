# ITSM Phase E — Formal IR/SR UAT Preparation Report

| Field | Value |
|---|---|
| Prepared | 2026-12-04 19:18 IST |
| Evidence directory | `docs/06-implementation/phase-e-company-wide-routing-uat/evidence-phase-e-formal-ir-sr-uat-prep-20261204-191813/` |
| Scope | **Preparation only** — no UAT scenario execution |
| CR | **Excluded** |
| Appsuat smoke prerequisite | **PASS** — `evidence-appsuat-post-deployment-smoke-20261204-190909/SMOKE-TEST-REPORT.md` |
| Overall prep status | **READY WITH KNOWN BLOCKERS** (see §7–§8) |

## Additive notice — owner blocker closure (2026-12-05)

This preparation report is **preserved**. Owner decisions recorded in
`../evidence-phase-e-uat-blocker-closure-20261205-042724/OWNER-DECISION-RECORD-D2-D3-D5.md`:

| Discrepancy | Owner decision | Formal UAT effect |
|---|---|---|
| **D2** | Option B — UAT-06 superseded by UAT-05; retain Group 3 company default | Fail Create live path **NOT TESTED**; execute **UAT-05** |
| **D3** | Accept OD-05 Option A execution + Option B unit-test evidence | UAT-04 live dual-map **NOT TESTED** (accepted prior evidence) |
| **D5** | Option C — code/unit-test evidence; live UI **NOT TESTED** | UAT-12 **NOT TESTED** with approved rationale |

**D1 / D4 / D6** remain open observations (see decision pack). Formal IR/SR live execution was **not** started by the blocker-closure pack. Checklist updated in place: `TESTER-CHECKLIST-IR-SR.md`.

## 1. Repository baseline

| Item | Observed |
|---|---|
| Branch | `cursor/itsm-phase1b-controlled-uat-consolidated` |
| HEAD | `c61f1e867331678d4f12b7831d06cd7bfa526064` |
| HEAD subject | `feat(itsm): Phase E company-wide routing and DEF-001 EF initializer disable` |
| Working-tree short-status entries | **33** (pre-existing; preserved — no commit/stash/reset) |
| Notable dirty paths | Tracked: `AnmolDristi/Web.config` (security boundary; not read/changed), publish profile `.user`; untracked docs/evidence + catalog migration orphans |

**Expected source commit matches HEAD.** No deploy or commit performed.

## 2. Deployed build identity (evidence only; no redeploy)

| Source | SHA-256 / commit |
|---|---|
| Expected commit | `c61f1e867331678d4f12b7831d06cd7bfa526064` |
| Approved deployed DLL | `343BDBC44D2FD512E3BFD8A5BC1DCDBCF63BF35A8D90BB1A7C4E5DD6AF7F297F` |
| Clean publish evidence | `evidence-phase-e-clean-publish-20261204-183747/` (build = publish SHA match) |
| HTTP runtime review | `evidence-phase-e-http-runtime-review-20261204-184110/` |
| Appsuat live hash | **Owner-verified** (smoke report); agent did not re-hash `D:\anmolapps\qaqcuat\bin` |
| Appsuat target | `MUMANMOAPP01` / IIS `qaqcuat` / `D:\anmolapps\qaqcuat` |
| Post-deploy smoke | ST-01–ST-09 **PASS** |

## 3. UAT database identity (read-only)

| Check | Result |
|---|---|
| `DB_NAME()` | `AnmolDristiDev` |
| `@@SERVERNAME` | `MUMANMOAPP01\SQLEXPRESS` |
| Access mode | SELECT via UAT reader MCP only |

Full snapshot: `uat-db-baseline-snapshot.md`

## 4. Routing and group configuration results

### 4.1 Active agent mappings — PASS vs promoted Phase E set (Ids 5–10)

Six active company mappings present (SAP / Network / HR parent + three item maps including Storage→AHS1767). Branch defaults Ids **1** and **4** remain **inactive**.

### 4.2 Active support-group mappings

| Mapping | Status |
|---|---|
| Id 1 — Group 1 ← Server (Cat 6) | **Active** |
| Id 2 — Group 1 ← Software/Password Reset (OD-05 temp) | **Inactive** (rollback intact) |

### 4.3 Company default (CompanyId 1094)

| Expected (post OD-04) | Observed |
|---|---|
| One active `IsCompanyDefault=1` | **Group 3 `IT-HOD Group`** — Active, Default Yes, BranchId null |

### 4.4 IT-HOD Group membership and Team Leader

| Expected (OD-04 execution) | Observed |
|---|---|
| TL = AHO540 sole | **Match** |
| Members AHO540, AHO445, B0704, AHO004, AHO523 | **Match** (5 active) |
| AHO539 absent | **Match** |
| Group 1 / 2 membership preserved | **Match** (AHO523 TL on G1; AHO085 on inactive G2) |

### 4.5 Inactive temporary OD-05 mappings

| Artifact | Observed |
|---|---|
| Agent map Id 11 (AHO523 @ 2/3/4) | **Inactive** |
| Group map Id 2 (Group 1 @ 2/3/4) | **Inactive** |

## 5. Approval / audit baseline

| Item | Observed |
|---|---|
| `MST_ApprovalConfiguration` | Id 1 active; **ItHeadApproverCode = AHO540** |
| Manager path | From requester Reporting Manager (e.g. Option B: requester whose RM is AHO540 collapses dual IT-Head) |
| Audit table | `TicketAuditLog` present (245 rows); sample SR26120009/10 + IR26120014 show Created / Approval / Rejection / StatusChange / Reassignment |
| Prior localhost SR approve→fulfil→close | SR26120010 Closed with complete audit chain (quoted prior evidence; not re-executed) |

## 6. Orphan-unassigned and historical preservation

| Metric | Baseline |
|---|---|
| Orphan-unassigned count | **32** (unchanged vs prior Phase E evidence) |
| Tickets with `SupportGroupId = 1` | Six rows preserved (incl. SR26120008–10) |
| All tickets `CompanyId` | **1094 only** (97 tickets) |

**Do not alter** orphan rows or historical SupportGroupId=1 tickets during formal UAT.

## 7. Discrepancies vs approved Phase E baseline / docs

| # | Topic | Baseline / doc expectation | Current UAT | Impact on formal UAT |
|---|---|---|---|---|
| D1 | Post-migration checklist §Data still says “No company default yet” | 0 default groups | Group 3 is company default | Checklist doc is **stale**; DB matches OD-04 approved outcome |
| D2 | Fail Create on unmapped leaf (e.g. Non-SAP Apps / Printer) | Fail Create when no destination | With IT-HOD default **active**, unmapped leaves should route to **Group 3**, not Fail Create | True Fail Create needs owner-authorized temporary default clear **or** inactive default — **blocked without auth**. **Owner closure 2026-12-05: D2 Option B — UAT-06 superseded by UAT-05; Group 3 retained.** |
| D3 | Agent-over-group dual leaf | Live dual maps for retest | OD-05 temps **inactive** (as required after rollback) | Retest needs temporary dual map auth **or** accept prior OD-05 Option A PASS + Option B unit evidence. **Owner closure 2026-12-05: D3 — prior Option A + Option B evidence accepted; live retest not required.** |
| D4 | Residual `BranchId=6` on active maps | Design: BranchId not used for routing eligibility | Values remain on rows | Observation — confirm Appsuat create from multiple branches still resolves company-wide |
| D5 | Cross-company denial (OD-06) | UI proof or Option C acceptance | No other-company Active user in DB; OD-06 still **OPEN** | Live UI denial **BLOCKED** until A/B/C. **Owner closure 2026-12-05: D5 Option C — code/unit tests accepted; live UI NOT TESTED.** |
| D6 | Historical SupportGroupId=1 count | Post-migration “three historical” wording | **Six** tickets now reference Group 1 (later UAT tickets added) | Preserve all; do not “fix” down to three |

No silent reconciliation applied — discrepancies listed for owner decision.

## 8. Known risks and blocked cases

| Risk / case | Status | Owner action needed before / during UAT |
|---|---|---|
| Fail Create proof with company default present | **CLOSED (D2 Option B)** — UAT-06 NOT TESTED / superseded by UAT-05; Group 3 retained | Live UAT-05 still required |
| Agent-over-group live dual map | **CLOSED (D3)** — prior Option A + Option B evidence accepted | Live dual-map Appsuat retest not required |
| Cross-company assignment denial | **CLOSED (D5 Option C)** — live UI NOT TESTED | FreeBuff reviews code/unit pack |
| SR full Manager→IT Head (AHO420) | **OPTIONAL** | OD-03 Option A credentials; Option B (AHO540 RM) already proven on SR26120010 |
| CR scenarios | **OUT OF SCOPE** | Do not execute |
| Credential coverage for agents (AHS1767, AHO523, AHO540, requesters) | Prerequisite | Tester must have authorized passwords / Switch User path |

## 9. Tester deliverables in this pack

| File | Purpose |
|---|---|
| `TESTER-CHECKLIST-IR-SR.md` | IR/SR-only cases with Expected + Evidence fields |
| `uat-db-baseline-snapshot.md` | Raw routing/group/orphan facts |
| This report | Baseline + discrepancies + blockers |

## 10. Non-modification confirmation

This preparation run did **not**:

- Create or modify tickets  
- Change routing or support-group mappings  
- Modify group membership or permissions  
- Execute SQL writes or EF migrations  
- Change application files, Web.config, or IIS  
- Deploy or commit  
- Alter the working tree beyond **additive** evidence under this new directory  

Pre-existing 33 short-status entries preserved.

## 11. Handover

Preparation **complete**. Formal IR/SR UAT **not started**.

Owner: review discrepancies D1–D6 and authorize blocked paths (Fail Create strategy; OD-05 retest; OD-06).  
Tester: execute using `TESTER-CHECKLIST-IR-SR.md` on Appsuat after owner clearance.
