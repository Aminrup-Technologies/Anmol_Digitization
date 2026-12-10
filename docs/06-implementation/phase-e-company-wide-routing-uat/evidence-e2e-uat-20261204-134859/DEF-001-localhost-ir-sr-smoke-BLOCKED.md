# Localhost IR/SR Creation Smoke Test — BLOCKED

| Field | Value |
|---|---|
| Date/time | 2026-12-04 15:22:09 +05:30 |
| Localhost URL | http://localhost:53713/login.aspx |
| Branch | `cursor/itsm-phase1b-controlled-uat-consolidated` |
| HEAD | `783846816e7c4b8617c743f97be82e576ab73843` |
| Working tree | Preserved (62 short-status entries observed; no reset/clean/stash/commit/push) |

## Pre-check results

### Build / DLL identity

| Item | Value | Status |
|---|---|---|
| IIS Express site | `AnmolDristi` → physical path `D:\PersonalRnD\AminrupWorks\Anmol_Digitization\AnmolDristi` | Observed |
| Candidate DLL path | `AnmolDristi\bin\AnmolDristi.dll` | Observed |
| Candidate SHA-256 (approved remediation build) | `5576B73C12BDC88F0DD3F41A0FF77C7293E5F3960D061AC81F048BE4C0A44554` | Reference |
| Actual `bin\AnmolDristi.dll` SHA-256 | `ABFFCFBB926D571A4F7BD220BC15AFAD6BB35C2F84A6E3671BE910CF64D3CA6A` | **MISMATCH** |
| DLL last write | 2026-12-04 15:14:54 | Observed |
| Process module hash via IIS Express | Not enumerable from this session (module list empty / restricted) | Limitation |

**DLL check:** **FAIL / inconclusive for “approved candidate loaded”** — project `bin` hash does **not** equal the approved DEF-001 remediation candidate. Login/page opens were reported previously by the operator; this run did not re-prove those page loads under the approved hash.

### Database identity (credentials redacted)

| Item | Value |
|---|---|
| Connection name | `DbConn` |
| Data source / server | `115.112.186.71` |
| Initial catalog / database | **`AnmolDristiDev`** |
| Auth | SQL auth present (user id / password **redacted**) |
| Dedicated local DB? | **No** |
| Shared Dev DB? | **Yes — `AnmolDristiDev`** |

**Database authorization check:** **BLOCKED** — shared `AnmolDristiDev` is not confirmed as an authorized dedicated test database for creating IR/SR test tickets under this instruction. Task rule: *Do not create tickets if the database is shared or its use for test data is not explicitly authorized.*

Also aligns with: *No production or UAT database writes* and read-only-by-default stance for non-local shared environments.

## Test execution matrix

| Test ID | Scenario | Result | Notes |
|---|---|---|---|
| PC-01 | Git branch / HEAD / preserve working tree | **PASS** | Inspected only; no destructive git ops |
| PC-02 | DLL SHA matches approved candidate | **FAIL** | `ABFFCFBB…` ≠ `5576B73C…` |
| PC-03 | DB is authorized dedicated test DB | **FAIL / BLOCKED** | Shared `AnmolDristiDev` on `115.112.186.71` |
| IR-01 | Create Incident | **BLOCKED** | Not executed — shared DB stop condition |
| SR-01 | Create Service Request | **BLOCKED** | Not executed |
| TL-01 | TicketList visibility of created tickets | **BLOCKED** | No tickets created |
| RT-01 | Phase E routing verification | **BLOCKED** | No tickets created |
| AU-01 | Audit entry verification | **BLOCKED** | No tickets created; DB audit not claimed |
| TN-01 | Tenant/company isolation | **BLOCKED** | No tickets created |

## Explicit non-actions

- No IR/SR created through UI
- No SQL inserts/updates
- No schema / `__MigrationHistory` / `Update-Database` / Phase E SQL
- No application source changes during this test
- No deploy / commit / push
- CR not tested

## Overall status

**BLOCKED**

Ticket creation smoke cannot proceed until the owner explicitly authorizes test data on `AnmolDristiDev` **or** points localhost `DbConn` at a dedicated authorized local/test database, **and** the running site is confirmed to load DLL SHA-256 `5576B73C12BDC88F0DD3F41A0FF77C7293E5F3960D061AC81F048BE4C0A44554` (or a newly approved successor hash).

## Await

Further authorization for:

1. Database target for IR/SR creation smoke, and  
2. Confirmation of which DLL build must be running on `localhost:53713`.
