# ITSM — Local Changes Inventory and Statement of Work (Proposal)

| Field | Value |
| --- | --- |
| Document type | Evidence-based SOW **proposal** (not an approved SOW, not a Go-Live authorization) |
| Prepared | 2026-12-09 |
| Repository | `D:\PersonalRnD\AminrupWorks\Anmol_Digitization` |
| Mode | Read-only inspection of the working tree; **this file only** created |
| Parallel work | Live Deployment Readiness Assessment — **not modified** by this task |
| Authority | Inventories local changes and proposes scopes. Does **not** authorize implementation, release inclusion, commit, deploy, or database mutation |

**Fact vs recommendation.** Sections marked **FACT** were observed in the repository or Git metadata on 2026-12-09. Sections marked **ASSUMPTION** or **RECOMMENDATION** are interpretive and require owner decision.

---

## 1. Executive summary

**FACT.** Branch `cursor/itsm-phase1b-controlled-uat-consolidated` at HEAD `de8de545571e9fee990ce987ce51723b2514adfc` matches the expected baseline. The working tree is dirty: **5** modified tracked files, **0** staged, **86** untracked paths (directories expanded to files). No local change was committed by this task.

**FACT.** Almost all **committed** ITSM Phase 1B / Gate 1 / Phase E / notification-origin behaviour already lives in HEAD history (for example `6d764b7`, `c61f1e8`, `eae4760`, `de8de545`). The local dirty tree is **not** a second copy of that feature set.

**FACT.** Local application/source deltas fall into three clusters:

1. **Sales TA/DA regional auditor routing** (untracked `ClaimAuditorRouting.cs`, modified `login.aspx.cs` / `SwitchUserHelper.cs` / `SalesMonthlyReview.aspx.cs`, untracked SQL `033_…`) — **not ITSM ticket workflow**.
2. **ITSM orphan / Development packaging leftovers** (empty `AddCatalogDisplayOrder` EF migration trio; untracked `Development.pubxml` + `Web.Development.config` while HEAD `AnmolDristi.csproj` already references them).
3. **Documentation, UAT evidence, and build artefacts** (plans, Gate 1 / Batch A–B evidence, Phase E DLL/zip packages, build logs).

**RECOMMENDATION.** Treat the **Initial ITSM Production Release** as a **clean package from an approved commit**, excluding Sales auditor routing, empty catalog migration stubs, local `Web.config`, Development-only transforms (unless a separate Development SOW), and binary UAT packages. Resolve the **dangling `AnmolDristi.csproj` references** introduced in Gate 1 commit `6d764b7` before declaring a reproducible Live build. Do **not** treat “present in working tree” as “approved for Go-Live.”

This document does **not** declare either proposed scope approved.

---

## 2. Repository baseline

### 2.1 Verified Git state (FACT)

| Item | Expected | Observed 2026-12-09 | Result |
| --- | --- | --- | --- |
| Branch | `cursor/itsm-phase1b-controlled-uat-consolidated` | Same | Match |
| HEAD | `de8de545571e9fee990ce987ce51723b2514adfc` | Same (`de8de54…`) | Match |
| Ahead of `origin/…` (left-right) | — | `0` behind / `5` ahead | Local tip not fully pushed |
| Staged changes | — | **None** | — |
| Modified tracked | — | **5** | Listed below |
| Untracked files | — | **86** | Listed / bucketed below |

### 2.2 Relevant recent ITSM commits on this branch (FACT, sample)

| Commit | Subject (short) |
| --- | --- |
| `de8de54` | docs(itsm): Phase 1B pending-case appsuat UAT retest evidence |
| `6d764b7` | feat(itsm): enforce agent eligibility and queue access rules (Gate 1) |
| `eae4760` | fix(itsm): scope notification origin to `ItsmPublicBaseUrl` |
| `277ebb0` | fix(itsm): complete Phase 1B remediation and regression coverage |
| `1b577ef` | fix(itsm): enforce group and tenant ownership rules |
| `c61f1e8` | feat(itsm): Phase E company-wide routing and DEF-001 EF initializer disable |
| `7838468` | ITSM Phase 1B: integrate R6 R7 TAT and mobile UAT candidate |

### 2.3 Working-tree inventory snapshot (FACT)

**Modified (unstaged):**

| Path | `git diff --numstat` (ins/del) |
| --- | --- |
| `AnmolDristi/Properties/PublishProfiles/ailqaqc.aminruptechnologies.co.in - Web Deploy.pubxml.user` | 1 / 1 |
| `AnmolDristi/SalesMonthlyReview.aspx.cs` | 24 / 2 |
| `AnmolDristi/SwitchUserHelper.cs` | 11 / 2 |
| `AnmolDristi/Web.config` | 2 / 2 |
| `AnmolDristi/login.aspx.cs` | 13 / 5 |

**Untracked buckets (file counts):**

| Bucket | Count | Notes |
| --- | --- | --- |
| ITSM app source (EF migration trio) | 3 | Empty `Up`/`Down` |
| ITSM Development publish/transform | 2 | Referenced by HEAD csproj; blobs absent from HEAD |
| Sales TA/DA source + SQL | 2 | `ClaimAuditorRouting.cs`, script `033_…` |
| ITSM docs / plans (top-level md) | 6 | Includes Live Readiness docs (parallel task) |
| ITSM evidence trees | 72 | Screenshots, results, diffs, CSVs, etc. |
| Build / package artefacts | 9 | Logs, IIS JSON, DLL/zip under phase-e evidence |
| **Total untracked** | **86** | |

**Preservation.** This task did not reset, clean, stash, checkout, commit, push, merge, or rebase. Pre-existing dirty and untracked files were left intact. Only this SOW file was added.

---

## 3. Local change inventory

Legend — **ITSM?** Yes / No / Mixed. **Category** uses §7 codes A–E.

### 3.1 Modified tracked files

| File path | Change type | Change summary | Business purpose | Technical impact | Dependencies | Risk | Evidence | Recommendation | ITSM? | Cat. |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| `AnmolDristi/login.aspx.cs` | Modified | Replaces hardcoded `AUDITOR_NAME`/`AUDITOR_CODE` (`Rohan Saraf` / `Audit` at HEAD) with `ClaimAuditorRouting.ApplyToSession` | Regional Sales auditor pool selection | Session / shared login | Requires `ClaimAuditorRouting.cs`; DbConn | **High** (claims routing + impersonation surface) | Diff vs HEAD; related history `478db06` on `feature/tada-regional-auditor-routing` | **Defer** from ITSM Go-Live; handle under Sales SOW | No | E |
| `AnmolDristi/SwitchUserHelper.cs` | Modified | Clears hardcoded auditor; resolves via `ClaimAuditorRouting` on switch-user | Same regional auditor rule under Switch User | Session / security-admin | Same | **High** | Diff vs HEAD | **Defer** from ITSM Go-Live | No (shared helper) | E |
| `AnmolDristi/SalesMonthlyReview.aspx.cs` | Modified | Refreshes auditor session on load; re-resolves auditor before `usp_SubmitSalesDailyActivities` | Correct auditor on new claim submit | UI + ADO.NET submit path (Sales) | Same + SP contract | **High** | Diff vs HEAD | **Defer** from ITSM Go-Live | No | E |
| `AnmolDristi/Web.config` | Modified | **2**/2 line change. **Content not inspected** (AGENTS.md security boundary) | UNKNOWN (local env / secrets / appSettings) | Configuration | Publish transforms | **High** if packaged | `git status`; numstat only | **Exclude** from any release package; owner private review | Mixed / Unknown | E |
| `…ailqaqc…Web Deploy.pubxml.user` | Modified | Local publish profile user state (1 line) | Local tooling | Configuration / publish metadata | None for Live | Low–Medium | numstat | **Exclude** (machine-local) | No | E |

### 3.2 Untracked application / SQL / publish files

| File path | Change type | Change summary | Business purpose | Technical impact | Dependencies | Risk | Evidence | Recommendation | ITSM? | Cat. |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| `AnmolDristi/ClaimAuditorRouting.cs` | Added (untracked) | Region → auditor pool (`East`/`South` → `Audit`; else `AuditOne`); session apply + SQL lookups | Sales regional auditor routing | Shared C# (not under `ITSM/`) | login / SwitchUser / SalesMonthlyReview / optional SQL 033 | **High** for Sales; **High** for ITSM **build** because HEAD csproj compiles it | File on disk; `git cat-file` absent at HEAD; csproj line added in `6d764b7`; prior impl on `478db06` (different size) | **Investigate** then either (a) ship minimal compile unit + Sales change set under Sales approval, or (b) remove csproj `Compile` include for ITSM-clean package | No (build coupling **Mixed**) | E / C |
| `Database/Scripts/033_TransferPendingAuditToAuditOne_ByRegion.sql` | Added (untracked) | Preview/commit (`@CommitChanges`) transfer of pending Audit → AuditOne by region | Backfill pending claims to new auditor rule | SQL / data mutation (Sales) | ClaimAuditorRouting rule; owner year/month | **High** (data rewrite) | Script header; related `478db06` | **Defer**; never run without named env + owner auth | No | E |
| `AnmolDristi/ITSM/DAL/Migrations/202611260458188_AddCatalogDisplayOrder.cs` (+ Designer + resx) | Added (untracked) | EF6 migration stub with **empty** `Up()`/`Down()` | Catalog `SortOrder` / display order — **intent UNKNOWN / superseded** | SQL / EF migrations | Model already uses `SortOrder`; `AddSlaTatMonitoring` embeds idempotent SortOrder catch-up | **Medium** (history/schema ambiguity) | File bodies; comments in `202611262145000_AddSlaTatMonitoring.cs`; phase-e scoped commit notes exclude stub | **Remediate / exclude** — do not apply empty stub; decide history row ownership with DBA | Yes | C / E |
| `AnmolDristi/Properties/PublishProfiles/Development.pubxml` | Added (untracked) | MSDeploy profile for `ailqaqc.aminruptechnologies.co.in` Development host | Dev publish for ITSM notification origin testing | Configuration / publish | `Web.Development.config` | Medium if mis-selected for Live | File comments; notification RC evidence excludes Dev from production RC | **Defer** from Live; optional Dev SOW | Yes (Dev only) | B / E |
| `AnmolDristi/Web.Development.config` | Added (untracked) | Transform sets `ItsmPublicBaseUrl` to Development host | Correct ITSM email/ticket links on Development | Configuration transform | Development.pubxml | Medium if applied to wrong env | File; `docs/…/itsm-notification-url-remediation-20261208/…` marks Dev **out of RC** | **Defer** from Live package | Yes (Dev only) | B / E |

### 3.3 Untracked documentation and evidence (grouped)

Individual screenshots/CSVs/diffs are not restated row-by-row; each group shares purpose and classification.

| Group / path pattern | Change type | Summary | Business purpose | Technical impact | Risk | Evidence / notes | Recommendation | Cat. |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| `docs/06-implementation/ITSM_PHASE1B_UAT_CLOSURE_ASSESSMENT.md` | Added | UAT cycle closure at evidence position | Close controlled UAT cycle; hand to Live readiness | Documentation | Low | Self-describes HEAD `de8de54…` | **Retain** as evidence | D |
| `docs/06-implementation/ITSM_LIVE_DEPLOYMENT_READINESS_HANDOVER.md` | Added | Handover checklist to Live readiness | Process continuity | Documentation | Low | Companion to closure | **Retain** | D |
| `docs/06-implementation/ITSM_LIVE_DEPLOYMENT_READINESS_ASSESSMENT.md` | Added | Parallel Live readiness assessment | Live gate evaluation | Documentation | Low | **Do not modify** from this SOW task | **Retain**; coordinate overlaps only | D |
| `docs/06-implementation/ITSM_PHASE1B_POST_GATE1_UAT_EXECUTION_PLAN.md` | Added | Post–Gate 1 remaining UAT plan | Outstanding UAT sequencing | Documentation | Low | Register 82-case basis | **Retain** | D |
| `docs/06-implementation/ITSM_PHASE1B_BATCH_A_EXECUTION_SHEET.md` | Added | Batch A execution sheet | Security/tenancy/approval negatives | Documentation | Low | — | **Retain** | D |
| `docs/itsm_company_wide_category_routing_design.md` | Added | Phase E company-wide routing design | Routing redesign decisions R-1…R-6 | Documentation / design | Medium (design vs deployed) | Status notes Phase E artefacts; DB apply not implied by presence | **Retain**; do not confuse with unapplied Live data | D |
| `docs/06-implementation/evidence-batch-a/` | Added | Batch A results + PNGs | UAT evidence | Documentation | Low | AUTH/R10/SEC artefacts | **Retain**; register sync still owner decision | D |
| `docs/06-implementation/evidence-batch-b/` | Added | Batch B preflight only | Prep for hold/resolve chain | Documentation | Low | States Batch B **not executed** | **Retain** | D |
| `docs/06-implementation/evidence-gate1-freebuff-review-20261208/` | Added | Gate 1 FreeBuff diffs, logs, handoffs | Independent review trail | Documentation | Low | — | **Retain** | D |
| `docs/06-implementation/evidence-gate1-postdeploy-verification-20261209/` | Added | Post-deploy Gate 1 verification + identity packs | Gate 1 conditional acceptance evidence | Documentation | Low | Closure ACCEPT WITH CONDITIONS (quoted elsewhere) | **Retain** | D |
| `docs/06-implementation/evidence-appsuat-2026-12-04/_tmp-switch.png` | Added | Scratch screenshot | UNKNOWN / scratch | Evidence | Low | Name suggests temp | **Investigate** retention | D / E |
| `docs/06-implementation/phase-e-company-wide-routing-uat/` (selected untracked: `_iis-*.json`, DLL/zip under evidence-deploy / artifacts) | Added | IIS precheck JSON + **binary packages** | Historical UAT deploy evidence | Artefacts | **High** if mistaken for Live RC | Live readiness notes package predates Gate 1 | **Exclude** from Live package; keep as historical evidence only | D / E |
| `docs/06-implementation/phase-e-company-wide-routing-build.log` | Added | Build log | Build diagnostics | Artefact | Low | — | **Exclude** from ship set | D |
| `Output-Build.txt` | Added | Root build output capture | Local build noise | Artefact | Low | — | **Exclude** | E |

### 3.4 Files not fully inspected

| Item | Limitation |
| --- | --- |
| `AnmolDristi/Web.config` | **Not opened** — security boundary; only status/numstat |
| `.pubxml.user` body | Not fully reviewed for embedded credentials; treat as local-only |
| Binary DLL/ZIP contents | Hashes/provenance not recomputed here; Live readiness already flags staleness |
| Every PNG/CSV byte | Presence and naming recorded; pixel/CSV content not re-validated |
| Parallel Live Readiness Assessment conclusions | Read for overlap awareness only; **not** re-adjudicated or edited |

### 3.5 Counts (FACT)

| Metric | Count |
| --- | --- |
| Modified tracked files reviewed | **5** |
| Staged files | **0** |
| Untracked files reviewed (inventory) | **86** |
| Of which ITSM-related (source + Dev publish + ITSM docs/evidence/design) | **~83** (3 migration + 2 Dev publish + 6 docs + 72 evidence; design counted in docs) |
| Unrelated / non-ITSM application changes (Sales auditor set + SQL + root build txt + local pubxml.user + Web.config unknown) | **8** path-level items (Sales cluster 5 modified/untracked code+SQL, plus Web.config, `.pubxml.user`, `Output-Build.txt`) — Web.config may also hold ITSM keys; values unknown |
| Primary classification A–E | See §7 |

---

## 4. Business requirements and objectives

### 4.1 Traceable ITSM themes already in HEAD (FACT — committed, not local deltas)

These are **not** “local changes,” but they define what initial ITSM Go-Live is expected to contain if that commit set is chosen:

| Theme | Origin / evidence | Workflow impact | Benefit | Acceptance signals | Missing validation |
| --- | --- | --- | --- | --- | --- |
| Agent eligibility / queue access (Gate 1) | `6d764b7`; Gate 1 closure pack | Assign / queue visibility | Prevent ineligible agents acting | Gate 1 ACCEPT WITH CONDITIONS | Live smoke; residual AUTH/SEC cases |
| Phase E company-wide category routing | `c61f1e8`; design doc; UAT pack | Create-time routing | Company-wide support destinations | Qualified Phase E UAT docs | Live data/mappings; open R6 fixtures |
| Notification public origin | `eae4760`; remediation evidence | Notification links | Correct host on UAT/LIVE | Transform + unit tests in RC | Live smoke of queued link host |
| Phase 1B R6–R10 / TAT / mobile | Multiple commits through `7838468`+ | Core IR/SR lifecycle | Stabilized Phase 1B candidate | UAT register (50 PASS / …) | 8 BLOCKED / 19 NOT TESTED / 5 PARTIAL |

### 4.2 Local functional change — Sales regional auditor routing

| Field | Value |
| --- | --- |
| Requirement | **UNKNOWN** as an approved ITSM Go-Live requirement. Closest Git history: `feat(tada): implement regional auditor routing safeguards` (`478db06`) on branch `feature/tada-regional-auditor-routing` — **Sales TA/DA**, not ITSM. |
| Affected workflow | Monthly Sales claim submit / approval auditor session; Switch User impersonation; optional pending-claim auditor transfer SQL |
| Expected benefit | East/South → `Audit`; other/missing region → `AuditOne`; stop hardcoded single auditor in session |
| Acceptance criteria | **UNKNOWN** (no signed ITSM AC found for this local set). **ASSUMPTION:** Sales BPO would define region matrix, transfer preview acceptance, Switch User behaviour |
| Test evidence | **Not found** in ITSM Gate 1 / Batch A–B packs for this feature |
| Missing validation | UAT/LIVE behavioural proof; conflict with AGENTS.md Sales finalization conflicts is **orthogonal** but raises release-governance caution |

### 4.3 Local ITSM packaging leftovers

| Field | Value |
| --- | --- |
| Empty `AddCatalogDisplayOrder` | Business need for SortOrder **exists** in ITSM admin UX (committed `CategoryAdministrationService`), but **schema catch-up is already in committed** `AddSlaTatMonitoring`. Local empty migration does not implement the requirement. |
| Development `ItsmPublicBaseUrl` | Supports Development host links. Production RC already standardizes **UAT + LIVE only** (quoted remediation evidence). |

---

## 5. Functional scope

### 5.1 In working tree but **outside** ITSM ticket product scope (FACT)

- Regional Sales auditor resolution and pending-claim transfer script.
- Local IIS/Web Deploy user profile churn.

### 5.2 ITSM functional behaviour in dirty tree (FACT)

- **No new ITSM BLL/UI ticket workflow feature** appears as a local modification under `AnmolDristi/ITSM/` except the **empty** EF migration stub.
- ITSM functional value in the dirty tree is almost entirely **documentation and UAT evidence**.

### 5.3 Committed ITSM scope candidate (FACT / pointer)

If owners select HEAD (or Gate 1 ancestor `6d764b7` plus later approved commits) as the release baseline, functional scope is defined by **those commits**, not by the dirty tree. See Live Readiness Assessment / handover for packaging gates (read-only reference; not amended here).

---

## 6. Technical scope

### 6.1 Stack and boundaries (assessment of local deltas)

| Concern | Assessment of **local** changes |
| --- | --- |
| ASP.NET Web Forms / .NET 4.8 | Sales page/login/helper edits are conventional Web Forms code-behind; no new framework introduced |
| EF6 / SQL Server | Empty EF migration is unsafe as an apply vehicle; Sales script is ADO/T-SQL outside ITSM schema |
| Modular monolith / UI–BLL–DAL | Local Sales changes bypass ITSM module boundaries (shared app root) — expected for Sales, **must not** be smuggled into an “ITSM-only” narrative |
| CompanyID tenant isolation | Not addressed by Sales auditor files; ITSM isolation remains in committed ITSM services |
| DTO projection / session gatekeeping | Switch User + login session mutation is **high sensitivity**; ITSM Gate 1 session rules are separate committed work |
| Roles / permissions / routing / audit / notifications | Local dirty set does not add ITSM permission rules; Dev transform only affects notification **origin** on Development publish |
| Production-release dependencies | HEAD `AnmolDristi.csproj` **already references** missing `ClaimAuditorRouting.cs`, `Development.pubxml`, `Web.Development.config` (`6d764b7`) — **clean checkout build integrity risk** |

### 6.2 Technical risks flagged (no fixes implemented)

| ID | Risk | Severity |
| --- | --- | --- |
| T-1 | Clean build of HEAD fails or is incomplete without untracked `ClaimAuditorRouting.cs` (csproj `Compile Include`) | High |
| T-2 | Accidental publish of dirty `Web.config` retargets environment / secrets | High |
| T-3 | Accidental selection of Development publish profile for Live | High |
| T-4 | Applying empty `AddCatalogDisplayOrder` or double-applying SortOrder vs `__MigrationHistory` drift | Medium–High |
| T-5 | Running script `033_…` against wrong env / with `@CommitChanges = 1` without preview acceptance | High |
| T-6 | Shipping Phase E UAT DLL/zip as Live RC (predates Gate 1) | High |
| T-7 | Coupling Sales auditor behaviour into ITSM release decision without Sales owner sign-off | High (governance) |

---

## 7. Classification of changes A–E

Primary category per change cluster (exactly one primary). Evidence is summarized; owners may reclassify.

### A — Production-critical

| Item | Evidence for / against |
| --- | --- |
| **None of the local dirty functional files** are demonstrated as approved ITSM initial Go-Live **features** beyond what is already committed | Gate 1 / Phase E / notification RC already in Git; remediation evidence explicitly excluded Sales dirties and Dev transform from production RC |

**Related packaging note (not a feature ship):** resolving dangling csproj references is **required for a reproducible Live build**, but that is classified under **C** below rather than “ship Sales auditor as ITSM A.”

**Count A (local change clusters):** **0**

### B — Functional enhancement

| Item | Evidence |
| --- | --- |
| `Development.pubxml` + `Web.Development.config` | Useful for Development notification-origin publish; **explicitly out of** production notification RC |

**Count B:** **1** cluster (Dev publish pair)

### C — Technical remediation

| Item | Evidence |
| --- | --- |
| Dangling HEAD csproj references to missing blobs (`ClaimAuditorRouting.cs`, Dev profile/transform) | Introduced in `6d764b7` (+8 lines csproj); files still untracked |
| Empty `AddCatalogDisplayOrder` migration trio | Empty bodies; SortOrder catch-up already in committed `AddSlaTatMonitoring`; prior docs recommend exclude |

**Count C:** **2** clusters

### D — Documentation and evidence

| Item | Evidence |
| --- | --- |
| UAT closure, post–Gate 1 plan, Batch A sheet, Batch A/B evidence, Gate 1 packs, Phase E design doc, Live readiness docs/handover | Untracked markdown + screenshots + results; process artefacts |

**Count D:** **1** large cluster (all ITSM docs/evidence/design listed in §3.3 except scratch/binaries called out as E)

### E — Deferred / unresolved

| Item | Evidence |
| --- | --- |
| Sales auditor routing set (ClaimAuditorRouting + login + SwitchUser + SalesMonthlyReview + SQL 033) | Not ITSM; requirement approval for production **UNKNOWN**; build coupling unresolved |
| Dirty `Web.config` | Content unknown; must not ship blindly |
| `.pubxml.user`, `Output-Build.txt`, Phase E DLL/zip as release candidates, `_tmp-switch.png` | Local/scratch/stale package risk |
| Whether empty migration history row in UAT implies Live need | Docs note UAT may already list migration id while stub empty — DBA decision pending |

**Count E:** **4** clusters (Sales set; Web.config; local tooling/artefacts; migration history ambiguity)

---

## 8. Dependencies and assumptions

### 8.1 Dependencies (FACT / ASSUMPTION)

| Dependency | Type |
| --- | --- |
| Owner selection of **release commit** (HEAD vs Gate 1 `6d764b7` vs other tag) | Decision — **pending** |
| Clean MSBuild package **without** dirty Web.config | Process |
| UAT/LIVE `ItsmPublicBaseUrl` transforms already committed | FACT |
| Sales auditor feature requires Sales/BPO + security approval if ever shipped | ASSUMPTION |
| Live schema compare / migration apply window | Not executed this task (read-only) |
| Parallel Live Deployment Readiness Assessment outcomes | Coordinate; do not silently override |

### 8.2 Assumptions (explicit)

1. “ITSM initial production scope” means the **approved ITSM Phase 1B / Gate 1 / notification** commit set, not every dirty file.
2. Empty EF stubs are **not** acceptable apply vehicles.
3. Binary artefacts under `docs/…/phase-e-…` are **evidence**, not Live installers, unless re-built and re-hashed from the approved commit.

---

## 9. Security and data-integrity considerations

| Topic | Finding |
| --- | --- |
| Secrets | `Web.config` not inspected; must stay out of commits/packages from dirty tree |
| Switch User | Local modification changes auditor session population during impersonation — security-sensitive; ITSM vs Sales ownership unclear for release bundling |
| Tenant isolation | No local ITSM tenant-rule change observed; residual UAT SEC/AUTH gaps remain in evidence packs |
| Data integrity | Script `033_…` rewrites pending auditor assignments; default `@CommitChanges = 0` is a safeguard in the script text, not an execution authorization |
| Notifications | Dev transform is host-scoped; Live still depends on LIVE transform + sender activation (sender not authorized by this SOW) |
| Audit logging | Sales auditor changes do not add ITSM ticket audit events; Gate 1 noted rejected-assign audit gaps remain in committed behaviour |

---

## 10. Testing and acceptance criteria

### 10.1 Already evidenced (quoted / pointed — not re-executed)

- Gate 1 post-deploy verification and final closure assessment under `evidence-gate1-postdeploy-verification-20261209/`.
- Batch A result markdown under `evidence-batch-a/`.
- Batch B **preflight only**.
- Master register (committed) still shows open PARTIAL/BLOCKED/NOT TESTED rows — closure assessment states cycle closed at evidence position **without** declaring Phase 1B acceptance.

### 10.2 Acceptance criteria for **this SOW proposal** (meta)

| Criterion | Status |
| --- | --- |
| Inventory complete for dirty/untracked ITSM-related paths | Met by this document |
| Sales vs ITSM distinguished | Met |
| Initial vs subsequent scopes proposed without approval claim | Met (§8 / §14) |
| Implementation / deploy authorized | **Not met / not claimed** |

### 10.3 Suggested acceptance if owners later approve scopes (RECOMMENDATION only)

| Scope | Suggested AC |
| --- | --- |
| ITSM Initial Production | Clean build from approved commit; LIVE transform origin; smoke Gate 1 eligibility + notification host; DBA schema checklist signed; residual UAT risks explicitly accepted or closed |
| Sales auditor subsequent | Region matrix tests; Switch User; submit path; script 033 preview then controlled commit; no ITSM regression |
| Dev publish subsequent | Publish to ailqaqc; notification link host = Development origin |

Effort for test execution: **TBD** (depends on owner-chosen residual UAT set).

---

## 11. Deployment and rollback considerations

| Topic | Position |
| --- | --- |
| Deploy authorization | **Not granted** by this document |
| Package source | **RECOMMENDATION:** approved commit only; exclude dirty Web.config and untracked Sales/Dev/migration stubs unless separately approved |
| EF migrations | Do **not** apply empty `AddCatalogDisplayOrder`; use committed migration chain + DBA T-SQL packages as separately authorized |
| Rollback | ITSM app rollback = previous IIS package; DB rollback only via owner-approved scripts (Phase E rollback is UAT-oriented per readiness notes — Live-specific rollback still required) |
| Sales script 033 | Rollback not defined in this SOW; treat as one-way data repair unless Sales owners supply reverse runbook |

---

## 12. Effort estimate

| Work package | Estimate | Basis |
| --- | --- | --- |
| Inventory / SOW (this task) | Done | This document |
| Resolve csproj dangling references (include blobs **or** remove includes) + clean Release package | **TBD** | Small engineering change, but needs owner choice between Sales-include vs ITSM-clean |
| Sales auditor feature complete (code review, UAT, script 033) | **TBD** | Cross-module; data migration risk |
| Commit/retain documentation packs | **TBD** | Mostly git add + review; no code |
| Live deploy + smoke | **TBD** | Owned by Live readiness, not this SOW |

Where not defensible from this inspection alone, estimates remain **TBD**.

---

## 13. Risks and unresolved decisions

| ID | Decision / risk | Owner (suggested) | Notes |
| --- | --- | --- | --- |
| D-1 | Which commit is the ITSM Live RC? | Release owner | HEAD is 5 commits ahead of origin; dirty tree ≠ RC |
| D-2 | How to fix csproj references to missing files? | App / release | Include vs remove |
| D-3 | Is Sales regional auditor in any near-term production train? | Sales BPO + IT | Currently **UNKNOWN** for ITSM SOW |
| D-4 | Empty catalog migration / UAT `__MigrationHistory` row | DBA | Exclude stub; reconcile history |
| D-5 | Residual UAT BLOCKED/PARTIAL/NOT TESTED | Product / security | Closure did not convert them to PASS |
| D-6 | Overlap with Live Deployment Readiness FAIL items on dirty tree | Release | Align exclusions; do not edit that assessment from here |

---

## 14. Proposed implementation sequence

**RECOMMENDATION only — not approved.**

1. Freeze **ITSM release commit** identity; push/tag only when owner asks.
2. Remediate csproj dangling references (**C**) on a controlled branch/commit.
3. Build Live package from clean tree; record hashes (Live readiness process).
4. Keep Sales auditor set (**E**) on a **separate** change list / SOW.
5. Optionally add Development publish pair (**B**) under a Development environment SOW.
6. Retain docs/evidence (**D**) via normal documentation commits when authorized.
7. Only then consider Live deploy under a separate authorization.

---

## 15. Deliverables and sign-off criteria

### 15.1 Deliverable of this task

- [x] `docs/06-implementation/ITSM_LOCAL_CHANGES_SOW.md` (this file)

### 15.2 Sign-off criteria for using this SOW later

| Sign-off | Meaning |
| --- | --- |
| Inventory acknowledged | Owners agree the file list/clusters are complete enough to decide |
| Scope selection | Owners pick Initial vs Subsequent lists below |
| Implementation authorization | **Separate** written authorization — not implied here |

No signature block is pre-filled. No PASS/approval is asserted.

---

## 16. Explicit exclusions

This SOW proposal **excludes** and does **not** authorize:

1. Modification of application source, SQL, roles, tickets, or configuration (beyond creating this document).
2. Inclusion of dirty `AnmolDristi/Web.config` in any package.
3. Production or UAT execution of `033_TransferPendingAuditToAuditOne_ByRegion.sql`.
4. Applying empty `202611260458188_AddCatalogDisplayOrder` as a Live migration.
5. Treating Phase E UAT DLL/ZIP artefacts as the Live RC.
6. Declaring Phase 1B acceptance or Go-Live readiness.
7. Editing the UAT master register or Gate 1 / Batch evidence bodies.
8. Editing `ITSM_LIVE_DEPLOYMENT_READINESS_ASSESSMENT.md` or other parallel readiness deliverables.
9. Resolving Sales TA/DA open conflicts in `docs/INDEX.md` §8 by inference.
10. Sender/SMTP activation or Live DB mutation.

---

## 17. Prioritization recommendation (two scopes)

### 17.1 Initial Production Release (proposed — **not approved**)

Include **only** what is demonstrably necessary for the **approved ITSM** initial Go-Live **from Git history**, plus packaging hygiene:

| Include | Rationale |
| --- | --- |
| Approved ITSM commit set (owner-chosen; e.g. Gate 1 lineage through notification fixes as separately certified) | Already reviewed in commits / UAT packs |
| Committed UAT/LIVE notification transforms | Production RC evidence |
| **C:** Fix dangling csproj references so clean build matches RC | Build integrity |

| Exclude from Initial | Rationale |
| --- | --- |
| Sales auditor routing files + script 033 | Not ITSM; approval UNKNOWN |
| Dirty Web.config / `.pubxml.user` | Env/secret / local tooling risk |
| Empty CatalogDisplayOrder migration | Superseded / unsafe stub |
| Development.pubxml / Web.Development.config | Out of production notification RC |
| Phase E binary packages as installers | Stale vs Gate 1 |
| Uncommitted evidence markdown | May be committed as docs later; not runtime |

### 17.2 Subsequent Enhancement Release (proposed — **not approved**)

| Item | Notes |
| --- | --- |
| Sales regional auditor routing + controlled data transfer | Own SOW, Sales UAT, security review |
| Development publish/transform formalization | Dev environment only |
| Catalog migration history cleanup | DBA-led |
| Remaining UAT BLOCKED/PARTIAL/NOT TESTED closure | New authorized UAT cycle |
| Optional ITSM enhancements deferred from Phase 1B | Per product backlog — not inferred here |

---

## 18. Overlaps and conflicts with Live Deployment Readiness

**FACT (overlap awareness only):** The parallel assessment already flags dirty `Web.config`, untracked `ClaimAuditorRouting.cs`, empty catalog migration, Development publish files, and stale Phase E packages as package risks. This SOW **agrees on those facts** and proposes SOW-oriented scope splits. It does **not** amend that assessment’s verdicts or checkboxes.

**Conflicts to manage (not resolved here):**

- ITSM Gate 1 commit `6d764b7` **project file** coupling to Sales/`ClaimAuditorRouting` and Dev transform paths.
- Documentation design for Phase E vs Live data readiness.
- UAT residuals vs pressure to ship Initial Production.

---

## Document control

| Version | Date | Note |
| --- | --- | --- |
| 0.1-proposal | 2026-12-09 | Initial inventory SOW proposal from working-tree inspection only |
