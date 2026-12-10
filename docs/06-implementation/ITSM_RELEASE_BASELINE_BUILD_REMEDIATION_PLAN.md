# ITSM — Release Baseline Freeze and Build Remediation Plan

| Field | Value |
| --- | --- |
| Document type | Release baseline + build remediation **plan** (not a Go-Live authorization, not a PASS build certificate) |
| Prepared | 2026-12-09 |
| Repository | `D:\PersonalRnD\AminrupWorks\Anmol_Digitization` |
| Mode | **READ-ONLY** inspection + this single document. No source/config/project edits, no build/publish, no SQL, no Git mutations, no package creation, no deployment |
| Candidate branch | `cursor/itsm-phase1b-controlled-uat-consolidated` |
| Candidate HEAD | `de8de545571e9fee990ce987ce51723b2514adfc` |
| Gate 1 commit | `6d764b7c6bfa0bd9f9a9c58c9be295080cc2601f` |
| Parallel docs (not modified) | `ITSM_LIVE_DEPLOYMENT_READINESS_ASSESSMENT.md`, `ITSM_LOCAL_CHANGES_SOW.md`, UAT evidence/register/closure packs |

**Status vocabulary:** **PASS** | **FAIL** | **BLOCKED** | **NOT VERIFIED** | **CONDITIONAL**.

**Overall verdict:** Candidate HEAD matches the expected tip and its **runtime tree equals Gate 1**, but a **clean checkout of the committed project cannot be treated as buildable** until dangling `AnmolDristi.csproj` references are remediated. No Live RC package was produced in this task. Production readiness remains **not claimed**.

---

## 1. Verified repository baseline

### 1.1 Git identity

| Check | Expected | Observed 2026-12-09 | Status |
| --- | --- | --- | --- |
| Branch | `cursor/itsm-phase1b-controlled-uat-consolidated` | Same | **PASS** |
| HEAD | `de8de545571e9fee990ce987ce51723b2514adfc` | Same (`de8de54`) | **PASS** |
| Upstream | `origin/cursor/itsm-phase1b-controlled-uat-consolidated` | Tracks; left-right **5 ahead / 0 behind** | **CONDITIONAL** |
| Origin tip | — | `277ebb0711c246ce4e37e6a587cf353422c3ac82` | **PASS** (fact) |
| Remote | — | `https://github.com/Aminrup-Technologies/Anmol_Digitization.git` | **PASS** |
| Staged files | — | **0** | **PASS** |
| Working tree dirty | Expected dirty (preserve) | **5** modified tracked; **27** untracked status paths (dirs expand to more files) | **PASS** (preserved) |

HEAD tip subject:

`docs(itsm): record Phase 1B pending-case appsuat UAT retest evidence`  
Author/date: KK - TL / 2026-12-08 18:19:09 +0530

### 1.2 Commits ahead of origin (not fully pushed)

| Commit | Subject | Runtime (`AnmolDristi/` / `Database/` / `tests/`) | Docs |
| --- | --- | --- | --- |
| `eae4760` | fix(itsm): scope notification origin to `ItsmPublicBaseUrl` for UAT/LIVE RC | **Yes** (17 paths) | Yes (3) |
| `c6ffb4f` | docs(itsm): Phase 1B and Phase E controlled UAT evidence | **No** | Yes (389) |
| `726bbc2` | docs(itsm): A5 appsuat regression UAT evidence | **No** | Yes (10) |
| `6d764b7` | feat(itsm): enforce agent eligibility and queue access rules (**Gate 1**) | **Yes** (18 paths) | No |
| `de8de54` | docs(itsm): Phase 1B pending-case appsuat UAT retest evidence | **No** | Yes (20) |

### 1.3 Working-tree inventory (pre-task snapshot — preserve)

**Modified (unstaged):**

- `AnmolDristi/Properties/PublishProfiles/ailqaqc.aminruptechnologies.co.in - Web Deploy.pubxml.user`
- `AnmolDristi/SalesMonthlyReview.aspx.cs`
- `AnmolDristi/SwitchUserHelper.cs`
- `AnmolDristi/Web.config` *(security boundary — content not inspected)*
- `AnmolDristi/login.aspx.cs`

**Untracked (status-level paths):** include `ClaimAuditorRouting.cs`, empty `AddCatalogDisplayOrder` migration trio, `Development.pubxml` + `Web.Development.config`, Sales SQL `033_…`, Live readiness/SOW/UAT evidence trees, Phase E DLL/ZIP artefacts, build logs. Full bucket analysis lives in the Local Changes SOW (quoted inventory; not re-adjudicated here).

**This task** adds only: `docs/06-implementation/ITSM_RELEASE_BASELINE_BUILD_REMEDIATION_PLAN.md`.

### 1.4 Baseline section status

| Finding | Status |
| --- | --- |
| Candidate branch/HEAD match | **PASS** |
| Tree usable as “already frozen ship set” without remediation | **FAIL** (dangling project refs + dirty local sources) |
| Push/tag freeze executed | **NOT VERIFIED** / **BLOCKED** (forbidden this task) |

---

## 2. Candidate release commit comparison

### 2.1 Gate 1 (`6d764b7`) vs candidate HEAD (`de8de545`)

| Dimension | Result | Status |
| --- | --- | --- |
| `AnmolDristi/` tree diff | **Empty** | **PASS** (identical runtime app tree) |
| `Database/` tree diff | **Empty** | **PASS** |
| Diff content | Documentation/evidence only under `docs/06-implementation/evidence-appsuat-phase1b-pending-20261208/` (+ related UAT report files) | **PASS** (docs-only delta) |

**Implication:** For **application binaries and committed SQL companions**, Gate 1 and candidate HEAD are the same source tip. Choosing `de8de545` does **not** add ITSM runtime behaviour beyond `6d764b7`; it only anchors additional UAT evidence commits.

### 2.2 What Gate 1 actually changed (runtime)

Gate 1 `6d764b7` (non-docs):

| Area | Paths (summary) |
| --- | --- |
| Project | `AnmolDristi/AnmolDristi.csproj` (+8 lines — see §4) |
| ITSM BLL | `DispatchService`, `ItsmTicketAccess`, `ReopenOwnershipRules`, `SupportGroupRules`, `TicketListService`, `TicketUpdateService`; **new** `ItsmAgentEligibilityRules`, `TicketListAccessRules` |
| ITSM DAL | **new** `ItsmAgentRoleLookup` |
| ITSM UI | `TicketList.aspx.cs` |
| Assembly | `InternalsVisibleTo("ItsmAuthorizationIntegrationTests")` |
| Tests | Authorization / Reopen / SupportGroup test project updates |

Gate 1 does **not** modify `login.aspx.cs`, `SwitchUserHelper.cs`, or `SalesMonthlyReview.aspx.cs` in the commit. Those callers of `ClaimAuditorRouting` exist only as **local dirty** edits.

### 2.3 Runtime still required that predates Gate 1 (dependencies)

| Commit | Role for Live RC |
| --- | --- |
| `eae4760` | Notification origin scoped to `ItsmPublicBaseUrl`; `UAT.pubxml` / `LIVE.pubxml`; `Web.UAT.config` / `Web.LIVE.config`; NotificationTests |
| `277ebb0` and earlier Phase 1B / Phase E lineage (e.g. `c61f1e8`, `1b577ef`, `7838468`, …) | Company-wide routing, group/tenant rules, R6–R10 / TAT / mobile candidate surface |

Origin tip `277ebb0` **lacks** both notification RC (`eae4760`) and Gate 1 (`6d764b7`). Shipping origin tip alone would **omit** those runtime fixes.

### 2.4 Comparison status

| Finding | Status |
| --- | --- |
| Gate 1 ↔ HEAD runtime identity | **PASS** |
| Documentation-only commits after Gate 1 identified | **PASS** |
| “Every post–Gate 1 commit is production runtime” | **FAIL** (disproven — docs-only tip) |

---

## 3. Committed ITSM runtime scope

Independent of the dirty working tree. Scope is what Git contains at `6d764b7` / `de8de545` (identical for `AnmolDristi/` + `Database/`).

### 3.1 Runtime source (committed)

| Bucket | At HEAD (facts) |
| --- | --- |
| ITSM UI | 7 pages + handlers: `CreateTicket`, `TicketList`, `TicketDetail`, `ApprovalConfig`, `CategoryConfig`, `SupportGroupConfig`, `SlaConfig`, `DownloadAttachment.ashx` (+ code-behinds/designers; 25 paths under `ITSM/UI/`) |
| ITSM BLL | 53 paths under `ITSM/BLL/` (includes Gate 1 eligibility/queue rules + notification URL rules) |
| ITSM DAL | 68 paths under `ITSM/DAL/` including **28** migration artefacts (9 migrations × `.cs`/`.Designer.cs`/`.resx` pattern + `Configuration.cs`) |
| Host project | Single web app `AnmolDristi/AnmolDristi.csproj` (.NET Framework **v4.8**); solution `AnmolDristi.sln` contains **only** that project |
| Shared host code | Non-`ITSM/` application surface ships with the same assembly (Sales/VMS/HRMS/etc. already in the monolith). **Committed** login still uses hardcoded Sales auditor session values — not the untracked router |

### 3.2 Project / solution / dependencies (committed)

| Item | Fact |
| --- | --- |
| Solution | `AnmolDristi.sln` → `AnmolDristi\AnmolDristi.csproj` |
| NuGet | `AnmolDristi/packages.config` (**36** packages); EF **6.4.4**, Newtonsoft.Json **13.0.3**, etc. HintPaths under `..\packages\` |
| Output | Debug/Release `OutputPath` = `bin\` |
| Local `packages\` / `bin\` / `obj\` | Present on this machine — **must not** be treated as release evidence |

### 3.3 Database scripts / migrations (committed)

**EF migrations (committed ids):**

- `202608120550515_InitialItsmSchema`
- `202608201200000_AddTicketAuditLog`
- `202608210700000_AddTicketCompanyId`
- `202608220132564_AddBranchLegacyId`
- `202608240451107_AddApprovalConfiguration`
- `202611261430000_AddSupportGroups`
- `202611262145000_AddSlaTatMonitoring` *(includes catalog SortOrder catch-up notes)*
- `202611271610000_AddResolutionAttachmentPurpose`
- `202612041200000_CompanyWideCategoryRouting`

**Companion T-SQL under `AnmolDristi/Database/` (committed sample):**  
`itsm_company_wide_category_routing.sql` (+ `_ROLLBACK`), `itsm_r6_support_groups.sql`, `itsm_r7_*`, `itsm_r8_resolution_attachment.sql`, `itsm_phase1b_permissions.sql`, `itsm_role_permissions.sql`, `itsm_navigation_permissions.sql`, `itsm_catalog_display_order.sql`, etc.

Phase E company-wide script header states **appsuat DBA path**, refuse gates, and “do not run EF Update-Database for the same change against the same database.” Live apply order remains **NOT VERIFIED** here (no DB connection).

### 3.4 Configuration (committed)

| Item | In HEAD? | Role |
| --- | --- | --- |
| `Web.config` | Yes (tracked) | Host config — **do not ship dirty local copy** |
| `Web.Release.config` | Yes | Release transforms (notification key removal / fail-closed behaviour per remediation evidence) |
| `Web.UAT.config` | Yes | UAT `ItsmPublicBaseUrl` |
| `Web.LIVE.config` | Yes | LIVE `ItsmPublicBaseUrl` = `https://apps.anmolindustries.com` |
| `UAT.pubxml` / `LIVE.pubxml` | Yes | FileSystem publish to `D:\DeployPackages-UAT` / `D:\DeployPackages-LIVE` |
| `LocalDeploy.pubxml` | Yes | Local package root (deletion root — not Live RC output) |
| `Web.Development.config` / `Development.pubxml` | **No** (untracked only) | Dev-only; see §4 |

### 3.5 Documentation-only commits (not runtime)

`c6ffb4f`, `726bbc2`, `de8de54` (and similar evidence packs) — **exclude** from binary package; retain as process evidence.

### 3.6 Outside ITSM (committed monolith reality)

The Live package of `AnmolDristi.dll` always contains non-ITSM modules. That is architectural fact, not an invitation to include **local Sales auditor** dirties. Untracked/dirty Sales auditor routing is **out of ITSM release functional scope**.

### 3.7 Scope section status

| Finding | Status |
| --- | --- |
| Committed ITSM module inventory at HEAD | **PASS** |
| Dirty tree equated to committed scope | **FAIL** (must not) |
| Live DB apply state of migrations/scripts | **NOT VERIFIED** |

---

## 4. Missing project reference analysis

### 4.1 How the dangling refs entered the tip

Commit `6d764b7` added to `AnmolDristi.csproj`:

1. `<None Include="Properties\PublishProfiles\Development.pubxml" />`
2. `<None Include="Web.Development.config">` (+ `DependentUpon` Web.config)
3. Gate 1 compile includes for ITSM eligibility/access/lookup types (**blobs present**)
4. `<Compile Include="ClaimAuditorRouting.cs" />` (**blob absent from Git at this tip**)

Notification RC `eae4760` / `tests/ITSM.NotificationTests/ConfigurationTests.cs` still asserts:

- R-3: Development.pubxml **not** registered  
- R-6: Web.Development.config **not** registered  
- R-7: ClaimAuditorRouting.cs **not** a Compile include  

Gate 1 therefore **regresses** those RC configuration contracts in the project file while leaving the blobs untracked.

### 4.2 Reference matrix

| Reference | Project | In HEAD blob? | Working tree only? | Required to compile? | Required to publish Live? | Module | Safe to exclude from ITSM Live RC? |
| --- | --- | --- | --- | --- | --- | --- | --- |
| `ClaimAuditorRouting.cs` (`Compile`) | `AnmolDristi.csproj` | **No** | **Yes** (untracked; also on `478db06` Sales branch — **different** SHA256 than local file) | **Yes** for committed csproj (missing Compile input) | No (not ITSM behaviour; committed callers do not reference it) | Sales TA/DA (not ITSM) | **Yes for product scope**; **No for current committed csproj** until include removed or blob committed under Sales approval |
| `Development.pubxml` (`None`) | `AnmolDristi.csproj` | **No** | **Yes** | **No** for CoreCompile (observed: prior Gate 1 worktree built after removing only the Compile line while leaving these None lines) | **No** (Live uses `LIVE.pubxml`) | ITSM Dev packaging | **Yes** — exclude from Live; restore notification RC exclusion |
| `Web.Development.config` (`None`) | `AnmolDristi.csproj` | **No** | **Yes** | **No** for CoreCompile (same observation) | **No** (Live uses `Web.LIVE.config`) | ITSM Dev transform | **Yes** — exclude from Live |
| `202611260458188_AddCatalogDisplayOrder.*` | **Not** referenced by csproj | **No** | **Yes** (empty `Up`/`Down`) | **No** | **No** | ITSM EF stub / leftover | **Yes** — exclude; SortOrder catch-up already in committed `AddSlaTatMonitoring` |
| Designer casing `*.designer.cs` vs tracked `*.Designer.cs` | `AnmolDristi.csproj` | Tracked as `Designer.cs` | N/A on Windows | **CONDITIONAL** on case-sensitive FS; **PASS** on this Windows/.NET Framework host | N/A | ITSM migrations | Not an ITSM exclusion issue on current host |

### 4.3 Related dirty files (not project includes, but release hazards)

| Path | Notes | Exclude from ITSM Live RC? |
| --- | --- | --- |
| Dirty `login.aspx.cs` / `SwitchUserHelper.cs` / `SalesMonthlyReview.aspx.cs` | Call untracked `ClaimAuditorRouting` | **Yes** |
| Dirty `Web.config` | Security boundary; values not inspected | **Yes** (never package dirty copy) |
| Dirty `.pubxml.user` | Machine-local publish state | **Yes** |
| Untracked SQL `Database/Scripts/033_…` | Sales pending-auditor transfer | **Yes** |
| Phase E UAT `AnmolDristi.dll` / ZIP under docs evidence | Predates Gate 1; stale package risk | **Yes** as Live installer |

### 4.4 Reference section status

| Finding | Status |
| --- | --- |
| Dangling Compile at Gate 1 / HEAD proven | **FAIL** (clean tree integrity) |
| Dev None refs dangling | **FAIL** vs notification RC contract; **CONDITIONAL** vs compile |
| Empty catalog migration not in csproj | **PASS** (no compile coupling) / **CONDITIONAL** (schema history ambiguity for DBA) |

**No project references were added, removed, or modified by this task.**

---

## 5. Clean-checkout build feasibility

### 5.1 What was and was not done

| Action | Status |
| --- | --- |
| Build/publish in the primary working tree | **Not run** (would risk bin/obj churn) |
| SQL / DB | **Not run** |
| Inspect project configuration + prior evidence | **Done** |
| Inspect existing detached worktree at `6d764b7` | **Done** (read-only) |

### 5.2 Committed-tree compile integrity (static)

| Revision | Missing `Compile` inputs in Git | Missing `None` inputs in Git | Status |
| --- | --- | --- | --- |
| `eae4760` (notification RC) | **0** | (Dev files intentionally absent and **not** referenced) | **PASS** (static) |
| `6d764b7` (Gate 1) | **1** — `ClaimAuditorRouting.cs` | **2** — `Development.pubxml`, `Web.Development.config` | **FAIL** |
| `de8de545` (candidate HEAD) | Same as Gate 1 | Same as Gate 1 | **FAIL** |

### 5.3 Historical worktree observation (quoted / local evidence — not a certification)

Path: `%TEMP%\itsm-rc-clean-6d764b7-20261208-181858` (detached `6d764b7`).

| Observation | Fact |
| --- | --- |
| Clean checkout initially lacks `ClaimAuditorRouting.cs` and Dev profile/transform blobs | Confirmed |
| Worktree `AnmolDristi.csproj` is **locally modified**: removes only the `ClaimAuditorRouting.cs` Compile line | Confirmed via `git diff` |
| `AnmolDristi\bin\AnmolDristi.dll` exists (timestamp 2026-12-08 18:20:03) after that local edit | Confirmed |
| That DLL proves **committed** `6d764b7` builds without remediation | **FAIL** — build used a **non-committed** csproj edit |
| Reproducible clean Release build of untouched Gate 1/HEAD | **NOT VERIFIED** this task |

Earlier Phase E clean-publish evidence (`c61f1e8`, docs under `phase-e-company-wide-routing-uat/…`) is **quoted historical** success for a **pre–Gate 1** commit and must not be reused as Gate 1 / HEAD Live package proof.

### 5.4 Proposed isolated build approach (owner authorization required — not executed)

Goal: prove compile/publish **without** touching the dirty primary tree.

1. Create a **new** detached worktree or clone at the **approved** commit (recommend post-remediation commit; see §8–§10).  
   Example pattern (authorization only):  
   `git worktree add --detach <NEW_DIR> <APPROVED_SHA>`
2. NuGet restore against `AnmolDristi/packages.config` into that tree’s `packages\` (or solution restore).
3. MSBuild Release, dedicated logger under a **new** evidence folder, e.g.  
   `docs/06-implementation/evidence-live-rc-YYYYMMDD/artifacts/`  
   Suggested command shape:  
   `"C:\Program Files (x86)\Microsoft Visual Studio\18\BuildTools\MSBuild\Current\Bin\MSBuild.exe" AnmolDristi.sln /t:Rebuild /p:Configuration=Release /p:Platform="Any CPU" /p:BaseOutputPath=<SEP_OUT>\ /p:OutputPath=<SEP_OUT>\bin\ /p:IntermediateOutputPath=<SEP_OUT>\obj\ /fl /flp:logfile=<EVIDENCE>\release-rebuild.log`
4. Live FileSystem publish using committed `LIVE.pubxml` only, with publishUrl overridden to an evidence-owned directory (do **not** reuse stale `D:\DeployPackages-LIVE` contents without backup). Record SHA256 of `AnmolDristi.dll` and zip.
5. Refuse any copy of primary-tree dirty `Web.config`, Sales auditor files, Dev profile, or Phase E UAT zips into the package.

**MSBuild is available** on this machine at the BuildTools path above — tool presence **PASS**; authorized clean rebuild **NOT VERIFIED**.

### 5.5 Feasibility section status

| Finding | Status |
| --- | --- |
| Clean checkout of committed Gate 1/HEAD without local files | **FAIL** (Compile) |
| Isolated worktree approach feasible after remediation | **CONDITIONAL** (owner auth + csproj fix commit) |
| Current primary tree “looks built” via existing bin | **NOT VERIFIED** as RC (dirty + untracked sources may have contributed historically) |

---

## 6. Proposed Live RC artifact inventory

Do **not** create the package in this task. Proposed set for an ITSM Live RC **after** build remediation and owner approval:

### 6.1 Required assemblies / bin

| Artifact | Notes |
| --- | --- |
| `AnmolDristi.dll` | Primary web app assembly from **Release** build of approved commit |
| Dependent bin DLLs from NuGet/HintPath set | EF6, Newtonsoft.Json, CodeDom providers, etc., as emitted by publish |
| Do not reuse | Docs-tree Phase E UAT DLL/ZIP; primary-tree `bin` without provenance |

### 6.2 ITSM pages and supporting files

| Set | Contents |
| --- | --- |
| ITSM UI | All `ITSM/UI/*.aspx` (+ `.cs` if updateable precompile leaves them), `.ashx`, designers as published |
| Views/static from host | Site master pages, shared CSS/JS/Resources referenced by ITSM pages (monolith publish set) |
| Precompile mode | `LIVE.pubxml`: `PrecompileBeforePublish=True`, `EnableUpdateable=True`, `DebugSymbols=False` |

### 6.3 Configuration structure

| Item | Rule |
| --- | --- |
| Packaged `Web.config` | Result of **Release + LIVE** transforms from a **clean** tree — never the dirty working copy |
| `ItsmPublicBaseUrl` | Must be `https://apps.anmolindustries.com` after LIVE transform |
| Connection strings / secrets | Owner/ops private verification — **not** inspected here (**NOT VERIFIED**) |
| Transforms themselves | Ship via publish pipeline; `None`/DependentUpon items should not be deployed as content |

### 6.4 Static assets

Host `Resources/**` (jQuery, SignalR, DataTables, etc.) as included by the web publish profile — no separate ITSM-only static root under `ITSM/`.

### 6.5 SQL / DBA (separate from IIS package)

| Class | Examples | Execution |
| --- | --- | --- |
| Companion T-SQL | `AnmolDristi/Database/itsm_*.sql` including Phase E routing + rollback, R6–R8, permissions, catalog | **DBA-owned**, named environment, refuse gates; Live variants may differ from appsuat headers |
| EF migrations | Committed migration set in §3.3 | Authority **EF vs script** must be chosen by DBA — do not double-apply |
| Untracked empty `AddCatalogDisplayOrder` | — | **Do not apply** |
| Sales `033_…` | — | **Out of ITSM Live RC** |

### 6.6 Inventory section status

| Finding | Status |
| --- | --- |
| Inventory proposed from committed structure | **PASS** (proposal) |
| Package produced / hashed for Gate 1 or HEAD | **FAIL** / **NOT VERIFIED** |

---

## 7. Exclusions

Must **never** be packaged into the ITSM Live RC (unless a separate, explicitly approved SOW says otherwise):

1. Dirty / local `AnmolDristi/Web.config`
2. Untracked `ClaimAuditorRouting.cs` and dirty Sales callers (`login.aspx.cs`, `SwitchUserHelper.cs`, `SalesMonthlyReview.aspx.cs`)
3. Untracked `Development.pubxml` / `Web.Development.config` (and any publish targeting Development host)
4. Untracked empty `202611260458188_AddCatalogDisplayOrder.*`
5. `Database/Scripts/033_TransferPendingAuditToAuditOne_ByRegion.sql`
6. `*.pubxml.user` and machine-local publish state
7. Stale Phase E UAT `AnmolDristi.dll` / ZIP packages under docs evidence trees
8. `Output-Build.txt`, scratch screenshots, IIS JSON prechecks used only as historical evidence
9. Secrets, credentials, private connection-string values from local config
10. Primary-tree `bin\` / `obj\` copied without a clean, logged rebuild

---

## 8. Minimal remediation list

Engineering changes are **proposed only** — not implemented here.

| ID | Remediation | Why | Owner |
| --- | --- | --- | --- |
| R-1 | On a controlled commit: remove `<Compile Include="ClaimAuditorRouting.cs" />` from `AnmolDristi.csproj` **or** commit an approved Sales blob with Sales sign-off | Restore clean Compile graph; keep Sales feature out of silent ITSM ship | Release + Sales (if include) |
| R-2 | Remove `<None>` includes for `Development.pubxml` and `Web.Development.config` from the Live tip **or** commit those files under a Dev-only SOW that is still excluded from Live publish | Restore notification RC R-3/R-6; avoid false “missing file” publish confusion | Release / ITSM |
| R-3 | Do **not** commit empty `AddCatalogDisplayOrder` stubs; DBA decides `__MigrationHistory` handling if UAT already recorded the id | Prevent empty migration apply | DBA / ITSM |
| R-4 | Freeze release from clean worktree/clone of post–R-1/R-2 SHA; ignore dirty primary tree | Reproducibility | Release |
| R-5 | Produce LIVE FileSystem package; record SHA256 + commit SHA in a new evidence folder | Replace stale Phase E packages | Build / Release |
| R-6 | Keep Sales auditor work on its own SOW/branch (`478db06` lineage); no hitchhiking on ITSM Live | Governance | Sales owner |
| R-7 | Decide whether tip tag is `6d764b7` (code) or `de8de545` (code + docs tip) — runtime identical today | Baseline clarity | Release owner |
| R-8 | Align NotificationTests expectations if project file intentionally changes again | Avoid silent test contract drift | ITSM eng |

**Minimal ITSM-clean path (recommended):** R-1 remove Compile include + R-2 remove Dev None includes + R-4/R-5 rebuild/publish. Do **not** commit Sales dirties for ITSM Live.

---

## 9. Risks and dependencies

| ID | Risk / dependency | Status |
| --- | --- | --- |
| K-1 | Committed Gate 1/HEAD csproj does not clean-compile | **FAIL** |
| K-2 | Accidental packaging of dirty `Web.config` | **FAIL** if process weak |
| K-3 | Stale Phase E zip mistaken for Gate 1 Live RC | **FAIL** as candidate |
| K-4 | Live DB schema / migration apply order | **NOT VERIFIED** |
| K-5 | Notification sender activation on Live | **NOT VERIFIED** / unauthorized here |
| K-6 | Branch 5 commits ahead of origin — remote freeze incomplete | **CONDITIONAL** |
| K-7 | UAT residual BLOCKED/PARTIAL/NOT TESTED cases (quoted from readiness/closure) | **CONDITIONAL** acceptance required |
| K-8 | Company-wide routing scripts are appsuat-guarded — Live script variant needed | **CONDITIONAL** |
| K-9 | Monolith deploy always ships non-ITSM modules | Accepted architecture — control via exclusions |
| K-10 | Existing `%TEMP%` Gate 1 worktree already has local csproj edit + DLL — not authoritative RC | **FAIL** as certification |

---

## 10. Required owner decisions

| # | Decision | Options | Blocking? |
| --- | --- | --- | --- |
| D-1 | **Release code baseline SHA** | A) `6d764b7` (Gate 1 code) · B) `de8de545` (same code + docs tip) · C) other | Yes |
| D-2 | **How to fix ClaimAuditorRouting Compile include** | A) Remove from csproj (ITSM-clean) · B) Commit Sales-approved source + optionally Sales callers · C) defer Live until Sales SOW lands | Yes for build |
| D-3 | **Development profile/transform refs** | A) Remove from csproj (align notification RC) · B) Commit Dev files but ban Live publish use | Yes for contract clarity |
| D-4 | **Authorize isolated clean Rebuild + LIVE publish** to a new evidence output directory | Approve command + paths | Yes for package proof |
| D-5 | **Push / tag policy** for the 5 unpushed commits + remediation commit | Push tip? Create `rc-*` / ITSM tag? | Process |
| D-6 | **DBA Live apply authority** | EF migrations vs companion scripts; Live refuse-gate values; include/exclude catalog history id | Yes for DB |
| D-7 | **Residual UAT risk acceptance** | Accept open register rows vs finish fixtures before Live | Product / Security |
| D-8 | **Go-Live authorization** | Explicit CAB/owner sign-off — **not** implied by this plan | Yes |

This plan does **not** make any of D-1…D-8.

---

## 11. Recommended execution sequence

1. **Freeze intent:** Treat `6d764b7` as the ITSM **runtime** baseline (or `de8de545` if owners want the docs tip SHA); acknowledge runtime trees are identical.  
2. **Owner D-2/D-3:** Prefer ITSM-clean csproj remediation (remove ClaimAuditor Compile + Dev None includes) on a **new** controlled commit — do not silently commit Sales dirties.  
3. **Owner D-4:** Authorized isolated worktree/clone at the remediated SHA; NuGet restore; Release Rebuild to a **new** evidence artifacts directory; capture logs.  
4. **LIVE publish** via committed `LIVE.pubxml` (override publishUrl into evidence dir if needed); hash DLL/zip; record commit SHA.  
5. **DBA track (parallel):** Live schema compare; choose EF vs script path; prepare Live-guarded scripts; never apply empty `AddCatalogDisplayOrder`.  
6. **Ops track:** IIS backup, app-pool, transform verification, smoke list, rollback zip.  
7. **Exclusions audit:** Confirm §7 list absent from package.  
8. **Only then:** Owner Go-Live decision (D-8).  

Do **not** move the existing branch tip or create a release branch in this task.

---

## 12. Findings scorecard (summary)

| # | Area | Status |
| --- | --- | --- |
| 1 | Branch / HEAD match candidate | **PASS** |
| 2 | Origin fully contains tip | **CONDITIONAL** (ahead 5) |
| 3 | Dirty tree preserved | **PASS** |
| 4 | Gate 1 ↔ HEAD runtime identity | **PASS** |
| 5 | Post–Gate 1 commits all runtime | **FAIL** (docs-only tip) |
| 6 | Committed ITSM scope identifiable | **PASS** |
| 7 | Clean Compile of committed Gate 1/HEAD | **FAIL** |
| 8 | Dev profile required for Live publish | **PASS** (not required) |
| 9 | Clean Live package exists for Gate 1/HEAD | **FAIL** / **NOT VERIFIED** |
| 10 | Production-ready / Go-Live | **BLOCKED** / **NOT VERIFIED** (no reproducible package; readiness gates elsewhere remain open) |

---

## 13. Release baseline recommendation

**Most defensible ITSM runtime baseline today:** commit **`6d764b7c6bfa0bd9f9a9c58c9be295080cc2601f`** (Gate 1), which already includes notification RC `eae4760` in its ancestry.

**Candidate HEAD `de8de545…`:** acceptable as a **documentation tip** over the same runtime tree; it does **not** improve buildability.

**Do not ship from the dirty primary working tree.**

**Do not treat origin tip `277ebb0` as the Live ITSM RC** — it lacks notification origin + Gate 1 runtime.

**Build caveat (blocking):** neither `6d764b7` nor `de8de545` is a clean-checkout Compile-complete tip until R-1 (and preferably R-2) lands. The last statically Compile-complete ITSM tip observed in this inspection is **`eae4760`**, which **omits Gate 1 eligibility/queue enforcement** — therefore **not** recommended as the functional Live baseline if Gate 1 is in scope.

**Recommended ship shape:**  
`Gate 1 functional tree` + `minimal csproj remediation commit` + `clean LIVE package with hashes` + `DBA/ops gates` — then owner Go-Live.

---

## 14. Working-tree preservation note

| Moment | State |
| --- | --- |
| Before | Branch/HEAD as §1; 5 modified; 27 untracked status paths; 0 staged |
| After | Same pre-existing dirties preserved; **only** this plan file added as a new untracked path |

No commits, resets, stashes, checkouts of dirty files, builds, publishes, SQL, or edits to Live Readiness / Local Changes SOW / UAT closure documents.

---

*End of plan. This document invents no approvals and does not certify that the release is buildable or production-ready.*
