# DLL Provenance Report — Localhost vs DEF-001 Candidate

Assessment only. No rebuild, replace, or deploy performed.

## Artifacts compared

| Role | Path | SHA-256 | Size (bytes) | LastWriteTime (local) |
|---|---|---|---|---|
| Localhost runtime (IIS Express project bin) | `AnmolDristi\bin\AnmolDristi.dll` | `ABFFCFBB926D571A4F7BD220BC15AFAD6BB35C2F84A6E3671BE910CF64D3CA6A` | 3,802,112 | 2026-12-04 15:14:54 |
| DEF-001 remediation candidate | `D:\DeployPackages\bin\AnmolDristi.dll` | `5576B73C12BDC88F0DD3F41A0FF77C7293E5F3960D061AC81F048BE4C0A44554` | 3,614,720 | 2026-12-04 15:12:28 |
| Pre-remediation appsuat evidence copy | `…/evidence-deploy-20261204-133249/AnmolDristi.dll` | `6D91AA3F…` | 3,614,720 | 2026-12-04 13:26:40 |

Size delta localhost − candidate = **+187,392 bytes**.

## Build inputs / timeline (observed)

| Time | Event |
|---|---|
| ~15:11 | `ItsmDbContext.cs` / `Global.asax.cs` written (initializer remediation) |
| 15:12:28 | Candidate DLL + `DEF-001-release-build.log` → hash **5576B73C…** recorded in remediation report |
| 15:12:30 | `DEF-001-ef-initializer-tests-build.log` |
| 15:14:54 | Project `bin\AnmolDristi.dll` → hash **ABFFCFBB…** (localhost smoke / later rebuild) |

Both candidate and localhost DLLs contain ASCII `DisableDatabaseInitializer` and `CompanyWideCategoryRouting` (string scan this assessment).

## Provenance conclusion

1. **5576B73C…** is the hash recorded as the Release build output immediately after the DEF-001 initializer implementation (`DEF-001-initializer-remediation.md`).
2. **ABFFCFBB…** is a **later, larger** project-bin rebuild (~2.5 minutes after the candidate). It still includes the initializer remediation functionally (CreateTicket worked; string present) but is **not byte-identical** to the recorded candidate — consistent with a rebuild against the **broader dirty working tree** (many Phase E ITSM files still modified/untracked), not a clean single-purpose remediation compile.
3. `Output-Build.txt` also shows a Release build + Web Deploy publish toward `ailqaqc.aminruptechnologies.co.in` — that log is **not** proof that ABFFCFBB was the candidate package; treat as a separate publish event unless owner correlates timestamps.

## Recommendation — exact artifact for next stage

| Next stage | Recommended artifact | Reason |
|---|---|---|
| **Localhost gap-closure UAT** | Owner **either** (1) formally approve **`ABFFCFBB…`** as the successor runtime hash for localhost-only testing, **or** (2) authorize a **fresh Release rebuild**, copy that DLL to a dated evidence folder, and use the **new** SHA as the sole approved hash | Avoid claiming 5576B73C while IIS Express loads ABFFCFBB |
| **Appsuat deploy (separate gate)** | Prefer package at `D:\DeployPackages\bin\AnmolDristi.dll` = **`5576B73C…`** **or** a newly rebuilt Release whose SHA is owner-approved **before** IIS replace | Do not deploy ABFFCFBB to appsuat without explicit approval of that exact SHA |

**Do not** silently treat ABFFCFBB as 5576B73C. **Do not** deploy without SHA approval.

## Blocks Phase E?

**Release-control yes** for “approved binary identity.” **Functional localhost conclusions** already stand under ABFFCFBB with discrepancy disclosed. Appsuat remains blocked until an approved SHA is deployed (prior gate pack).
