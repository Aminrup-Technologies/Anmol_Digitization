# ITSM LIVE — schema-only scope checklist

**Status:** Planning / scope definition only. **NOT AUTHORIZED for LIVE execution.**  
**Owner intent (2026-12-10):** Apply structural schema to LIVE; seed business records via application frontend (not SQL templates 21–27).  
**Package:** `Database/Deployments/ITSM_LIVE_FINAL_NOT_APPROVED/`  
**Baseline:** `release/itsm-project-remediation` @ `ff504f935a665450b3f32eb5a833f8bc968ed1d0`  
**LIVE target (when separately authorized):** `MUMANMOAPP01\SQLEXPRESS` / `AnmolDristi` / CompanyId **1094**

This document does **not** approve LIVE writes. Disposable re-proof and FreeBuff delta acceptance remain prerequisites.

---

## 1. In scope for LIVE structural apply (SQL)

| Order | Script | What it does | Frontend substitute? |
| ---: | --- | --- | --- |
| 1 | `01_PREFLIGHT.sql` | Read-only identity + residual inventory | N/A |
| 2 | `02_R6_SupportGroups_FINAL.sql` | `Tickets.SupportGroupId` FK + `IX_SupportGroupId` | **No** — DDL |
| 3 | `03_R8_ResolutionAttachment_FINAL.sql` | `AttachmentPurpose` + DF/CK + filtered UX | **No** — DDL |
| 4 | `04_R7_SlaMetricSeeds_FINAL.sql` | Global `Response` / `Resolution` metric **rows** | **No reliable UI** — keep in SQL structural path |
| 5 | `05_PhaseE_SupportMapping_FINAL.sql` | `MST_SupportMapping` CompanyId/audit cols, BranchId nullability, indexes/FK | **No** — DDL |
| 6 | `06_MigrationHistory_FINAL.sql` | EF `__MigrationHistory` for R6/R7/R8/Phase E | **No** |
| 7 | `07_RBAC_CreateRoles_FINAL.sql` | `ITSM_Agent`, `ITSMAdmin` (`ITSM_Manager` off) | **No** for package contract |
| 8 | `08_RBAC_RegisterPermissions_FINAL.sql` | 12 PermissionKey rows | **No** |
| 9 | `09_RBAC_GrantRolePermissions_FINAL.sql` | 17 role–permission grants | **No** |
| 10 | `90_POSTFLIGHT.sql` | Structural vs operational report | N/A |

**WHO-1 Option A:** keep `@CreateManager = 0`. Approval authority stays designated approvers, not `ITSM_Manager`.

---

## 2. Explicitly out of scope for LIVE SQL (frontend / later)

| Item | Package artifact | Owner path |
| --- | --- | --- |
| Ticket statuses | `21_SEED_*` | App / separate seed if no UI |
| Category / SubCategory / Item | `22_SEED_*` | **CategoryConfig.aspx** |
| Priority / Impact / Urgency / RequestType | `23_SEED_*` | Confirm UI path before Go-Live |
| SLA calendars / hours / policies / targets | `24_` / `25_SEED_*` | **SlaConfig.aspx** |
| Approval configuration | `26_SEED_*` | **ApprovalConfig.aspx** |
| Support groups / members / routing | `27_SEED_*` | **SupportGroupConfig.aspx** (+ CategoryConfig mappings) |
| `ITSM_Agent` UserRole membership | `10_*` grants (default off) | User/role admin — named Active employees for CompanyId **1094** |

Do **not** execute templates `21`–`27` under this schema-only intent unless a specific area has no working UI.

---

## 3. App frontend coverage (schema-only aftermath)

| Area | UI present in package app tree? | Notes |
| --- | --- | --- |
| Catalog + support mapping | **Yes** — `CategoryConfig.aspx` | |
| Support groups / members | **Yes** — `SupportGroupConfig.aspx` | |
| SLA config | **Yes** — `SlaConfig.aspx` | Needs metric defs from stage `04` first |
| Approval config | **Yes** — `ApprovalConfig.aspx` | |
| Ticket status admin | **No** dedicated `ITSM/UI` page | EF `Configuration.EnsureTicketStatus` exists but `ItsmDbContext` uses `SetInitializer(null)` — do **not** assume auto-seed on LIVE |
| Priority / impact / urgency / request type admin | **Not verified** as dedicated pages | Confirm before claiming full frontend seeding |
| Agent role assignment | Outside ITSM UI set | Must still name Active CompanyId 1094 employees |

Operational postflight **BLOCKED** until these exist is **expected** and acceptable under schema-only Go-Live *if* owner accepts deferred operational readiness.

---

## 4. Preconditions before any LIVE schema apply

| # | Gate | Current status |
| ---: | --- | --- |
| A | FreeBuff **delta** review of FB-01..05 remediation accepted | **REQUESTED** |
| B | Remediated package hashes verified (manifest 38/38; aggregate in remediation report) | Authored; await FreeBuff |
| C | Restore `AnmolDristi_ITSM_Validation` from 09-Dec bak (clears partial Phase E) | **Not done** |
| D | Disposable re-apply `01`→`09` + `90` structural **PASS** | **Blocked** on A–C |
| E | Explicit owner/CAB text authorizing **LIVE structural apply only** on `AnmolDristi` | **Missing** |
| F | Pre-LIVE backup + VERIFYONLY recorded for the cutover window | Prior 09-Dec bak exists; may need fresh if LIVE changed |

---

## 5. Recommended LIVE execution shape (when E is granted)

1. Read-only LIVE preflight (`01`) — refuse on identity mismatch.  
2. Apply `02`→`09` with `@ConfirmApply = 1` only on `AnmolDristi`, remediated package, `sqlcmd -I -b`.  
3. Skip `21`–`27` and skip `10` UserRole grants.  
4. Run `90_POSTFLIGHT` — require **STRUCTURAL PASS**; accept **OPERATIONAL BLOCKED**.  
5. Configure via UI: catalog, groups, SLA, approvals; assign agents; create statuses if UI exists else minimal approved seed.  
6. Smoke: create ticket → route → assign → resolve attachment → SLA clock → approval visibility.

---

## 6. Non-goals

- No Dev/UAT data copy into LIVE  
- No automatic disposable cleanup without restore authorization  
- No commit/push/merge as part of this checklist  
- No LIVE write until gates A–E are closed in writing  

---

## 7. Next concrete actions

1. Complete FreeBuff delta review (`00_FREEBUFF_REVIEW_REQUEST.md`).  
2. Authorize disposable restore + structural re-proof.  
3. Issue LIVE schema-only authorization naming server, database, package hash, and “no seed templates 21–27”.  
4. After LIVE structural PASS, seed via frontend and re-check operational readiness separately.
