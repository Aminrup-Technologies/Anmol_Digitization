# Appsuat Deployment Gate — OD-02 Prerequisites

| Field | Value |
| --- | --- |
| Target | Formal appsuat IR/SR E2E (Phase E) |
| Prior gate pack | `evidence-e2e-uat-20261204-153412/` — **GATE BLOCKED** |
| This document | Exact prerequisites only; **no deploy performed** |

## Artifact state (quoted)

| Artifact | SHA-256 | Notes |
| --- | --- | --- |
| Candidate package `D:\DeployPackages\bin\AnmolDristi.dll` | `5576B73C12BDC88F0DD3F41A0FF77C7293E5F3960D061AC81F048BE4C0A44554` | `DisableDatabaseInitializer` True; DEF-001 recorded candidate |
| Localhost project bin | `ABFFCFBB926D571A4F7BD220BC15AFAD6BB35C2F84A6E3671BE910CF64D3CA6A` | Functional remediation; **≠** candidate; localhost-only approval |
| Last verified appsuat evidence copy | `6D91AA3F…` | Pre-remediation; DEF-001 cause |
| Live appsuat IIS bin | **NOT OBSERVED** | Paths inaccessible from assessment host |

## Exact prerequisites (ordered)

| # | Prerequisite | Pass criterion | Owner |
| --- | --- | --- | --- |
| 1 | Select deploy SHA | Written approval of **one** exact SHA-256 (`5576B73C…` **or** newly rebuilt Release SHA recorded in a dated evidence folder) | Release owner |
| 2 | Authorize OD-02 | Change ticket / explicit authorize to replace appsuat `AnmolDristi.dll` only (no Production) | Owner |
| 3 | Deploy | Authorized operator copies approved DLL to appsuat IIS bin | Ops |
| 4 | Live hash proof | Post-deploy SHA of **live** appsuat DLL equals approved SHA; record in new evidence pack | UAT / agent under auth |
| 5 | Remediaton smoke | Appsuat CreateTicket loads without ItsmDbContext model-compatibility exception | UAT |
| 6 | Identity / DB | Confirm appsuat points at authorized UAT DB (`AnmolDristiDev` or named equivalent); CompanyId 1094 scope | Owner |
| 7 | Credentials | Controlled accounts for IR/SR matrix available (no credential invent) | Owner |
| 8 | Formal E2E | Execute appsuat IR/SR E2E + routing edges under separate authorized pack | UAT |

## Hard stops (do not proceed if)

- Deploying ABFFCFBB to appsuat without **explicit** approval of that exact SHA.
- Claiming remediation from localhost PASS alone.
- Running formal E2E while live hash still matches `6D91AA3F…` or is unknown.
- EF migrations, fabricated `__MigrationHistory`, SQL writes, or mapping changes as part of “deploy”.
- Touching Production.

## What localhost PASS does **not** unlock

Localhost OD-07 / OD-03/OD-08 / IR lifecycle under ABFFCFBB prove **AnmolDristiDev + localhost runtime** behaviour. They do **not** satisfy appsuat binary identity, IIS state, or appsuat session matrix.

## Gate status

| Gate | Status |
| --- | --- |
| Formal appsuat E2E | **BLOCKED** |
| Recommended next action | Owner completes rows 1–2; ops row 3; then evidence rows 4–8 |

## GO / NO-GO for formal appsuat UAT

**NO-GO** until prerequisites 1–5 are evidenced. After 1–7, **GO** to start formal appsuat E2E pack (still not Phase E closure until that pack + remaining OD-04/05/06 disposition).
