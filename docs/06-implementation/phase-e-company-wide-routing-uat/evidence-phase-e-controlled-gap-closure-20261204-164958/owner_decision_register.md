# Owner Decision Register — Controlled Gap Closure

| Field | Value |
| --- | --- |
| Pack | `evidence-phase-e-controlled-gap-closure-20261204-164958` |
| Date | 2026-12-04 16:49 +05:30 |
| Rule | Record **only** decisions explicitly approved by the owner. Recommendations stay labeled. |

## Explicitly approved (owner)

| ID | Decision | Source of approval | Exact record |
| --- | --- | --- | --- |
| OD-02 candidate | Appsuat deploy **candidate** SHA | This task instruction §3 OD-02 | `5576B73C12BDC88F0DD3F41A0FF77C7293E5F3960D061AC81F048BE4C0A44554` preferred; do **not** substitute `ABFFCFBB…` |
| OD-04 business rule | Company Default Group = **IT-HOD Group** | This task instruction §3 OD-04 | Membership = designated IT HOD + **direct** reports only; indirect reports excluded unless separately approved; Group 2 remains inactive/untouched |

## Explicit non-approvals (do not elevate)

| Topic | Status |
| --- | --- |
| OD-02 **IIS DLL replace** / appsuat deploy execution | **Not authorized** by candidate selection alone |
| OD-04 IT HOD EmployeeCode / direct-report roster / business owner name | **Not supplied** — must not invent |
| OD-04 which SupportGroup Id will hold IT-HOD Group / `IsCompanyDefault` | **Not designated** (new group vs rename vs other) |
| OD-05 Option A or B as Phase E closure standard | **Not owner-approved** this pack (recommendation below) |
| OD-06 Option A/B/C as Phase E closure standard | **Not owner-approved** this pack (recommendation below) |
| Phase E closed | **No** |
| Appsuat UAT GO | **No** |

## Recommendations (not approvals)

| ID | Recommendation | Rationale |
| --- | --- | --- |
| OD-05 | Prefer **Option B** — accept code + automated `ItsmSupportGroupTests` as precedence proof | Dual-leaf live UI absent in config; manufacturing dual map prohibited without separate auth; all precedence unit tests **PASS** this session |
| OD-06 | Prefer **Option C** — accept DAL/`TicketUpdateService` company check + automated cross-company reassign denial tests | No other-company Active user on AnmolDristiDev; manufacturing users prohibited; live multi-company UI **NOT PERFORMED** |

## OD-04 — Required roster fields (not populated)

Read-only group snapshot (AnmolDristiDev, Co 1094): Group 1 `Local UAT Gap R6 Group` active, `IsCompanyDefault=false`; Group 2 `Pan India Infra Team` inactive, `IsCompanyDefault=false`. **Group 2 not used.**

| Field | Required for config | Owner value |
| --- | --- | --- |
| Business owner name | Yes | ________ |
| Designated IT HOD EmployeeCode | Yes | ________ |
| Evidence to validate HOD identity | HR/user master Active + role confirmation | ________ |
| Direct-report EmpCodes only | Yes (ReportingManagerCode = HOD) | ________ |
| Evidence to validate direct reports | Read-only ReportingManagerCode query under auth | ________ |
| Target SupportGroup Id / name for IT-HOD Group | New vs existing (not Group 2) | ________ |
| Change ticket for reversible `IsCompanyDefault` | Yes | ________ |
| Post-config Fail Create retest authorized? | Yes (Software semantics change) | ☐ |

**Proposed reversible plan (not executed):** create or designate IT-HOD Group → set members to HOD + validated direct reports → set `IsCompanyDefault=true` for Co 1094 only → create IR on unmapped category → expect SupportGroupId = that group → rollback = clear flag + re-verify Fail Create. **No step run in this pack.**

Note: SR approval `ItHead` EmpCode from prior tickets (e.g. AHO540) is **approval-config evidence only**, not an approved IT-HOD Group designation.

## Pending owner inputs

1. Authorize OD-02 **deploy** of exact `5576B73C…` to appsuat (change ticket) — separate from candidate approval.
2. Complete OD-04 roster table above.
3. Accept or reject OD-05 Option B (or authorize Option A dual-map window).
4. Accept or reject OD-06 Option C (or authorize A/B multi-tenant identity).
