# Owner Decision Register — IT-HOD Roster Correction

Evidence: `evidence-phase-e-it-hod-roster-prep-20261204-173401/`  
Continues: `evidence-phase-e-od04-od05-prep-20261204-173025/` and gap-closure `...-164958/`.

## Approved (owner)

| ID | Decision | Status |
| --- | --- | --- |
| OD-04 | Company Default Group = IT-HOD Group | **Approved** (business rule) |
| OD-04 | IT HOD = **AHO540** (supersedes AHO445-as-HOD) | **Approved** |
| OD-04 | Direct reports = AHO445, B0704, AHO004, AHO523 | **Approved** |
| OD-04 | Membership = AHO540, AHO445, B0704, AHO004, AHO523 | **Approved** |
| OD-04 | Business owner = AHO540 | **Approved** |
| OD-04 | Exclude AHO539 entirely | **Approved** |
| OD-04 | Do not reuse Group 1 or Group 2 | **Approved** (prior + this pack) |
| OD-05 | Option B accepted (code + automated-test evidence) | **Approved** |
| OD-05 | Option A preferred as additional confidence test | **Approved preference** — plan prepared earlier; **not executed** |
| OD-06 | Option C accepted (code + tests; no other-company user; no multi-tenant DB change) | **Approved** |

## Verified this pack (not a mutation)

| Item | Result |
| --- | --- |
| Five intended employees Active / Co 1094 / hierarchy vs AHO540 | **PASS — no discrepancy** |
| Extra active direct reports of AHO540 | **None** |
| Service supports create → members → activate → default | **Yes** |
| Groups 1 & 2 unchanged at inspection | **Confirmed** |

## Proposed only (requires further authorization)

| Action | Status |
| --- | --- |
| Create dedicated IT-HOD SupportGroup via `CreateGroup` | **Proposed — not authorized** |
| Add five members (AHO540 as TL recommended) | **Proposed — not authorized** |
| Activate new group | **Proposed — not authorized** |
| Set `IsCompanyDefault` on new group | **Proposed — not authorized** |
| OD-05 Option A dual-mapping UI test | **Prepared earlier — not authorized to execute** |
| OD-02 appsuat deploy of candidate SHA | **Pending** (separate track) |
| Phase E closure / appsuat E2E | **Blocked** until authorized steps complete |

## Superseded interpretation

Prior pack treated AHO445 as IT HOD with membership `{AHO445, B0704, AHO004, AHO523}`. That interpretation is **superseded**. Do not create a group from the superseded roster.
