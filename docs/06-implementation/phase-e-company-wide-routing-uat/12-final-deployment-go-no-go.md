# Phase E — Final Deployment GO / NO-GO (IR/SR UAT only)

| | |
| :--- | :--- |
| **Technical verdict** | **GO** (upgraded from CONDITIONAL after operator IIS evidence recorded) |
| **Owner authorization** | **Not assumed** — this document does **not** authorize IIS start, publish, or go-live |
| **Scope** | IR + SR UAT only — **CR parked** |
| **Target** | `https://appsuat.anmolindustries.com` |
| **Prior synthesis observed at (UTC)** | `2026-12-04T07:51:02.980Z` |
| **IIS evidence addendum** | Operator-provided; checked at **04-Dec-2026 1:03:11 PM** (local). **No new live IIS probe by agent.** |
| **Agent actions** | Documentation update only for this addendum. No deploy, IIS change, SQL write, rollback, config change, scratch drop, or Git mutation. |

Evidence pack reviewed:

| # | Report | Role in this assessment |
| ---: | :--- | :--- |
| 1 | `07-ir-sr-uat-deployment-readiness.md` | App/DLL/test readiness (pre-apply; partially **stale**) |
| 2 | `08-phase-f2-fresh-reconciliation.md` | Pre-apply fingerprint GO for DBA stage (**historical**) |
| 3 | `09-phase-f1-3-independent-post-migration-verification.md` | Post-apply schema/index/routing/ticket (**current**, gaps closed by 11 for approvals/audits) |
| 4 | `10-final-pre-deployment-verification.md` | Script + IIS gap analysis (IIS gap **closed by operator evidence below**) |
| 5 | `11-approval-audit-baseline-comparison.md` | Approvals/audits before/after vs scratch (**current PASS**) |

---

## Revision history (preserve original assessment)

| When | Technical verdict | Notes |
| :--- | :---: | :--- |
| Initial synthesis (`Observed at` `2026-12-04T07:51:02.980Z`) | **CONDITIONAL** | All DB/DLL/approval/audit checks ready; IIS `qaqcuat` Stopped state **not independently verified** — report 10 gap open; no timestamped capture filed in the report body yet |
| This addendum | **GO** (technical) | Records previously supplied operator IIS evidence (below). Does **not** claim a new live IIS check. Owner authorization remains separate. |

Original CONDITIONAL rationale (retained for audit trail): residual blocker was absence of timestamped IIS Stopped evidence for site/pool `qaqcuat`. That residual is addressed by §5.1; technical verdict may therefore upgrade to **GO**. Owner publish/start authority is still **not** granted by this file.

---

## 1. Repository baseline

| Check | Expected | Observed | Result |
| :--- | :--- | :--- | :---: |
| Branch | `cursor/itsm-phase1b-controlled-uat-consolidated` | same | **PASS** |
| HEAD | `783846816e7c4b8617c743f97be82e576ab73843` | same | **PASS** |
| Git mutations | none | none (no stage/commit/push/reset/clean/stash) | **PASS** |

### Working-tree status (preserved; not cleaned)

**Modified (tracked):** Phase E ITSM BLL/UI/entities, `AnmolDristi.csproj`, `Web.config`, publish `.user`, `tests/ITSM.SupportGroupTests/Program.cs`, and related ITSM files listed in `git status`.

**Untracked (sample):** F1.3 apply/rollback SQL under `AnmolDristi/Database/`; EF `202612041200000_CompanyWideCategoryRouting.*` (DBA path only — not for appsuat EF apply); phase-e UAT docs including this file; other UAT evidence packs.

`AnmolDristi/Web.config` remains a local security-boundary working-tree change and was **not** overwritten.

---

## 2. Release DLL identity

| Item | Value | Result |
| :--- | :--- | :---: |
| Path | `AnmolDristi\bin\AnmolDristi.dll` | — |
| Expected SHA-256 | `14BF69C3C1A72D4765904C084E2ABEE1A793BE030F98366ACEFC9E611D987D5D` | — |
| Observed SHA-256 | `14BF69C3C1A72D4765904C084E2ABEE1A793BE030F98366ACEFC9E611D987D5D` | **PASS** |
| Size / stamp | 3,614,720 bytes; LastWriteTime `04 Dec 2026 10:46:18` local | recorded |

Do **not** deploy stale `obj\Release\Package\PackageTmp` output (different hash recorded in earlier F2 notes).

---

## 3. F1.3 migration / schema / routing / tickets (reconciled)

| Check | Evidence | Result |
| :--- | :--- | :---: |
| Live identity | `MUMANMOAPP01\SQLEXPRESS` / `AnmolDristiDev` | **PASS** |
| Apply outcome (quoted) | `WasAlreadyApplied=0`, `CommittedByThisRun=1` on 04-Dec-2026 | quoted operator/DBA |
| Phase E columns present | Live `CompanyId` `COL_LENGTH=4`; report 09 schema table | **PASS** |
| Indexes / FKs | Report 09 — company UIX/IX filters match apply script; legacy Company_Branch indexes absent | **PASS** |
| Routing | Branch defaults Id 1/4 inactive; Ids 5–10 active @1094; Group 1 active; Group 2 inactive; Server Cat 6 → Group 1; no company-default | **PASS** (09) |
| Ticket routing preservation | `_migmeta_ticket_routing_20261204` vs live: 91 rows, 0 divergent; fingerprint 91/58/1/32 | **PASS** (09; reconfirmed in 10) |
| `_bak_*` / `_migmeta_*` | Four bak + migmeta artefacts present; `_rb_*` absent | **PASS** (09) |
| EF `CompanyWide` history | Live count **0**; no fabricated rows | **PASS** |
| EF `Update-Database` for `202612041200000_CompanyWideCategoryRouting` | Not run by agents; DBA SQL path only | **PASS** |

Report **08** pre-apply “GO for DBA backup/apply” is **historical** (complete). Report **07** “SQL not yet applied” is **stale** relative to post-apply state.

---

## 4. Approval / audit baseline comparison (report 11)

| Object | Live | Scratch `AnmolDristiDev_ApprovalAuditBaseline_20261204` | Row-level diffs | Verdict |
| :--- | ---: | ---: | ---: | :---: |
| `itsm.TicketApprovals` | **53** (Id 1–53) | **53** (Id 1–53) | live-only / scratch-only / changed = **0** | **PASS** |
| `itsm.TicketAuditLog` | **228** (Id 1–228) | **228** (Id 1–228) | live-only / scratch-only / changed = **0** | **PASS** |

Method: full outer join on PK + per-column compare + `BINARY_CHECKSUM(*)`. No post-backup `ActionedOn` activity; apply script has zero references to either table. Gaps in reports **09**/**10** for approval/audit before/after are **closed** by **11**.

---

## 5. Operator gates — backup, maintenance, IIS

| Gate | Evidence class | Status |
| :--- | :--- | :---: |
| Full backup `D:\anmoldb\Backups\AnmolDristiDev_04Dec26.bak` | Operator: `RESTORE VERIFYONLY WITH CHECKSUM` passed; backup ts **04-Dec-2026 12:37:45**; scratch restore from this bak succeeded 13:18:25 | **PASS** (operator + independent scratch presence) |
| Maintenance window for apply | Script requires `@ConfirmMaintenanceWindow=1`; apply committed; operator reported stopped writers during apply | **PASS** as **operator-quoted** execution precondition |
| IIS site `qaqcuat` Stopped | Operator-provided timestamped capture (§5.1) | **PASS** (operator-provided; **not** a new agent live check) |
| IIS pool `qaqcuat` Stopped | Operator-provided timestamped capture (§5.1) | **PASS** (operator-provided; **not** a new agent live check) |
| Agent did not start/stop IIS | All passes including this addendum | **PASS** |

### 5.1 Operator-provided IIS evidence (timestamped)

**Source:** Operator on UAT IIS host using `Get-Website` and `Get-WebAppPoolState`.  
**Checked at:** `04-Dec-2026 1:03:11 PM`  
**Agent live re-check:** **Not performed** for this addendum.

| Object | Property | Operator value |
| :--- | :--- | :--- |
| Website | Name | `qaqcuat` |
| Website | State | `Stopped` |
| Website | Physical path | `D:\anmolapps\qaqcuat` |
| Application pool | Name | `qaqcuat` |
| Application pool | State | `Stopped` |

This closes the IIS evidence gap called out in report **10** and in the initial **CONDITIONAL** synthesis of this file.

---

## 6. Scratch baseline retention

| Check | Observed | Result |
| :--- | :--- | :---: |
| Name | `AnmolDristiDev_ApprovalAuditBaseline_20261204` | — |
| State | `ONLINE` | **PASS** |
| `is_read_only` | `true` | **PASS** |
| Dropped | No | **PASS** |

Do **not** drop until owner explicitly approves after evidence retention.

---

## 7. Scope control

| Item | Status |
| :--- | :---: |
| IR in scope for UAT deploy/test | **Yes** |
| SR in scope | **Yes** |
| CR | **Parked / out of scope** — no CR scenarios in deploy GO |
| Production access | **None** |

---

## 8. Stale, missing, or not independently verified

| Item | Classification |
| :--- | :--- |
| Report 07 “SQL not applied / deploy not READY” | **Stale** for DB apply (done); app publish still pending owner auth |
| Report 08 pre-cutover baseline fingerprint | **Historical** (correct for its time; superseded by post-apply 09–11) |
| Report 09/10 approval/audit NOT VERIFIED | **Superseded** by report 11 PASS |
| IIS `qaqcuat` Stopped capture | **Closed** via operator evidence §5.1 (not agent-probed) |
| App smoke after deploy (CategoryConfig, create IR/SR) | **Not run** — deferred until authorised publish |
| Platform backup recovery *procedure* readiness | DBA-owned; scratch restore proves bak usability for comparison only |
| `Web.config` transform / connection string for publish | Local WT security boundary; authorised UAT target required — secrets not read |

---

## 9. What was not done

- No IIS start/stop/recycle (including this addendum)  
- No application deploy/publish  
- No SQL writes, DDL, apply, rollback, cleanup  
- No scratch drop  
- No EF `Update-Database`  
- No production access  
- No Git stage/commit/push/reset/clean/stash  
- **No new live IIS probe** when filing §5.1  

---

## 10. Explicit verdict

### Technical: GO

The residual CONDITIONAL item (missing timestamped IIS Stopped evidence) is closed by **operator-provided** `Get-Website` / `Get-WebAppPoolState` results at **04-Dec-2026 1:03:11 PM** showing website and pool `qaqcuat` **Stopped**, path `D:\anmolapps\qaqcuat`. Combined with prior PASS results for F1.3 schema/routing, ticket preservation, approval (**53**) / audit (**228**) zero-diff baseline compare, Release DLL SHA, and approved Git HEAD, the **technical** verdict is upgraded from **CONDITIONAL** to **GO** for controlled IR/SR UAT deployment readiness.

### Owner authorization: not assumed

This upgrade is **technical readiness only**. It does **not** authorize:

- publishing the Release build,  
- starting IIS site/pool `qaqcuat`, or  
- beginning IR/SR UAT smoke.

Owner must separately authorise those steps. CR remains parked.
