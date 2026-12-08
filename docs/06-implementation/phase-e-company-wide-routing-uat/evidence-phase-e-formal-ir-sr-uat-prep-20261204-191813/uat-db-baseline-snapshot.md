# Read-only UAT DB baseline snapshot

| Field | Value |
|---|---|
| Captured | 2026-12-04 ~19:18 IST |
| Reader | `user-AnmolDristi-UAT-Reader` (SELECT only) |
| `DB_NAME()` | `AnmolDristiDev` |
| `@@SERVERNAME` | `MUMANMOAPP01\SQLEXPRESS` |

## Active agent mappings (CompanyId 1094)

| Id | Agent | Level | Taxonomy | BranchId |
|---|---|---|---|---|
| 5 | AHO004 | Parent | SAP (Cat 4) | 6 |
| 6 | AHO523 | Parent | Network (Cat 3) | 6 |
| 7 | AHO526 | Parent | HR Application (Cat 5) | 6 |
| 8 | BS636 | Item | HR Application / Attendance Management / Zone Wise (5/9/11) | 6 |
| 9 | AHO489 | Item | Punch / Data In/Out / In (7/13/17) | 6 |
| 10 | AHS1767 | Item | Storage / NAS / New Shared Storage (8/14/18) | 6 |

## Inactive / retired agent mappings (selected)

| Id | Agent | Notes | IsActive |
|---|---|---|---|
| 1 | B0704 | Branch default (BranchId 4) retired | 0 |
| 4 | AHO085 | Branch default (BranchId 6) retired | 0 |
| 11 | AHO523 | OD-05 Option A temp dual-map on Software/Other Applications/Password Reset (2/3/4) | 0 |

## Support groups

| Id | Name | Active | IsCompanyDefault | BranchId |
|---|---|---|---|---|
| 1 | Local UAT Gap R6 Group | Yes | No | 6 |
| 2 | Pan India Infra Team | No | No | 6 |
| 3 | IT-HOD Group | Yes | **Yes** | null |

## Group memberships

| Group | Employee | TeamLeader | Active |
|---|---|---|---|
| 1 | AHO523 | Yes | Yes |
| 2 | AHO085 | No | Yes |
| 3 | AHO540 | **Yes** | Yes |
| 3 | AHO445 | No | Yes |
| 3 | B0704 | No | Yes |
| 3 | AHO004 | No | Yes |
| 3 | AHO523 | No | Yes |

## Support group mappings

| Id | Group | Taxonomy | Active |
|---|---|---|---|
| 1 | 1 (Local UAT Gap R6) | Server (Cat 6) parent | **Yes** |
| 2 | 1 | Software / Other Applications / Password Reset (2/3/4) | **No** (OD-05 rollback) |

## Approval configuration

| Id | ItHeadApproverCode | IsActive |
|---|---|---|
| 1 | AHO540 | Yes |

Manager approval is seeded from requester `ReportingManagerCode` (not stored on this table).

## Orphan-unassigned tickets

| Metric | Value |
|---|---|
| Count (`AssigneeCode` null/blank AND `SupportGroupId` IS NULL) | **32** |

Must remain **32** after formal UAT unless owner separately authorizes historical cleanup (not in scope).

## Tenant ticket population

| CompanyId | TicketCount |
|---|---|
| 1094 | 97 |
| Other | **0** (no other-company tickets in this DB) |

## Historical SupportGroupId = 1 tickets (preserved)

IR26110018, IR26120009, IR26120010, SR26120008, SR26120009, SR26120010
