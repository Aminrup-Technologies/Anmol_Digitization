# ITSM Phase E — Post-Commit Verification and Release Build

| Field | Value |
| --- | --- |
| Prepared | 2026-12-04 ~18:21–18:23 IST |
| Mode | Source verification + automated tests + isolated Release rebuild only |
| Evidence dir | `docs/06-implementation/phase-e-company-wide-routing-uat/evidence-phase-e-post-commit-build-20261204-182137/` |

## 1. Repository identity and integrity

| Check | Expected | Observed | Result |
| --- | --- | --- | --- |
| Branch | `cursor/itsm-phase1b-controlled-uat-consolidated` | same | **PASS** |
| HEAD | `c61f1e867331678d4f12b7831d06cd7bfa526064` | same | **PASS** |
| Parent | `783846816e7c4b8617c743f97be82e576ab73843` | same | **PASS** |
| Subject | `feat(itsm): Phase E company-wide routing and DEF-001 EF initializer disable` | same | **PASS** |
| Committed file count | 30 | 30 | **PASS** |
| Manifest set equality | `SCOPED-RELEASE-COMMIT-MANIFEST.md` §2 list | exact match | **PASS** |
| Excluded paths in commit | none (`Web.config`, `*.pubxml.user`, CatalogDisplayOrder stub, evidence/docs, build logs) | none present | **PASS** |
| Staged (initial) | 0 | 0 | **PASS** |
| Short-status count (initial) | 33 | **33** | **PASS** |

Supporting captures: `committed-paths.txt`, `git-status-initial.txt`.

## 2. Exact 30-file manifest comparison

Committed paths (`git show --name-only HEAD`) match the approved copy-paste list in:

`docs/06-implementation/phase-e-company-wide-routing-uat/evidence-phase-e-scoped-commit-prep-20261204-180832/SCOPED-RELEASE-COMMIT-MANIFEST.md`

`Compare-Object` result: **SETS_EQUAL** (no extras, no missing).

## 3. Git status (initial and final)

| Moment | Staged | `git status --short` count |
| --- | --- | --- |
| Before tests/build | 0 | 33 |
| After tests/build + evidence write | 0 | 33 |

Full lists: `git-status-initial.txt`, `git-status-final.txt`.

Working tree preserved: no reset, clean, stash, checkout, restore, stage, amend, commit, or push. Unrelated dirty entries (including `AnmolDristi/Web.config` and publish profile `.user`) left intact.

Evidence directory itself remains under the already-untracked `docs/06-implementation/phase-e-company-wide-routing-uat/` tree (status count unchanged at 33).

## 4. Isolated clean source for Release build

| Item | Value |
| --- | --- |
| Method | `git worktree add --detach` under `%TEMP%` |
| Path (transient) | `C:\Users\ANMOL\AppData\Local\Temp\phase-e-release-build-20261204-182137` |
| Worktree HEAD | `c61f1e867331678d4f12b7831d06cd7bfa526064` |
| Worktree dirty count | 0 |
| Main working tree | untouched |
| Post-evidence cleanup | worktree removed with `git worktree remove --force` after DLL copy into evidence |

Capture: `worktree-identity.txt`.

## 5. Toolchain

| Item | Value |
| --- | --- |
| MSBuild | `C:\Program Files (x86)\MSBuild\14.0\Bin\MSBuild.exe` |
| Version | `14.0.25420.1` (VS2015 / MSBuild 14) |
| Target framework | .NET Framework 4.8 (`v4.8` in project) |
| Platform | `AnyCPU` (project default; `PlatformTarget` x86 in AnmolDristi) |

Captures: `msbuild-path.txt`, `msbuild-version.txt`.

## 6. EF initializer test

| Item | Value |
| --- | --- |
| Project | `tests/ITSM.EfInitializerTests/ItsmEfInitializerTests.csproj` |
| Build command | MSBuild 14, `/p:Configuration=Release /p:Platform=AnyCPU` (from isolated worktree) |
| Build exit | **0** |
| Executable | `...\tests\ITSM.EfInitializerTests\bin\Release\ItsmEfInitializerTests.exe` |
| Run exit | **0** |
| Console | `All ITSM EF initializer tests passed.` |
| Result | **PASS** |
| Database | **Not required / not modified** — in-process EF6 initializer reflection + source text checks only |

Captures: `ef-initializer-build.log`, `ef-initializer-run.log`, `ef-initializer-summary.txt`.

## 7. Support Group rules test

| Item | Value |
| --- | --- |
| Project | `tests/ITSM.SupportGroupTests/ItsmSupportGroupTests.csproj` |
| Build command | MSBuild 14, `/p:Configuration=Release /p:Platform=AnyCPU` (from isolated worktree) |
| Build exit | **0** |
| Executable | `...\tests\ITSM.SupportGroupTests\bin\Release\ItsmSupportGroupTests.exe` |
| Run exit | **0** |
| Console | `All ITSM Phase E support-group tests passed.` |
| Result | **PASS** |
| Coverage | **88** `PASS` assertions in run log (agent precedence, group precedence, company scoping, fail-closed, ResolveDispatch contract, claim/assign/reassign helpers, R6 status interaction, etc.) |
| Skipped | **None** observed |
| Documented gap (asserted, not skipped) | Test 15: Admin/Manager `RoleKey` alone does not grant group claim |

Captures: `support-group-build.log`, `support-group-run.log`, `support-group-summary.txt`.

Test source was not modified.

## 8. Full application Release build

| Item | Value |
| --- | --- |
| Project | `AnmolDristi/AnmolDristi.csproj` |
| Command | see `release-build-command.txt` |
| Targets | `/t:Rebuild` |
| Configuration | `Release` |
| Platform | `AnyCPU` |
| Source | isolated worktree at `c61f1e8…` (dirty main tree not used) |
| Exit code | **0** |
| Errors | **0** (`release-build-errors.txt` empty) |
| Warnings | **33** (pre-existing COM zkemkeeper MSB3305 + unused locals/async; listed in `release-build-warnings.txt`) |

Full log: `release-build-full.log`.

No EF Update-Database, no SQL execution, no IIS publish/deploy, no Web.config change, no source edits.

## 9. Build artifact

| Item | Value |
| --- | --- |
| Build output path (worktree, removed after copy) | `...\phase-e-release-build-20261204-182137\AnmolDristi\bin\AnmolDristi.dll` |
| Durable evidence copy | `artifacts/AnmolDristi.dll` (this evidence directory; **not** a deployment folder) |
| Size | **3,614,720** bytes |
| Last write (local) | 2026-12-04 18:22:41 |
| Last write (UTC) | 2026-12-04T12:52:41.6977621Z |
| SHA-256 | `121806ACF1630A20283347A15D95E5E7E82E50EAD821431257706A7D4EDB7076` |
| Built from commit | `c61f1e867331678d4f12b7831d06cd7bfa526064` |
| Prior candidate SHA | `5576B73C12BDC88F0DD3F41A0FF77C7293E5F3960D061AC81F048BE4C0A44554` |
| Differs from prior | **Yes** — new SHA is a **candidate pending owner review** (not auto-approved) |

Capture: `dll-artifact.txt`.

## 10. Explicit non-actions

Confirmed **not** performed during this task:

- SQL script execution
- EF migrations / Update-Database
- `Web.config` modification
- IIS deployment / publish
- Push to remote
- Git commit / amend / stage
- Overwrite of any existing deployment candidate DLL outside this evidence folder
- Modification of source, project, or test files to force green results

## 11. Risks / limitations / deviations

1. **New DLL SHA pending owner approval** — do not treat as authorized for OD-02 appsuat deploy until owner signs off.
2. Release build warnings (33) are pre-existing noise (zkemkeeper COM + unused variables); zero errors.
3. Isolated worktree was removed after copying the DLL into `artifacts/`; rebuild reproducibility requires recreating a clean worktree at the same commit with the same MSBuild 14 command.
4. Support Group suite documents an intentional permission gap (Admin/Manager role alone ≠ group claim); not a test failure.
5. No formal appsuat E2E or IIS smoke was in scope for this task.

## 12. Verdict

| Gate | Result |
| --- | --- |
| Commit / manifest integrity | **PASS** |
| EF initializer automated test | **PASS** |
| Support Group automated test | **PASS** |
| Isolated Release rebuild | **PASS** (exit 0) |
| Artifact SHA recorded | **Yes** — candidate only |
| Deploy / SQL / push | **Not done** (correct stop) |

**Stop.** Await owner approval of SHA `121806ACF1630A20283347A15D95E5E7E82E50EAD821431257706A7D4EDB7076` and separate OD-02 deployment authorization.
