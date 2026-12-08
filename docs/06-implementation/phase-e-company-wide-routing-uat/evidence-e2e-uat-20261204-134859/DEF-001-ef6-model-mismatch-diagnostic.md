# DEF-001 — Read-Only EF6 Model Mismatch Diagnostic

| Field | Value |
|---|---|
| Investigation date | 2026-12-04 |
| Mode | **READ ONLY** — no source, database, deployment, or configuration changes |
| UAT evidence pack | `docs/06-implementation/phase-e-company-wide-routing-uat/evidence-e2e-uat-20261204-134859/` |
| Approved deployed DLL SHA-256 | `6D91AA3F55E6E559DB70055FEE5E1B417A66FEEA2E12948931791B385336D51B` |
| Symptom | `System.InvalidOperationException: The model backing the 'ItsmDbContext' context has changed since the database was created.` |

---

## 1. Root cause (with evidence)

**Root cause:** The deployed Phase E application constructs `ItsmDbContext` under EF6’s **default** database initializer `CreateDatabaseIfNotExists<ItsmDbContext>`. On first use, that initializer runs model compatibility against `itsm.__MigrationHistory`. The live Code First model in the deployed assembly includes Phase E entity changes, but the **latest** history row’s compressed `Model` blob is still `202611271610000_AddResolutionAttachmentPurpose` (pre–Phase E). Compatibility fails and the exception is thrown **before** business queries run.

Physical Phase E columns/indexes **are present** (T-SQL apply succeeded). EF6’s check does **not** compare the CLR model to the physical schema; it compares the CLR model to the **last `__MigrationHistory.Model`**. Correct Phase E tables therefore do not prevent this exception.

### Evidence chain

| # | Evidence | Observation |
|---|---|---|
| 1 | UAT stack (CreateTicket / TicketList) | `CreateDatabaseIfNotExists\`1.InitializeDatabase` → `InternalContext.PerformDatabaseInitialization` → failure before page bind |
| 2 | Repository search | **No** `Database.SetInitializer` anywhere; `Global.asax.cs` `Application_Start` does not configure EF; `Web.config` `<entityFramework>` has only SQL provider |
| 3 | `Migrations/Configuration.cs` | `AutomaticMigrationsEnabled = false`; **no** `MigrateDatabaseToLatestVersion` registration |
| 4 | UAT `__MigrationHistory` (read-only) | 9 rows; latest = `202611271610000_AddResolutionAttachmentPurpose`; **0** `CompanyWideCategoryRouting` rows |
| 5 | Approved DLL (hash match) | Contains `IsCompanyDefault`, `CompanyWideCategoryRouting`, `CreatedByCode`; does **not** contain `SetInitializer` / `MigrateDatabaseToLatestVersion` |
| 6 | Phase E cutover docs / T-SQL header | Explicit DBA-SQL path; forbid `Update-Database` and fabricated history; incorrectly imply “app startup does not auto-migrate” is sufficient safety |
| 7 | Phase E migration `.resx` Target | **Byte-identical** to `AddResolutionAttachmentPurpose` Target (len 18892, same SHA-256 prefix) — Designer comment admits PLACEHOLDER pre–Phase E snapshot |

**Confidence:** High for the initializer + history/model mismatch mechanism. Residual uncertainty (below) does not change the operational conclusion that UAT cannot load ITSM pages until the compatibility gate is addressed by an authorised remediator.

---

## 2. Exact EF6 initialization mechanism

```
new ItsmDbContext()
  → first query / AsNoTracking / etc.
  → InternalContext.Initialize()
  → IDatabaseInitializer.InitializeDatabase
  → default: CreateDatabaseIfNotExists<ItsmDbContext>
  → CompatibleWithModel(throwIfNoMetadata: true) using itsm.__MigrationHistory
  → model hash ≠ last history Model  → InvalidOperationException (observed message)
```

| Mechanism | Present? | Role |
|---|---|---|
| `Database.SetInitializer(...)` | **No** | Not called → EF6 default applies |
| `CreateDatabaseIfNotExists` | **Yes (default)** | **Raises the exception** (confirmed by UAT stack) |
| `MigrateDatabaseToLatestVersion` | **No** | Not configured |
| `DropCreateDatabaseIfModelChanges` | **No** | Not configured |
| `NullDatabaseInitializer` / `SetInitializer(null)` | **No** | Would disable the check; not present |
| `DbMigrationsConfiguration` | **Yes** | `AutomaticMigrationsEnabled = false` only; used for Package Manager / Update-Database, **not** wired at runtime |
| Custom `CompatibleWithModel` | **No** | None found |

**First common choke point:** `ItsmTenantContext.ResolveCompanyId` opens `new ItsmDbContext()` and queries `UserMasters`. CreateTicket, TicketList, CategoryConfig, and SupportGroupConfig all reach context use early in `Page_Load` / service calls, so they all fail the same way.

---

## 3. Expected versus actual migration metadata

### Context key

| | Value |
|---|---|
| Expected / observed | `AnmolDristi.ITSM.DAL.Migrations.Configuration` |
| ProductVersion on rows | `6.4.4` |

### History on UAT (actual, read-only)

| MigrationId | ModelBytes (LEN) |
|---|---|
| `202608120550515_InitialItsmSchema` | 8665 |
| `202608201200000_AddTicketAuditLog` | 9076 |
| `202608210700000_AddTicketCompanyId` | 9192 |
| `202608220132564_AddBranchLegacyId` | 9109 |
| `202608240451107_AddApprovalConfiguration` | 9369 |
| `202611260458188_AddCatalogDisplayOrder` | 9367 |
| `202611261430000_AddSupportGroups` | 10627 |
| `202611262145000_AddSlaTatMonitoring` | 14132 |
| `202611271610000_AddResolutionAttachmentPurpose` | **14169** (latest) |

### Phase E migration artefact (source / DLL)

| Item | State |
|---|---|
| Id | `202612041200000_CompanyWideCategoryRouting` |
| In UAT `__MigrationHistory` | **Absent** (intentional DBA path) |
| Compiled into approved DLL | **Yes** (string present) |
| Git tracking | Untracked in working tree (`??`); not in `HEAD` commit `7838468` |
| `IMigrationMetadata.Target` (.resx) | **Identical** to previous migration Target — **not** a regenerated Phase E model snapshot |

### What the deployed app’s CLR model expects vs what history claims

| Aspect | Deployed CLR model (Phase E entities in DLL / working tree) | Latest history Model (`AddResolutionAttachmentPurpose`) |
|---|---|---|
| `SupportMapping.CompanyId` | Required `int` | Absent |
| `SupportMapping.BranchId` | `int?` | Required `int` (HEAD / pre–Phase E) |
| `SupportMapping` audit codes | `CreatedByCode` / `ModifiedByCode` | Absent |
| `SupportGroup.IsCompanyDefault` | `bool` | Absent |
| `SupportGroup.BranchId` | `int?` | Required `int` |
| `SupportGroupMapping.ItemId` | `int?` + FK | Absent |
| `SupportGroupMapping` audit codes | Present | Absent |

Therefore: **even if** a history row for `CompanyWideCategoryRouting` were inserted using the **current** `.resx` Target (placeholder), the Model blob would still describe the **pre–Phase E** model and would **still** fail compatibility against the Phase E CLR model. Absence of the Phase E history row is **sufficient** to explain today’s failure; a naive history insert using the placeholder Target would **not** be a complete fix.

---

## 4. Expected versus actual schema differences

Comparison uses Phase E entity mappings + T-SQL postconditions vs UAT read-only `describe_table` / index queries.

### `itsm.MST_SupportMapping`

| Element | Phase E entity / T-SQL intent | UAT actual | Match? |
|---|---|---|---|
| `CompanyId` | `int` NOT NULL | present, NOT NULL | Yes |
| `BranchId` | nullable | nullable | Yes |
| `CreatedByCode` / `ModifiedByCode` | nvarchar(50) null | present | Yes |
| `UIX_*` company-scoped filtered uniques | Parent/Category/Item | present with Phase E filters | Yes |
| `IX_MST_SupportMapping_Company` | present | present | Yes |

### `itsm.MST_SupportGroup`

| Element | Intent | UAT actual | Match? |
|---|---|---|---|
| `IsCompanyDefault` | bit NOT NULL default 0 | present, default `((0))` | Yes |
| `BranchId` | nullable | nullable | Yes |
| `UIX_MST_SupportGroup_OneActiveCompanyDefault` | filtered unique on CompanyId | present (`IsActive=1 AND IsCompanyDefault=1`) | Yes |

### `itsm.MST_SupportGroupMapping`

| Element | Intent | UAT actual | Match? |
|---|---|---|---|
| `ItemId` | nullable + FK to `MST_Item` | present + FK | Yes |
| Audit codes | nullable | present | Yes |
| BranchId | nullable | nullable | Yes |
| Company-scoped `UIX_*` (no BranchId in key) | present | present | Yes |

**Conclusion:** Physical schema is consistent with the Phase E **T-SQL** outcome and with the Phase E **entity** nullability for the inspected columns/indexes. The runtime failure is **not** explained by missing `CompanyId` / `IsCompanyDefault` columns.

**Limitation:** This investigation did not exhaustively diff every ITSM table against the full last Model snapshot (binary EDMX in history). No contradictory Phase E column was found on the three routing tables.

---

## 5. Phase E T-SQL vs EF6 migration model consistency

| Topic | Assessment |
|---|---|
| Intended appsuat path | **T-SQL only** (`itsm_company_wide_category_routing.sql`); EF `Update-Database` explicitly excluded |
| Schema outcome | T-SQL applies backups, backfill, NOT NULL `CompanyId`, indexes, data deactivations — **aligned** with Phase E entities for routing tables |
| EF `Up()` vs T-SQL | Documented deltas: EF leaves `CompanyId` nullable after partial backfill; T-SQL completes reconciliation and forces NOT NULL; T-SQL has backup/`_migmeta` that EF lacks |
| EF Target metadata | **Not consistent** with Phase E CLR model (placeholder = previous Target) |
| Cutover assumption error | Docs treat `AutomaticMigrationsEnabled = false` + “no MigrateDatabaseToLatestVersion” as proving startup safety. That only prevents **auto schema migration**. It does **not** disable `CreateDatabaseIfNotExists` model checks |

**Verdict:** T-SQL and the **intended physical** Phase E model are largely consistent. T-SQL and EF6 **migration metadata** (history + Target snapshot) are **intentionally and currently inconsistent**. That inconsistency is what EF6 rejects at runtime.

---

## 6. Affected pages and shared dependencies

### Observed failing pages (UAT)

| Page | Path | Failure |
|---|---|---|
| Create Ticket | `/ITSM/UI/CreateTicket.aspx` | DEF-001 |
| Ticket Queue | `/ITSM/UI/TicketList.aspx` | DEF-001 |
| Category Config | `/ITSM/UI/CategoryConfig.aspx` | DEF-001 |
| Support Group Config | `/ITSM/UI/SupportGroupConfig.aspx` | DEF-001 |

### Shared dependency

Any code path that executes `new ItsmDbContext()` under the default initializer is affected, including (non-exhaustive, from repository references):

- `ItsmTenantContext` (common early call)
- `TicketService`, `TicketListService`, `TicketDetailService`, `TicketUpdateService`
- `DispatchService`, `CategoryAdministrationService`, `SupportMappingAdminService`, `SupportGroupAdminService`
- SLA / approval / attachment / audit writers that open the context

Pages that never open `ItsmDbContext` (e.g. Home, Switch User) continue to work — matching UAT observations.

---

## 7. Remediation options (not executed)

| Option | Action | Pros | Cons / risks |
|---|---|---|---|
| **A. Disable EF initializer** | Authorised code change: `Database.SetInitializer<ItsmDbContext>(null)` (e.g. static ctor or `Application_Start`); rebuild; redeploy approved DLL | Matches DBA-owned schema strategy; does not touch DB; does not require history fabrication | Silent if future schema drifts; requires new approved build + IIS deploy; must still verify schema by checklist |
| **B. Fabricate `__MigrationHistory` row** | Insert Phase E MigrationId + Model matching **current** CLR model | Keeps default initializer | **Forbidden by cutover rules**; current `.resx` Target is wrong — insert of placeholder Model would **still fail**; generating correct Model needs tooling/lab; easy to corrupt history |
| **C. `Update-Database` Phase E migration** | Run EF migrator on UAT | Would attempt schema Up | **Forbidden**; schema already applied — Up may fail or double-apply; Target placeholder means history Model still wrong after “success”; high risk |
| **D. Regenerate Target then align metadata** | Refresh snapshot from current `ItsmDbContext`, then either greenfield EF path or carefully recorded history sync | Makes EF artefacts truthful | Multi-step; needs owner approval; still conflicts with “T-SQL only / no history fabricate” unless policy changes |
| **E. Roll back application DLL only** | Redeploy pre–Phase E assembly matching history Model | May clear compatibility error | Loses Phase E app behaviour; schema remains Phase E — routing/admin code would not match design; not a Phase E UAT path |

---

## 8. Preferred remediation plan (do **not** execute here)

**Preferred: Option A**, as the cutover already chose T-SQL as the schema authority for appsuat.

1. Owner-approved code change: set `Database.SetInitializer<ItsmDbContext>(null)` once at process start (document why: DBA script owns schema; disable CreateDatabaseIfNotExists compatibility gate).
2. Optionally document the same in cutover / AGENTS notes so future packs do not equate `AutomaticMigrationsEnabled = false` with “no EF startup check”.
3. Rebuild Release; compute SHA-256; owner approve replacement artefact.
4. Deploy to UAT IIS path under change control (stop pool → replace → start) — **outside this investigation**.
5. Do **not** rerun `itsm_company_wide_category_routing.sql`.
6. Do **not** insert `__MigrationHistory` rows.
7. Do **not** run `Update-Database`.
8. Re-run smoke: CreateTicket, TicketList, CategoryConfig, SupportGroupConfig load; then resume IR/SR UAT.

**Follow-on (separate owner decision):** regenerate `CompanyWideCategoryRouting` Target snapshot for environments that will be EF-managed later (greenfield), so Option D remains viable elsewhere.

---

## 9. Pre-checks, post-checks, rollback controls

### Pre-checks (before any remediating deploy)

- Confirm IIS site/pool and physical path still match quoted UAT baseline.
- Reconfirm DLL to be replaced is the approved hash `6D91AA3F…` (or record current live hash if drift).
- Read-only confirm Phase E schema postconditions still hold (`CompanyId`, `IsCompanyDefault`, filtered UIX indexes, backup tables as required by ops).
- Confirm `__MigrationHistory` still ends at `AddResolutionAttachmentPurpose` (no surprise EF apply).
- Preserve working-tree / release evidence; no `git clean` / stash of unrelated work.

### Post-checks

- CreateTicket / TicketList / CategoryConfig / SupportGroupConfig return 200 UI (not YSOD).
- Create one IR and one SR under designated UAT accounts; confirm routing fields in UI.
- No new `__MigrationHistory` rows appear.
- No schema change vs pre-check fingerprint.

### Rollback controls

- Keep prior approved DLL binary available.
- IIS: stop pool → restore previous DLL → start.
- Do **not** run Phase E T-SQL rollback solely to fix DEF-001 (schema is not the broken part).
- If app rollback to pre–Phase E is chosen instead, treat as feature rollback and re-validate routing expectations separately.

---

## 10. Independent verification steps

1. Reproduce YSOD on CreateTicket; confirm stack still shows `CreateDatabaseIfNotExists.InitializeDatabase`.
2. Read-only: `SELECT MigrationId FROM itsm.__MigrationHistory ORDER BY MigrationId` — latest pre–Phase E.
3. Confirm approved/live DLL SHA-256; strings include `IsCompanyDefault` and lack `SetInitializer`.
4. Confirm Phase E `.resx` Target hash equals previous migration Target (placeholder still true until regenerated).
5. After authorised Option A deploy: pages load; history row count unchanged; schema fingerprint unchanged.
6. Optional lab (not UAT write): compute Code First model hash from the Phase E assembly and compare to last history Model — proves inequality without changing UAT.

---

## 11. Deployed / source identity

| Item | Finding |
|---|---|
| Approved artefact hash | `6D91AA3F55E6E559DB70055FEE5E1B417A66FEEA2E12948931791B385336D51B` |
| Evidence DLL | `docs/.../evidence-deploy-20261204-133249/AnmolDristi.dll` — **hash matches** |
| Git `HEAD` | `783846816e7c4b8617c743f97be82e576ab73843` — **pre–Phase E entities** (e.g. `SupportMapping.BranchId` required, no `CompanyId`) |
| Working tree | Modified Phase E entities + untracked Phase E migration files + T-SQL scripts — **source of the Release build** (per Phase E build/deploy pack) |
| Limitation | Exact commit SHA of the Release build is **not** a clean git commit; identity is the **DLL hash** plus build log / deploy evidence, not `HEAD` alone |

---

## 12. Remaining uncertainty

- Exact binary Model hash inequality was inferred from stack + metadata + entity delta; not recomputed in a lab harness during this pass.
- Other non–Phase E model drift between the assembly and `AddResolutionAttachmentPurpose` Model is **possible but not evidenced**; Phase E delta alone is enough to fail CompatibleWithModel.
- Live IIS bin hash was not re-read from `MUMANMOAPP01` in this investigation; identity relies on the approved evidence artefact and prior release-owner verification quoted in UAT.

None of these uncertainties overturn the mechanistic root cause above.

---

## 13. Confirmation — no changes made

This investigation performed **only**:

- Repository file reads / searches
- Read-only UAT MCP queries (`describe_table`, `SELECT` / catalog)
- Hash / string inspection of the **existing** evidence DLL
- Writing **this diagnostic markdown** under the existing UAT evidence directory

**Not performed:** source edits, EF migrations, `__MigrationHistory` writes, `Update-Database`, T-SQL apply/rollback, rebuild/republish, Web.config/IIS/DLL changes, git commit/stage/stash/reset/clean.

Working-tree pre-existing modifications and untracked files were left in place.
