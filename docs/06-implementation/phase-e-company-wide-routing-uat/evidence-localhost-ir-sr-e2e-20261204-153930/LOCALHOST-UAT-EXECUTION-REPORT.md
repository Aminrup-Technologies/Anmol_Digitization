# Localhost IR/SR End-to-End UAT — Execution Report

| Field | Value |
|---|---|
| Evidence directory | `docs/06-implementation/phase-e-company-wide-routing-uat/evidence-localhost-ir-sr-e2e-20261204-153930/` |
| Date/time | 2026-12-04 15:39–15:56 +05:30 |
| Branch | `cursor/itsm-phase1b-controlled-uat-consolidated` |
| HEAD | `783846816e7c4b8617c743f97be82e576ab73843` |
| Working tree | Preserved — 62 short-status entries; no reset/clean/stash/stage/commit/push |
| Local URL | http://localhost:53713 |
| Database | `AnmolDristiDev` @ `115.112.186.71` (owner-authorized) |
| CompanyId | 1094 |
| CR | Excluded |
| Appsuat deploy | Not performed (out of scope) |

## Runtime identity

| Item | Value |
|---|---|
| DLL path | `D:\PersonalRnD\AminrupWorks\Anmol_Digitization\AnmolDristi\bin\AnmolDristi.dll` |
| SHA-256 | `ABFFCFBB926D571A4F7BD220BC15AFAD6BB35C2F84A6E3671BE910CF64D3CA6A` |
| Candidate SHA-256 | `5576B73C12BDC88F0DD3F41A0FF77C7293E5F3960D061AC81F048BE4C0A44554` |
| Hash match candidate | **False** (release-control discrepancy; functional UAT continued) |
| `DisableDatabaseInitializer` in DLL | **True** |

## Primary tickets (new this run)

| Ticket | Type | Requester | Route | Final status |
|---|---|---|---|---|
| IR26120013 | IR | AHO526 | Network → agent **AHO523** | **Closed** |
| SR26120009 | SR | AHO526 | Server → group **1** (Local UAT Gap R6) | **Rejected** |

Smoke tickets preserved unchanged: `IR26120012`, `SR26120008`. Orphan-unassigned count remains **32**.

## Scenario totals

### IR

| Result | Count |
|---|---|
| PASS | 6 (IR-01 create, IR-02 routing, IR-03 visibility, IR-04 process, IR-05 reassign, IR-07 resolve/close) |
| FAIL | 0 |
| BLOCKED | 0 |
| NOT PERFORMED / N/A | 1 (IR-06 approval-style Reject UI not applicable to IR New/In Progress; Cancelled-without-reason not separately exercised) |

### SR

| Result | Count |
|---|---|
| PASS | 4 (SR-01 create, SR-02 routing, SR-04 reject empty blocked + reject with reason) |
| FAIL | 0 |
| BLOCKED | 1 (SR-03 full sequential Approve — Manager approver **AHO420** outside controlled account set; ItHead AHO540 UI showed Reject only) |
| NOT PERFORMED | 2 (SR-05 fulfilment, SR-06 resolve/close — depend on approved ticket) |

### Routing edges / isolation

See `ROUTING-EDGE-CASES.md`. Item-level, category-level, and group-level routes observed. Company IT HOD fallback and Fail Create not exercised (no `IsCompanyDefault` group; no safe unmapped path). Cross-company write denial **BLOCKED** (no authorized negative write). Tenant: all new tickets/audits `CompanyId=1094`.

## Key functional findings

1. **IR lifecycle (IR26120013):** Create → New/AHO523 → In Progress (AHO523) → Reassign to S522 (reason mandatory) → Resolved (S522) → Closed (requester AHO526). Audits consistent.
2. **Reassignment reason:** Empty reason blocked (`Reassignment requires a reason`); with reason succeeded AHO523→S522.
3. **Closure policy:** From Resolved, **requester** may Close (assignee UI had no Closed action) — matches `TicketActionPolicy`.
4. **SR rejection:** Empty rejection blocked; AHO540 rejection with reason set status **Rejected** and wrote audit `Rejection` with Detail reason, CompanyId 1094.
5. **SR approval path:** Incomplete — Manager `AHO420` not in controlled accounts; sequential approval prevented ItHead Approve UI.

## Defects

None newly opened as application defects. Open release-control item: DLL hash ≠ candidate (DEF-002 from prior pack). See `DEFECT-REGISTER.md`.

## Boundaries respected

No source/Web.config/IIS/schema/`__MigrationHistory`/Phase E SQL changes. No appsuat deploy. No smoke-ticket mutation. No credentials in evidence. Phase E not closed.
