# Owner Decision Register — OD-04 / OD-05 / OD-06 (Prep Pack)

| Field | Value |
| --- | --- |
| Pack | `evidence-phase-e-od04-od05-prep-20261204-173025` |
| Baseline | `evidence-phase-e-controlled-gap-closure-20261204-164958/` |
| Nature | Record approvals + planning only — **no config mutation** |

## Approved by owner (this task)

| ID | Decision | Recorded detail |
| --- | --- | --- |
| OD-04 rule | Company Default Group = **IT-HOD Group** | Unchanged |
| OD-04 HOD | EmployeeCode **AHO445** | Kaushik Kumar Majhi (Active, Co 1094) |
| OD-04 direct reports (owner-named) | **B0704**, **AHO004**, **AHO523** | AHO445 must not be listed twice as a direct report |
| OD-04 intended membership | **AHO445, B0704, AHO004, AHO523** | HOD + named reports |
| OD-04 business owner | EmployeeCode **AHO540** | Subrat Kumar Patra |
| OD-05 Option B | **Accepted** | Code + automated tests sufficient for precedence |
| OD-05 Option A | **Preferred additional confidence test** | Temporary dual-mapping UI — **prepare only; not executed** |
| OD-06 Option C | **Accepted** | Code + automated tests; no other-company user; no multi-tenant DB change |

## Explicitly not approved / not executed

| Action | Status |
| --- | --- |
| Create / rename SupportGroup for IT-HOD | **Proposed only** — needs authorization |
| Set membership / Team Leader / IsActive / IsCompanyDefault | **Not authorized** this pack |
| Activate Group 2 / repurpose Group 1 | **Prohibited** |
| Insert dual agent+group mappings (OD-05 A) | **Proposed only** — needs authorization |
| Create tickets / deploy IIS / change appsuat | **Not authorized** |

## HR vs owner roster (disclosure)

Owner membership list is recorded as approved intent. Read-only `MST_UserMaster` shows **ReportingManagerCode mismatches** for “direct reports of AHO445” — see `od04_support_group_assessment.md`. Owner must confirm whether membership is **explicit roster** (override HR) or must match `ReportingManagerCode = AHO445` before any group mutation.
