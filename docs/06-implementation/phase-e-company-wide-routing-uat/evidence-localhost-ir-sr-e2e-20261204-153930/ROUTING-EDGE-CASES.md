# Routing Edge Cases — Localhost E2E 2026-12-04

Configuration source: read-only `AnmolDristiDev.itsm.MST_SupportMapping` / `MST_SupportGroupMapping` (CompanyId 1094). No mapping edits performed.

| Case | Method | Expected | Actual | Result |
|---|---|---|---|---|
| Item-level agent mapping | Read-only smoke `IR26120012` Storage>NAS>New Shared Storage (ItemId 18 → AHS1767) | AHS1767 | AHS1767; group null | **PASS** (quoted preserved smoke + DB confirm) |
| Category-level agent mapping | New `IR26120013` Network (CategoryId 3 → AHO523) | AHO523 | AHO523 | **PASS** |
| Parent-category mapping | No distinct parent-only active mapping beyond category tiles exercised | — | — | **NOT PERFORMED** (no unique parent-only test path without inventing config) |
| Agent precedence over group | Network has agent mapping; Server has group mapping — different categories | Agent wins when both would apply | Not co-located on same leaf in active config | **NOT PERFORMED** (no dual-mapping leaf available without inventing) |
| Group mapping when no agent | `SR26120009` Server CategoryId 6 → SupportGroupId 1 | Group 1 | SupportGroupId 1; assignee null | **PASS** |
| Company IT HOD fallback | Require `IsCompanyDefault` group | HOD queue | No `IsCompanyDefault=1` group for Company 1094 (groups 1 false, 2 inactive) | **BLOCKED** (config absent) |
| Fail Create when no route | Need category with no agent/group/HOD | Fail Create | Not attempted (would invent/alter config) | **NOT PERFORMED** |
| Same-company cross-branch assignment | Reassign AHO523→S522 (both selectable in company agent list) | Allowed | Succeeded; status unchanged In Progress | **PASS** |
| Cross-company assignment denial | Attempt assign outside CompanyId 1094 | Denied | Not executed — no authorized negative cross-company write | **BLOCKED** |
| BranchId reporting-only | Tickets retain BranchId 6 (Corporate East) while company-wide route applies | Branch retained | BranchId 6 on IR26120013 and SR26120009 | **PASS** |
| Group ID 2 untouched | Pan India Infra Team | Inactive / not used | Id 2 IsActive=false; not assigned | **PASS** (observation) |
| Server interim group retained | Local UAT Gap R6 Group Id 1 | Used for Server | SR26120009 SupportGroupId 1 | **PASS** |

## Mapping snapshot (Company 1094 active agent maps)

| Id | CategoryId | Sub/Item | SupportAgentCode |
|---|---|---|---|
| 6 | 3 Network | — | AHO523 |
| 8 | 5 (inactive cat) | Item 11 | BS636 |
| 9 | 7 Punch | Item 17 | AHO489 |
| 10 | 8 Storage | Item 18 | AHS1767 |

Active group map: Id 1 → CategoryId 6 Server → SupportGroupId 1.
