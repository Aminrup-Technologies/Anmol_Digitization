# A5 — Pre-session ticket baseline (read-only UAT)

| Field | Value |
|---|---|
| Captured | 2026-12-06 ~06:06 IST |
| Database | `AnmolDristiDev` on `MUMANMOAPP01\SQLEXPRESS` |
| Reader | the least-privilege UAT read-only reader |
| CompanyId | 1094 |

## Candidate tickets

| Ticket | Id | Status | Assignee | SupportGroupId | Group | Requester | Planned use |
|---|---|---|---|---|---|---|---|
| IR26120020 | 110 | New | Unassigned | 3 | IT-HOD Group | AHO445 | A5-01 / A5-02 (Group 3 claim + assign) |
| IR26120016 | 105 | New | Unassigned | 3 | IT-HOD Group | A0432 | Spare Group 3 unassigned |
| IR26120009 | 92 | New | Unassigned | 1 | Local UAT Gap R6 Group | AHO445 | A5-02 non-member claim (Group 1; only AHO523 is member) |
| SR26120014 | 109 | Pending Approval | Unassigned | 1 | Local UAT Gap R6 Group | AHO445 | A5-06 PA self-assign / take ownership |
| SR26120008 | 96 | Pending Approval | Unassigned | 1 | Local UAT Gap R6 Group | AHO445 | Spare PA |
| IR26120024 | 122 | Resolved | AHO523 | 3 | IT-HOD Group | AHS1181 | A5-04 eligible reopen (assignee in Group 3) |
| SR26120011 | 101 | Resolved | AHO523 | 1 | Local UAT Gap R6 Group | AHO051 | Alternate eligible reopen |
| IR26120021 | 114 | New | S522 | null | — | AHO445 | A5-10 smoke / same-company context |
| SR26120017 | 113 | In Progress | AHO523 | 1 | Local UAT Gap R6 Group | AHO445 | A5-10 smoke (do not mutate unless needed) |
| IR26120018 | 107 | New | AHS1767 | null | — | AHO445 | A5-10 smoke |

## Group membership (Company 1094, active)

| GroupId | Name | Default | Active members |
|---|---|---|---|
| 1 | Local UAT Gap R6 Group | No | AHO523 (TL) |
| 3 | IT-HOD Group | Yes | AHO004, AHO445, AHO523, AHO540 (TL), B0704 |

## Known ineligible same-company employees (not in Group 3)

Examples used for negative assignment/claim design (Active, CompanyId 1094, not Group 3 members): `S522`, `AHO085`, `AHS1767`, `AHO489`, `AHO464`.

## Identity inventory notes

| Need | Result |
|---|---|
| Active employees with `CompanyId <> 1094` | **None** (only 1094 and NULL company rows) |
| Resolved group-owned ticket with assignee **not** in that group | **None** among current Resolved rows |
| Pending Approval group-owned ticket with ≥2 active members | **None** — Group 1 PA tickets exist but Group 1 has only AHO523 |

## Baseline audit max Ids (candidates)

| Ticket | Audit Ids observed | Latest ActionType |
|---|---|---|
| IR26120009 | 225 | Created |
| SR26120008 | 230 | Created |
| IR26120016 | 268 | Created |
| SR26120014 | 273 | Created |
| IR26120020 | 274 | Created |
| IR26120024 | 326–329 | Created → Reassignment → StatusChange → StatusChange (Resolved) |

No state-changing application actions performed for this baseline.
