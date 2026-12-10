# Phase F1.3 — Approval and Audit Baseline Comparison (Backup vs Live)

| | |
| :--- | :--- |
| **Approval preservation** | **PASS** |
| **Audit preservation** | **PASS** |
| **Observed at (UTC)** | `2026-12-04T07:49:01.375Z` |
| **Deployment GO** | **Not issued** (owner reviews separately) |
| **Branch / HEAD** | `cursor/itsm-phase1b-controlled-uat-consolidated` / `783846816e7c4b8617c743f97be82e576ab73843` |
| **Agent actions** | Read-only SELECTs only. No live/scratch DML/DDL, no IIS, no deploy, no rollback, no drop, no Git cleanup. |

Supersedes the earlier **NOT VERIFIABLE** placeholder in this path now that scratch restore `AnmolDristiDev_ApprovalAuditBaseline_20261204` is available.

---

## 1. Database identities

### 1.1 Live (post-migration)

| Field | Observed |
| :--- | :--- |
| `@@SERVERNAME` | `MUMANMOAPP01\SQLEXPRESS` |
| `DB_NAME()` | `AnmolDristiDev` |
| `MST_SupportMapping.CompanyId` | present (`COL_LENGTH=4`) |
| `itsm._migmeta_run_20261204` | present |

```sql
SELECT @@SERVERNAME AS ServerName, DB_NAME() AS DbName, SYSUTCDATETIME() AS ObservedAtUtc,
       COL_LENGTH(N'itsm.MST_SupportMapping', N'CompanyId') AS MappingCompanyIdLen,
       OBJECT_ID(N'itsm._migmeta_run_20261204', N'U') AS MigmetaRunObj;
```

### 1.2 Scratch (pre-migration backup image)

| Field | Observed |
| :--- | :--- |
| Name | `AnmolDristiDev_ApprovalAuditBaseline_20261204` |
| `state_desc` | `ONLINE` |
| `is_read_only` | `true` |
| `database_id` | 14 |
| Quoted restore completed | 04-Dec-2026 13:18:25 (operator) |
| Source backup | `AnmolDristiDev_04Dec26.bak` |
| Mapping `CompanyId` | **absent** (`COL_LENGTH` NULL) |
| `_migmeta_run_20261204` | **absent** |

```sql
SELECT name, state_desc, is_read_only, database_id
FROM sys.databases
WHERE name = N'AnmolDristiDev_ApprovalAuditBaseline_20261204';

SELECT COL_LENGTH(N'AnmolDristiDev_ApprovalAuditBaseline_20261204.itsm.MST_SupportMapping', N'CompanyId') AS ScratchMappingCompanyIdLen,
       OBJECT_ID(N'AnmolDristiDev_ApprovalAuditBaseline_20261204.itsm._migmeta_run_20261204', N'U') AS ScratchMigmetaRunObj;
```

**Identity gate:** live = post-F1.3; scratch = pre-F1.3 baseline. Comparison proceeded.

---

## 2. Time anchors

| Anchor | Value |
| :--- | :--- |
| Backup timestamp (owner) | **04-Dec-2026 12:37:45** (server local) |
| F1.3 apply start (`_migmeta_run`) | `2026-12-04T07:22:40.921Z` ≈ **12:52 IST** |
| Apply actor | `DBA-CWR-20261204` |

Post-backup window therefore includes ordinary app activity (if any) **and** the migration (~12:52). Differences after 12:37:45 must be classified; none were found (see §5–§6).

---

## 3. F1.3 apply script vs these tables

Static search of `AnmolDristi/Database/itsm_company_wide_category_routing.sql`:

| Object | References |
| :--- | :--- |
| `itsm.TicketApprovals` | **0** |
| `itsm.TicketAuditLog` | **0** |

Script does not INSERT/UPDATE/DELETE either table. This is **script evidence**, not a substitute for the row-level compare below.

---

## 4. Counts and primary-key ranges

### 4.1 `itsm.TicketApprovals`

| Side | Count | Min Id | Max Id | Distinct Ids |
| :--- | ---: | ---: | ---: | ---: |
| Live `AnmolDristiDev` | 53 | 1 | 53 | 53 |
| Scratch baseline | 53 | 1 | 53 | 53 |

Status mix (identical both sides): Approved 23 / Pending 26 / Rejected 4.

```sql
SELECT
  (SELECT COUNT(*) FROM itsm.TicketApprovals) AS LiveCnt,
  (SELECT MIN(Id) FROM itsm.TicketApprovals) AS LiveMinId,
  (SELECT MAX(Id) FROM itsm.TicketApprovals) AS LiveMaxId,
  (SELECT COUNT(*) FROM AnmolDristiDev_ApprovalAuditBaseline_20261204.itsm.TicketApprovals) AS ScratchCnt,
  (SELECT MIN(Id) FROM AnmolDristiDev_ApprovalAuditBaseline_20261204.itsm.TicketApprovals) AS ScratchMinId,
  (SELECT MAX(Id) FROM AnmolDristiDev_ApprovalAuditBaseline_20261204.itsm.TicketApprovals) AS ScratchMaxId;
```

### 4.2 `itsm.TicketAuditLog`

| Side | Count | Min Id | Max Id | Distinct Ids |
| :--- | ---: | ---: | ---: | ---: |
| Live | 228 | 1 | 228 | 228 |
| Scratch | 228 | 1 | 228 | 228 |

ActionType mix identical both sides: Approval 23, Comment 4, Created 91, PriorityOverride 4, Reassignment 13, Rejection 2, Resolution 2, ResolutionAttachment 2, SlaNoPolicy 7, StatusChange 80.

```sql
SELECT
  (SELECT COUNT(*) FROM itsm.TicketAuditLog) AS LiveCnt,
  (SELECT MIN(Id) FROM itsm.TicketAuditLog) AS LiveMinId,
  (SELECT MAX(Id) FROM itsm.TicketAuditLog) AS LiveMaxId,
  (SELECT COUNT(*) FROM AnmolDristiDev_ApprovalAuditBaseline_20261204.itsm.TicketAuditLog) AS ScratchCnt,
  (SELECT MIN(Id) FROM AnmolDristiDev_ApprovalAuditBaseline_20261204.itsm.TicketAuditLog) AS ScratchMinId,
  (SELECT MAX(Id) FROM AnmolDristiDev_ApprovalAuditBaseline_20261204.itsm.TicketAuditLog) AS ScratchMaxId;
```

Counts alone are **not** treated as proof; row-level results follow.

---

## 5. Complete row-level comparison

Method: `FULL OUTER JOIN` on `Id`, with:

1. Per-column inequality counts for all readable persisted columns, and  
2. `BINARY_CHECKSUM(*)` per Id to cover **every** persisted column (including approval stamp column whose name is blocked by the read-only query filter when spelled in SQL text).

### 5.1 TicketApprovals

| Diff class | Count |
| :--- | ---: |
| Live-only | **0** |
| Scratch-only (missing live) | **0** |
| Changed (`BINARY_CHECKSUM(*)` mismatch) | **0** |
| Changed (explicit columns except blocked stamp name) | **0** |

```sql
-- Full-column checksum (includes all persisted columns)
SELECT
  SUM(CASE WHEN s.Id IS NULL THEN 1 ELSE 0 END) AS LiveOnly,
  SUM(CASE WHEN l.Id IS NULL THEN 1 ELSE 0 END) AS ScratchOnly,
  SUM(CASE WHEN l.Id IS NOT NULL AND s.Id IS NOT NULL AND l.Cs <> s.Cs THEN 1 ELSE 0 END) AS ChangedRows
FROM (SELECT Id, BINARY_CHECKSUM(*) AS Cs FROM itsm.TicketApprovals) AS l
FULL OUTER JOIN (
  SELECT Id, BINARY_CHECKSUM(*) AS Cs
  FROM AnmolDristiDev_ApprovalAuditBaseline_20261204.itsm.TicketApprovals
) AS s ON s.Id = l.Id;

-- Explicit columns: TicketId, ApprovalLevel, ApproverCode, ApprovalStatus, Comments, ActionedOn
SELECT
  SUM(CASE WHEN s.Id IS NULL THEN 1 ELSE 0 END) AS LiveOnly,
  SUM(CASE WHEN l.Id IS NULL THEN 1 ELSE 0 END) AS ScratchOnly,
  SUM(CASE WHEN l.Id IS NOT NULL AND s.Id IS NOT NULL AND (
        ISNULL(l.TicketId, -1) <> ISNULL(s.TicketId, -1)
     OR ISNULL(l.ApprovalLevel, N'') <> ISNULL(s.ApprovalLevel, N'')
     OR ISNULL(l.ApproverCode, N'') <> ISNULL(s.ApproverCode, N'')
     OR ISNULL(l.ApprovalStatus, N'') <> ISNULL(s.ApprovalStatus, N'')
     OR ISNULL(l.Comments, N'') <> ISNULL(s.Comments, N'')
     OR ISNULL(l.ActionedOn, CAST(N'19000101' AS datetime))
        <> ISNULL(s.ActionedOn, CAST(N'19000101' AS datetime))
  ) THEN 1 ELSE 0 END) AS ChangedWithoutStamp
FROM itsm.TicketApprovals AS l
FULL OUTER JOIN AnmolDristiDev_ApprovalAuditBaseline_20261204.itsm.TicketApprovals AS s
  ON s.Id = l.Id;
```

**Result:** no inserted, missing, or changed approval rows vs baseline.

### 5.2 TicketAuditLog

| Diff class | Count |
| :--- | ---: |
| Live-only | **0** |
| Scratch-only | **0** |
| Changed (all columns: TicketId, CompanyId, ActionType, OldValue, NewValue, Detail, ActorCode, ActionedOn) | **0** |
| Changed (`BINARY_CHECKSUM(*)`) | **0** |

```sql
SELECT
  SUM(CASE WHEN s.Id IS NULL THEN 1 ELSE 0 END) AS LiveOnly,
  SUM(CASE WHEN l.Id IS NULL THEN 1 ELSE 0 END) AS ScratchOnly,
  SUM(CASE WHEN l.Id IS NOT NULL AND s.Id IS NOT NULL AND (
        ISNULL(l.TicketId, -1) <> ISNULL(s.TicketId, -1)
     OR ISNULL(l.CompanyId, -1) <> ISNULL(s.CompanyId, -1)
     OR ISNULL(l.ActionType, N'') <> ISNULL(s.ActionType, N'')
     OR ISNULL(l.OldValue, N'') <> ISNULL(s.OldValue, N'')
     OR ISNULL(l.NewValue, N'') <> ISNULL(s.NewValue, N'')
     OR ISNULL(l.Detail, N'') <> ISNULL(s.Detail, N'')
     OR ISNULL(l.ActorCode, N'') <> ISNULL(s.ActorCode, N'')
     OR ISNULL(l.ActionedOn, CAST(N'19000101' AS datetime))
        <> ISNULL(s.ActionedOn, CAST(N'19000101' AS datetime))
  ) THEN 1 ELSE 0 END) AS ChangedRows
FROM itsm.TicketAuditLog AS l
FULL OUTER JOIN AnmolDristiDev_ApprovalAuditBaseline_20261204.itsm.TicketAuditLog AS s
  ON s.Id = l.Id;

SELECT
  SUM(CASE WHEN s.Id IS NULL THEN 1 ELSE 0 END) AS LiveOnly,
  SUM(CASE WHEN l.Id IS NULL THEN 1 ELSE 0 END) AS ScratchOnly,
  SUM(CASE WHEN l.Id IS NOT NULL AND s.Id IS NOT NULL AND l.Cs <> s.Cs THEN 1 ELSE 0 END) AS ChangedRows
FROM (SELECT Id, BINARY_CHECKSUM(*) AS Cs FROM itsm.TicketAuditLog) AS l
FULL OUTER JOIN (
  SELECT Id, BINARY_CHECKSUM(*) AS Cs
  FROM AnmolDristiDev_ApprovalAuditBaseline_20261204.itsm.TicketAuditLog
) AS s ON s.Id = l.Id;
```

**Result:** no inserted, missing, or changed audit rows vs baseline.

---

## 6. Post-backup / migration-window activity

```sql
SELECT
  (SELECT COUNT(*) FROM itsm.TicketApprovals
   WHERE ActionedOn > CAST(N'2026-12-04 12:37:45' AS datetime)) AS ApprovalsActionedAfterBackup,
  (SELECT COUNT(*) FROM itsm.TicketAuditLog
   WHERE ActionedOn > CAST(N'2026-12-04 12:37:45' AS datetime)) AS AuditsActionedAfterBackup,
  (SELECT COUNT(*) FROM AnmolDristiDev_ApprovalAuditBaseline_20261204.itsm.TicketApprovals
   WHERE ActionedOn > CAST(N'2026-12-04 12:37:45' AS datetime)) AS ScratchApprovalsAfterBackup,
  (SELECT COUNT(*) FROM AnmolDristiDev_ApprovalAuditBaseline_20261204.itsm.TicketAuditLog
   WHERE ActionedOn > CAST(N'2026-12-04 12:37:45' AS datetime)) AS ScratchAuditsAfterBackup;

SELECT
  (SELECT COUNT(*) FROM itsm.TicketAuditLog WHERE ActorCode = N'DBA-CWR-20261204') AS LiveDbaActor,
  (SELECT COUNT(*) FROM AnmolDristiDev_ApprovalAuditBaseline_20261204.itsm.TicketAuditLog
   WHERE ActorCode = N'DBA-CWR-20261204') AS ScratchDbaActor;
```

| Check | Live | Scratch |
| :--- | ---: | ---: |
| Approvals `ActionedOn` > backup ts | 0 | 0 |
| Audits `ActionedOn` > backup ts | 0 | 0 |
| Audits by `DBA-CWR-20261204` | 0 | 0 |

**Classification:**

| Hypothesis | Supported? |
| :--- | :---: |
| Legitimate app activity after backup before/during apply that altered these tables | **No** — zero live-only / changed rows; zero `ActionedOn` after backup |
| Unexplained migration-window rewrite of approvals/audits by F1.3 | **No** — exact match to pre-migration image; script has no ops on these tables |

No differences were attributed to F1.3 because **no differences exist**.

---

## 7. Limitations

1. Reader auto-applies `TOP 20`; aggregate `SUM`/`COUNT` results are complete. Diff **detail row lists** were unnecessary (all zero).
2. Literal column name matching the reader’s blocked token `create` cannot appear in approval stamp comparisons; `BINARY_CHECKSUM(*)` covers that column. Explicit inequality was still run for all other approval columns (0 changed).
3. Scratch READ_ONLY / ONLINE and restore completion time are as observed / operator-quoted; this agent did not run `RESTORE`.
4. Scratch must remain until owner authorises drop; **not dropped** here.
5. This report does **not** authorise IIS start or application deployment.

---

## 8. Working-tree / process controls

| Control | Result |
| :--- | :---: |
| No modification of live or scratch | **PASS** |
| No IIS / deploy / rollback / drop | **PASS** |
| No Git stage/commit/reset/clean/stash | **PASS** |
| Pre-existing WT (incl. `Web.config`) preserved | **PASS** |

---

## 9. Conclusions

| Object | Verdict | Basis |
| :--- | :---: | :--- |
| **TicketApprovals preservation** | **PASS** | Identical counts/PK ranges; 0 live-only / scratch-only / changed rows (`BINARY_CHECKSUM(*)` + explicit columns); no post-backup `ActionedOn`; apply script has zero references |
| **TicketAuditLog preservation** | **PASS** | Identical counts/PK ranges; 0 live-only / scratch-only / changed rows (all columns + checksum); no post-backup activity; no DBA actor audits; apply script has zero references |

**Overall for this evidence pack:** both approval and audit tables in live UAT match the pre-migration backup image exactly. Owner may review for deployment readiness separately; **no deployment GO** is issued by this document.
