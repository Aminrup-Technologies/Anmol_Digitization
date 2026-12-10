# OD-02 — Artifact Approval Record (Owner Selection Required)

| Field | Value |
| --- | --- |
| Pack | `evidence-phase-e-owner-decisions-20261204-163415` |
| Purpose | Record candidates for appsuat DLL replace; **owner selects** |
| Agent action | **None selected / none approved** in this pack |
| Re-hash date | 2026-12-04 16:34 +05:30 (read-only) |

## Candidate matrix

| ID | Role | Path | SHA-256 | Size (bytes) | LastWriteTime (local) |
| --- | --- | --- | --- | --- | --- |
| C1 | DEF-001 remediation candidate (DeployPackages) | `D:\DeployPackages\bin\AnmolDristi.dll` | `5576B73C12BDC88F0DD3F41A0FF77C7293E5F3960D061AC81F048BE4C0A44554` | 3,614,720 | 2026-12-04 15:12:28 |
| C2 | Localhost project-bin runtime | `AnmolDristi\bin\AnmolDristi.dll` | `ABFFCFBB926D571A4F7BD220BC15AFAD6BB35C2F84A6E3671BE910CF64D3CA6A` | 3,802,112 | 2026-12-04 15:14:54 |
| C3 | Last verified appsuat deploy evidence copy | `…/evidence-deploy-20261204-133249/AnmolDristi.dll` (quoted) | `6D91AA3F55E6E559DB70055FEE5E1B417A66FEEA2E12948931791B385336D51B` | 3,614,720 | 2026-12-04 13:26:40 (quoted) |
| C4 | Fresh Release rebuild (not yet built) | TBD path in dated evidence folder | **TBD** after owner-authorized rebuild | TBD | TBD |

Size delta C2 − C1 = **+187,392** bytes. C1 ≠ C2. **Do not treat as interchangeable.**

## Provenance (quoted / observed)

| Time | Event | Source |
| --- | --- | --- |
| ~15:11 | `ItsmDbContext` / `Global.asax` initializer remediation written | DEF-001 remediation |
| 15:12:28 | C1 Release candidate produced | `DEF-001-release-build.log` / DeployPackages |
| 15:14:54 | C2 project-bin rebuild (broader dirty tree) | Localhost smoke / E2E / gap-closure runtime |
| Prior appsuat FAIL | C3 live at test time | `evidence-e2e-uat-20261204-134859/UAT-REPORT.md` |

C1 is the hash recorded as the DEF-001 remediation Release output.  
C2 is a later larger rebuild used for localhost UAT; approved **localhost-only** for gap-closure (`…160908/DLL-IDENTITY.txt`), **not** appsuat.  
C3 is the pre-remediation appsuat artefact that caused DEF-001 (EF6 model / initializer behaviour).

## Initializer-remediation evidence

| Check | C1 `5576B73C…` | C2 `ABFFCFBB…` | C3 `6D91AA3F…` |
| --- | --- | --- | --- |
| ASCII `DisableDatabaseInitializer` | True (gate/assessment scan) | True | **False** (quoted) |
| Localhost CreateTicket without model exception | N/A (not loaded as Express bin) | Observed PASS | N/A |
| Appsuat CreateTicket remediated | **Not proven** (not deployed / live hash unobserved) | **Not proven** | FAIL (DEF-001) |

Remediation design (quoted): `Database.SetInitializer<ItsmDbContext>(null)` via `DisableDatabaseInitializer` in `ItsmDbContext` / `Global.asax` (`DEF-001-initializer-remediation.md`).

## Owner selection block (blank — fill to authorize)

| Field | Owner entry |
| --- | --- |
| Selected candidate ID | ☐ C1 (`5576B73C…`) ☐ C2 (`ABFFCFBB…`) ☐ C4 (new SHA: ________) |
| Exact SHA-256 approved for **appsuat** | ________________________________ |
| Authorization statement | ________________________________ |
| Change ticket / reference | ________________________________ |
| Approver name / date | ________________________________ |
| Explicit exclusions | Production out of scope; no silent hash substitution |

**Hard rule:** Deploying C2 to appsuat requires **explicit** approval of `ABFFCFBB…` as the appsuat SHA — localhost approval does not transfer.

## Required deployment checks (after owner selects)

See `APPSUAT-RELEASE-CHECKLIST.md`. Minimum: live post-deploy SHA equals selected SHA; CreateTicket smoke without ItsmDbContext model exception; no EF migration / SQL invent as part of deploy.
