# Phase E UAT Deployment — STOPPED (wrong execution host)

| | |
| :--- | :--- |
| **Final UAT deployment verdict** | **STOPPED — PRE-DEPLOYMENT CHECK FAILED** |
| **Deployed?** | **No** |
| **IIS started?** | **No** |
| **SQL / migrations** | **Not touched** |
| **CR** | **Excluded** (unchanged) |
| **Owner authorization** | Present for artifact `6D91AA3F…`, but **cannot be executed from this agent host** |
| **Deployment start (UTC)** | `2026-12-04T08:01:40.7539597Z` |
| **Stopped (local)** | `2026-12-04T13:32:49+05:30` (archive timestamp) |

## Why stopped

Per instruction: *If a pre-deployment check fails, stop and report the evidence. Do not silently change the approved artifact or configuration.*

| Check | Result | Evidence |
| :--- | :---: | :--- |
| Package DLL SHA-256 = approved `6D91AA3F55E6E559DB70055FEE5E1B417A66FEEA2E12948931791B385336D51B` | **PASS** | `D:\DeployPackages\bin\AnmolDristi.dll` |
| Repo branch / HEAD | **PASS** | `cursor/itsm-phase1b-controlled-uat-consolidated` / `783846816e7c4b8617c743f97be82e576ab73843` |
| Agent host is UAT IIS host with site `qaqcuat` | **FAIL** | Agent host **`AILL079KOL`**. Local IIS sites: `Default Web Site`, `webdc` only. **No** `qaqcuat` site/pool. |
| Physical path `D:\anmolapps\qaqcuat` exists | **FAIL** | `D:\anmolapps` **does not exist** on `AILL079KOL` |
| Remoting / DNS to `MUMANMOAPP01` | **FAIL** | DNS lookup for `MUMANMOAPP01` failed from this host |
| appsuat publish profile | **FAIL** | Only `LocalDeploy` → `D:\DeployPackages` and `ailqaqc.aminruptechnologies.co.in` Web Deploy profiles exist — **no** appsuat/`qaqcuat` profile |

Deploying onto `AILL079KOL` or to `ailqaqc` would violate the approved target `https://appsuat.anmolindustries.com` / `D:\anmolapps\qaqcuat`.

## Package verification (completed)

| Item | Value |
| :--- | :--- |
| Package DLL | `D:\DeployPackages\bin\AnmolDristi.dll` |
| SHA-256 | `6D91AA3F55E6E559DB70055FEE5E1B417A66FEEA2E12948931791B385336D51B` |
| Size | 3,614,720 |
| LastWriteTime | 2026-12-04 13:26:40 +05:30 |
| Match approved | **Yes** |
| Repo `bin` same hash | **Yes** |

### Package contents / IR-SR surfaces

Present under `D:\DeployPackages\ITSM\UI\`: `CreateTicket.aspx`, `TicketList.aspx`, `TicketDetail.aspx`, `CategoryConfig.aspx`, `SupportGroupConfig.aspx`.

### Dependency warnings (reviewed; no speculative binding-redirect edits)

| Assembly | Observation | Action |
| :--- | :--- | :--- |
| `System.Net.Http` | **Not** present as `bin\System.Net.Http.dll`; package `Web.config` contains binding redirects (including a `4.0.1.1` redirect line). Framework-provided assembly expected at runtime on .NET 4.8. | **No change** made |
| `Microsoft.AI.WindowsServer` | `bin\Microsoft.AI.WindowsServer.dll` **present** (116,792 bytes); AI packages listed in `packages.config` (2.9.0 / related). | **No change** made |

### Working tree

`AnmolDristi/Web.config` remains modified; no reset/clean/stash/stage/commit/push.

## Archive created

| Artefact | Path |
| :--- | :--- |
| Evidence folder | `docs/06-implementation/phase-e-company-wide-routing-uat/evidence-deploy-20261204-133249/` |
| Manifest | `…/PRECHECK-MANIFEST.md` |
| Retained DLL copy | `…/AnmolDristi.dll` (hash verified) |
| Full package zip | `D:\DeployPackages\AnmolDristi_PhaseE_UAT_20261204-133249_SHA6D91AA3F.zip` |
| Zip SHA-256 | `A892E306EFFB187ADB13F02D0DA6F817EC3879D9B956ACE333384AF2A4B00E46` |
| Zip also copied into evidence folder | Yes |

## Not performed (blocked)

- Confirm `qaqcuat` Stopped on UAT host (not visible from this machine)
- Backup of `D:\anmolapps\qaqcuat`
- File copy / MSDeploy to UAT physical path
- Deployed DLL re-hash on UAT
- Start app pool / website
- Application health / IR-SR smoke tests
- SQL changes

## IIS / health / smoke

| Item | Result |
| :--- | :--- |
| IIS status (UAT) | **NOT VERIFIED from this host** |
| Application health | **NOT RUN** |
| Smoke tests | **NOT RUN** |

## Required next step (operator on UAT host or with remoting)

On **`MUMANMOAPP01`** (or the host that owns `D:\anmolapps\qaqcuat` / site `qaqcuat`):

1. Confirm site + pool `qaqcuat` are **Stopped**.
2. Backup existing `D:\anmolapps\qaqcuat`.
3. Deploy the archived package zip (or sync from `D:\DeployPackages` after verifying DLL SHA `6D91AA3F…`).
4. Re-hash deployed `bin\AnmolDristi.dll`.
5. Start pool + site; run IR/SR smoke only.

Do **not** use the `ailqaqc` Web Deploy profile for this UAT cutover.
