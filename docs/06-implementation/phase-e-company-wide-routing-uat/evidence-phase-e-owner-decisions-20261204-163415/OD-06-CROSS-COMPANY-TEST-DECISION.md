# OD-06 — Cross-Company Denial Test Decision

| Field | Value |
| --- | --- |
| Status | **OPEN** — awaiting owner |
| Source alternatives | Reproduced from `…160545/CROSS-COMPANY-NEGATIVE-TEST-PLAN.md` and closure-readiness `…162832/` |
| Constraint | Do not invent users/companies in this pack |

## Current evidence

| Fact | Status |
| --- | --- |
| Same-company reassign | **PASS** — IR26120013 AHO523 → S522 |
| Reassign enforces same `CompanyId` | Code path in `TicketUpdateService.ReassignTicket` (assessment-quoted) |
| Other-company Active identity on AnmolDristiDev | **None** — `MST_UserMaster` CompanyId 1094 only |
| Live UI cross-company denial | **BLOCKED** / not executable today |

## Alternatives A / B / C (reproduced)

| Option | What owner authorizes | Authorization requirements | Evidence requirements |
| --- | --- | --- | --- |
| **A** | Temporary Active test user with `CompanyId ≠ 1094` on **AnmolDristiDev** only; EmpCode usable as Switch User / reassign target | Named change ticket; reversible; no Production; document CompanyId and EmpCode; deactivation plan | UI reassign attempt; deny or absent from dropdown; assignee unchanged; no Reassignment audit; rollback user |
| **B** | Point localhost (or named UAT host) at a dedicated multi-tenant UAT clone that already has ≥2 companies | Separate **DbConn** authorization; environment named; no Production | Same UI/DB assertions as A on that clone |
| **C** | Accept **code-path review + automated unit/integration test** as sufficient Phase E cross-company denial evidence | Written acceptance that live UI negative is **not** required for Phase E close | Cite code location + automated test id/path; no live other-company write |

## Recommendation (labeled — not a fourth alternative)

No new Option D is introduced.  
**Recommendation only:** If multi-tenant UI proof is not available in calendar, prefer **Option C** with explicit written acceptance so Phase E is not blocked indefinitely on data that does not exist; prefer **A** if a reversible UAT-only user can be authorized quickly.

| Field | Owner entry |
| --- | --- |
| Selected option | ☐ A ☐ B ☐ C |
| If A: EmpCode / CompanyId / ticket | ________ |
| If B: DB name / server / ticket | ________ |
| If C: accepted evidence citations | ________ |
| Approver / date | ________ |

## Safe design constraints

- No SQL that rewrites historical tickets or the 32 orphan-unassigned records.
- No harvesting real other-company production employees without multi-tenant test design.
- Do not expose credentials in evidence.

## Closure impact

Blocks **UI-proven** cross-company denial until A or B executes, **or** until C is formally accepted as the Phase E evidence standard.
