# ITSM Phase 1B – Controlled UAT Session (late 03-Dec-2026)

**Date observed:** 03-Dec-2026 ~23:13–23:20 IST  
**Environment:** `https://ailqaqc.aminruptechnologies.co.in` (hostname verified)  
**Candidate branch:** `cursor/itsm-phase1b-controlled-uat-consolidated` @ `783846816e7c4b8617c743f97be82e576ab73843`  
**Build SHA in UI:** **Not available**  
**Operator:** AHO445 — Kaushik Kumar Majhi  
**Method:** Switch User only; no SQL writes; no source/config/deploy changes; no credentials captured  

## Session outcomes

| Step | Result | Evidence |
|---|---|---|
| Host = UAT | **PASS** | `ailqaqc.aminruptechnologies.co.in` |
| Login as AHO445 | **PASS** | `home.aspx` Employee Code AHO445; Zone Corporate East |
| CategoryConfig | **BLOCKED** | IIS **403 Forbidden** (unchanged DEF-P1B-001) |
| SupportGroupConfig | **BLOCKED** | IIS **403 Forbidden** |
| Switch User → AHO085 | **PASS** | Banner Swarup Ghosh; Return to My Account available; Corporate East |
| TicketDetail `?id=86` (CR26120004) | **BLOCKED** | EF `InvalidOperationException` — ItsmDbContext model vs database |
| TicketList | **BLOCKED** | Same EF exception |
| CreateTicket | **BLOCKED** | Same EF exception |
| SC-D agent claim | **NOT RUN** | Depends on TicketDetail |
| SC-E resolve/reopen | **NOT RUN** | Depends on SC-D |
| R7 TAT re-check | **NOT RUN** | Depends on TicketDetail |
| Return to AHO445 | **PASS** | `SwitchUser.aspx?action=return` → home AHO445 |

## New defect — DEF-P1B-004

**Title:** ITSM ticket UI hard-fails with EF model mismatch on UAT  

**Observed exception:**  
`System.InvalidOperationException: The model backing the 'ItsmDbContext' context has changed since the database was created. Consider using Code First Migrations to update the database.`  

**Stack clue:** `System.Data.Entity.CreateDatabaseIfNotExists`1.InitializeDatabase` (default EF initializer; no `NullDatabaseInitializer` / `MigrateDatabaseToLatestVersion` set in app code).  

**Read-only DB notes (AnmolDristi UAT reader):**  
- `itsm.__MigrationHistory` includes `202611260458188_AddCatalogDisplayOrder` plus SupportGroups / SlaTat / ResolutionAttachmentPurpose.  
- Candidate/consolidated branch **tracks** SortOrder on `Category` entity but the `AddCatalogDisplayOrder` migration files are **untracked** locally (empty `Up()`/`Down()`), while history row exists in UAT.  
- `itsm.MST_Category` has column `SortOrder`.  

**Impact:** All controlled UAT paths that need TicketList / TicketDetail / CreateTicket are **stopped**. Prior same-day session (~22:31–22:47 IST) successfully used those pages; this late session could not.

## Unchanged prior blockers

| ID | Status |
|---|---|
| DEF-P1B-001 IIS 403 on `*Config.aspx` | Still present |
| DEF-P1B-002 Sales East vs Corporate East agent mapping | Not re-tested (UI down) |
| DEF-P1B-003 SR Manager identity not on approved list | Not re-tested (UI down) |

## Restoration

| Step | Result |
|---|---|
| Exit Switch User | **PASS** — AHO445 on `home.aspx` |
| Business tickets | Untouched (no ticket actions possible) |
| Source/config/SQL/deploy | Unchanged by this session |

## Owner actions required before UAT can resume

1. Align UAT app binaries + `itsm.__MigrationHistory` / schema so ItsmDbContext initializes without exception (and preferably set a non-destructive DB initializer for UAT).  
2. Confirm deployed bits match `7838468…` / `cursor/itsm-phase1b-controlled-uat-consolidated`.  
3. Keep DEF-P1B-001 IIS ACL fix for config pages.  
4. Provide Sales East–mapped agent (or Corporate East requester) for R4–R5 / SC-D–E after UI recovers.
