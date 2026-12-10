# ITSM — Release DLL Provenance Investigation

| Field | Value |
| --- | --- |
| Prepared | 2026-12-04 ~18:34 IST |
| Mode | **Read-only** — no rebuild, clean, restore, modify, stage, commit, push, or IIS deploy |
| Expected source commit | `c61f1e867331678d4f12b7831d06cd7bfa526064` |

## 1. Repository identity

| Item | Observed |
| --- | --- |
| Branch | `cursor/itsm-phase1b-controlled-uat-consolidated` |
| HEAD | `c61f1e867331678d4f12b7831d06cd7bfa526064` |
| Commit time | 2026-12-04 **18:17:23** +0530 |
| Subject | `feat(itsm): Phase E company-wide routing and DEF-001 EF initializer disable` |
| Staged | **0** |
| `git status --short` | **33** (preserved; includes dirty `Web.config`, `.pubxml.user`, CatalogDisplayOrder stub, docs/evidence) |

Capture: `git-status.txt`.

## 2. Artifacts under comparison

| Role | Path | SHA-256 | Size | FS LastWrite | PE `TimeDateStamp` |
| --- | --- | --- | --- | --- | --- |
| Current local Release / project bin | `AnmolDristi\bin\AnmolDristi.dll` | `5576B73C12BDC88F0DD3F41A0FF77C7293E5F3960D061AC81F048BE4C0A44554` | 3,614,720 | **2026-12-04 15:12:28** | `0x6B128B04` (= 15:12:28) |
| File System Publish output | `D:\DeployPackages\bin\AnmolDristi.dll` | **same `5576B73C…`** | 3,614,720 | 15:12:28 | identical |
| Owner-approved isolated Release | `…/evidence-phase-e-post-commit-build-20261204-182137/artifacts/AnmolDristi.dll` | `121806ACF1630A20283347A15D95E5E7E82E50EAD821431257706A7D4EDB7076` | 3,614,720 | **2026-12-04 18:22:41** | `0x6B12B799` (= 18:22:41) |

Also confirmed bit-identical to current bin (`5576B73C…`, same timestamp):

- `AnmolDristi\obj\Release\AnmolDristi.dll`
- `AnmolDristi\obj\Release\Package\PackageTmp\bin\AnmolDristi.dll`
- `AnmolDristi\obj\Release\AspnetCompileMerge\TempBuildDir\bin\AnmolDristi.dll`
- `AnmolDristi\obj\Release\AspnetCompileMerge\Source\bin\AnmolDristi.dll`
- `tests\ITSM.EfInitializerTests\bin\Release\AnmolDristi.dll` (copied dependency)

Publish profile `LocalDeploy.pubxml`: `WebPublishMethod=FileSystem`, `LastUsedBuildConfiguration=Release`, `publishUrl=D:\DeployPackages`, `PrecompileBeforePublish=True`, `DeleteExistingFiles=True`.

**Publish vs local build:** `DEP_VS_CUR_BYTE_DIFF=0` — published DLL is a **byte-identical copy** of the local project-bin DLL, not a separately compiled assembly.

## 3. Was the current DLL compiled from commit `c61f1e8…`?

**No — not as a post-commit rebuild.**

Timeline:

| Time (IST) | Event |
| --- | --- |
| **15:12:28** | PE + filesystem timestamp of `5576B73C…` (dirty-tree Release; HEAD was still `7838468…`) |
| **18:17:23** | Scoped release commit `c61f1e8…` |
| **18:22:41** | Isolated clean worktree Release → `121806AC…` |

Current `AnmolDristi\bin\AnmolDristi.dll` and all publish/package copies still carry the **15:12:28** stamp. That is **~3 hours before** the commit. A genuine rebuild from `c61f1e8…` would advance `TimeDateStamp` / LastWriteTime (as the isolated build did at 18:22).

Conclusion: Visual Studio Release / File System Publish that still yield `5576B73C…` are **reusing (or republishing) the pre-commit 15:12 artifact**, not producing a new compile from HEAD.

## 4. Binary / metadata comparison (`5576B73C…` vs `121806AC…`)

| Check | Result |
| --- | --- |
| File size | Equal (3,614,720) |
| Raw SHA-256 | Different |
| Byte differences | **214** bytes across **29** contiguous ranges |
| CorFlags | Identical (v4.0.30319, PE32, ILONLY, unsigned) |
| First diffs | PE COFF `TimeDateStamp` at offset 136 |
| Mid/end diffs | Module GUID (16 bytes), PDB GUID, embedded **PDB absolute path**, related checksum/pointer bytes |

Embedded PDB paths (debug directory):

- Current (`5576…`): `d:\PersonalRnD\AminrupWorks\Anmol_Digitization\AnmolDristi\obj\Release\AnmolDristi.pdb`
- Approved (`121806…`): `C:\Users\ANMOL\AppData\Local\Temp\phase-e-release-build-20261204-182137\AnmolDristi\obj\Release\AnmolDristi.pdb`

### Metadata-normalized equality

After zeroing PE timestamp-related header bytes, the 16-byte module GUID region, mid-file pointer nibbles tied to those fields, and the trailing debug/PDB path region through EOF:

| Item | Value |
| --- | --- |
| Remaining byte differences | **0** |
| Normalized payload SHA-256 (both) | `C94ACF0A64D9657EFBED30ABB999CEC44FAC2A99D1F93CBCDE75ECE73F19EF62` |
| Normalized equal | **True** |

**Best-supported explanation:** the SHA difference is **non-deterministic build metadata** (compile clock, MVID/PDB GUIDs, and absolute PDB path baked into the PE), **not** divergent application IL / Phase E functional payload.

ASCII markers present in **both** DLLs: `DisableDatabaseInitializer`, `IsCompanyDefault`, `SetCompanyDefault`, `CompanyWideCategoryRouting`.

Capture: `comparison-summary.txt`.

## 5. Did the 15:12 build include uncommitted source?

**Yes (at build time).** Per prior UAT baseline audit (`evidence-phase-e-uat-release-baseline-audit-20261204-180423`), `5576B73C…` was produced while HEAD remained `7838468…` with DEF-001 + Phase E sources dirty/untracked.

Those same AnmolDristi sources were later committed as `c61f1e8…`. Working-tree mtimes of the 30 committed paths vs 15:12:28: **29 ≤ 15:12**, **1 after** (`tests/ITSM.EfInitializerTests/Program.cs` @ 15:12:50) — and that test project is **not** compiled into `AnmolDristi.dll`.

So:

- Git attribution of `5576B73C…` → **dirty-tree Release @ 15:12**, not “built from commit `c61f1e8`”.
- Functional payload attribution → **equivalent** to the clean `c61f1e8` Release (`121806AC…`) per normalized identity.

Uncommitted files still dirty today (`Web.config`, CatalogDisplayOrder stub, docs, etc.) are **not** reflected in the still-stale 15:12 DLL (no post-commit project-bin rebuild observed).

## 6. ASP.NET / dependency warnings (`System.Net.Http`, `Microsoft.AI.WindowsServer`)

Read-only review (no binding-redirect or package edits):

| Assembly | Observation | Risk |
| --- | --- | --- |
| `System.Net.Http` | **Not** present as `bin\System.Net.Http.dll` under project bin or `D:\DeployPackages\bin`. Project references framework `System.Net.Http`. Prior deploy-stop note recorded package `Web.config` binding-redirect lines for Http on an earlier package; runtime expected from .NET 4.8 GAC/framework. | Residual ASP.NET compile/publish **warning** risk if tooling probes for a bin-local copy; **not** evidence of missing Phase E IL. Do not invent redirects without owner-authorized change. |
| `Microsoft.AI.WindowsServer` | Present in publish bin (`D:\DeployPackages\bin\Microsoft.AI.WindowsServer.dll`, 116,792 bytes). Referenced from `AnmolDristi.csproj` → packages AI WindowsServer **2.9.0**. `ApplicationInsights.config` / publish `Web.config` wire AI HTTP modules. | Package present; classic AI/framework version friction can still warn at compile/publish. Unrelated to the SHA split between `5576…` and `121806…`. |

Isolated post-commit Release log (`evidence-phase-e-post-commit-build-20261204-182137`) recorded **33** warnings (zkemkeeper COM + unused locals/async) and **0** errors — no Http/AI conflict lines in that MSBuild 14 rebuild log.

## 7. Answers to investigation questions

### Root cause (best-supported)

1. **Primary process cause of “VS/publish still show `5576B73C…`”:** local Release outputs and File System Publish package are still the **15:12:28 pre-commit** DLL. Publish is **byte-identical** to that bin. There is **no** evidence of a post-`c61f1e8` project-bin recompile (PE stamp would have moved).
2. **Primary technical cause of SHA ≠ approved `121806AC…`:** same functional assembly body, different **PE timestamp / MVID / PDB path metadata** from building in different directories at different times (repo tree @ 15:12 vs clean temp worktree @ 18:22). Proven by metadata-normalized **identity**.

### Is the current DLL attributable to the approved commit?

| Sense | Verdict |
| --- | --- |
| Built-from-commit / reproducible Release of `c61f1e8` | **No** (pre-commit dirty-tree artifact) |
| Functionally same payload as clean `c61f1e8` Release | **Yes** (normalized byte identity with `121806AC…`) |

### Is the current publish safe to use for Appsuat deployment?

**Not declared approved.**

- Change-control: published SHA is **`5576B73C…`**, which is **not** the post-commit owner-approved hash **`121806AC…`**.
- Technical equivalence evidence supports treating them as the **same functional build** modulo metadata, **if** the owner explicitly accepts that equivalence.
- Process still requires separate **OD-02** deploy authorization; this report does **not** authorize IIS replace.

### Unresolved risks

1. SHA-based gate mismatch (`5576…` vs approved `121806…`) until owner decides.
2. Stale bin/publish workflow can silently republish old PE stamps after new commits.
3. `System.Net.Http` / AI publish warnings remain environmental/package issues; not resolved here; no config edits made.
4. Dirty `Web.config` on the working tree is **not** proven baked into `AnmolDristi.dll`, but publish copies whatever `Web.config` the publish profile emits — treat Web.config as a **separate** deploy control (out of DLL SHA scope).

## 8. Recommended next action (owner)

1. **Accept functional equivalence** of `5576B73C…` ↔ `121806AC…` based on this normalized-identity evidence, **or**
2. Require a **clean** post-commit Release rebuild + File System Publish, then approve the **new** SHA (expect another metadata-driven hash unless deterministic build settings are introduced).
3. Only after SHA decision: issue **OD-02** appsuat deploy authorization naming the exact SHA to place on IIS.
4. Do not treat either hash as Production-ready from this investigation alone.

## 9. Explicit non-actions

No rebuild, clean, restore, source/project/`Web.config` edits, staging, commit, push, or IIS deployment occurred during this investigation.

## 10. Verdict (for owner review — not deployment approval)

| Question | Result |
| --- | --- |
| Why two SHAs? | Metadata/path/timestamp variance + current VS/publish still serving **pre-commit 15:12** artifact |
| Current DLL = clean `c61f1e8` build? | **Process: No.** **Payload: Yes (normalized).** |
| Publish safe / approved for Appsuat? | **Not approved here.** Equivalence evidence available; OD-02 + owner SHA choice still required. |
