# Defect Register — Localhost IR/SR E2E 2026-12-04

## New application defects this pack

**None observed** for exercised IR lifecycle, reassignment reason enforcement, SR create/routing, or rejection reason enforcement.

## Open release-control item (carried)

### DEF-LOC-001 / prior DEF-002 — High — Localhost DLL hash ≠ DEF-001 candidate

| Field | Value |
|---|---|
| Severity | High (artefact identity) |
| Classification | Release control |
| Observed SHA-256 | `ABFFCFBB926D571A4F7BD220BC15AFAD6BB35C2F84A6E3671BE910CF64D3CA6A` |
| Candidate SHA-256 | `5576B73C12BDC88F0DD3F41A0FF77C7293E5F3960D061AC81F048BE4C0A44554` |
| Functional note | DLL contains `DisableDatabaseInitializer`; CreateTicket/ITSM pages operable |
| Status | **OPEN** — does not block localhost functional conclusions; blocks “approved candidate binary” claim |

## Test limitations (not defects)

| ID | Note |
|---|---|
| LIM-01 | SR sequential Approve blocked: Manager approver `AHO420` outside controlled UAT account list |
| LIM-02 | IR approval-Reject UI N/A outside Pending Approval |
| LIM-03 | Company IT HOD fallback not testable: no `IsCompanyDefault` group |
| LIM-04 | Cross-company denial not executed: negative write not authorized |
| LIM-05 | Fail Create not executed: would require inventing unmapped catalog |

## Incorrect Switch User attempt (execution note)

Search `S522` first matched **BS522** (Chandan Raj). Corrected by searching `Tinku Kumar Roy` → **S522**. Not an application defect; test-execution caveat.
