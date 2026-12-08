# ITSM Phase E — Clean Post-Commit Release Build and File System Publish

| Field | Value |
| --- | --- |
| Prepared | 2026-12-04 ~18:37–18:39 IST |
| Mode | Isolated worktree build + File System Publish only |
| IIS deploy / SQL / EF / commit / push | **Not performed** |

## 1. Source commit and worktree verification

| Check | Expected | Observed | Result |
| --- | --- | --- | --- |
| Original branch | `cursor/itsm-phase1b-controlled-uat-consolidated` | same | **PASS** |
| Commit | `c61f1e867331678d4f12b7831d06cd7bfa526064` | same | **PASS** |
| Subject | `feat(itsm): Phase E company-wide routing and DEF-001 EF initializer disable` | same | **PASS** |
| Worktree | detached at commit | `C:\Users\ANMOL\AppData\Local\Temp\phase-e-clean-publish-20261204-183747` | **PASS** |
| Worktree dirty count | 0 | **0** | **PASS** |
| Build source | isolated worktree only | original WT not used | **PASS** |
| `LocalDeploy.pubxml.user` | not used | **absent** in worktree profiles (only committed `LocalDeploy.pubxml` + unrelated ailqaqc profiles) | **PASS** |

Captures: `worktree-head.txt`, `worktree-commit.txt`, `worktree-status.txt`, `publish-profiles-list.txt`.

Original working tree was **not** the build source. Dirty files were **not** copied into the worktree.

## 2. Original repository preservation

| Moment | Staged | Short-status count |
| --- | --- | --- |
| Before | 0 | **33** |
| After | 0 | **33** |

Original `AnmolDristi\bin\AnmolDristi.dll` remains stale `5576B73C…` @ 15:12:28 (untouched).  
Existing `D:\DeployPackages\bin\AnmolDristi.dll` remains `5576B73C…` (not overwritten).

Captures: `git-status-original-initial.txt`, `git-status-original-final.txt`.

## 3. Clean Release rebuild

| Item | Value |
| --- | --- |
| MSBuild | `C:\Program Files (x86)\MSBuild\14.0\Bin\MSBuild.exe` |
| Version | **14.0.25420.1** |
| Project | `AnmolDristi\AnmolDristi.csproj` (worktree) |
| Targets | `/t:Rebuild` |
| Configuration | `Release` |
| Platform | `AnyCPU` |
| Start | 2026-12-04T18:38:09.5014857+05:30 |
| End | 2026-12-04T18:38:15.7245116+05:30 |
| Exit | **0** |
| Warnings | **33** (COM zkemkeeper + unused locals/async) |
| Errors | **0** |

Command: `release-rebuild-command.txt`  
Log: `release-rebuild-full.log`  
Warnings/errors: `release-rebuild-warnings.txt`, `release-rebuild-errors.txt`

### Build DLL

| Item | Value |
| --- | --- |
| Path | `C:\Users\ANMOL\AppData\Local\Temp\phase-e-clean-publish-20261204-183747\AnmolDristi\bin\AnmolDristi.dll` |
| Size | 3,614,720 bytes |
| LastWrite | 2026-12-04 **18:38:15** |
| SHA-256 | `343BDBC44D2FD512E3BFD8A5BC1DCDBCF63BF35A8D90BB1A7C4E5DD6AF7F297F` |
| Evidence copy | `artifacts/AnmolDristi.build.dll` |
| Provenance | Fresh Rebuild in isolated worktree at `c61f1e8…` (not reused original bin/obj) |

Differs from prior baseline `121806AC…` and stale `5576B73C…` (expected PE/MVID/PDB metadata variance across build times/paths).

## 4. File System Publish

### Profile / settings used

Committed `LocalDeploy.pubxml` (copied to evidence as `LocalDeploy.pubxml.used.txt`):

| Setting | Value |
| --- | --- |
| WebPublishMethod | FileSystem |
| LastUsedBuildConfiguration | Release |
| LastUsedPlatform | Any CPU |
| PrecompileBeforePublish | **True** |
| EnableUpdateable | True |
| DebugSymbols | False |
| WDPMergeOption | DonotMerge |
| DeleteExistingFiles | True (profile) |
| Profile `publishUrl` | `D:\DeployPackages` (**overridden** on command line) |

**Override:** `/p:publishUrl=D:\DeployPackages\PhaseE-c61f1e8-clean-publish` so existing `D:\DeployPackages` root contents were not deleted/overwritten.  
**Not used:** dirty original `.pubxml.user`.

Web.Release.config transform: applied by standard Web Publishing pipeline as configured by the committed project (AutoParameterization / package pipeline observed in log).

### Publish execution

| Item | Value |
| --- | --- |
| Command | see `filesystem-publish-command.txt` |
| Start | 2026-12-04T18:38:26.6579460+05:30 |
| End | 2026-12-04T18:38:43.7092772+05:30 |
| Exit | **0** |
| Destination | `D:\DeployPackages\PhaseE-c61f1e8-clean-publish` |
| Source tree | worktree only (`CoreCompile` up-to-date against **worktree** Rebuild outputs) |
| Summary | Build succeeded — **2** Warning(s), **0** Error(s) (AspNetPreCompile) |

Full log: `filesystem-publish-full.log`.

### Published DLL

| Item | Value |
| --- | --- |
| Path | `D:\DeployPackages\PhaseE-c61f1e8-clean-publish\bin\AnmolDristi.dll` |
| Size | 3,614,720 bytes |
| LastWrite | 2026-12-04 **18:38:15** (same as build) |
| SHA-256 | `343BDBC44D2FD512E3BFD8A5BC1DCDBCF63BF35A8D90BB1A7C4E5DD6AF7F297F` |
| Evidence copy | `artifacts/AnmolDristi.publish.dll` |

## 5. Binary verification

| Comparison | Result |
| --- | --- |
| Build SHA-256 | `343BDBC44D2FD512E3BFD8A5BC1DCDBCF63BF35A8D90BB1A7C4E5DD6AF7F297F` |
| Publish SHA-256 | `343BDBC44D2FD512E3BFD8A5BC1DCDBCF63BF35A8D90BB1A7C4E5DD6AF7F297F` |
| Raw SHA equal | **Yes** |
| Byte-identical (`BYTE_DIFF_COUNT`) | **0** — **Yes** |
| Matches prior owner baseline `121806AC…` | **No** (fresh metadata; not assumed) |
| Matches stale `5576B73C…` | **No** |

Capture: `dll-comparison.txt`.

ASP.NET precompile (`EnableUpdateable=True`) did **not** alter `AnmolDristi.dll` bytes; publish copied the worktree Release DLL unchanged into the new package `bin`.

### Auditable link

```
commit c61f1e867331678d4f12b7831d06cd7bfa526064
  → isolated worktree (dirty=0)
    → MSBuild 14 Rebuild Release
      → worktree bin AnmolDristi.dll SHA 343BDBC4…
        → File System Publish (LocalDeploy settings + new publishUrl)
          → D:\DeployPackages\PhaseE-c61f1e8-clean-publish\bin\AnmolDristi.dll
             SHA 343BDBC4… (byte-identical)
```

## 6. Warning analysis

### A. Compile-time (Rebuild) — 33 warnings

Examples: MSB3305 zkemkeeper COM marshal; CS0168/CS0219 unused locals; CS1998 async without await; CS0414 unused field.

| Classification | Rationale |
| --- | --- |
| **Non-blocking tooling/package / pre-existing code quality** | Exit 0; same family as prior clean Release; do not block package identity |

### B. ASP.NET precompile (Publish) — 2 warnings (recurred)

Captured in `aspnetcompiler-warnings.txt`:

1. **`System.Net.Http` (via AnmolDristi)**  
   `ASPNETCOMPILER : warning : ... AnmolDristi ... dependencies are: System.Net.Http, Version=4.2.0.0 ... higher than the target ...`

2. **`Microsoft.AI.WindowsServer`**  
   `ASPNETCOMPILER : warning : ... Microsoft.AI.WindowsServer, Version=2.9.0.0 ... dependencies are: System.Net.Http, Version=4.0.0.0 ...`

| Warning | Build-blocking? | Classification | Evidence |
| --- | --- | --- | --- |
| System.Net.Http / AnmolDristi | **No** (publish exit 0) | **Runtime risk requiring investigation** before Production; for Appsuat treat as known ASPNETCOMPILER framework-facade warning pending owner runtime smoke | No `bin\System.Net.Http.dll` in publish package; framework-provided assembly expected on .NET 4.8 host; **no** binding-redirect edits made |
| Microsoft.AI.WindowsServer | **No** (publish exit 0) | **Non-blocking tooling/package warning** with residual runtime caveat if AI modules load Http incorrectly | `Microsoft.AI.WindowsServer.dll` **present** in publish bin (116,792 bytes); package AI 2.9.0; warning is dependency-target mismatch reported by ASPNETCOMPILER, not a missing file |

**Not dismissed** solely because exit code was 0. No reference/redirect/package changes were made to suppress them.

## 7. Explicit non-actions

- No IIS deployment  
- No SQL execution / EF migration  
- No source, project, `Web.config`, or binding-redirect modification  
- No stage / commit / push  
- No overwrite of original WT bin/obj or existing `D:\DeployPackages\bin`  
- Evidence **not** staged or committed  

## 8. Verdict (pending owner + OD-02)

| Gate | Result |
| --- | --- |
| Clean rebuild from `c61f1e8` | **PASS** |
| File System Publish to new folder | **PASS** |
| Build ↔ Publish DLL byte-identical | **PASS** |
| New candidate SHA | `343BDBC44D2FD512E3BFD8A5BC1DCDBCF63BF35A8D90BB1A7C4E5DD6AF7F297F` |
| Deploy authorized | **No** — stop for owner review and separate OD-02 |

**New publish directory:** `D:\DeployPackages\PhaseE-c61f1e8-clean-publish`  
**Evidence directory:** `docs/06-implementation/phase-e-company-wide-routing-uat/evidence-phase-e-clean-publish-20261204-183747/`
