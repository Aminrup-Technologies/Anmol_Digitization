# UAT Defect Register — Phase E IR/SR E2E (2026-12-04 15:34)

## DEF-001 — Critical — Appsuat ItsmDbContext model mismatch

| Field | Value |
|---|---|
| Severity | Critical |
| Classification | Environment / deployment (EF6 initializer vs T-SQL Phase E schema) |
| First observed | 2026-12-04 ~13:51 (quoted prior pack `evidence-e2e-uat-20261204-134859`) |
| Appsuat pages affected (quoted) | CreateTicket, TicketList, CategoryConfig, SupportGroupConfig |
| Exception (quoted) | `The model backing the 'ItsmDbContext' context has changed since the database was created.` |
| Last verified live DLL (quoted evidence hash) | `6D91AA3F55E6E559DB70055FEE5E1B417A66FEEA2E12948931791B385336D51B` — **no** `DisableDatabaseInitializer` |
| Remediation implemented in source (working tree) | `Database.SetInitializer<ItsmDbContext>(null)` via `DisableDatabaseInitializer` |
| Remediation candidate package | `D:\DeployPackages\bin\AnmolDristi.dll` = `5576B73C12BDC88F0DD3F41A0FF77C7293E5F3960D061AC81F048BE4C0A44554` (strings include remediation) |
| Deployed to appsuat this run | **No** |
| Live appsuat hash this run | **NOT OBSERVED** (IIS path inaccessible from agent host) |
| Status | **OPEN** — blocks formal appsuat IR/SR E2E |
| Dependent scenarios | All appsuat IR/SR create, queue, routing, workflow, audit UI cases → **BLOCKED** |

## DEF-002 — High — Localhost runtime hash ≠ recorded remediation candidate

| Field | Value |
|---|---|
| Severity | High (release / artefact control) |
| Classification | Build artefact identity drift |
| Observed | 2026-12-04 15:14+ |
| Candidate SHA-256 | `5576B73C12BDC88F0DD3F41A0FF77C7293E5F3960D061AC81F048BE4C0A44554` |
| Localhost `AnmolDristi\bin\AnmolDristi.dll` | `ABFFCFBB926D571A4F7BD220BC15AFAD6BB35C2F84A6E3671BE910CF64D3CA6A` |
| Functional note | Local bin **does** contain `DisableDatabaseInitializer`; CreateTicket loads |
| Risk | Cannot claim “approved candidate DLL” was the runtime used for smoke or for a signed UAT deploy |
| Status | **OPEN** — requires owner to (a) re-approve `ABFFCFBB…`, (b) rebuild to regenerate/match `5576B73C…`, or (c) deploy only the package that hashes to the approved SHA |

## Closed / not applicable this pack

None newly closed. Prior FAIL report was **not** rewritten.
