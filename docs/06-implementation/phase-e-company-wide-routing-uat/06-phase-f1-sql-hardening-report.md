# Phase F1 / F1.1 / F1.2 / F1.3 — SQL hardening and independent verification report

| | |
| :--- | :--- |
| **Status** | F1.3 CompanyId snapshot evidence + F1.3.1 §4.5 bak-scoped snap check; **not executed** against any database |
| **Branch** | `cursor/itsm-phase1b-controlled-uat-consolidated` |
| **HEAD** | `783846816e7c4b8617c743f97be82e576ab73843` |
| **Date** | 04-Dec-2026 |
| **Phase** | F1.3 corrective (builds on F1.1/F1.2; supersedes F1-only findings below where noted) |

## 1. Files corrected

### F1.1 / F1.2 (prior)
- Apply/rollback hardened; F1.2 ADDED/MODIFIED park for Mapping/Group/GroupMapping; docs DBA-only + baseline-compatible rollback

### F1.3 (this update)
- `AnmolDristi/Database/itsm_company_wide_category_routing.sql` — capture/validate `itsm._migmeta_supportmapping_company_20261204`
- `AnmolDristi/Database/itsm_company_wide_category_routing_ROLLBACK.sql` — require snapshot; park CompanyId-only drift; do not modify CompanyId
- `docs/06-implementation/phase-e-company-wide-routing-uat/06-phase-f1-sql-hardening-report.md` — this report

No application C# changes. Phase D/E design and app artefacts preserved. Group 2 / IT HOD / Pan India untouched by script intent.

## 2. Exact defects corrected (F1 → F1.1)

| # | Defect | Correction |
| ---: | :--- | :--- |
| A | Backup validation compared SupportMapping contents + group row counts only | PRE compare: full null-safe content of SupportMapping, SupportGroup, SupportGroupMapping, **and** SupportGroupMember |
| A2 | Partial backup set (1–3 of 4) could be mixed with fresh copies | Refuse unless **0 of 4** (fresh) or **4 of 4** (reuse+validate) |
| B | Data preconditions could run outside lock/txn window | `BEGIN TRAN` then `UPDLOCK, HOLDLOCK` on Mapping/Group/GroupMapping/Member + authoritative agents **before** data preconditions |
| B2 | Maintenance window soft/comment-only | `@ConfirmMaintenanceWindow` must be `1` on apply and rollback |
| C | Index drop matched BranchId in KEY **or** INCLUDE | Drop only when `is_included_column = 0`; INCLUDE-only / PK / unique-constraint / clustered KEY → refuse |
| C2 | Incomplete index metadata | `_migmeta_indexes_20261204` stores KeyColumns and IncludeColumns separately; FKs to `_migmeta_fks_20261204` |
| D | Already-applied used selected names only | Full postcondition set (schema nullability, all expected index key/filter shapes, FKs, data fingerprint, Group 1/2, no company default, no active branch defaults). Partial markers → refuse |
| E | `BackupReused` could mark fresh as reused | `BackupReused = 0` when all four created this run; `1` only when all four reused |
| F | Database name guard only | `@ExpectedServerName` **and** `@ExpectedDatabaseName`; both refuse `REPLACE_ME`; BIN2 match to `@@SERVERNAME` / `DB_NAME()` |
| R-A | UAT ticket capture before txn; errors swallowed into empty table | Ticket evidence built **inside** txn; missing `_migmeta_ticket_routing_20261204` → refuse; no empty stand-in |
| R-B | Tickets identified mainly by CreatedOn vs StartedAtUtc | Diff vs apply-time snap: NEW / AssigneeCode / SupportGroupId / BranchId / CompanyId / MULTI; holding table only; no ticket rewrite |
| R-C | Membership changes unreviewed | Pre-cutover `_bak_SupportGroupMember_20261204`; park ADDED/MODIFIED; restore from backup; exact six-column + rowcount match |
| R-D | Stale `_rb_*` holding tables reused | Existing holding tables must match freshly computed sets or THROW stale |
| R-E | Post-commit query failure could look like rollback | Inner TRY/CATCH after COMMIT; outer CATCH distinguishes REFUSED / ROLLED BACK / AFTER COMMIT |

### F1.2 finding (from F2 independent review) and resolution

| # | Defect after F1.1 | F1.2 correction |
| ---: | :--- | :--- |
| R-F | SupportMapping / SupportGroupMapping parked only Id-not-in-backup (ADDED); MODIFIED existing rows overwritten from backup without holding evidence | Park ADDED **and** MODIFIED (null-safe common-column compare) into `_rb_SupportMapping_20261204` / `_rb_SupportGroupMapping_20261204` **before** restore |
| R-G | SupportGroup had no `_rb_` holding table; live group edits overwritten silently | `_rb_SupportGroup_20261204` parks MODIFIED groups; ADDED groups still **refuse** (manual review; never silent delete) |
| R-H | `IsCompanyDefault` forced to 0 and `GroupMapping.ItemId` cleared / `Mapping.ModifiedByCode` cleared without capturing prior live values | Phase E force predicates include those rows in the park set; `SELECT l.*` retains Phase E columns on holding rows |
| R-I | Docs implied exact baseline schema restoration by default | Default rollback is **baseline-compatible** (BranchId/indexes/FKs/data); Phase E columns kept unless `@DropPhaseEColumns=1` |

### F1.3 finding and resolution (CompanyId-only drift)

| # | Defect after F1.2 | F1.3 correction |
| ---: | :--- | :--- |
| R-J | SupportMapping.CompanyId is Phase E (absent from `_bak_*`). Baseline-compatible rollback does **not** change CompanyId, so UAT CompanyId-only edits were invisible to park predicates that compared only bak columns / mutated Phase E fields | Apply records post-backfill `SupportMappingId` + `CompanyId` into `itsm._migmeta_supportmapping_company_20261204`. Rollback requires that snap, parks live rows whose CompanyId differs from snap into `_rb_SupportMapping_20261204` (full live row), and still does **not** rewrite CompanyId |

**Exact mechanism**

1. **Apply (inside txn, after CompanyId backfill + agent match validation):** create snap if absent and insert every mapping Id/CompanyId; if snap already exists, refuse when incomplete/divergent (never silently recreate). Re-validate snap vs live before COMMIT. Already-applied path requires the same snap match as a postcondition. Apply-time snap Id set equals the `_bak_SupportMapping` Id set.
2. **Rollback:** refuse if snap missing. Section 4.5 validates snap Id completeness **against `_bak_SupportMapping_20261204`** (every bak Id in snap; no unexpected snap Ids; no NULL CompanyId) — **not** against all current live rows, so UAT-created mappings are not refused and reach ADDED parking. SupportMapping park set = ADDED ∪ bak-column MODIFIED ∪ Phase E reset rows ∪ **CompanyId ≠ snap** (snap join on Id). Holding-table freshness compares all live columns (includes CompanyId). CompanyId is not rewritten. Tickets/approvals/audits untouched.

### F1.3.1 pre-review blocking defect (corrected)

| Defect | Correction |
| :--- | :--- |
| Section 4.5 used `FULL OUTER JOIN` of snap to **live** `MST_SupportMapping` and refused when `s.SupportMappingId IS NULL`, blocking rollback whenever UAT added a mapping | Validate snap against `_bak_SupportMapping_20261204` only; new live Ids proceed to existing ADDED park |

**Other ADDED-mapping guards reviewed:** `51021` still refuses only when a **bak** Id is missing live (deleted baseline) — does not block ADDED. SupportGroup `51020` still refuses ADDED groups (intentional). No other rollback guard was found that refuses new SupportMapping Ids before parking.

## 3. Transaction boundaries

### Apply

1. Outside txn: server+DB identity, maintenance flag, baseline table/column presence, pass-1 already-applied classify.
2. If already applied (all postconditions): **no** txn; post-commit verify only.
3. If partial Phase E markers: **THROW** (nothing changed).
4. Else: `BEGIN TRAN` → locks → pass-2 reclassify → data preconditions → backups (4) → ticket snap → index/FK inventory → schema/data work → pass-4 postconditions → `COMMIT` → informational verify.

### Rollback (F1.2)

1. Outside txn: server+DB identity, maintenance flag, evidence existence (`_bak_*` ×4 + `_migmeta_ticket_routing_20261204`), schema catalog guards (incl. BranchId INCLUDE/clustered blockers).
2. `BEGIN TRAN` → locks → data guards (incl. refuse ADDED SupportGroup) → ticket evidence + holding freshness → **park ADDED/MODIFIED Mapping, Group, GroupMapping, Member** (validate `_rb_*` vs fresh set) → delete ADDED mapping/group-mapping/member rows → restore from backup → force `IsCompanyDefault=0` / clear `ItemId` / clear Mapping `ModifiedByCode` → baseline-compatible schema → postconditions → `COMMIT` → informational verify.
3. Tickets / approvals / audits never updated. Backups / migmeta / `_rb_*` never dropped.

## 4. Backup, configuration park, and membership validation

| Artefact | Apply | Rollback |
| :--- | :--- | :--- |
| `_bak_SupportMapping/Group/GroupMapping/Member_20261204` | Create all four or reuse all four after full content compare | Required; refuse if missing |
| `_migmeta_ticket_routing_20261204` | Create or must match live at apply | Required for ticket evidence |
| `_migmeta_supportmapping_company_20261204` | Create after CompanyId backfill; refuse divergent reuse | Required; CompanyId-only park source |
| `_migmeta_run_20261204.BackupReused` | 0 fresh / 1 reused | N/A |
| `_rb_SupportMapping/Group/GroupMapping_20261204` | N/A | Park ADDED/MODIFIED (live Id + Phase E cols); stale refuse |
| `_rb_SupportGroupMember_20261204` | N/A | Park ADDED/MODIFIED; restore + exact six-column verify |
| Membership | Backed up; POST must equal backup | Park divergences; restore; verify SupportGroupId, EmployeeCode, IsTeamLeader, IsActive, CreatedOn, ModifiedOn |

### Schema rollback description (default)

Default rollback (`@DropPhaseEColumns = 0`) is **baseline-compatible**, not an exact baseline schema reconstruction:

- Restores BranchId NOT NULL, baseline indexes, and Branch FKs.
- Restores baseline routing **data** from `_bak_*`.
- Keeps Phase E-only columns (CompanyId / IsCompanyDefault / ItemId / CreatedByCode / ModifiedByCode) unless owner sets `@DropPhaseEColumns = 1`.

## 5. Ticket capture comparison (rollback)

Evidence set (static design — **not executed**):

- TicketId absent from `_migmeta_ticket_routing_20261204` → `NEW`
- AssigneeCode / SupportGroupId / BranchId / CompanyId differ → `ASSIGNEE` / `GROUP` / `BRANCH` / `COMPANY` / `MULTI`
- Written to `_rb_PhaseE_UatTickets_20261204` for manual compatibility review
- Snapshot tickets missing live → WARN only; not rewritten

## 6. Server / database guard behaviour

| Parameter | Behaviour |
| :--- | :--- |
| `@ExpectedServerName` | Must equal `@@SERVERNAME` (BIN2); `REPLACE_ME` refused |
| `@ExpectedDatabaseName` | Must equal `DB_NAME()` (BIN2); `REPLACE_ME` refused |
| `@ConfirmMaintenanceWindow` | Must be `1` |

## 7. Index and FK comparison (static)

### Apply postcondition indexes (`@IdxExpect`)

Agent mapping: ActiveParent / ActiveCategory / ActiveItem / Company / BranchId  
Group: OneActiveCompanyDefault / Company / BranchId  
Group mapping: ActiveParent / ActiveCategory / ActiveItem / Company / BranchId / ItemId  

Keys and normalised filter tokens checked. Legacy `IX_*_Company_Branch` must be absent after apply. Branch FKs: `BranchId`→`MST_Branch.Id` (single-column, enabled) on all three tables; Item FK on GroupMapping.

### Rollback postcondition indexes

`IX_BranchId` ×3, `IX_*_Company_Branch` ×2, R6 `UIX_*` with **BranchId in keys** and ItemId forbidden in filter tokens. Branch FKs must be enabled and trusted.

### Drop rule (both scripts)

BranchId KEY (`is_included_column = 0`) on non-PK non-unique-constraint nonclustered indexes only. INCLUDE-only BranchId → refuse (cannot ALTER safely without dropping INCLUDE indexes, which is disallowed).

## 8. Static validation performed

| Check | Result |
| :--- | :--- |
| Executable `GO` separators | **0** in both scripts |
| `SET XACT_ABORT ON` | Present (both) |
| Single `BEGIN TRAN` / `COMMIT` | Present; CATCH rolls back only if `@@TRANCOUNT > 0` and not already committed |
| Post-commit errors ≠ “rolled back” | Confirmed (inner CATCH + `@committed` / `@rolledBack` messaging) |
| Server + DB guards | Confirmed |
| Backup full compare + partial refuse | Confirmed |
| KEY vs INCLUDE index drop | Confirmed |
| Membership backup + rollback restore | Confirmed |
| Ticket snap-based holding evidence | Confirmed |
| F1.2 Mapping/Group/GroupMapping ADDED+MODIFIED park | Confirmed (static) |
| F1.2 `_rb_SupportGroup` + Phase E reset capture | Confirmed (static) |
| F1.3 CompanyId snap capture + already-applied require | Confirmed (static) |
| F1.3 rollback CompanyId-only park; CompanyId not rewritten | Confirmed (static) |
| Executable `GO` | **0** (re-checked F1.3) |
| SQL Server execution / parse | **Not performed** (forbidden) |
| Runtime apply/rollback test | **Not performed** |

## 9. Remaining limitations / residual risks

1. No live SQL parse, plan check, or appsuat execution.
2. Fingerprint DECLAREs remain the 04-Dec-2026 quoted snapshot; operator must refresh before apply (F2 fresh read matched; recheck immediately before apply).
3. Filter-definition matching uses tokenised/normalised strings; version-specific `filter_definition` formatting is a residual risk mitigated by key-column + uniqueness + `has_filter` checks.
4. Tickets are not locked during apply; concurrent ticket routing changes fail the final postcondition and roll back — requires quiet window (`@ConfirmMaintenanceWindow`).
5. Rollback re-run after success refuses stale `_rb_*` until DBA renames/reviews them.
6. `@DropPhaseEColumns` defaults to 0; column drop is owner-gated and untested at runtime.
7. Dynamic SQL paths reviewed statically only.
8. Databases already migrated with F1.1/F1.2 apply **without** `_migmeta_supportmapping_company_20261204` cannot use F1.3 rollback until DBA reconstructs that snap under owner approval (script will not fabricate it). Fresh F1.3 apply creates it.
9. CompanyId snap is a point-in-time post-backfill image; later legitimate CompanyId corrections during UAT are parked on rollback but left in place on live tables (baseline-compatible path does not revert CompanyId).

### DBA prerequisites (unchanged + F1.3)

1. Set `@ExpectedServerName`, `@ExpectedDatabaseName`, `@ConfirmMaintenanceWindow=1`.
2. Platform backup + recovery confirmation; IIS quiet window (F2 pending gates).
3. Apply **only** the DBA script (no EF on same DB).
4. Preserve `_bak_*`, `_migmeta_*` (incl. CompanyId snap), and `_rb_*` until UAT acceptance.
5. If rolling back a pre-F1.3 apply, stop and obtain owner direction for snap reconstruction — do not invent rows.

## 10. GO / NO-GO recommendation

**Static GO for artefact readiness** — apply and rollback scripts address the F1.1 + F1.2 + F1.3 defect lists under static review.

**Runtime NO-GO** — database execution, IIS deploy, live UAT tickets, and production access remain **unauthorised**. F2 CONDITIONAL GO and its operator-owned gates still apply.

## 11. Confirmation

No database connection, SQL execution, IIS deployment, live ticket creation, production access, git stage, or git commit was performed in Phase F1.3.
