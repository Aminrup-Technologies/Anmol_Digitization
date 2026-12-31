# ITSM — Live Deployment Readiness Assessment

**Assessment date:** 2026-12-09  
**Mode:** Read-only inspection + this single report. No deploy, SQL execution, migrations, source/config edits, IIS changes, register edits, commit, or push.  
**Repository:** `D:\PersonalRnD\AminrupWorks\Anmol_Digitization`  

**Overall recommendation:** **Do not deploy ITSM to production on the current evidence.** See §14.

Statuses used: **PASS** | **FAIL** | **BLOCKED** | **NOT VERIFIED** | **CONDITIONAL**.

---

## 1. Executive assessment

| Question | Answer |
|---|---|
| Is the current ITSM release technically and operationally ready for production? | **No** — not on verified evidence |
| Can Go-Live be recommended? | **No** |
| Is Phase 1B acceptance implied? | **No** |
| Is the UAT cycle closed? | **Yes** (at evidence position only) — see UAT closure assessment |

**Primary blockers:** unclean release tree (modified `Web.config` + untracked sources); no production-certified package tied to Gate 1 / HEAD; Live DB schema/migration apply order **NOT VERIFIED**; Live IIS/rollback/ops approvals **NOT VERIFIED**; Phase 1B register still 19 NOT TESTED / 8 BLOCKED / 5 PARTIAL; notification sender activation unauthorized/unverified.

---

## 2. Verified repository and release baseline

| Check | Status | Evidence | Impact | Required action | Owner |
|---|---|---|---|---|---|
| Branch | **PASS** | `cursor/itsm-phase1b-controlled-uat-consolidated` | Matches expected | None | — |
| HEAD | **PASS** | `de8de545571e9fee990ce987ce51723b2514adfc` | Matches previously reported | Treat as UAT tip, not auto-ship | Release owner |
| Ahead of origin | **CONDITIONAL** | Ahead **5** commits | Local tip includes commits not on `origin/...` tip `277ebb0` | Confirm what will ship; push only if authorized | Release owner |
| Latest ITSM implementation commit | **PASS** | `6d764b7` — `feat(itsm): enforce agent eligibility and queue access rules` | Gate 1 code | Include in release candidate selection | ITSM owner |
| Relevant ITSM commits (sample) | **PASS** | `eae4760` ItsmPublicBaseUrl; `c61f1e8` Phase E routing; `277ebb0` Phase 1B remediation | Traceability | Document chosen RC commit set | Release owner |
| UAT closure docs exist | **PASS** | `ITSM_PHASE1B_UAT_CLOSURE_ASSESSMENT.md`; `ITSM_LIVE_DEPLOYMENT_READINESS_HANDOVER.md` | Handover present | Read before Live gates | — |
| Uncommitted changes affect release | **FAIL** | Modified: `Web.config`, `SwitchUserHelper.cs`, `login.aspx.cs`, …; Untracked: `ClaimAuditorRouting.cs`, ITSM migration `202611260458188_*`, Development publish/config, Batch evidence, Phase E zips/DLLs | Dirty tree cannot be assumed = certified package | Freeze release from clean checkout of approved commit; quarantine local dirty files | Release owner |

**Working tree before/after this task:** Pre-existing M/?? preserved; **only** this assessment file added (untracked).

---

## 3. Source and architecture readiness

Inspected: `AnmolDristi/ITSM/{UI,BLL,DAL}`, `AnmolDristi.csproj`, `BasePage.cs`, `SwitchUserHelper.cs`.

| Check | Status | Evidence | Impact | Required action | Owner |
|---|---|---|---|---|---|
| ASP.NET Web Forms / C# / .NET 4.8 | **PASS** | `AnmolDristi.csproj` L20 `TargetFrameworkVersion` v4.8; Web App project type | Matches established stack | None | — |
| EF6 data access | **PASS** | `ITSM/DAL/ItsmDbContext.cs`; EF 6.4.4 refs in csproj | Standard ITSM DAL | Confirm Live uses same provider/conn | DBA / app |
| Modular UI → BLL → DAL | **PASS** | UI has no `ItsmDbContext`; BLL services own context | Intentional modular monolith in one project | None | — |
| UI inline SQL | **PASS** | No SqlCommand/Execute* in `ITSM/UI` | Architecture rule met | None | — |
| BLL free of System.Web | **PASS** | No `using System.Web` under `ITSM/BLL` | Testable BLL | None | — |
| DAL as exclusive SQL surface | **CONDITIONAL** | BLL still uses `ExecuteSqlCommand` / locking SQL in `ItsmNotification.cs`, `SlaCalendarConcurrency.cs`, `TicketAttachmentService.cs`; DAL `ItsmAgentRoleLookup` SqlQuery | Acceptable if documented; not a thin DAL-only boundary | Document exception list in release notes | Architect |
| CompanyId isolation (ticket paths) | **PASS** | e.g. `TicketListService.BuildQueueQuery`; `TicketDetailService` company filter; `ItsmTenantContext` | Tenant safety on core paths | Live smoke confirm | Security |
| Branch master dropdown scope | **CONDITIONAL** | `GetBranches()` returns all branches (UI filter) | Not ticket data leak by itself | Accept or tighten | Product |
| DTO Select + AsNoTracking reads | **PASS** | Ticket list/detail projections | Read hygiene | None | — |
| Session USERID + branch | **CONDITIONAL** | ITSM gates `USERID` + `BRANCH` (not `BranchID`); admin pages may omit `WORKMAN` | Naming ≠ checklist literal; core ticket pages also require WORKMAN | Document Live session contract | App owner |
| No DataTables / static mutable UI state | **PASS** | ITSM UI audit | Thread-safety hygiene | None | — |
| Agent eligibility rules present | **PASS** | `ItsmAgentEligibilityRules.cs`; RoleKey `ITSM_Agent` | Gate 1 core | Live smoke | — |
| Dirty untracked ITSM sources | **FAIL** | Untracked `ClaimAuditorRouting.cs`; untracked migration trio `202611260458188_*` | Risk of accidental publish inclusion or schema drift | Exclude from package unless explicitly approved into RC | Release owner |

**Additive note (2026-12-31).** Ticket Queue branch lookup now takes the actor company and lists only active enrolled company branches, the same set Company Branches shows as Enrolled. The CONDITIONAL Branch master dropdown row above is the earlier capture. LIVE was not re-checked for this note.

---

## 4. Build and package readiness

| Check | Status | Evidence | Impact | Required action | Owner |
|---|---|---|---|---|---|
| Solution / project | **PASS** | `AnmolDristi.sln`; `AnmolDristi/AnmolDristi.csproj` | Known build entry | MSBuild Release from clean tree | Build owner |
| Target framework / platform | **PASS** | v4.8; AnyCPU Debug/Release property groups | Matches IIS .NET 4.x expectation | Confirm app pool CLR v4.0 | Ops |
| Dependencies | **PASS** | packages.config / HintPaths (EF 6.4.4, etc.) | Restore required | NuGet restore on build agent | Build |
| Fresh Release build this audit | **NOT VERIFIED** | No build run (would risk bin/output churn) | No new warning/error proof | Authorized clean Release build to dedicated folder | Build |
| Package ↔ identifiable commit | **FAIL** | Phase E UAT zip `…SHA6D91AA3F.zip` / DLL under `phase-e-…/evidence-deploy-20261204-133249/` predates Gate 1 `6d764b7` / HEAD docs tip | Cannot ship that zip as Gate 1 Live package | Produce new package from approved commit; record SHA256 | Release |
| Package hashes recorded for RC | **NOT VERIFIED** | No Live RC hash pack for `6d764b7`/`de8de545` | Non-reproducible claim | Hash DLL/zip into Live readiness evidence folder | Release |
| Debug / Dev config leakage | **CONDITIONAL** | Untracked `Web.Development.config`, `Development.pubxml`; modified `.pubxml.user` | Accidental Dev settings in package | Publish profile review; OnlyFilesToRunTheApp | Release |

**Proposed build (not executed):**  
`msbuild AnmolDristi.sln /p:Configuration=Release /p:Platform="Any CPU"`  
Output to a **new** dated folder under `docs/06-implementation/evidence-live-readiness-YYYYMMDD/artifacts/` — only when owner authorizes and confirms no overwrite of existing packages.

---

## 5. Database and migration readiness

| Check | Status | Evidence | Impact | Required action | Owner |
|---|---|---|---|---|---|
| ITSM EF migrations present | **PASS** | `ITSM/DAL/Migrations/*` from InitialItsmSchema through CompanyWideCategoryRouting | Schema evolution in repo | Ordered apply vs Live | DBA |
| Companion T-SQL packages | **PASS** | `AnmolDristi/Database/itsm_*.sql` (roles, R6–R8, catalog, company-wide routing + **ROLLBACK**) | DBA-owned apply path | Agree EF vs script authority | DBA / ITSM |
| Idempotency / destructive ops | **CONDITIONAL** | Phase E rollback script is large, backup-table dependent, UAT-targeted (`appsuat…` header); not a generic Live rollback | Wrong env = high risk | Live-specific preflight + refuse gates | DBA |
| Untracked catalog migration | **FAIL** | `202611260458188_AddCatalogDisplayOrder.*` **untracked** | Ambiguous whether Live needs it | Decide include/exclude; never apply from dirty tree silently | DBA |
| Live schema compatibility | **NOT VERIFIED** | No Live DB connection this task | Unknown drift | Read-only Live schema compare | DBA |
| CompanyId on ticket schema | **PASS** (repo) | Migration `AddTicketCompanyId`; entity `Ticket.CompanyId` | Tenant column exists in model | Confirm Live column | DBA |
| Data backfill required | **NOT VERIFIED** | Phase E routing may need mapping data | Routing failures post-deploy | Owner data plan | Product / DBA |
| Production DB mutation | **BLOCKED** | Explicitly forbidden this task | Cannot close Live DB gate here | Separate authorized DBA window | DBA |

**Assumption vs evidence:** Repository proves scripts/migrations exist. **Live apply state is unknown.**

---

## 6. Production configuration readiness

| Check | Status | Evidence | Impact | Required action | Owner |
|---|---|---|---|---|---|
| Live transform for public origin | **PASS** | `Web.LIVE.config` sets `ItsmPublicBaseUrl` = `https://apps.anmolindustries.com` (InsertIfMissing + SetAttributes) | Correct LIVE origin policy in transform | Confirm LIVE.pubxml applied at publish | Release |
| ItsmPublicBaseUrl sole origin (code) | **PASS** | `ItsmNotification.OriginSettingName`; `ItsmNotificationUrlRules.ResolveOrigin` — no VMS fallback | Prevents UAT→prod link bug | Live smoke of notification URL | App |
| Production connection strings / secrets | **NOT VERIFIED** | `Web.config` is security boundary (AGENTS.md); values not inspected | Cannot certify Live DbConn | Owner/ops private review | Ops / Security |
| Dirty local Web.config | **FAIL** | Git shows `M AnmolDristi/Web.config` | Env retarget risk | Do not publish local dirty Web.config; rebuild from clean + transforms | Release |
| SMTP / sender activation | **NOT VERIFIED** | Queue via `dbo.NotificationQueue`; sender service not evidenced for Live | Mail may queue but not send | Separate authorization to activate sender | Ops |
| Auth / session config | **NOT VERIFIED** | Live IIS/auth settings not in repo evidence | Session failures | Ops review | Ops |
| Logging / diagnostics | **NOT VERIFIED** | UAT SMK-07 IIS/Event logs BLOCKED | Blind post-deploy | Establish Live log access | Ops |

---

## 7. Security and access readiness

| Check | Status | Evidence | Impact | Required action | Owner |
|---|---|---|---|---|---|
| Agent eligibility (ITSM_Agent) | **PASS** (code + Gate 1 UAT) | `ItsmAgentEligibilityRules`; Gate 1 closure ACCEPT WITH CONDITIONS | Core assign safety | Live smoke | Security |
| ITSMAdmin alone insufficient | **PASS** | Same + Gate 1 AHO445 negative | Privilege boundary | Live smoke | — |
| Queue visibility / All Open permission | **CONDITIONAL** | `TicketListAccessRules`; G1-SMK-05 negative **BLOCKED** | All Open deny not proven | Provide no-Queue.View identity or accept residual risk | Security |
| Company isolation (app paths) | **PASS** (code) | List/detail company filters | Tenant safety | Live smoke; SEC-01 residual (no other-company UAT data) | Security |
| Group / Lead / routing rules | **CONDITIONAL** | SupportGroupRules; Phase E scripts; R6-05/DEF-P1B-002/R6-09 still open in UAT | Incomplete Phase 1B routing confidence | Explicit risk accept or finish fixtures | Product |
| Switch User | **CONDITIONAL** | `SwitchUserHelper.cs`; modified locally (dirty) | Impersonation risk if dirty code ships | Ship only committed approved helper | Security |
| Rejected-assign audit gap | **CONDITIONAL** | Gate 1 documented limitation | Incomplete audit trail | Accept or enhance later | Compliance |
| AUTH1-03 / AUTH-04 / SEC-01 | **BLOCKED** / **NOT VERIFIED** in UAT | Batch A evidence | Residual auth/tenant gaps | Risk accept or finish UAT | Owner |

---

## 8. IIS deployment and rollback readiness

| Check | Status | Evidence | Impact | Required action | Owner |
|---|---|---|---|---|---|
| Production IIS site / path / pool | **NOT VERIFIED** | No Live IIS runbook found for ITSM; UAT AppSuat ≠ Live | Cannot execute deploy safely | Document Live IIS topology | Ops |
| App pool identity / CLR | **NOT VERIFIED** | — | Runtime failure risk | Document | Ops |
| Folder permissions / assemblies | **NOT VERIFIED** | — | Attachment/write failures | Document | Ops |
| Web.config transform via LIVE profile | **CONDITIONAL** | `Web.LIVE.config` exists; Live publish execution **NOT VERIFIED** | Wrong origin/secrets | Dry-run publish to isolated folder | Release |
| Deployment sequence / restart | **NOT VERIFIED** | Handover checklist only (unchecked) | Ad-hoc deploy risk | Write Live procedure | Ops |
| Backup current app files | **NOT VERIFIED** | — | No rollback baseline | Mandatory before Live | Ops |
| Rollback package / steps | **NOT VERIFIED** for Live app; UAT Phase E SQL rollback exists but **UAT-scoped** | Wrong rollback = outage | Live app zip + SQL plan | Ops / DBA |
| Post-deploy verification owner | **NOT VERIFIED** | — | Orphan smoke | Name owner | Ops |
| Production IIS access this task | **BLOCKED** | Forbidden | Cannot close IIS gate | Separate ops window | Ops |

---

## 9. Production smoke-test readiness

**Proposed production-safe checklist** (not executed):

| # | Test | Class | Notes |
|---|---|---|---|
| 1 | Application availability | Read-only | HTTPS home/login |
| 2 | Employee authentication | Session create | Use authorized Live smoke account |
| 3 | ITSM navigation + authorization | Read-only | Menus per role |
| 4 | Ticket creation | **Mutating** | Only if Live disposable policy exists |
| 5 | Default routing | Mutating or observe on create | Requires (4) |
| 6 | Agent My Queue | Read-only if ticket exists | Prefer pre-seeded disposable |
| 7 | All Open authorization | Read-only | Positive + negative if fixture exists |
| 8 | Ticket detail | Read-only | Company-scoped |
| 9 | Permitted transitions | **Mutating** | Hold/resolve only on disposable |
| 10 | Audit log creation | Observe after (9) | |
| 11 | Company / branch isolation | Read-only probe | Limited; SEC-01 residual |
| 12 | Notification behavior | Observe queue row if authorized; **do not** activate unapproved sender | Link host = ItsmPublicBaseUrl |

| Check | Status | Evidence | Impact | Required action | Owner |
|---|---|---|---|---|---|
| Smoke plan drafted | **PASS** | This section | Ready to refine | Approve Live smoke policy | Owner |
| Smoke executed | **NOT VERIFIED** | Forbidden | — | Post-deploy only | Ops |
| Disposable Live ticket policy | **NOT VERIFIED** | — | Blocks mutating smokes | Define policy | Business |

---

## 10. Operational readiness

| Check | Status | Evidence | Impact | Required action | Owner |
|---|---|---|---|---|---|
| App / IIS monitoring | **NOT VERIFIED** | — | Blind ops | Define monitors | Ops |
| Error logging access | **NOT VERIFIED** | UAT logs BLOCKED historically | Incident delay | Grant ops access | Ops |
| DB backup / restore | **NOT VERIFIED** | — | Data loss risk | Confirm RPO/RTO | DBA |
| Support / escalation ownership | **NOT VERIFIED** | — | Orphan incidents | Name owners | Business / IT |
| Deploy / rollback responsibility | **NOT VERIFIED** | — | Ambiguous change control | CAB / named roles | IT |
| Post-deploy watch window | **NOT VERIFIED** | — | — | Define duration | Ops |
| Business / IT / security / change approvals | **NOT VERIFIED** | No signed Live artefacts in repo | Cannot Go-Live | Collect signatures | Change Mgmt |

---

## 11. UAT residual risks

From `ITSM_PHASE1B_UAT_CLOSURE_ASSESSMENT.md` (preserved):

| Item | Position |
|---|---|
| Register counts | **50 PASS / 5 PARTIAL / 8 BLOCKED / 19 NOT TESTED / 0 FAIL** (unchanged) |
| Gate 1 | ACCEPT WITH CONDITIONS |
| Phase 1B acceptance | **Not approved** |
| Go-Live | **Not approved** |
| Dec 8 pack vs register | **Unresolved** |
| Batch A evidence vs register lag | R10-04/05, AUTH-06 evidence PASS; AUTH1-03/SEC-01 BLOCKED; AUTH-04 not started |
| Batch B | Preflight only; R5-03+ blocked on disposable fixture |
| Known limitations | Rejected-assign audit gap; G1-SMK-05; AppSuat logs; R6-05 / DEF-P1B-002 / R6-09 / Pan India CFG |

**Do not reinterpret UAT closure as production approval.**

---

## 12. Blockers and required owner decisions

| ID | Blocker | Decision needed |
|---|---|---|
| L-01 | Dirty working tree (Web.config + sources + untracked migrations) | Freeze clean RC checkout |
| L-02 | No Live package hashed to `6d764b7` / approved commit | Authorize clean Release build + checksum |
| L-03 | Live DB schema/migration state unknown | DBA read-only compare + apply plan |
| L-04 | Live IIS / rollback / ops approvals missing | Produce Live runbook + signatures |
| L-05 | Notification sender activation | Authorize or explicitly waive for Go-Live |
| L-06 | Phase 1B incomplete UAT (register) | Risk-accept residuals or finish UAT |
| L-07 | R6-05 / DEF-P1B-002 / R6-09 / Pan India | Dispose or defer with written risk |
| L-08 | Dec 8 vs register discrepancy | Register hygiene authorization |
| L-09 | SEC-01 / AUTH1-03 / AUTH-04 residuals | Accept or remediate |

---

## 13. Recommended next actions (ordered)

1. **Select release commit** (likely include `6d764b7`; decide whether docs-only `de8de545` is in/out of package).  
2. **Clean workspace / clean CI checkout** — exclude dirty `Web.config` and untracked experiments.  
3. **Authorized Release build** to a new Live readiness artefacts folder; record SHA256.  
4. **DBA Live schema preflight** (read-only) vs migrations/`itsm_*.sql`; write apply/rollback for Live.  
5. **Ops Live IIS runbook** (path, pool, backup, deploy, rollback, logs).  
6. **Config review** (secrets offline): DbConn, ItsmPublicBaseUrl via LIVE transform, sender.  
7. **Risk acceptance memo** for residual UAT gaps **or** finish critical UAT.  
8. **CAB / signed Go-Live** — only after L-01…L-05 closed or formally waived.  
9. **Post-deploy smoke** per §9 under Live policy.

---

## 14. Overall deployment recommendation

| Recommendation | **DO NOT DEPLOY to production** on current verified evidence |
|---|---|
| Closest status | **BLOCKED** pending L-01…L-05 (and risk acceptance for L-06…L-09) |
| Conditional path | Possible only after clean RC package + Live DB/IIS/config/ops gates + written residual-risk acceptance |
| Phase 1B / Go-Live | **Not approved** by this assessment |

---

## Appendix A — Findings tally (approximate)

| Status | Count (section findings) |
|---|---|
| PASS | Architecture core, branch/HEAD, transforms for ItsmPublicBaseUrl, Gate 1 code rules, closure docs present, smoke plan drafted |
| FAIL | Dirty release tree; no Gate-1-aligned hashed Live package; untracked migration ambiguity |
| BLOCKED | Live DB connect; Live IIS access; production tests; sender activation without auth |
| NOT VERIFIED | Live secrets, SMTP/sender, monitoring, backups, approvals, Live schema, fresh Release build |
| CONDITIONAL | DAL SQL exceptions; session naming; All Open negative; Switch User dirty file; Phase E rollback UAT-scoped |

---

## Appendix B — Change-control (this assessment)

| Check | Result |
|---|---|
| Deploy / SQL / migrations / IIS / tickets / roles | **No** |
| Source / config / register / evidence edits | **No** |
| Commit / push | **No** |
| Pre-existing dirty/untracked | Preserved |
| File created | `docs/06-implementation/ITSM_LIVE_DEPLOYMENT_READINESS_ASSESSMENT.md` |

---

*End of Live Deployment Readiness Assessment.*
