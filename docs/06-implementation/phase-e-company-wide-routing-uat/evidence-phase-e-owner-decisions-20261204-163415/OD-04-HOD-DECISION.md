# OD-04 — Company Default / IT HOD Decision

| Field | Value |
| --- | --- |
| Status | **OPEN** — awaiting owner |
| CompanyId scope | 1094 |
| Constraint | Do **not** invent employees; do **not** activate groups in this pack |

## Current configuration (quoted evidence)

| Group Id | Name | IsActive | IsCompanyDefault |
| --- | --- | --- | --- |
| 1 | Local UAT Gap R6 Group | true | **false** |
| 2 | Pan India Infra Team | **false** | **false** |

No active `IsCompanyDefault=true` group for Company 1094 → HOD / company-default fallback unreachable in `SupportGroupRules` / `DispatchService` chain.

## Why this decision exists

Phase E requires proving: Agent → Group → **Company default** → Fail Create includes a live company-default win. Fail Create on Software is already **PASS** while no default exists (`…160908/` OD-07). Setting a default **changes** Fail Create semantics for unmapped categories — both behaviours must be owned.

## Decisions the owner must make

| # | Decision | Owner entry |
| --- | --- | --- |
| 1 | Which support group may be `IsCompanyDefault=true` for Co 1094? | ☐ Group 1 ☐ New group (Id/name: ____) ☐ Other (____) ☐ Defer HOD from Phase E |
| 2 | Business owner of that designation | Name: ________ |
| 3 | Authorize reversible config change (admin UI or controlled SQL) under a named change ticket | Ticket: ________ |
| 4 | Confirm Group Id **2** remains inactive unless separately authorized | ☐ Confirm inactive ☐ Separate authorization attached |
| 5 | IT HOD **roster** for the designated default group (members who may claim) | EmpCodes: ________ (**owner-supplied only**; do not invent) |

## Explicit non-actions (this pack)

- No group flag changes.
- No member inserts.
- No activation of Group 2.
- No fabricated HOD employee identities.

## Evidence required after authorization (future controlled UAT)

| Step | Expected |
| --- | --- |
| Create on unmapped category (e.g. Software) with default set | Routes to designated group; ticket persists; assignee null |
| DB | `SupportGroupId` = designated default; CompanyId 1094 |
| Rollback plan | Clear `IsCompanyDefault`; re-verify Software Fail Create (or re-route as designed) |

## Closure impact

Blocks Phase E acceptance of **HOD / company-default fallback**. Does not reopen localhost Fail Create PASS under current config.
