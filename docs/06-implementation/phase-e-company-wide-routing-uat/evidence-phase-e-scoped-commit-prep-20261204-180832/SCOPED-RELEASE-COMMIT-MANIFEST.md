# ITSM Phase E — Scoped Release Commit Manifest (Preparation Only)

| Field | Value |
| --- | --- |
| Prepared | 2026-12-04 ~18:08 IST |
| Basis audit | `evidence-phase-e-uat-release-baseline-audit-20261204-180423/UAT-RELEASE-BASELINE-AUDIT.md` |
| Mode | **Preparation only** — nothing staged, committed, built-over-candidate, or deployed |

## 1. Repository revalidation

| Item | Audit baseline | Now | Match |
| --- | --- | --- | --- |
| Branch | `cursor/itsm-phase1b-controlled-uat-consolidated` | same | **Yes** |
| HEAD | `783846816e7c4b8617c743f97be82e576ab73843` | same | **Yes** |
| `git status --short` count | 62 | **62** | **Yes** |

Capture: `git-status-full.txt` in this evidence directory. Working tree preserved.

## 2. Exact proposed staged-file manifest

**Proposed commit set (30 paths).** Stage **only** these when owner approves.

### A. DEF-001 (required)

| Path | Status | Reason |
| --- | --- | --- |
| `AnmolDristi/ITSM/DAL/ItsmDbContext.cs` | M | Static ctor + `DisableDatabaseInitializer` → `SetInitializer(null)` |
| `AnmolDristi/Global.asax.cs` | M | `Application_Start` calls disable before session timer |
| `tests/ITSM.EfInitializerTests/Program.cs` | ?? | Console tests for initializer registration (no DB) |
| `tests/ITSM.EfInitializerTests/ItsmEfInitializerTests.csproj` | ?? | Test project (.NET 4.8, references AnmolDristi) |

### B. Phase E routing / group / tenant isolation (required)

| Path | Status | Reason |
| --- | --- | --- |
| `AnmolDristi/ITSM/BLL/SupportGroupRules.cs` | M | Agent→group→company-default→fail; company-scoped eligibility |
| `AnmolDristi/ITSM/BLL/DispatchService.cs` | M | Company-scoped create-time dispatch |
| `AnmolDristi/ITSM/BLL/SupportGroupAdminService.cs` | M | Company-wide groups, `SetCompanyDefault`, mappings w/ ItemId |
| `AnmolDristi/ITSM/BLL/SupportMappingAdminService.cs` | M | Company-scoped agent mapping admin |
| `AnmolDristi/ITSM/BLL/CategoryAdministrationService.cs` | M | Catalog admin alignment with company-wide mapping |
| `AnmolDristi/ITSM/BLL/TicketService.cs` | M | Create path uses Phase E resolve |
| `AnmolDristi/ITSM/BLL/TicketUpdateService.cs` | M | Company-scoped take-ownership / reassign checks |
| `AnmolDristi/ITSM/BLL/TicketListService.cs` | M | Company-scoped queue / group membership |
| `AnmolDristi/ITSM/BLL/TicketDetailService.cs` | M | Detail access aligned with company scope |
| `AnmolDristi/ITSM/BLL/ItsmTicketAccess.cs` | M | Access helpers for company-scoped tickets |
| `AnmolDristi/ITSM/DAL/Entities/SupportGroup.cs` | M | `IsCompanyDefault` (+ related) |
| `AnmolDristi/ITSM/DAL/Entities/SupportGroupMapping.cs` | M | `ItemId`, audit codes, company scope |
| `AnmolDristi/ITSM/DAL/Entities/SupportMapping.cs` | M | `CompanyId`, audit codes |
| `AnmolDristi/ITSM/UI/SupportGroupConfig.aspx` | M | Company default UI |
| `AnmolDristi/ITSM/UI/SupportGroupConfig.aspx.cs` | M | Wire-up CreateGroup / members / default / mappings |
| `AnmolDristi/ITSM/UI/SupportGroupConfig.aspx.designer.cs` | M | Designer for new controls |
| `AnmolDristi/ITSM/UI/CategoryConfig.aspx` | M | Agent + group fallback mapping panels |
| `AnmolDristi/ITSM/UI/CategoryConfig.aspx.cs` | M | Calls SupportMappingAdminService / SupportGroupAdminService |
| `AnmolDristi/ITSM/UI/CategoryConfig.aspx.designer.cs` | M | Designer for mapping controls |

### C. Project / build metadata (required, scoped)

| Path | Status | Reason |
| --- | --- | --- |
| `AnmolDristi/AnmolDristi.csproj` | M | **Only** verified adds: Compile + EmbeddedResource for `202612041200000_CompanyWideCategoryRouting` (+ Designer). Diff is +7 lines — no other unrelated csproj churn observed in the Compile/EmbeddedResource hunk |

### D. Migration / SQL deployment source (required for release packaging)

| Path | Status | Reason |
| --- | --- | --- |
| `AnmolDristi/ITSM/DAL/Migrations/202612041200000_CompanyWideCategoryRouting.cs` | ?? | EF Up/Down for Phase E columns/indexes (source of truth for model) |
| `AnmolDristi/ITSM/DAL/Migrations/202612041200000_CompanyWideCategoryRouting.Designer.cs` | ?? | EF metadata companion (csproj DependentUpon) |
| `AnmolDristi/ITSM/DAL/Migrations/202612041200000_CompanyWideCategoryRouting.resx` | ?? | EF resx companion (csproj EmbeddedResource) |
| `AnmolDristi/Database/itsm_company_wide_category_routing.sql` | ?? | **Approved DBA apply path** (F1.3); identity guards; not agent-executed |
| `AnmolDristi/Database/itsm_company_wide_category_routing_ROLLBACK.sql` | ?? | Paired rollback companion |

### E. Automated tests (required)

| Path | Status | Reason |
| --- | --- | --- |
| `tests/ITSM.SupportGroupTests/Program.cs` | M | Large Phase E precedence / group-rule automated coverage (Option B evidence basis) |

### Manifest path list (copy-paste staging order)

```
AnmolDristi/Global.asax.cs
AnmolDristi/ITSM/DAL/ItsmDbContext.cs
AnmolDristi/AnmolDristi.csproj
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
AnmolDristi/ITSM/DAL/Migrations/202612041200000_CompanyWideCategoryRouting.cs
AnmolDristi/ITSM/DAL/Migrations/202612041200000_CompanyWideCategoryRouting.Designer.cs
AnmolDristi/ITSM/DAL/Migrations/202612041200000_CompanyWideCategoryRouting.resx
AnmolDristi/ITSM/UI/CategoryConfig.aspx
AnmolDristi/ITSM/UI/CategoryConfig.aspx.cs
AnmolDristi/ITSM/UI/CategoryConfig.aspx.designer.cs
AnmolDristi/ITSM/UI/SupportGroupConfig.aspx
AnmolDristi/ITSM/UI/SupportGroupConfig.aspx.cs
AnmolDristi/ITSM/UI/SupportGroupConfig.aspx.designer.cs
AnmolDristi/Database/itsm_company_wide_category_routing.sql
AnmolDristi/Database/itsm_company_wide_category_routing_ROLLBACK.sql
tests/ITSM.EfInitializerTests/Program.cs
tests/ITSM.EfInitializerTests/ItsmEfInitializerTests.csproj
tests/ITSM.SupportGroupTests/Program.cs
```

**Verified unique path count: 30** (A 4 + B 19 + C 1 + D 5 + E 1; copy-paste list matches; each path exists in the working tree; csproj once).

> If owner wants the empty CatalogDisplayOrder stub **excluded** (recommended) — it is **not** in this list.

## 3. Explicit exclusion list

| Path / pattern | Classification | Why exclude |
| --- | --- | --- |
| `AnmolDristi/Web.config` | Unsafe | Env/security boundary |
| `AnmolDristi/Properties/PublishProfiles/*pubxml.user` | Unsafe | Local publish machine state |
| `Output-Build.txt` | Scratch | Local build log |
| `docs/06-implementation/phase-e-company-wide-routing-build.log` | Scratch | Local build log |
| `docs/06-implementation/phase-e-company-wide-routing-uat/**` (all evidence) | Evidence | Not release binary source; archive separately if desired |
| `docs/06-implementation/evidence-*`, Phase 1B UAT CSVs/reports | Unrelated docs | Not required to build/run Phase E |
| `docs/phase1b-final-review/**` | Unrelated | Review packages/zips/diffs |
| `docs/itsm_company_wide_category_routing_design.md` | Documentation only | Useful but not essential to compile; omit unless owner approves docs commit |
| `AnmolDristi/ITSM/DAL/Migrations/202611260458188_AddCatalogDisplayOrder.*` | Unrelated / unsafe stub | Empty `Up`/`Down`; **not** referenced in `AnmolDristi.csproj`; not Phase E routing |
| `D:\DeployPackages\**`, `AnmolDristi\bin\**` | Binaries | Never commit |
| Any other `?? docs/06-implementation/*` not listed in §2 | Docs / evidence | Out of scope |

## 4. Diff-review findings

| Area | Finding |
| --- | --- |
| DEF-001 | Clean additive diffs on `ItsmDbContext` / `Global.asax`; comments dated 2026-12-04; no secrets |
| Phase E BLL | Coherent company-wide rewrite: global agent precedence, company default, `SetCompanyDefault`, Item-level group maps, company checks on update/list/detail |
| UI | Support Group Config + Category Config wiring matches BLL; designer deltas small |
| Entities | Align with Phase E columns (`IsCompanyDefault`, `CompanyId`, `ItemId`, audit codes) |
| `AnmolDristi.csproj` | Only CompanyWide migration Compile/EmbeddedResource adds verified |
| Secrets scan | No `Password=` / connection-string hits in proposed `git diff` hunks |
| CatalogDisplayOrder | Empty migration on disk, not in project — **exclude** |
| SQL pair | F1.3 apply + rollback; operator must set `@ExpectedServerName` / `@ExpectedDatabaseName`; explicitly forbids EF Update-Database on same DB; no IT-HOD seed |
| EF migration vs UAT DB | Quoted prior UAT read (`__MigrationHistory`) listed migrations only through `202611271610000_AddResolutionAttachmentPurpose` — **no** `202612041200000_CompanyWideCategoryRouting` row, while `IsCompanyDefault` column was present via **T-SQL apply path**. Committing EF migration sources does **not** re-apply schema; do **not** run Update-Database against AnmolDristiDev |

## 5. Tests and outstanding risks

### Tests that can be run before commit (not executed in this prep)

| Test | How | Claims |
| --- | --- | --- |
| `ItsmEfInitializerTests` | MSBuild Release + run exe (as in DEF-001 remediation) | **Not re-run here** — prior pack recorded PASS; treat as **pending re-verify** before commit |
| `ItsmSupportGroupTests` | MSBuild `tests/ITSM.SupportGroupTests` + run | **Not executed here** — large `Program.cs` rewrite; re-run required |
| Full `AnmolDristi.csproj` Release rebuild | MSBuild 14 / .NET 4.8 | **Not executed** — required before attributing a new DLL SHA |

### Risks (unresolved until owner-ordered verify)

1. **Dual schema authority:** UAT already on T-SQL Phase E schema; EF history row absent — committing EF migration is for source control / future environments only; Update-Database against UAT remains **forbidden**.
2. **CatalogDisplayOrder orphan** left untracked — do not silently add to csproj.
3. **SupportGroupTests** volume (~40KB) — regression risk if not executed pre-commit.
4. **Dirty tree remainder** after scoped commit still holds Web.config, evidence, docs — status count will not go to zero.
5. **Approved candidate `5576B73C…`** still not HEAD-attributed; post-commit Release rebuild needed for reproducible SHA.
6. This prep **did not** compile or run tests — no PASS claimed.

## 6. Proposed commit message

**Subject:**
```
feat(itsm): Phase E company-wide routing and DEF-001 EF initializer disable
```

**Description:**
```
Add company-scoped ITSM routing (agent before group before company-default),
support-group admin defaults, and mapping UI/BLL updates. Disable EF6
CreateDatabaseIfNotExists for ItsmDbContext (DEF-001) so DBA-owned Phase E
schema is not blocked by model/history checks.

Include CompanyWideCategoryRouting EF migration sources and the F1.3 T-SQL
apply/rollback pair for DBA deployment. Add EfInitializerTests and update
SupportGroup automated tests.

Does not change Web.config, deploy IIS, or apply SQL. UAT schema remains on
the T-SQL path; do not EF Update-Database against AnmolDristiDev.
```

## 7. Expected impact on UAT database / applied migration

| Action | Impact on `AnmolDristiDev` |
| --- | --- |
| Staging/committing this manifest | **None** (git only) |
| Later appsuat/UAT DLL deploy of a rebuild | Runtime DEF-001 + Phase E code; **no** automatic schema change if initializer stays null and AutomaticMigrationsEnabled false |
| Running committed T-SQL apply | **Already applied** path expected on current UAT (ALREADY APPLIED / no-op) if postconditions hold — operator-owned; **not** part of commit |
| EF Update-Database of `202612041200000…` | **Must not** run against current UAT (script header + prior evidence) |

OD-04 group Id 3 / OD-05 inactive maps 11 & 2 are **data** already on UAT — unaffected by commit itself.

## 8. Preparation integrity

| Check | Result |
| --- | --- |
| Files staged by this task | **None** |
| Source modified by this task | **None** (report only under evidence dir) |
| Candidate DLL / Web.config / IIS / SQL execution | **Not touched** |
| Branch / HEAD / 62-entry status | Preserved |

## 9. Owner gate

**Stop.** Await explicit approval to:

1. `git add` **only** the §2 manifest paths, then  
2. create the commit with the §6 message, then  
3. (separate task) Release rebuild + new SHA approval + OD-02 deploy auth.
