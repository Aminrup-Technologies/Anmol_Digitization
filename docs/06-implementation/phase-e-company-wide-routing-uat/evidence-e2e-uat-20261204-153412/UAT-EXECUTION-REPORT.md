# Phase E IR/SR E2E UAT — Execution Report (GATE BLOCKED)

| Field | Value |
|---|---|
| Evidence directory | `docs/06-implementation/phase-e-company-wide-routing-uat/evidence-e2e-uat-20261204-153412/` |
| Date/time (local) | 2026-12-04 15:34–15:36 +05:30 |
| Branch | `cursor/itsm-phase1b-controlled-uat-consolidated` |
| HEAD | `783846816e7c4b8617c743f97be82e576ab73843` |
| Working tree | Preserved — 62 short-status entries; no reset/clean/stash/stage/commit/push |
| Scope | IR + SR only (CR excluded) |
| Appsuat URL | https://appsuat.anmolindustries.com |
| Localhost URL | http://localhost:53713 |
| Prior FAIL report | Left unchanged: `evidence-e2e-uat-20261204-134859/UAT-REPORT.md` |
| Overall result | **GATE BLOCKED — formal appsuat E2E NOT PERFORMED** |

## Executive verdict

Formal IR/SR end-to-end UAT on **appsuat cannot safely proceed**. The approved DEF-001 remediation binary is **not** confirmed as the live appsuat runtime. No UAT DLL replacement was performed (requires explicit owner approval for an exact SHA-256).

Localhost continues to load CreateTicket without the EF6 model-compatibility exception, and the smoke tickets remain intact on `AnmolDristiDev`. That does **not** authorize treating appsuat as remediated.

## Artifact identity matrix

| Artifact | Path | SHA-256 | `DisableDatabaseInitializer` string | Role |
|---|---|---|---|---|
| DEF-001 remediation candidate (recorded) | — | `5576B73C12BDC88F0DD3F41A0FF77C7293E5F3960D061AC81F048BE4C0A44554` | Expected True | Release candidate |
| Deploy package bin (this host) | `D:\DeployPackages\bin\AnmolDristi.dll` | `5576B73C12BDC88F0DD3F41A0FF77C7293E5F3960D061AC81F048BE4C0A44554` | **True** | Candidate package present locally; **not deployed by this run** |
| Current project bin (localhost runtime source) | `AnmolDristi\bin\AnmolDristi.dll` | `ABFFCFBB926D571A4F7BD220BC15AFAD6BB35C2F84A6E3671BE910CF64D3CA6A` | **True** | Functional remediation present; **≠ candidate** |
| Prior approved appsuat deploy evidence copy | `…/evidence-deploy-20261204-133249/AnmolDristi.dll` | `6D91AA3F55E6E559DB70055FEE5E1B417A66FEEA2E12948931791B385336D51B` | **False** | Last hash-verified appsuat artefact; caused DEF-001 |
| Live IIS path `\\MUMANMOAPP01\d$\anmolapps\qaqcuat\bin\AnmolDristi.dll` | — | **NOT OBSERVED** | — | Path not accessible from this agent host |
| Live IIS path `D:\anmolapps\qaqcuat\bin\AnmolDristi.dll` | — | **NOT OBSERVED** | — | Path not present on this host |

### Localhost remediation presence

- Project bin contains `DisableDatabaseInitializer` and `SetInitializer` ASCII strings; does **not** contain `CreateDatabaseIfNotExists`.
- Observed: `http://localhost:53713/ITSM/UI/CreateTicket.aspx` loads for AHO445 without ItsmDbContext model exception (screenshot `screenshots/GATE-localhost-CreateTicket-loads.png`).
- Conclusion: localhost runtime **contains the initializer remediation behaviour**, but the loaded file hash is **`ABFFCFBB…`**, not the recorded candidate **`5576B73C…`**. Successful smoke does **not** prove the candidate DLL is what ran.

### Appsuat remediation presence

- No live appsuat DLL hash obtainable this session (remote IIS path inaccessible).
- No evidence of an authorized redeploy of `5576B73C…` (or any successor) after the FAIL report that used `6D91AA3F…`.
- Evidence copy of the last verified deploy DLL lacks `DisableDatabaseInitializer` / `SetInitializer`.
- Appsuat session required re-authentication; CreateTicket redirected to login.aspx. Approved passwords were not re-supplied in this continuation; no credential guessing performed.
- Conclusion: **approved DEF-001 remediation binary is not established as running on appsuat**.

## Formal UAT safety gate

| Gate | Status |
|---|---|
| Source changes | Not modified this run (pre-existing dirty tree preserved) |
| Build artefact approval for appsuat | **Pending owner** — choose `5576B73C…` and/or newly approve `ABFFCFBB…` |
| UAT deployment of remediation DLL | **Not performed** (blocked pending exact SHA approval) |
| Database / Phase E SQL / `Update-Database` / fabricated `__MigrationHistory` | **Not performed** |
| Formal appsuat IR/SR E2E | **NOT PERFORMED — GATE BLOCKED** |

## Test totals (this evidence pack)

| Result | Count | Notes |
|---|---|---|
| PASS | 3 | GATE-A01 login page reachable; GATE-L01 localhost CreateTicket loads; GATE-DB01 smoke tickets + orphan count preserved |
| FAIL | 0 | No new functional FAIL asserted against appsuat this pack (prior FAIL pack unchanged) |
| BLOCKED | 1 | GATE-U01 formal appsuat E2E pending remediation deploy + credentials |
| NOT PERFORMED | 11 | Auth matrix, IR lifecycle, SR lifecycle, routing edges, rejection/audit matrix, tenant write negatives |

See `UAT-TEST-REGISTER.md` for IDs.

## Lifecycle / matrix outcomes (appsuat)

| Area | Result |
|---|---|
| IR lifecycle | **NOT PERFORMED** (gate blocked) |
| SR lifecycle | **NOT PERFORMED** (gate blocked) |
| Routing edge cases | **NOT PERFORMED** (gate blocked) |
| Tenant isolation (appsuat functional) | **NOT PERFORMED**; DB read-only: smoke tickets `CompanyId=1094`; orphan-unassigned count still **32** |
| Rejection / audit workflows | **NOT PERFORMED** |

## Defects

| ID | Severity | Title | Status |
|---|---|---|---|
| DEF-001 | Critical | EF6 ItsmDbContext model mismatch on appsuat ITSM pages | **OPEN** — remediation built/packaged; **not confirmed deployed to appsuat** |
| DEF-002 | High (release control) | Localhost runtime DLL hash ≠ recorded DEF-001 candidate | **OPEN** — `ABFFCFBB…` ≠ `5576B73C…` |

## Non-actions (confirmed)

- Did not commit, push, tag, reset, clean, stash, or overwrite unrelated work
- Did not deploy or replace appsuat DLL
- Did not modify IIS, Web.config, schema, migration history, or Phase E SQL
- Did not delete/rewrite smoke tickets `IR26120012` / `SR26120008`
- Did not alter the prior FAIL evidence directory contents as a “fix”

## Owner approvals still required

1. **Exact SHA-256** authorised for appsuat DLL replacement (`5576B73C…` package is present at `D:\DeployPackages\bin\AnmolDristi.dll`, **or** owner newly approves `ABFFCFBB…` / a fresh rebuild hash).
2. **Authorised operator** to deploy that SHA to IIS `qaqcuat` on `MUMANMOAPP01` and return the post-deploy live hash.
3. **Approved UAT credentials handoff** (or active authenticated session) to resume appsuat scenarios after deploy.
4. FreeBuff independent review **after** a completed evidence pack — not claimed here.

## Exact next action

Owner approves one remediation SHA for appsuat deploy → authorised operator deploys and returns live `bin\AnmolDristi.dll` SHA-256 → re-open controlled appsuat IR/SR E2E under a **new** dated evidence directory (keep `evidence-e2e-uat-20261204-134859` intact).
