# G1-SR25 Phase 1 — Pre-execution verification

**Timestamp (IST):** 2026-12-09 ~08:47–08:50  
**Owner-confirmed environment:** AppSuat UI `https://appsuat.anmolindustries.com` + SQL `MUMANMOAPP01\SQLEXPRESS` / `AnmolDristiDev` / CompanyId **1094**  
**Mode:** Read-only SELECTs only in this phase. No ticket mutation yet.

## 1. Ticket SR26120025

| Field | Value | Result |
|---|---|---|
| Id | 133 | Observed |
| TicketNumber | SR26120025 | Observed |
| CompanyId | **1094** | **PASS** |
| AssigneeCode | AHO456 | Observed |
| RequesterCode | AHO343 | Observed |
| SupportGroupId | NULL (group-less) | Observed |
| StatusId / Name | 3 / In Progress | Observed |
| PriorityId / Name | 1 / P1 - Critical | Observed |

## 2. Identity eligibility (CompanyId 1094)

| Code | Name | Active | Company 1094 | ITSM_Agent | ITSMAdmin | Gate use |
|---|---|---|---|---|---|---|
| AHO489 | Anindita Dam | Y | Y | **Y** | N | Eligible agent — **PASS** |
| AHO445 | Kaushik Kumar Majhi | Y | Y | **N** | Y | Negative target (Admin-alone) — **PASS** |
| AHO364 | Ramesh Chandra Nayak | Y | Y | N | N | Alt negative — **PASS** |
| AHO523 | Dinabandhu Adhikary | Y | Y | Y | N | Group Lead + agent |
| AHO343 | Jiten Das | Y | Y | N | N | Requester |
| AHO456 | Nabarun Basu | Y | Y | Y | N | Current assignee (pre-baseline) |

AHO450 not used (holds ITSM_Agent).

## 3. Group Lead AHO523

| Field | Value |
|---|---|
| SupportGroupId | 1 |
| Name | Local UAT Gap R6 Group |
| GroupCompanyId | 1094 |
| GroupIsActive | true |
| IsTeamLeader | true |
| MembershipIsActive | true |
| Employee Active + Company 1094 | Y |
| Qualifies | **PASS** |

## 4. Pre-execution audit (`itsm.TicketAuditLog`, TicketId=133)

| Id | ActionType | OldValue | NewValue | Detail | ActorCode | ActionedOn |
|---|---|---|---|---|---|---|
| 380 | Created | | Pending Approval | SR26120025 | AHO343 | 2026-12-08 14:42:03 |
| 381 | Approval | Pending | Approved (partial) | | AHO305 | 2026-12-08 14:44:38 |
| 382 | Approval | Pending | Approved | | AHO540 | 2026-12-08 14:45:00 |
| 383 | StatusChange | Pending Approval | In Progress | | AHO540 | 2026-12-08 14:45:00 |
| 384 | Reassignment | AHO489 | AHO456 | Concerned Person | AHO489 | 2026-12-08 14:47:56 |

Historical audit preserved (5 rows). No deletions performed.

## 5. Application environment check

| Check | Result |
|---|---|
| Portal URL reachable | `https://appsuat.anmolindustries.com/` — observed |
| Login page | `https://appsuat.anmolindustries.com/login.aspx` — observed |
| DB alignment with owner confirmation | Ticket/identity reads from `AnmolDristiDev` match prior AppSuat UI ticket ids (133 / SR26120025) |
| UI login for Phase 2+ | **BLOCKED** pending operator credentials (agent does not hold password; prior smoke recorded no password capture) |

## Phase 1 gate

Identity and tenant conditions for AHO489 / AHO445 / AHO523 / CompanyId 1094: **PASS**.  
Proceed to Phase 2 only after interactive AppSuat login.
