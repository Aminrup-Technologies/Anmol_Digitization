# Phase E — Controlled Localhost Gap-Closure UAT Execution Report

| Field | Value |
| --- | --- |
| Pack | `evidence-localhost-gap-closure-20261204-160908` |
| Date | 2026-12-04 |
| Scope | OD-07 Fail Create + OD-03/OD-08 fresh SR approval/fulfilment |
| Host | `http://localhost:53713` |
| Database | `AnmolDristiDev` @ `115.112.186.71` |
| CompanyId | 1094 |
| Branch / HEAD | `cursor/itsm-phase1b-controlled-uat-consolidated` / `783846816e7c4b8617c743f97be82e576ab73843` |
| Working-tree short-status entries | **62** preserved (no stage/commit/push/reset) |
| Phase E closed? | **No** |

## Preconditions

| Check | Result |
| --- | --- |
| Localhost DLL SHA-256 | `ABFFCFBB926D571A4F7BD220BC15AFAD6BB35C2F84A6E3671BE910CF64D3CA6A` |
| Approved runtime for this pack | Same ABFFCFBB (owner-authorized localhost successor for gap-closure only) |
| Candidate SHA match | False (`5576B73C…` not deployed) |
| `DisableDatabaseInitializer` | True |
| DB target | AnmolDristiDev @ 115.112.186.71 |
| CompanyId | 1094 |
| AHO445 ReportingManagerCode | AHO540 |
| Orphan unassigned baseline | 32 |

No appsuat/production touch. No source, Web.config, IIS, DLL, SQL write, mapping, or historical-ticket changes.

## Results summary

| Test | Ticket | Result |
| --- | --- | --- |
| OD-07 Fail Create | None | **PASS** |
| OD-03/OD-08 Fresh SR path | SR26120010 | **PASS** |

## What was proven

1. **Fail Create** on Software / Other Applications / Password Reset: UI error `CT-6B82C82C`, zero ticket/approval/audit inserts, orphans stay 32.
2. **Fresh SR** as AHO445 → Manager AHO540 approve (IT Head skipped as same person) → Group 1 → AHO523 claim → In Progress → Resolved → requester Close. Full audit trail CompanyId 1094.

## Limitations

- Appsuat E2E still blocked pending OD-02 deploy of approved candidate SHA.
- Cross-company / HOD / IsCompanyDefault scenarios not in this pack (require owner OD-04+).
- Parent-map / precedence matrix items outside OD-07/03/08 not re-executed here.

## Revised Phase E closure recommendation

**Do not mark Phase E closed.**

Localhost gap-closure for the authorized OD-07 and OD-03/OD-08 paths is **complete and PASS**. Phase E company-wide routing UAT remains **open** until at least:

1. Owner disposition of OD-01 (ABFFCFBB vs 5576B73C) for any non-localhost target.
2. OD-02 appsuat deploy + appsuat IR/SR E2E.
3. Remaining routing-gap owner decisions (HOD / company-default OD-04, cross-company, parent-precedence if still required).

Recommended next owner step: decide appsuat DLL identity, then authorize appsuat controlled UAT — not Phase E closure.
