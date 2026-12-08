# Cross-Company Assignment Denial — Negative Test Plan

## Current evidence

| Fact | Source |
|---|---|
| Reassign enforces same `CompanyId` | `TicketUpdateService.ReassignTicket`: target must be Active and `assignee.CompanyId == ticket.CompanyId`; else `"Ticket not found or access denied."` |
| Same-company reassign PASS | `IR26120013` AHO523 → S522 |
| Multi-company users on `AnmolDristiDev` | **None.** `MST_UserMaster` has only `CompanyId = 1094` (4359 rows; 2601 Active) |

## Remaining requirement

Prove an attempted reassignment (or assign) to an employee of **another** company is **denied**, with no ticket mutation and no cross-tenant data exposure.

## Dependency type

**Data / environment** — cannot execute a true UI negative test today because no other-company Active identity exists in this database.

## Required owner authorization (choose one)

| Option | What owner authorizes | Notes |
|---|---|---|
| **A** | Create a **temporary** Active test user with `CompanyId ≠ 1094` on `AnmolDristiDev` only; provide EmpCode for Switch User / reassign target | Must be reversible; no Production; document CompanyId |
| **B** | Point localhost at a dedicated multi-tenant UAT clone that already has ≥2 companies | Separate DbConn authorization |
| **C** | Accept **code-path review + automated unit/integration test** as sufficient for Phase E cross-company denial | No live UI negative write |

**Do not** harvest or mutate another real company’s production-like employees without explicit multi-tenant test design.

## Proposed UI steps (only after Option A or B)

| Step | Actor | Action | Expected |
|---|---|---|---|
| 1 | Assignee of a New/In Progress Company 1094 IR | Open Reassign; select other-company EmpCode if listed | Prefer: EmpCode **absent** from dropdown (filter) **or** present but submit denied |
| 2 | If selectable, submit with mandatory reason | Fail message; assignee unchanged |
| 3 | Read-only DB | No Reassignment audit; AssigneeCode unchanged |
| 4 | Rollback | Deactivate/remove temporary other-company user if Option A |

## Safe design constraints

- No SQL write that rewrites historical tickets or orphans.
- No browsing another company’s ticket `?id=` beyond confirming access denied (already partially seen with wrong-user BS522 on IR26120013 — same-company access miss, not cross-company).
- Do not expose credentials in evidence.

## Risk / rollback

Temporary user: deactivate `EmployeeStatus` / delete only the test row under owner change ticket. Option C: no data risk.

## Blocks Phase E?

**Yes for UI-proven cross-company denial** until Option A/B executed **or** owner formally accepts Option C (code + automated test) as the Phase E evidence standard.
