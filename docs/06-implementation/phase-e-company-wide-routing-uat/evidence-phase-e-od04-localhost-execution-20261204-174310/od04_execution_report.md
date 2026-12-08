# OD-04 Execution Report — Localhost → UAT DB

**Result:** **PASS**  
**Date/time:** 2026-12-04 ~17:45–17:50 IST  
**Environment:** Localhost IIS Express `http://localhost:53713`  
**Database:** `AnmolDristiDev` @ `MUMANMOAPP01\SQLEXPRESS` (Data Source `115.112.186.71`)  
**Actor session:** AHO445 (Kaushik Kumar Majhi)  
**Service path:** `SupportGroupConfig.aspx` → `SupportGroupAdminService` (CreateGroup / UpsertMember / SetGroupActive / SetCompanyDefault)  
**No direct SQL mutations.**

## Operations performed

| Step | Operation | Outcome |
| --- | --- | --- |
| 1 | `CreateGroup` name `IT-HOD Group`, Co 1094 | **Success** — IDENTITY **Id = 3** |
| 2 | Upsert AHO540 Team Leader active | **Success** (member Id 3) |
| 3 | Upsert AHO445, B0704, AHO004, AHO523 active non-TL | **Success** (Ids 4, 5, 6, 7) |
| 4 | `SetGroupActive` true | **Success** |
| 5 | `SetCompanyDefault` true | **Success** — UI: “Company default group saved. Any other default was cleared.” |

AHO539 not added.

## Generated SupportGroup ID

**3** (database IDENTITY via CreateGroup — not hardcoded).

## Before → after (CompanyId 1094)

### Before

| Id | Name | Active | Default |
| --- | --- | --- | --- |
| 1 | Local UAT Gap R6 Group | Yes | No |
| 2 | Pan India Infra Team | No | No |

### After

| Id | Name | Active | Default |
| --- | --- | --- | --- |
| 1 | Local UAT Gap R6 Group | Yes | No |
| 2 | Pan India Infra Team | No | No |
| **3** | **IT-HOD Group** | **Yes** | **Yes** |

## Exclusions observed

No Production writes, no IIS deploy/restart, no appsuat DLL replace, no Web.config edit, no migration/EF Update-Database, no routing mapping changes, no tickets, no git commit/push.

## Screenshot

`ui-after-company-default.png` — group list shows IT-HOD Group Active=Yes, Company Default=Yes, 5 members, TL Subrat Kumar Patra.
