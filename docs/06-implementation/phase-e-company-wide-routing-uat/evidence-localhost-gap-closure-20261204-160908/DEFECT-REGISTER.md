# Defect Register — Localhost Gap-Closure UAT

| ID | Severity | Area | Summary | Status |
| --- | --- | --- | --- | --- |
| — | — | — | No new defects opened by OD-07 or OD-03/OD-08 execution | — |

## Observations (not defects)

| Note | Detail |
| --- | --- |
| OD-01 SHA mismatch | Localhost runtime `ABFFCFBB…` ≠ candidate `5576B73C…`. Owner authorized this gap-closure pack against current localhost runtime (see `DLL-IDENTITY.txt`). Not appsuat deploy approval. |
| IT Head skip | When Manager and IT Head resolve to the same employee (AHO540), create audit records skip of IT Head row. Expected for this requester; documented in SR test. |
| Historical orphans | Count remains **32**; not modified. |

## Carry-forward from prior packs (quoted; not re-tested here)

| ID | Topic | Notes |
| --- | --- | --- |
| DEF-001 | EF6 initializer | Localhost DLL contains `DisableDatabaseInitializer`; CreateTicket operable this session. |
| OD-02 | appsuat deploy | Still required before appsuat E2E; out of scope for this pack. |
