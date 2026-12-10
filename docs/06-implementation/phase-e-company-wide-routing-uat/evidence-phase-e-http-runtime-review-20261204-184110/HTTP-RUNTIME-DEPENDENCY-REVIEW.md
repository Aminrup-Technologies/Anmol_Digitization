# ITSM Phase E — System.Net.Http Runtime Dependency Review

| Field | Value |
| --- | --- |
| Prepared | 2026-12-04 ~18:41 IST |
| Mode | **Read-only** — no rebuild, republish, config/source edits, IIS touch, SQL/EF, stage/commit/push |
| Publish directory | `D:\DeployPackages\PhaseE-c61f1e8-clean-publish` |
| Source commit | `c61f1e867331678d4f12b7831d06cd7bfa526064` |
| Appsuat target (not contacted) | Host `MUMANMOAPP01`, IIS app `qaqcuat`, path `D:\anmolapps\qaqcuat` |

Original repo short-status remained **33** / staged **0** after this review.

## 1. Artifact SHA verification

| Item | Value |
| --- | --- |
| Path | `D:\DeployPackages\PhaseE-c61f1e8-clean-publish\bin\AnmolDristi.dll` |
| Observed SHA-256 | `343BDBC44D2FD512E3BFD8A5BC1DCDBCF63BF35A8D90BB1A7C4E5DD6AF7F297F` |
| Expected (clean publish) | same |
| Match | **Yes** |

Capture: `facts-summary.txt`.

## 2. Published Web.config — assembly binding (Http focus)

Only the `<assemblyBinding>` block was excerpted (no connection strings or other secrets). Capture: `webconfig-assemblyBinding-excerpt.txt`.

### System.Net.Http

| Check | Result |
| --- | --- |
| `System.Net.Http` mentioned in published `Web.config` | **No** |
| `dependentAssembly` / `assemblyIdentity` for `System.Net.Http` | **Absent** |
| Binding redirect for `System.Net.Http` | **None** |

### Other binding redirects present (for context)

| Assembly | publicKeyToken | Redirect |
| --- | --- | --- |
| `System.Runtime.CompilerServices.Unsafe` | `b03f5f7f11d50a3a` | `0.0.0.0-5.0.0.0` → `5.0.0.0` |
| `System.Diagnostics.DiagnosticSource` | `cc7b13ffcd2ddd51` | `0.0.0.0-5.0.0.0` → `5.0.0.0` |
| `Microsoft.ApplicationInsights` | `31bf3856ad364e35` | `0.0.0.0-2.22.0.997` → `2.22.0.997` |
| `NLog` | `5120e14c03d0593c` | `0.0.0.0-5.0.0.0` → `5.0.0.0` |
| `System.Memory` | `cc7b13ffcd2ddd51` | `0.0.0.0-4.0.1.1` → `4.0.1.1` |

**Implication (verified):** the publish package does **not** redirect `System.Net.Http`; resolution is left to the **CLR / .NET Framework** on the host (framework unification / GAC / Framework directory), not to a bin-local copy or Web.config redirect.

## 3. Published bin inventory (relevant assemblies)

Full listing: `publish-bin-inventory.txt`.

| Assembly | Present in publish `bin`? | Assembly version | File version | Size | Notes |
| --- | --- | --- | --- | --- | --- |
| `System.Net.Http.dll` | **No** | — | — | — | Not deployed with package |
| `AnmolDristi.dll` | Yes | 1.0.0.0 | 1.0.0.0 | 3,614,720 | SHA verified above |
| `Microsoft.AI.WindowsServer.dll` | **Yes** | 2.9.0.0 | 2.9.0.23612 | 116,792 | PKT `31bf3856ad364e35` |
| `Microsoft.ApplicationInsights.dll` | Yes | 2.22.0.997 | 2.22.0.00997 | 386,488 | Matches Web.config redirect target |
| `Microsoft.AI.Web.dll` | Yes | 2.9.0.0 | 2.9.0.23612 | 95,280 | |
| `Microsoft.AI.DependencyCollector.dll` | Yes | 2.9.0.0 | 2.9.0.23612 | 147,504 | |
| Other `Microsoft.AI.*` | Yes | (see inventory) | | | Agent.Intercept, PerfCounter, TelemetryChannel, NLogTarget |

### Assembly reference evidence (ReflectionOnlyLoadFrom on published DLLs)

| Assembly | References `System.Net.Http` as |
| --- | --- |
| `AnmolDristi.dll` | `System.Net.Http, Version=4.2.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a` |
| `Microsoft.AI.WindowsServer.dll` | `System.Net.Http, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a` |

## 4. Committed project / package evidence (`c61f1e8…`)

From `AnmolDristi/AnmolDristi.csproj` at the approved commit:

| Item | Evidence |
| --- | --- |
| Target framework | `<TargetFrameworkVersion>v4.8</TargetFrameworkVersion>` |
| `System.Net.Http` reference | `<Reference Include="System.Net.Http" />` — **no `HintPath`**, no `SpecificVersion` |
| NuGet package for Http | **Absent** from `packages.config` |
| Expected resolve path | **.NET Framework 4.8 reference / runtime assemblies** (framework-provided), **not** a private `bin` copy |

`Microsoft.AI.WindowsServer`:

| Item | Evidence |
| --- | --- |
| Reference | `Microsoft.AI.WindowsServer, Version=2.9.0.0, … PublicKeyToken=31bf3856ad364e35` |
| HintPath | `..\packages\Microsoft.ApplicationInsights.WindowsServer.2.9.0\lib\net45\Microsoft.AI.WindowsServer.dll` |
| packages.config | `Microsoft.ApplicationInsights.WindowsServer` version **2.9.0**, `targetFramework="net48"` |
| Related AI packages | Web / DependencyCollector / PerfCounter / TelemetryChannel **2.9.0**; core ApplicationInsights **2.22.0** |

## 5. Explanation of the ASPNETCOMPILER warnings

Quoted from clean-publish evidence `…/evidence-phase-e-clean-publish-20261204-183747/aspnetcompiler-warnings.txt` (also recurred in publish summary):

1. **AnmolDristi** — dependencies include `System.Net.Http, Version=4.2.0.0` — “version of the .NET Framework that is higher than the target …”
2. **Microsoft.AI.WindowsServer** — dependencies include `System.Net.Http, Version=4.0.0.0` — same class of message.

### What the evidence shows these warnings are

| Fact | Support |
| --- | --- |
| Not “missing DLL in package” for AI | `Microsoft.AI.WindowsServer.dll` **is** in publish `bin` |
| Not “missing private Http package” | Project intentionally uses **framework** reference; Http **not** in `packages.config`; Http **not** in publish `bin` by design |
| Matches compile-time reference identities | AnmolDristi → Http **4.2.0.0**; AI.WindowsServer → Http **4.0.0.0** (ReflectionOnly) |
| 4.2.0.0 is the net48 **reference-assembly** identity on the build host | Build-host path `...\Reference Assemblies\...\v4.8\System.Net.Http.dll` reports **AssemblyVersion 4.2.0.0** (**build-host only**; not Appsuat) |
| Warning source | **ASP.NET precompilation** (`PrecompileBeforePublish=True`), not a failed file copy |

**Best-supported classification:**

| Warning | Classification |
| --- | --- |
| System.Net.Http via AnmolDristi | **Compiler / precompile reference-resolution warning** about framework facade version vs the precompiler’s target notion. **Not** a verified missing deployable. Residual **runtime** outcome depends on host framework (below). |
| Microsoft.AI.WindowsServer | **Compiler reference-resolution warning**; DLL is **present** and packaged. Not an unresolved *package* dependency in the publish tree. Residual runtime still depends on host `System.Net.Http` load. |

Neither warning was build-blocking (publish exit 0). They are **not** dismissed solely for that reason; they remain **documented residual checks** until Appsuat framework evidence exists.

## 6. Target environment assessment (Appsuat)

| Item | Status |
| --- | --- |
| IIS contact / remote path probe | **Not performed** (restriction) |
| Installed .NET Framework version on `MUMANMOAPP01` | **Unverified** |
| GAC / Framework `System.Net.Http` version on Appsuat | **Unverified** |
| Live `qaqcuat` bin contents | **Unverified** |

**Do not infer** that Appsuat matches this build host. Build-host Framework folder observations (e.g. `C:\Windows\Microsoft.NET\Framework64\v4.0.30319\System.Net.Http.dll` reporting assembly version **4.0.0.0** with a 4.8.x file version on **this** machine) are **local host facts only** and are **not** Appsuat evidence.

## 7. Runtime compatibility conclusion

### Verified facts

1. Clean publish DLL SHA is `343BDBC4…`.
2. Package does **not** ship `System.Net.Http.dll` and has **no** Http binding redirect.
3. Committed project targets **.NET Framework 4.8** and references Http as a **framework** assembly.
4. AnmolDristi metadata requests Http **4.2.0.0**; AI.WindowsServer requests Http **4.0.0.0**.
5. AI.WindowsServer **is** deployed in publish `bin` at assembly version **2.9.0.0**.
6. ASPNETCOMPILER warnings are **precompile reference warnings**, consistent with those reference identities—not evidence of a missing AI binary in the package.

### Unverified (must remain open)

1. Whether Appsuat `qaqcuat` hosts a .NET Framework installation that can unify/load those Http requests.
2. Whether Appsuat GAC/Framework Http matches what the app will request at runtime.
3. Whether Application Insights modules will load without Http-related failures on that host.

### Conclusion for owner review (not a deploy approval)

| Question | Answer |
| --- | --- |
| Does the warning prove the publish package is incomplete for Http? | **No** — Http is designed to come from the framework, not `bin`. |
| Does the warning prove Appsuat will fail? | **No** — Appsuat framework/GAC **unverified**. |
| Does the warning prove Appsuat will succeed? | **No** — same gap. |
| Practical risk posture | **Conditional residual runtime risk**: acceptable to treat as **non-blocking for package completeness**, but **Appsuat smoke after OD-02** (or a separate read-only host framework check authorized by owner) is still required before calling Http risk closed. |
| AI.WindowsServer warning | **Known ASPNETCOMPILER reference warning** with **resolved package DLL in bin**; not an unresolved missing-file dependency in the publish output. |

**Recommendation:** Do not change Web.config / redirects / packages in response to this warning without a separate authorized change. Prefer confirming Appsuat .NET 4.8+ availability under a dedicated read-only host check or post-deploy smoke after OD-02.

## 8. Explicit non-actions

No source/`Web.config`/project/package/publish/IIS modifications; no rebuild/republish; no SQL/EF; no stage/commit/push; original **33** dirty entries preserved.

## 9. Stop

Evidence only. **No deployment.** Await owner review and separate OD-02 authorization.
