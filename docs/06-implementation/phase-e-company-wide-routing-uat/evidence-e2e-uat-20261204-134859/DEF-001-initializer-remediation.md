# DEF-001 — EF6 Initializer Remediation (implementation record)

| Field | Value |
|---|---|
| Date | 2026-12-04 |
| Branch | `cursor/itsm-phase1b-controlled-uat-consolidated` |
| HEAD (unchanged) | `783846816e7c4b8617c743f97be82e576ab73843` |
| Diagnostic | `DEF-001-ef6-model-mismatch-diagnostic.md` |

## Change summary

| File | Change |
|---|---|
| `AnmolDristi/ITSM/DAL/ItsmDbContext.cs` | Static constructor + `DisableDatabaseInitializer()` → `Database.SetInitializer<ItsmDbContext>(null)` |
| `AnmolDristi/Global.asax.cs` | `Application_Start` calls `DisableDatabaseInitializer()` before session timer setup |
| `tests/ITSM.EfInitializerTests/` | Focused console verification (no DB writes) |

## Explicit non-changes

- No Web.config / IIS / DLL deploy
- No `__MigrationHistory` writes
- No `Update-Database`
- No Phase E T-SQL apply/rollback
- `AutomaticMigrationsEnabled` remains `false`
- No `MigrateDatabaseToLatestVersion`
- No entity/routing/workflow edits for this remediation beyond initializer registration

## Verification (observed)

| Check | Result |
|---|---|
| `ItsmEfInitializerTests` (Release) | **PASS** — all checks |
| Release rebuild `AnmolDristi.csproj` | **PASS** (MSBuild 14.0 / .NET 4.8 toolchain) |
| New local DLL SHA-256 | `5576B73C12BDC88F0DD3F41A0FF77C7293E5F3960D061AC81F048BE4C0A44554` |
| Prior approved UAT DLL SHA-256 | `6D91AA3F55E6E559DB70055FEE5E1B417A66FEEA2E12948931791B385336D51B` (superseded by this build; not deployed by this task) |
| App `SetInitializer` registrations | Only `Database.SetInitializer<ItsmDbContext>(null)` via `DisableDatabaseInitializer` |
| `MigrateDatabaseToLatestVersion` in app | None |
| `AutomaticMigrationsEnabled` | Remains `false` |
| Competing initializer in Global / ItsmDbContext | None |
| Build log | `DEF-001-release-build.log` |

UAT page re-test and IIS republish remain **owner-authorised** follow-on steps (not performed by this change set). No `__MigrationHistory` or T-SQL changes were made.
