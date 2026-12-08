# OD-02 Deployment Readiness — Appsuat (Not Performed)

| Field | Value |
| --- | --- |
| Deployment performed? | **No** |
| Pool stop / IIS restart / Web.config change? | **No** |
| Ticket creation? | **No** |

## Exact candidate

| Item | Value |
| --- | --- |
| Owner-preferred SHA-256 | `5576B73C12BDC88F0DD3F41A0FF77C7293E5F3960D061AC81F048BE4C0A44554` |
| Artifact path (verified present) | `D:\DeployPackages\bin\AnmolDristi.dll` |
| Independent re-hash (2026-12-04 16:49) | **Match** `5576B73C…` |
| Size / LastWriteTime | 3,614,720 bytes / 2026-12-04 15:12:28 |
| `DisableDatabaseInitializer` ASCII | **True** |
| `CreateDatabaseIfNotExists` ASCII | **False** |

## Do not substitute

| Artifact | SHA-256 | Role |
| --- | --- | --- |
| Localhost project bin | `ABFFCFBB926D571A4F7BD220BC15AFAD6BB35C2F84A6E3671BE910CF64D3CA6A` | Later rebuild; localhost UAT only |
| Pre-remediation appsuat evidence copy | `6D91AA3F55E6E559DB70055FEE5E1B417A66FEEA2E12948931791B385336D51B` | DEF-001 cause; no initializer |

## Source / build verification

| Check | Result |
| --- | --- |
| Remediation record | `…134859/DEF-001-initializer-remediation.md` records new local DLL SHA = `5576B73C…` |
| Implementation files | `ItsmDbContext.cs` + `Global.asax.cs` → `DisableDatabaseInitializer` / `SetInitializer(null)` |
| Release build log | `…134859/DEF-001-release-build.log` — MSBuild emitted `AnmolDristi -> …\bin\AnmolDristi.dll` with existing CS warnings; no `error CS` / Build FAILED observed in scanned log |
| Git HEAD at remediation | `783846816e7c4b8617c743f97be82e576ab73843` (unchanged; dirty tree present) |
| Focused EF initializer tests (this session) | **PASS** |

## Current appsuat live DLL

| Path attempted | Result |
| --- | --- |
| `D:\anmolapps\qaqcuat\bin\AnmolDristi.dll` | **Not present** on this host |
| `\\MUMANMOAPP01\d$\anmolapps\qaqcuat\bin\AnmolDristi.dll` | **Not accessible** |
| Live appsuat SHA | **NOT OBSERVED** |

Quoted last verified appsuat artefact remains `6D91AA3F…` (pre-remediation).

## Authorization still required (exact)

Candidate SHA approval ≠ deploy permission. Operator must obtain:

1. Written change ticket authorizing replace of appsuat IIS `AnmolDristi.dll` with **only** `5576B73C…`.
2. Named appsuat physical path / app pool / server (quoted historical: `MUMANMOAPP01`, `D:\anmolapps\qaqcuat`, pool `qaqcuat` — confirm before use).
3. Post-deploy live hash capture authorization.
4. Separate authorization for appsuat smoke + formal E2E (credentials).

## Operator deployment steps (do not execute here)

1. Confirm change ticket cites SHA `5576B73C12BDC88F0DD3F41A0FF77C7293E5F3960D061AC81F048BE4C0A44554`.
2. On build host: `Get-FileHash D:\DeployPackages\bin\AnmolDristi.dll -Algorithm SHA256` → must equal that SHA.
3. Copy candidate to a dated staging folder; re-hash staging copy.
4. On appsuat host (authorized session): capture **current** live DLL SHA (rollback baseline).
5. Stop only if owner procedure requires pool stop (this pack does not authorize stop).
6. Replace `AnmolDristi.dll` in appsuat `bin` with the verified candidate only (no Web.config edit).
7. Start pool / recycle only if authorized procedure requires it.
8. Re-hash **live** appsuat DLL → must equal `5576B73C…`.
9. Smoke: login → CreateTicket.aspx loads without ItsmDbContext model exception.
10. Record evidence in a **new** appsuat deploy pack; then seek formal E2E auth.

## Rollback steps

1. Restore the pre-replace DLL whose SHA was captured in step 4 (or known good backup).
2. Re-hash live path → equals rollback baseline.
3. Smoke CreateTicket / prior behaviour as authorized.
4. Do **not** roll forward to `ABFFCFBB…` unless separately approved.

## Statement

**Deployment was not performed** in this controlled gap-closure pack.
