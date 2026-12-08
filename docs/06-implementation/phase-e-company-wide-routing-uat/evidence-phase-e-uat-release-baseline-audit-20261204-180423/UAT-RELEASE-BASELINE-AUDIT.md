# ITSM Phase E — UAT Release Baseline and Commit Readiness Audit

| Field | Value |
| --- | --- |
| Audit time | 2026-12-04 ~18:04 IST |
| Mode | **Audit only** — no stage/commit/stash/reset/build-over-candidate/deploy |
| Repository | `D:\PersonalRnD\AminrupWorks\Anmol_Digitization` |
| Status capture | `git-status-full.txt` |

## 1. Branch / HEAD / status

| Item | Recorded baseline | Observed now | Match |
| --- | --- | --- | --- |
| Branch | `cursor/itsm-phase1b-controlled-uat-consolidated` | `cursor/itsm-phase1b-controlled-uat-consolidated` | **Yes** |
| HEAD | `783846816e7c4b8617c743f97be82e576ab73843` | `783846816e7c4b8617c743f97be82e576ab73843` | **Yes** |
| `git status --short` count | 62 | **62** | **Yes** |

HEAD subject (unchanged): `ITSM Phase 1B: integrate R6 R7 TAT and mobile UAT candidate`.

Working tree was **not** altered by this audit.

## 2. Working-tree classification (62 entries)

Full list: `git-status-full.txt`.

| Class | Count | Contents (summary) |
| --- | --- | --- |
| **ITSM application source** | **27** | Modified: `AnmolDristi.csproj`, `Global.asax.cs`, ITSM BLL (Category/Dispatch/Access/SupportGroup*/SupportMapping/Ticket*), entities, `ItsmDbContext.cs`, CategoryConfig/SupportGroupConfig aspx trio, `Web.config`, publish profile `.user`. Untracked: `Database/itsm_company_wide_category_routing*.sql`, EF migrations `202611260458188_*`, `202612041200000_CompanyWideCategoryRouting*` |
| **ITSM tests** | **2** | `M tests/ITSM.SupportGroupTests/Program.cs`; `?? tests/ITSM.EfInitializerTests/` |
| **Phase E evidence / routing docs** | **2** | `?? docs/06-implementation/phase-e-company-wide-routing-uat/`; `?? docs/06-implementation/phase-e-company-wide-routing-build.log` |
| **Other implementation / Phase 1B docs** | **24** | Other `docs/06-implementation/evidence-*`, UAT reports/registers/CSVs, `docs/itsm_company_wide_category_routing_design.md`, `docs/phase1b-final-review/*` packages |
| **Unrelated / local scratch** | **6** | `AnmolDristi.csproj` already counted in ITSM; remaining: publish `.pubxml.user`, `Web.config` (security/env boundary — treat as **must not commit**), `?? Output-Build.txt`, plus design/review zips under phase1b-final-review (docs). Re-bucket for release intent: **must-exclude** items listed in §8 |
| **Unknown** | **1** | `?? Output-Build.txt` (local build scratch) |

> Counts above follow path-prefix classification used in this audit (ITSM source includes `Web.config` / `.pubxml.user` / SQL / migrations). Release inclusion is stricter — see §7–§8.

### Modified ITSM source files (committed HEAD + dirty)

```
AnmolDristi/AnmolDristi.csproj
AnmolDristi/Global.asax.cs
AnmolDristi/ITSM/BLL/CategoryAdministrationService.cs
AnmolDristi/ITSM/BLL/DispatchService.cs
AnmolDristi/ITSM/BLL/ItsmTicketAccess.cs
AnmolDristi/ITSM/BLL/SupportGroupAdminService.cs
AnmolDristi/ITSM/BLL/SupportGroupRules.cs
AnmolDristi/ITSM/BLL/SupportMappingAdminService.cs
AnmolDristi/ITSM/BLL/TicketDetailService.cs
AnmolDristi/ITSM/BLL/TicketListService.cs
AnmolDristi/ITSM/BLL/TicketService.cs
AnmolDristi/ITSM/BLL/TicketUpdateService.cs
AnmolDristi/ITSM/DAL/Entities/SupportGroup.cs
AnmolDristi/ITSM/DAL/Entities/SupportGroupMapping.cs
AnmolDristi/ITSM/DAL/Entities/SupportMapping.cs
AnmolDristi/ITSM/DAL/ItsmDbContext.cs
AnmolDristi/ITSM/UI/CategoryConfig.aspx(.cs/.designer.cs)
AnmolDristi/ITSM/UI/SupportGroupConfig.aspx(.cs/.designer.cs)
```

## 3. DEF-001 EF initializer — source provenance

| Question | Finding |
| --- | --- |
| Source files | `AnmolDristi/ITSM/DAL/ItsmDbContext.cs` (static ctor + `DisableDatabaseInitializer` → `Database.SetInitializer<ItsmDbContext>(null)`); `AnmolDristi/Global.asax.cs` (`Application_Start` calls `DisableDatabaseInitializer`); tests under `tests/ITSM.EfInitializerTests/` |
| Present at **HEAD** `7838468…`? | **No.** `git show HEAD:…/ItsmDbContext.cs` has **no** `SetInitializer` / `DisableDatabaseInitializer`. HEAD `Global.asax.cs` `Application_Start` has no ITSM initializer call |
| Working tree? | **Yes.** `git diff` shows DEF-001 comments and code as **uncommitted** additions (`ItsmDbContext.cs` +23 lines; `Global.asax.cs` +6 lines) |
| Source commit SHA | **None** — not committed. Remediation record cites same branch/HEAD while changes remained dirty: `evidence-e2e-uat-20261204-134859/DEF-001-initializer-remediation.md` |

**Conclusion:** DEF-001 exists only in the working tree (plus test folder). It cannot be attributed to commit `7838468…`.

## 4. Approved candidate DLL verification

| Item | Value |
| --- | --- |
| Path | `D:\DeployPackages\bin\AnmolDristi.dll` |
| Observed SHA-256 | `5576B73C12BDC88F0DD3F41A0FF77C7293E5F3960D061AC81F048BE4C0A44554` |
| Matches approved | **Yes** |
| Size | 3,614,720 bytes |
| LastWriteTime | 2026-12-04 **15:12:28** |
| PDB beside candidate | **Absent** (`AnmolDristi.pdb` not found under `D:\DeployPackages\bin`) |

### Local bin contrast (not the approved candidate)

| Item | Value |
| --- | --- |
| Path | `AnmolDristi\bin\AnmolDristi.dll` |
| SHA-256 | `E920F5B7990169EFB989D22161F78029EC0C9A5C65398D004643FA2451D3F19A` |
| Size | 3,802,112 |
| LastWriteTime | 2026-12-04 **17:39:15** |

Local bin **≠** approved candidate (later rebuild after further WT activity).

## 5. Source-to-binary provenance (approved `5576B73C…`)

| Evidence | Supports attribution to current HEAD? |
| --- | --- |
| Matching filename under DeployPackages | **No** (name alone forbidden as proof) |
| SHA matches owner-approved string | Proves file integrity of **that artifact**, not git commit |
| `DEF-001-release-build.log` LastWriteTime = DLL LastWriteTime `15:12:28` | Correlates Release build event with artifact time |
| Build log output path | `AnmolDristi\bin\AnmolDristi.dll` (then staged/copied to DeployPackages — copy step not hashed in-log) |
| Remediation record | States Release rebuild produced SHA `5576B73C…` on this branch while HEAD remained `7838468…` with dirty WT |
| HEAD contains DEF-001 / Phase E company-wide sources? | **No** for DEF-001; Phase E company-wide sources are also **dirty / untracked**, not at HEAD |
| PDB / CI / SourceLink binding to `7838468…` | **Not found** |
| Bit-identical rebuild from HEAD | **Not demonstrated**; HEAD lacking initializer would not match remediation intent |

**Verdict:** Provenance to **current HEAD fails**.  
Strongest supported statement: approved DLL is the **integrity-verified** artifact recorded from a **2026-12-04 ~15:12 Release build of a dirty working tree** (at least DEF-001 + then-present Phase E sources), **not** a clean checkout of `7838468…`.

Post-15:12 WT changes (OD-04/OD-05 UAT, later local rebuild `E920F5B7…`) mean **current** tree is **not** frozen at the candidate’s build inputs.

## 6. Reproducible Release build (supported toolchain)

Per `AGENTS.md` / remediation record / `AnmolDristi.sln` + `AnmolDristi.csproj` (.NET Framework **4.8**, MSBuild **14.0** observed in DEF-001 log):

```bat
REM From repo root, after a clean commit checkout (recommended):
"C:\Program Files (x86)\MSBuild\14.0\bin\MSBuild.exe" AnmolDristi.sln /t:Rebuild /p:Configuration=Release /p:Platform="Any CPU" /v:m
```

Or project-scoped (as used in remediation narrative):

```bat
"C:\Program Files (x86)\MSBuild\14.0\bin\MSBuild.exe" AnmolDristi\AnmolDristi.csproj /t:Rebuild /p:Configuration=Release /p:Platform=AnyCPU /v:m
```

Output: `AnmolDristi\bin\AnmolDristi.dll`  
Then: `Get-FileHash AnmolDristi\bin\AnmolDristi.dll -Algorithm SHA256`  
Do **not** overwrite `D:\DeployPackages\bin\AnmolDristi.dll` until the new hash is owner-approved.

**This audit did not run a build.**

## 7. Proposed release commit contents (if owner authorizes a commit)

**Intent:** one reproducible Phase E + DEF-001 source commit (or a small ordered pair), excluding secrets and evidence noise.

### Propose include

| Area | Paths |
| --- | --- |
| DEF-001 | `AnmolDristi/ITSM/DAL/ItsmDbContext.cs`, `AnmolDristi/Global.asax.cs`, `tests/ITSM.EfInitializerTests/**` |
| Phase E routing / groups | Modified ITSM BLL/UI/entities listed in §2; `AnmolDristi/AnmolDristi.csproj` **if** only project-file entries for new compiles; migrations `202612041200000_CompanyWideCategoryRouting*`; T-SQL `itsm_company_wide_category_routing.sql` (+ ROLLBACK if owner wants paired scripts); `tests/ITSM.SupportGroupTests/Program.cs` if required for green tests |
| Optional docs | Selected Phase E design/spec under `docs/` **if** owner wants docs in same commit — prefer separate docs commit |

### Must not include (§8)

See next section.

## 8. Explicit exclusions (do not stage / commit)

| Path / class | Reason |
| --- | --- |
| `AnmolDristi/Web.config` | Security / environment boundary (`AGENTS.md`) |
| `*.pubxml.user` | Machine-local publish state |
| `Output-Build.txt` | Scratch build output |
| Entire `docs/06-implementation/phase-e-company-wide-routing-uat/evidence-*` trees | Evidence packs; commit only if owner explicitly wants archival in git |
| `docs/06-implementation/evidence-*`, large UAT CSVs/zips under phase1b-final-review | Unrelated or bulky; separate decision |
| `docs/06-implementation/phase-e-company-wide-routing-build.log` | Local build log |
| Any Production / appsuat bin overwrite | Out of scope |
| Database data / live schema apply | Not a git commit item; separate change ticket |

## 9. Deployment readiness

### READY or NOT READY

**NOT READY** to deploy the approved candidate as a **HEAD-attributed** reproducible UAT release.

### Reasons

1. Candidate SHA verifies, but **cannot** be proven built from commit `7838468…`.
2. DEF-001 (required for appsuat DEF-001 closure) is **uncommitted**.
3. Phase E company-wide routing implementation is **uncommitted** (dirty + untracked).
4. No PDB/CI SourceLink tying `5576B73C…` to HEAD.
5. Current `AnmolDristi\bin` DLL already diverges (`E920F5B7…`), showing tree/build drift after the candidate timestamp.
6. Deploying `5576B73C…` without a commit still possible as an **artifact-only** path, but that is **not** a reproducible source-controlled release baseline.

### Safest path (recommended)

1. Owner authorizes a **scoped commit** (include §7, exclude §8) — **not performed by this audit**.
2. Tag or record the new commit SHA.
3. Clean Release rebuild from that commit; record new SHA-256.
4. Owner approves the **new** hash (or confirms bit-identical to `5576B73C…` if achieved).
5. Separate change ticket for appsuat IIS replace + live hash proof (OD-02) — still outstanding.

### Alternate (artifact-only, weaker)

Deploy already-approved `5576B73C…` under explicit owner acceptance that provenance is **dirty-tree Release @ 15:12**, not HEAD — still requires OD-02 deploy auth; does **not** fix commit readiness.

## 10. Integrity of this audit

| Check | Result |
| --- | --- |
| Branch/HEAD unchanged | Yes |
| Status count still 62 | Yes (initial capture); audit added only files under this evidence directory |
| No stash/reset/clean/stage/commit | Yes |
| Candidate DLL not modified | Yes |
