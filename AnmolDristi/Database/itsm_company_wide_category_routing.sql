-- =============================================================================
-- When: 2026-12-04 (Phase F1.3 corrective)
-- Why:  Phase E company-wide category routing for ITSM IR/SR UAT readiness.
--       F1.3 adds apply-time SupportMapping CompanyId evidence
--       (itsm._migmeta_supportmapping_company_20261204) so rollback can park
--       CompanyId-only drift. Retains F1.1 safeguards: strict already-applied
--       detection, refusal of partial schema, server + database identity
--       guards, locks before data preconditions, full backup content compare
--       (incl. SupportGroupMember), BranchId KEY-only index drops, and
--       post-COMMIT verification that cannot be mistaken for a rollback.
-- What: Atomic schema + data migration companion (DBA path).
--       NOT executed by the agent. appsuat DBA path only.
-- Branch/Baseline (carried unchanged from the F1 header; NOT re-verified here):
--       Branch   cursor/itsm-phase1b-controlled-uat-consolidated
--       Baseline 783846816e7c4b8617c743f97be82e576ab73843
-- Target site: appsuat.anmolindustries.com
-- =============================================================================
--
-- OPERATOR MUST SET BOTH @ExpectedServerName AND @ExpectedDatabaseName below to
-- the approved UAT values (exact @@SERVERNAME and exact DB_NAME(); binary,
-- case-sensitive comparison). Leaving either as REPLACE_ME forces a refuse.
--
-- Approved migration path for appsuat: THIS SCRIPT ONLY.
--   * Do NOT run EF Update-Database for 202612041200000_CompanyWideCategoryRouting
--     against the same database.
--   * Do NOT fabricate itsm.__MigrationHistory rows.
--   * AutomaticMigrationsEnabled = false; app startup does not auto-migrate.
--
-- Explicitly NOT done by this script:
--   * No IT HOD / IsCompanyDefault = 1 group is created or activated
--   * No Pan India Group Id 2 change
--   * No ticket / approval / audit rewrite
--   * No employee account change
--
-- Run outcomes (exactly one):
--   A. FRESH APPLY     schema is pure baseline; migration runs in one txn.
--   B. ALREADY APPLIED every postcondition below holds; no change is made and
--                      no transaction is opened; only the verification
--                      result sets are emitted.
--   C. REFUSE          anything else, including a PARTIAL Phase E schema
--                      (some Phase E columns/indexes present but not every
--                      postcondition). Nothing is changed.
--
-- Transaction model:
--   Single batch (no GO). SET XACT_ABORT ON. ONE BEGIN TRANSACTION and ONE
--   COMMIT. Any failure before COMMIT rolls the entire transaction back
--   (including backup/_migmeta tables created in it). Post-COMMIT verification
--   queries run in their own TRY/CATCH and can only print a warning; they never
--   claim a rollback.
--
-- Single-batch implementation notes (read before editing):
--   * Statements that name columns added by this migration (Mapping.CompanyId,
--     Group.IsCompanyDefault, GroupMapping.ItemId, *.CreatedByCode/ModifiedByCode)
--     are dynamic SQL on purpose. A static reference would fail batch compile on
--     a baseline database.
--   * The state_check label below is a re-entrant check block selected by
--     @pass: 1 = classify before any lock, 2 = re-classify after locks,
--     3 = backup content validation, 4 = final postconditions before COMMIT.
--     Passes 1 and 4 evaluate the SAME already-applied condition set, so
--     detection and postconditions cannot drift apart.
--   * ALTER COLUMN BranchId NULL cannot succeed while BranchId is an INCLUDED
--     column of an index. This script must not drop such indexes (owner rule),
--     so it REFUSES in that case (error 50024) instead of guessing.
--   * Ticket rows are not locked (would stall the live app). A ticket change
--     between the snapshot and the final check fails the final check and rolls
--     back; re-run in a quiet window.
--   * After CompanyId backfill, the script records every SupportMapping Id and
--     CompanyId into itsm._migmeta_supportmapping_company_20261204 (apply-time
--     Id set = then-live mappings, which equals the _bak_* Id set). Missing or
--     divergent evidence is refused (never silently recreated) on already-
--     applied runs and before COMMIT. Rollback validates that snap against
--     _bak_SupportMapping so UAT-added mappings can still be parked as ADDED.
-- =============================================================================

SET NOCOUNT ON;
SET XACT_ABORT ON;
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET NUMERIC_ROUNDABORT OFF;

IF @@TRANCOUNT > 0
BEGIN
    RAISERROR(N'Phase F1.1 refuse: run this script on a connection with no open transaction. Nothing changed.', 16, 1);
    RETURN;
END;

/* ========== OPERATOR PARAMETERS (edit before cutover) ========== */
DECLARE @ExpectedServerName SYSNAME = N'REPLACE_ME';   -- exact @@SERVERNAME
DECLARE @ExpectedDatabaseName SYSNAME = N'REPLACE_ME'; -- exact DB_NAME()
DECLARE @ConfirmMaintenanceWindow BIT = 0;             -- must be 1; approved quiet window only
DECLARE @ActorCode NVARCHAR(50) = N'DBA-CWR-20261204';

-- Declared pre-cutover fingerprint (04-Dec-2026 UAT snapshot). Refresh from the
-- fresh pre-cutover checklist before apply; mismatch hard-stops.
DECLARE @ExpectedMappingCount INT = 8;
DECLARE @ExpectedActiveBranchDefaultCount INT = 2;
DECLARE @ExpectedGroupCount INT = 2;
DECLARE @ExpectedGroupMappingCount INT = 1;
DECLARE @ExpectedCompanyId INT = 1094;
DECLARE @ExpectedGroup1Id INT = 1;
DECLARE @ExpectedGroup2Id INT = 2;
DECLARE @ExpectedServerCategoryId INT = 6;
DECLARE @ExpectedServerMappingId INT = 1;
DECLARE @ExpectedBranchDefaultId1 INT = 1;
DECLARE @ExpectedBranchDefaultCode1 NVARCHAR(50) = N'B0704';
DECLARE @ExpectedBranchDefaultId2 INT = 4;
DECLARE @ExpectedBranchDefaultCode2 NVARCHAR(50) = N'AHO085';

/* ========== WORKING VARIABLES (do not edit) ========== */
DECLARE @committed BIT = 0;
DECLARE @alreadyApplied BIT = 0;
DECLARE @pass INT = 0;
DECLARE @markerCount INT = 0;
DECLARE @fail NVARCHAR(500) = NULL;
DECLARE @sql NVARCHAR(MAX);
DECLARE @msg NVARCHAR(2048);
DECLARE @n INT;
DECLARE @deactivatedCount INT = NULL;
DECLARE @bakPreExisting INT = 0;
DECLARE @backupCreatedThisRun BIT = 0;
DECLARE @runNotes NVARCHAR(400);
DECLARE @tbl SYSNAME;
DECLARE @bdFilter NVARCHAR(200);
DECLARE @bdNotFilter NVARCHAR(200);
DECLARE @g2Filter NVARCHAR(200);

DECLARE @err NVARCHAR(2048);
DECLARE @errNumber INT;

-- backup compare engine
DECLARE @cmpPhase VARCHAR(10);
DECLARE @jobId INT;
DECLARE @label NVARCHAR(100);
DECLARE @live NVARCHAR(128);
DECLARE @bak NVARCHAR(128);
DECLARE @flt NVARCHAR(200);
DECLARE @colExpr NVARCHAR(MAX);
DECLARE @diff INT;
DECLARE @colGap INT;

DECLARE @CmpJob TABLE (
    JobId INT NOT NULL PRIMARY KEY,
    Phase VARCHAR(10) NOT NULL,      -- PRE | APPLIED | POST
    Label NVARCHAR(100) NOT NULL,
    LiveObj NVARCHAR(128) NOT NULL,
    BakObj NVARCHAR(128) NOT NULL,
    FilterSql NVARCHAR(200) NOT NULL,
    ExcludeCols NVARCHAR(200) NOT NULL,
    ColExpr NVARCHAR(MAX) NULL
);

-- Expected Phase E index definitions (filter tokens are stored normalised:
-- brackets, parentheses and spaces removed).
DECLARE @IdxExpect TABLE (
    TableName SYSNAME NOT NULL,
    IndexName SYSNAME NOT NULL,
    IsUnique BIT NOT NULL,
    HasFilter BIT NOT NULL,
    KeyCols NVARCHAR(400) NOT NULL,
    Tok1 NVARCHAR(100) NULL,
    Tok2 NVARCHAR(100) NULL,
    Tok3 NVARCHAR(100) NULL,
    Tok4 NVARCHAR(100) NULL
);

DECLARE @IdxLive TABLE (
    TableName SYSNAME NOT NULL,
    IndexName SYSNAME NOT NULL,
    IsUnique BIT NOT NULL,
    HasFilter BIT NOT NULL,
    IsDisabled BIT NOT NULL,
    KeyCols NVARCHAR(MAX) NULL,
    FilterNorm NVARCHAR(MAX) NULL
);

INSERT INTO @IdxExpect (TableName, IndexName, IsUnique, HasFilter, KeyCols, Tok1, Tok2, Tok3, Tok4)
VALUES
 (N'MST_SupportMapping',      N'UIX_MST_SupportMapping_ActiveParent',   1, 1, N'CompanyId,CategoryId',
    N'IsActive=1', N'SubCategoryIdISNULL', N'ItemIdISNULL', N'CategoryIdISNOTNULL'),
 (N'MST_SupportMapping',      N'UIX_MST_SupportMapping_ActiveCategory', 1, 1, N'CompanyId,CategoryId,SubCategoryId',
    N'IsActive=1', N'SubCategoryIdISNOTNULL', N'ItemIdISNULL', NULL),
 (N'MST_SupportMapping',      N'UIX_MST_SupportMapping_ActiveItem',     1, 1, N'CompanyId,CategoryId,SubCategoryId,ItemId',
    N'IsActive=1', N'ItemIdISNOTNULL', NULL, NULL),
 (N'MST_SupportMapping',      N'IX_MST_SupportMapping_Company',         0, 0, N'CompanyId', NULL, NULL, NULL, NULL),
 (N'MST_SupportMapping',      N'IX_BranchId',                           0, 0, N'BranchId', NULL, NULL, NULL, NULL),
 (N'MST_SupportGroup',        N'UIX_MST_SupportGroup_OneActiveCompanyDefault', 1, 1, N'CompanyId',
    N'IsActive=1', N'IsCompanyDefault=1', NULL, NULL),
 (N'MST_SupportGroup',        N'IX_MST_SupportGroup_Company',           0, 0, N'CompanyId', NULL, NULL, NULL, NULL),
 (N'MST_SupportGroup',        N'IX_BranchId',                           0, 0, N'BranchId', NULL, NULL, NULL, NULL),
 (N'MST_SupportGroupMapping', N'UIX_MST_SupportGroupMapping_ActiveParent',   1, 1, N'CompanyId,CategoryId',
    N'IsActive=1', N'SubCategoryIdISNULL', N'ItemIdISNULL', NULL),
 (N'MST_SupportGroupMapping', N'UIX_MST_SupportGroupMapping_ActiveCategory', 1, 1, N'CompanyId,CategoryId,SubCategoryId',
    N'IsActive=1', N'SubCategoryIdISNOTNULL', N'ItemIdISNULL', NULL),
 (N'MST_SupportGroupMapping', N'UIX_MST_SupportGroupMapping_ActiveItem',     1, 1, N'CompanyId,CategoryId,SubCategoryId,ItemId',
    N'IsActive=1', N'ItemIdISNOTNULL', NULL, NULL),
 (N'MST_SupportGroupMapping', N'IX_MST_SupportGroupMapping_Company',    0, 0, N'CompanyId', NULL, NULL, NULL, NULL),
 (N'MST_SupportGroupMapping', N'IX_BranchId',                           0, 0, N'BranchId', NULL, NULL, NULL, NULL),
 (N'MST_SupportGroupMapping', N'IX_ItemId',                             0, 0, N'ItemId', NULL, NULL, NULL, NULL);

-- Backup-compare jobs. PRE = validate/copy-check backups against live baseline.
-- APPLIED = already-applied check (Group 2 vs backup, only if backup exists).
-- POST = nothing unintended changed (compared to backup, common columns only).
SET @bdFilter = N'Id IN (' + CAST(@ExpectedBranchDefaultId1 AS NVARCHAR(12)) + N',' + CAST(@ExpectedBranchDefaultId2 AS NVARCHAR(12)) + N')';
SET @bdNotFilter = N'Id NOT IN (' + CAST(@ExpectedBranchDefaultId1 AS NVARCHAR(12)) + N',' + CAST(@ExpectedBranchDefaultId2 AS NVARCHAR(12)) + N')';
SET @g2Filter = N'Id = ' + CAST(@ExpectedGroup2Id AS NVARCHAR(12));

INSERT INTO @CmpJob (JobId, Phase, Label, LiveObj, BakObj, FilterSql, ExcludeCols)
VALUES
 (1,  'PRE',     N'SupportMapping (all rows)',      N'itsm.MST_SupportMapping',      N'itsm._bak_SupportMapping_20261204',      N'1 = 1', N''),
 (2,  'PRE',     N'SupportGroup (all rows)',        N'itsm.MST_SupportGroup',        N'itsm._bak_SupportGroup_20261204',        N'1 = 1', N''),
 (3,  'PRE',     N'SupportGroupMapping (all rows)', N'itsm.MST_SupportGroupMapping', N'itsm._bak_SupportGroupMapping_20261204', N'1 = 1', N''),
 (4,  'PRE',     N'SupportGroupMember (all rows)',  N'itsm.MST_SupportGroupMember',  N'itsm._bak_SupportGroupMember_20261204',  N'1 = 1', N''),
 (5,  'APPLIED', N'SupportGroup Id 2 (Pan India)',  N'itsm.MST_SupportGroup',        N'itsm._bak_SupportGroup_20261204',        @g2Filter, N''),
 (6,  'POST',    N'SupportMapping (rows other than the two deactivated defaults)', N'itsm.MST_SupportMapping', N'itsm._bak_SupportMapping_20261204', @bdNotFilter, N''),
 (7,  'POST',    N'SupportMapping (two deactivated defaults, excluding IsActive/ModifiedOn)', N'itsm.MST_SupportMapping', N'itsm._bak_SupportMapping_20261204', @bdFilter, N'IsActive,ModifiedOn'),
 (8,  'POST',    N'SupportGroup (all rows)',        N'itsm.MST_SupportGroup',        N'itsm._bak_SupportGroup_20261204',        N'1 = 1', N''),
 (9,  'POST',    N'SupportGroupMapping (all rows)', N'itsm.MST_SupportGroupMapping', N'itsm._bak_SupportGroupMapping_20261204', N'1 = 1', N''),
 (10, 'POST',    N'SupportGroupMember (all rows)',  N'itsm.MST_SupportGroupMember',  N'itsm._bak_SupportGroupMember_20261204',  N'1 = 1', N'');

BEGIN TRY
    /* ================================================================== */
    /* 1. Identity guards + baseline presence (outside any transaction)   */
    /* ================================================================== */
    IF @ExpectedServerName IS NULL
       OR LTRIM(RTRIM(@ExpectedServerName)) = N''
       OR CHARINDEX(N'REPLACE_ME', @ExpectedServerName) > 0
    BEGIN
        THROW 50001, N'Phase F1.1 refuse: set @ExpectedServerName to the exact approved @@SERVERNAME before running (REPLACE_ME is not accepted).', 1;
    END;

    IF @ExpectedDatabaseName IS NULL
       OR LTRIM(RTRIM(@ExpectedDatabaseName)) = N''
       OR CHARINDEX(N'REPLACE_ME', @ExpectedDatabaseName) > 0
    BEGIN
        THROW 50003, N'Phase F1.1 refuse: set @ExpectedDatabaseName to the exact approved DB_NAME() before running (REPLACE_ME is not accepted).', 1;
    END;

    IF ISNULL(@@SERVERNAME, N'') COLLATE Latin1_General_BIN2 <> @ExpectedServerName COLLATE Latin1_General_BIN2
    BEGIN
        SET @msg = N'Phase F1.1 refuse: @@SERVERNAME=[' + ISNULL(@@SERVERNAME, N'<NULL>')
                 + N'] does not match @ExpectedServerName=[' + @ExpectedServerName + N']. Nothing changed.';
        THROW 50002, @msg, 1;
    END;

    IF ISNULL(DB_NAME(), N'') COLLATE Latin1_General_BIN2 <> @ExpectedDatabaseName COLLATE Latin1_General_BIN2
    BEGIN
        SET @msg = N'Phase F1.1 refuse: DB_NAME()=[' + ISNULL(DB_NAME(), N'<NULL>')
                 + N'] does not match @ExpectedDatabaseName=[' + @ExpectedDatabaseName + N']. Nothing changed.';
        THROW 50004, @msg, 1;
    END;

    IF ISNULL(@ConfirmMaintenanceWindow, 0) <> 1
        THROW 50005, N'Phase F1.1 refuse: @ConfirmMaintenanceWindow must be set to 1. Run only inside the approved quiet/maintenance window. Nothing changed.', 1;

    PRINT N'Phase F1.1: identity guards passed. Server=[' + @@SERVERNAME + N'] Database=[' + DB_NAME() + N'].';

    IF OBJECT_ID(N'itsm.MST_SupportMapping', N'U') IS NULL
       OR OBJECT_ID(N'itsm.MST_SupportGroup', N'U') IS NULL
       OR OBJECT_ID(N'itsm.MST_SupportGroupMapping', N'U') IS NULL
       OR OBJECT_ID(N'itsm.MST_SupportGroupMember', N'U') IS NULL
       OR OBJECT_ID(N'itsm.MST_Item', N'U') IS NULL
       OR OBJECT_ID(N'itsm.Tickets', N'U') IS NULL
       OR OBJECT_ID(N'dbo.MST_UserMaster', N'U') IS NULL
       OR OBJECT_ID(N'dbo.MST_Branch', N'U') IS NULL
    BEGIN
        THROW 50006, N'Phase F1.1 refuse: required itsm/dbo tables missing. Schema not recognised.', 1;
    END;

    SELECT @n = COUNT(*)
    FROM (VALUES
        (N'itsm.MST_SupportMapping', N'Id'), (N'itsm.MST_SupportMapping', N'BranchId'),
        (N'itsm.MST_SupportMapping', N'IsBranchDefault'), (N'itsm.MST_SupportMapping', N'SupportAgentCode'),
        (N'itsm.MST_SupportMapping', N'IsActive'), (N'itsm.MST_SupportMapping', N'CategoryId'),
        (N'itsm.MST_SupportMapping', N'SubCategoryId'), (N'itsm.MST_SupportMapping', N'ItemId'),
        (N'itsm.MST_SupportMapping', N'ModifiedOn'),
        (N'itsm.MST_SupportGroup', N'Id'), (N'itsm.MST_SupportGroup', N'CompanyId'),
        (N'itsm.MST_SupportGroup', N'BranchId'), (N'itsm.MST_SupportGroup', N'Name'),
        (N'itsm.MST_SupportGroup', N'IsActive'),
        (N'itsm.MST_SupportGroupMapping', N'Id'), (N'itsm.MST_SupportGroupMapping', N'CompanyId'),
        (N'itsm.MST_SupportGroupMapping', N'BranchId'), (N'itsm.MST_SupportGroupMapping', N'SupportGroupId'),
        (N'itsm.MST_SupportGroupMapping', N'CategoryId'), (N'itsm.MST_SupportGroupMapping', N'SubCategoryId'),
        (N'itsm.MST_SupportGroupMapping', N'IsActive'),
        (N'itsm.MST_SupportGroupMember', N'Id'), (N'itsm.MST_SupportGroupMember', N'SupportGroupId'),
        (N'itsm.MST_SupportGroupMember', N'EmployeeCode'), (N'itsm.MST_SupportGroupMember', N'IsTeamLeader'),
        (N'itsm.MST_SupportGroupMember', N'IsActive'), (N'itsm.MST_SupportGroupMember', N'CreatedOn'),
        (N'itsm.MST_SupportGroupMember', N'ModifiedOn'),
        (N'itsm.Tickets', N'Id'), (N'itsm.Tickets', N'AssigneeCode'), (N'itsm.Tickets', N'SupportGroupId'),
        (N'itsm.Tickets', N'BranchId'), (N'itsm.Tickets', N'CompanyId'),
        (N'dbo.MST_UserMaster', N'EmployeeCode'), (N'dbo.MST_UserMaster', N'EmployeeStatus'),
        (N'dbo.MST_UserMaster', N'CompanyId'),
        (N'dbo.MST_Branch', N'Id'), (N'itsm.MST_Item', N'Id')
    ) AS v (t, c)
    WHERE COL_LENGTH(v.t, v.c) IS NULL;

    IF @n > 0
    BEGIN
        THROW 50007, N'Phase F1.1 refuse: required baseline columns missing. Schema not recognised.', 1;
    END;

    /* ================================================================== */
    /* 2. Strict already-applied detection (pass 1) / re-entrant checks    */
    /* ================================================================== */
    SET @pass = 1;

state_check:
    /* ---- [A] Phase E artifact markers (catalog only; safe on baseline) ---- */
    SET @markerCount = 0;

    SELECT @markerCount = @markerCount + COUNT(*)
    FROM (VALUES
        (N'itsm.MST_SupportMapping', N'CompanyId'),
        (N'itsm.MST_SupportMapping', N'CreatedByCode'),
        (N'itsm.MST_SupportMapping', N'ModifiedByCode'),
        (N'itsm.MST_SupportGroup', N'IsCompanyDefault'),
        (N'itsm.MST_SupportGroupMapping', N'ItemId'),
        (N'itsm.MST_SupportGroupMapping', N'CreatedByCode'),
        (N'itsm.MST_SupportGroupMapping', N'ModifiedByCode')
    ) AS v (t, c)
    WHERE COL_LENGTH(v.t, v.c) IS NOT NULL;

    SELECT @n = COUNT(*)
    FROM sys.indexes AS i
    INNER JOIN (VALUES
        (N'itsm.MST_SupportMapping', N'UIX_MST_SupportMapping_ActiveParent'),
        (N'itsm.MST_SupportMapping', N'UIX_MST_SupportMapping_ActiveCategory'),
        (N'itsm.MST_SupportMapping', N'UIX_MST_SupportMapping_ActiveItem'),
        (N'itsm.MST_SupportMapping', N'IX_MST_SupportMapping_Company'),
        (N'itsm.MST_SupportGroup', N'UIX_MST_SupportGroup_OneActiveCompanyDefault'),
        (N'itsm.MST_SupportGroupMapping', N'UIX_MST_SupportGroupMapping_ActiveItem'),
        (N'itsm.MST_SupportGroupMapping', N'IX_ItemId')
    ) AS v (t, nm) ON i.object_id = OBJECT_ID(v.t) AND i.name = v.nm;
    SET @markerCount = @markerCount + @n;

    -- Phase E form of the two legacy-named group-mapping unique indexes
    -- (baseline form keys on BranchId; Phase E form does not).
    SELECT @n = COUNT(*)
    FROM sys.indexes AS i
    WHERE i.object_id = OBJECT_ID(N'itsm.MST_SupportGroupMapping')
      AND i.name IN (N'UIX_MST_SupportGroupMapping_ActiveParent', N'UIX_MST_SupportGroupMapping_ActiveCategory')
      AND NOT EXISTS (
            SELECT 1
            FROM sys.index_columns AS ic
            INNER JOIN sys.columns AS col ON col.object_id = ic.object_id AND col.column_id = ic.column_id
            WHERE ic.object_id = i.object_id AND ic.index_id = i.index_id
              AND ic.is_included_column = 0 AND col.name = N'BranchId');
    SET @markerCount = @markerCount + @n;

    -- Item FK (GroupMapping.ItemId -> MST_Item.Id)
    SELECT @n = COUNT(*)
    FROM sys.foreign_keys AS fk
    INNER JOIN sys.foreign_key_columns AS fkc ON fkc.constraint_object_id = fk.object_id
    INNER JOIN sys.columns AS pc ON pc.object_id = fkc.parent_object_id AND pc.column_id = fkc.parent_column_id
    WHERE fk.parent_object_id = OBJECT_ID(N'itsm.MST_SupportGroupMapping')
      AND fk.referenced_object_id = OBJECT_ID(N'itsm.MST_Item')
      AND pc.name = N'ItemId';
    SET @markerCount = @markerCount + @n;

    SET @fail = NULL;

    /* ---- [B] Already-applied evaluation (passes 1 and 4) ---- */
    IF @pass IN (1, 4)
    BEGIN
        -- Snapshot live index definitions (key columns only, normalised filter).
        DELETE FROM @IdxLive;
        INSERT INTO @IdxLive (TableName, IndexName, IsUnique, HasFilter, IsDisabled, KeyCols, FilterNorm)
        SELECT
            OBJECT_NAME(i.object_id), i.name, i.is_unique, i.has_filter, i.is_disabled,
            STUFF((
                SELECT N',' + c.name
                FROM sys.index_columns AS ic
                INNER JOIN sys.columns AS c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
                WHERE ic.object_id = i.object_id AND ic.index_id = i.index_id
                  AND ic.is_included_column = 0 AND ic.key_ordinal > 0
                ORDER BY ic.key_ordinal
                FOR XML PATH(N''), TYPE).value(N'.[1]', N'nvarchar(max)'), 1, 1, N''),
            REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(ISNULL(i.filter_definition, N''),
                N'[', N''), N']', N''), N'(', N''), N')', N''), N' ', N'')
        FROM sys.indexes AS i
        WHERE i.object_id IN (
                OBJECT_ID(N'itsm.MST_SupportMapping'),
                OBJECT_ID(N'itsm.MST_SupportGroup'),
                OBJECT_ID(N'itsm.MST_SupportGroupMapping'))
          AND i.type > 0
          AND i.name IS NOT NULL;

        IF NOT EXISTS (
            SELECT 1 FROM sys.columns
            WHERE object_id = OBJECT_ID(N'itsm.MST_SupportMapping')
              AND name = N'CompanyId' AND is_nullable = 0)
            SET @fail = N'SupportMapping.CompanyId is missing or still nullable';

        IF @fail IS NULL
        BEGIN
            SELECT @n = COUNT(*)
            FROM sys.columns
            WHERE object_id IN (
                    OBJECT_ID(N'itsm.MST_SupportMapping'),
                    OBJECT_ID(N'itsm.MST_SupportGroup'),
                    OBJECT_ID(N'itsm.MST_SupportGroupMapping'))
              AND name = N'BranchId' AND is_nullable = 1;
            IF @n <> 3
                SET @fail = N'BranchId is not nullable on all three routing tables';
        END;

        IF @fail IS NULL
        BEGIN
            SELECT @n = COUNT(*)
            FROM (VALUES
                (N'itsm.MST_SupportMapping', N'CompanyId'),
                (N'itsm.MST_SupportMapping', N'CreatedByCode'),
                (N'itsm.MST_SupportMapping', N'ModifiedByCode'),
                (N'itsm.MST_SupportGroup', N'IsCompanyDefault'),
                (N'itsm.MST_SupportGroupMapping', N'ItemId'),
                (N'itsm.MST_SupportGroupMapping', N'CreatedByCode'),
                (N'itsm.MST_SupportGroupMapping', N'ModifiedByCode')
            ) AS v (t, c)
            WHERE COL_LENGTH(v.t, v.c) IS NULL;
            IF @n > 0
                SET @fail = N'a Phase E column (CompanyId/IsCompanyDefault/ItemId/CreatedByCode/ModifiedByCode) is missing';
        END;

        IF @fail IS NULL
        BEGIN
            SELECT TOP (1) @fail = N'index missing or wrong definition: ' + e.TableName + N'.' + e.IndexName
            FROM @IdxExpect AS e
            WHERE NOT EXISTS (
                SELECT 1 FROM @IdxLive AS l
                WHERE l.TableName = e.TableName AND l.IndexName = e.IndexName
                  AND l.IsUnique = e.IsUnique AND l.HasFilter = e.HasFilter
                  AND l.IsDisabled = 0 AND l.KeyCols = e.KeyCols
                  AND (e.Tok1 IS NULL OR CHARINDEX(e.Tok1, l.FilterNorm) > 0)
                  AND (e.Tok2 IS NULL OR CHARINDEX(e.Tok2, l.FilterNorm) > 0)
                  AND (e.Tok3 IS NULL OR CHARINDEX(e.Tok3, l.FilterNorm) > 0)
                  AND (e.Tok4 IS NULL OR CHARINDEX(e.Tok4, l.FilterNorm) > 0))
            ORDER BY e.TableName, e.IndexName;
        END;

        IF @fail IS NULL
           AND EXISTS (
                SELECT 1 FROM sys.indexes
                WHERE (object_id = OBJECT_ID(N'itsm.MST_SupportGroup') AND name = N'IX_MST_SupportGroup_Company_Branch')
                   OR (object_id = OBJECT_ID(N'itsm.MST_SupportGroupMapping') AND name = N'IX_MST_SupportGroupMapping_Company_Branch'))
            SET @fail = N'legacy IX_MST_SupportGroup_Company_Branch / IX_MST_SupportGroupMapping_Company_Branch still present';

        IF @fail IS NULL
        BEGIN
            SELECT @n = COUNT(DISTINCT fk.parent_object_id)
            FROM sys.foreign_keys AS fk
            INNER JOIN sys.foreign_key_columns AS fkc ON fkc.constraint_object_id = fk.object_id
            INNER JOIN sys.columns AS pc ON pc.object_id = fkc.parent_object_id AND pc.column_id = fkc.parent_column_id
            INNER JOIN sys.columns AS rc ON rc.object_id = fkc.referenced_object_id AND rc.column_id = fkc.referenced_column_id
            WHERE fk.parent_object_id IN (
                    OBJECT_ID(N'itsm.MST_SupportMapping'),
                    OBJECT_ID(N'itsm.MST_SupportGroup'),
                    OBJECT_ID(N'itsm.MST_SupportGroupMapping'))
              AND fk.referenced_object_id = OBJECT_ID(N'dbo.MST_Branch')
              AND pc.name = N'BranchId' AND rc.name = N'Id'
              AND fk.is_disabled = 0
              AND (SELECT COUNT(*) FROM sys.foreign_key_columns AS x WHERE x.constraint_object_id = fk.object_id) = 1;
            IF @n <> 3
                SET @fail = N'BranchId -> dbo.MST_Branch.Id foreign key missing/disabled on one of the three routing tables';
        END;

        IF @fail IS NULL
        BEGIN
            SELECT @n = COUNT(*)
            FROM sys.foreign_keys AS fk
            INNER JOIN sys.foreign_key_columns AS fkc ON fkc.constraint_object_id = fk.object_id
            INNER JOIN sys.columns AS pc ON pc.object_id = fkc.parent_object_id AND pc.column_id = fkc.parent_column_id
            INNER JOIN sys.columns AS rc ON rc.object_id = fkc.referenced_object_id AND rc.column_id = fkc.referenced_column_id
            WHERE fk.parent_object_id = OBJECT_ID(N'itsm.MST_SupportGroupMapping')
              AND fk.referenced_object_id = OBJECT_ID(N'itsm.MST_Item')
              AND pc.name = N'ItemId' AND rc.name = N'Id'
              AND fk.is_disabled = 0;
            IF @n < 1
                SET @fail = N'ItemId -> itsm.MST_Item.Id foreign key missing/disabled on SupportGroupMapping';
        END;

        -- Data conditions (dynamic: they name Phase E columns, which exist only now).
        IF @fail IS NULL
        BEGIN
            SET @sql = N'
SET @f = CASE
    WHEN EXISTS (SELECT 1 FROM itsm.MST_SupportMapping WHERE CompanyId IS NULL)
        THEN N''a SupportMapping row has NULL CompanyId''
    WHEN EXISTS (
            SELECT 1 FROM itsm.MST_SupportMapping AS m
            WHERE NOT EXISTS (
                SELECT 1 FROM dbo.MST_UserMaster AS u
                WHERE u.EmployeeCode = m.SupportAgentCode AND u.CompanyId = m.CompanyId))
        THEN N''SupportMapping.CompanyId does not match the agent employee CompanyId''
    WHEN EXISTS (SELECT 1 FROM itsm.MST_SupportGroup WHERE IsCompanyDefault = 1)
        THEN N''a SupportGroup row has IsCompanyDefault = 1 (forbidden)''
    WHEN EXISTS (SELECT 1 FROM itsm.MST_SupportMapping WHERE IsBranchDefault = 1 AND IsActive = 1)
        THEN N''an active IsBranchDefault = 1 mapping remains''
    WHEN NOT EXISTS (SELECT 1 FROM itsm.MST_SupportMapping
                     WHERE Id = @i1 AND SupportAgentCode = @a1 AND IsBranchDefault = 1 AND IsActive = 0)
      OR NOT EXISTS (SELECT 1 FROM itsm.MST_SupportMapping
                     WHERE Id = @i4 AND SupportAgentCode = @a4 AND IsBranchDefault = 1 AND IsActive = 0)
        THEN N''approved branch-default rows are not both present as deactivated (IsBranchDefault=1, IsActive=0)''
    WHEN NOT EXISTS (SELECT 1 FROM itsm.MST_SupportGroup
                     WHERE Id = @g1 AND IsActive = 1 AND CompanyId = @c AND IsCompanyDefault = 0)
        THEN N''Group 1 is not active with the expected CompanyId and IsCompanyDefault = 0''
    WHEN NOT EXISTS (SELECT 1 FROM itsm.MST_SupportGroupMapping
                     WHERE Id = @sm AND SupportGroupId = @g1 AND CategoryId = @cat
                       AND SubCategoryId IS NULL AND ItemId IS NULL AND IsActive = 1 AND CompanyId = @c)
        THEN N''Server parent mapping to Group 1 is missing or altered''
    WHEN NOT EXISTS (SELECT 1 FROM itsm.MST_SupportGroup
                     WHERE Id = @g2 AND IsActive = 0 AND CompanyId = @c)
        THEN N''Group 2 is not inactive with the expected CompanyId''
    WHEN OBJECT_ID(N''itsm._migmeta_supportmapping_company_20261204'', N''U'') IS NULL
        THEN N''SupportMapping CompanyId snapshot itsm._migmeta_supportmapping_company_20261204 is missing''
    WHEN EXISTS (
            SELECT 1
            FROM itsm.MST_SupportMapping AS m
            FULL OUTER JOIN itsm._migmeta_supportmapping_company_20261204 AS s
                ON s.SupportMappingId = m.Id
            WHERE m.Id IS NULL OR s.SupportMappingId IS NULL
               OR EXISTS (SELECT m.CompanyId EXCEPT SELECT s.CompanyId)
               OR s.CompanyId IS NULL)
        THEN N''SupportMapping CompanyId snapshot is incomplete or diverges from live mappings''
    ELSE NULL
END;';
            EXEC sys.sp_executesql
                @sql,
                N'@f NVARCHAR(500) OUTPUT, @c INT, @g1 INT, @g2 INT, @sm INT, @cat INT, @i1 INT, @a1 NVARCHAR(50), @i4 INT, @a4 NVARCHAR(50)',
                @f = @fail OUTPUT,
                @c = @ExpectedCompanyId,
                @g1 = @ExpectedGroup1Id,
                @g2 = @ExpectedGroup2Id,
                @sm = @ExpectedServerMappingId,
                @cat = @ExpectedServerCategoryId,
                @i1 = @ExpectedBranchDefaultId1,
                @a1 = @ExpectedBranchDefaultCode1,
                @i4 = @ExpectedBranchDefaultId2,
                @a4 = @ExpectedBranchDefaultCode2;
        END;
    END;

    /* ---- [C] Backup-compare engine (pass 1 APPLIED, pass 3 PRE, pass 4 POST) ---- */
    IF @pass IN (1, 3, 4) AND @fail IS NULL
    BEGIN
        SET @cmpPhase = CASE @pass WHEN 1 THEN 'APPLIED' WHEN 3 THEN 'PRE' ELSE 'POST' END;

        -- Null-safe column predicate over columns present on BOTH sides
        -- (all columns incl. CreatedOn/ModifiedOn/CreatedByCode/ModifiedByCode
        -- when they exist on both sides). Non-comparable types are skipped.
        UPDATE j
        SET j.ColExpr = STUFF((
                SELECT N' OR (l.' + QUOTENAME(c.name) + N' <> b.' + QUOTENAME(c.name)
                     + N' OR (l.' + QUOTENAME(c.name) + N' IS NULL AND b.' + QUOTENAME(c.name) + N' IS NOT NULL)'
                     + N' OR (l.' + QUOTENAME(c.name) + N' IS NOT NULL AND b.' + QUOTENAME(c.name) + N' IS NULL))'
                FROM sys.columns AS c
                INNER JOIN sys.columns AS bc
                    ON bc.object_id = OBJECT_ID(j.BakObj) AND bc.name = c.name
                WHERE c.object_id = OBJECT_ID(j.LiveObj)
                  AND c.system_type_id NOT IN (34, 35, 99, 189, 240, 241)
                  AND CHARINDEX(N',' + c.name + N',', N',' + j.ExcludeCols + N',') = 0
                ORDER BY c.column_id
                FOR XML PATH(N''), TYPE).value(N'.[1]', N'nvarchar(max)'), 1, 4, N'')
        FROM @CmpJob AS j;

        SET @jobId = 0;
        WHILE @fail IS NULL
        BEGIN
            SELECT TOP (1)
                @jobId = j.JobId, @label = j.Label, @live = j.LiveObj, @bak = j.BakObj,
                @flt = j.FilterSql, @colExpr = j.ColExpr
            FROM @CmpJob AS j
            WHERE j.Phase = @cmpPhase AND j.JobId > @jobId
            ORDER BY j.JobId;

            IF @@ROWCOUNT = 0
                BREAK;

            IF OBJECT_ID(@bak, N'U') IS NULL
            BEGIN
                -- APPLIED: "only if backup exists". PRE/POST: backups must exist.
                IF @cmpPhase <> 'APPLIED'
                    SET @fail = @label + N': backup table ' + @bak + N' does not exist';
                CONTINUE;
            END;

            IF @cmpPhase = 'PRE'
                SELECT @colGap = COUNT(*)
                FROM sys.columns AS c
                WHERE c.object_id = OBJECT_ID(@live)
                  AND NOT EXISTS (SELECT 1 FROM sys.columns AS bc WHERE bc.object_id = OBJECT_ID(@bak) AND bc.name = c.name);
            ELSE
                SELECT @colGap = COUNT(*)
                FROM sys.columns AS bc
                WHERE bc.object_id = OBJECT_ID(@bak)
                  AND NOT EXISTS (SELECT 1 FROM sys.columns AS c WHERE c.object_id = OBJECT_ID(@live) AND c.name = bc.name);

            IF @colGap > 0
            BEGIN
                SET @fail = @label + N': column set of live table and backup differ (' + CAST(@colGap AS NVARCHAR(12)) + N' column(s))';
                BREAK;
            END;

            IF @colExpr IS NULL
                SET @colExpr = N'1 = 0';

            SET @sql = N'SELECT @d = COUNT(*) FROM (SELECT * FROM ' + @live + N' WHERE ' + @flt + N') AS l'
                     + N' FULL OUTER JOIN (SELECT * FROM ' + @bak + N' WHERE ' + @flt + N') AS b ON b.Id = l.Id'
                     + N' WHERE l.Id IS NULL OR b.Id IS NULL OR ' + @colExpr + N';';
            EXEC sys.sp_executesql @sql, N'@d INT OUTPUT', @d = @diff OUTPUT;

            IF @diff > 0
                SET @fail = @label + N': differs from backup ' + @bak + N' (' + CAST(@diff AS NVARCHAR(12)) + N' row(s))';
        END;
    END;

    /* ---- return to caller by pass ---- */
    IF @pass = 1 GOTO pass1_done;
    IF @pass = 2 GOTO pass2_done;
    IF @pass = 3 GOTO pass3_done;
    GOTO pass4_done;

pass1_done:
    IF @markerCount > 0
    BEGIN
        IF @fail IS NULL
        BEGIN
            SET @alreadyApplied = 1;
            PRINT N'Phase F1.1: ALREADY APPLIED - every postcondition holds. No transaction opened; no schema/data change; backups preserved.';
            GOTO post_commit_verify;
        END;

        SET @msg = N'Phase F1.1 refuse: INCONSISTENT / PARTIAL Phase E state (' + CAST(@markerCount AS NVARCHAR(12))
                 + N' Phase E artifact(s) present) but not every postcondition holds: ' + ISNULL(@fail, N'<unknown>')
                 + N'. Nothing changed. Do not re-run blindly; DBA review required.';
        THROW 50070, @msg, 1;
    END;

    PRINT N'Phase F1.1: schema is pure baseline; proceeding with the migration path.';

    /* ================================================================== */
    /* 3. BEGIN TRANSACTION (migration path only)                          */
    /* ================================================================== */
    BEGIN TRANSACTION;

    /* ================================================================== */
    /* 4. Locks (UPDLOCK, HOLDLOCK) before any data precondition is read   */
    /* ================================================================== */
    SELECT @n = COUNT(*) FROM itsm.MST_SupportMapping WITH (UPDLOCK, HOLDLOCK);
    SELECT @n = COUNT(*) FROM itsm.MST_SupportGroup WITH (UPDLOCK, HOLDLOCK);
    SELECT @n = COUNT(*) FROM itsm.MST_SupportGroupMapping WITH (UPDLOCK, HOLDLOCK);
    SELECT @n = COUNT(*) FROM itsm.MST_SupportGroupMember WITH (UPDLOCK, HOLDLOCK);
    SELECT @n = COUNT(*)
    FROM dbo.MST_UserMaster AS u WITH (UPDLOCK, HOLDLOCK)
    WHERE u.EmployeeCode IN (SELECT m.SupportAgentCode FROM itsm.MST_SupportMapping AS m);

    -- Re-classify under lock: a concurrent apply between detection and lock
    -- must not be mistaken for baseline.
    SET @pass = 2;
    GOTO state_check;

pass2_done:
    IF @markerCount <> 0
    BEGIN
        SET @msg = N'Phase F1.1 refuse: Phase E artifacts appeared after detection ('
                 + CAST(@markerCount AS NVARCHAR(12)) + N' present). State changed concurrently. Rolled back; re-run to re-detect.';
        THROW 50071, @msg, 1;
    END;

    /* ================================================================== */
    /* 5. Hard data preconditions (all under lock)                         */
    /* ================================================================== */
    /* 5.1 Every mapping resolves to exactly one employee. */
    IF EXISTS (
        SELECT 1
        FROM itsm.MST_SupportMapping AS m
        OUTER APPLY (
            SELECT COUNT(*) AS Cnt
            FROM dbo.MST_UserMaster AS u
            WHERE u.EmployeeCode = m.SupportAgentCode
        ) AS x
        WHERE x.Cnt <> 1)
        THROW 50010, N'Phase F1.1 refuse: a SupportMapping row does not resolve to exactly one MST_UserMaster row.', 1;

    /* 5.2 Mapped agents are Active and have a company. */
    IF EXISTS (
        SELECT 1
        FROM itsm.MST_SupportMapping AS m
        INNER JOIN dbo.MST_UserMaster AS u ON u.EmployeeCode = m.SupportAgentCode
        WHERE u.EmployeeStatus <> N'Active' OR u.CompanyId IS NULL)
        THROW 50011, N'Phase F1.1 refuse: mapped agent is inactive or has NULL CompanyId.', 1;

    /* 5.3 Duplicate active agent taxonomy nodes (company from employee). */
    IF EXISTS (
        SELECT 1
        FROM itsm.MST_SupportMapping AS m
        INNER JOIN dbo.MST_UserMaster AS u ON u.EmployeeCode = m.SupportAgentCode
        WHERE m.IsActive = 1 AND m.IsBranchDefault = 0 AND m.CategoryId IS NOT NULL
        GROUP BY u.CompanyId, m.CategoryId, m.SubCategoryId, m.ItemId
        HAVING COUNT(*) > 1)
        THROW 50013, N'Phase F1.1 refuse: duplicate active agent mapping at a company/taxonomy node.', 1;

    /* 5.4 Branch defaults: exactly Id 1/B0704 and Id 4/AHO085, both active. */
    IF (SELECT COUNT(*) FROM itsm.MST_SupportMapping WHERE IsBranchDefault = 1 AND IsActive = 1)
       <> @ExpectedActiveBranchDefaultCount
        THROW 50014, N'Phase F1.1 refuse: unexpected active branch-default count (expected exactly the two approved rows). If both are already deactivated this is not a baseline; refuse.', 1;

    IF NOT EXISTS (
            SELECT 1 FROM itsm.MST_SupportMapping
            WHERE Id = @ExpectedBranchDefaultId1 AND SupportAgentCode = @ExpectedBranchDefaultCode1
              AND IsBranchDefault = 1 AND IsActive = 1)
       OR NOT EXISTS (
            SELECT 1 FROM itsm.MST_SupportMapping
            WHERE Id = @ExpectedBranchDefaultId2 AND SupportAgentCode = @ExpectedBranchDefaultCode2
              AND IsBranchDefault = 1 AND IsActive = 1)
        THROW 50015, N'Phase F1.1 refuse: approved branch-default rows (Id 1/B0704, Id 4/AHO085) are not both present and active.', 1;

    IF EXISTS (
        SELECT 1 FROM itsm.MST_SupportMapping
        WHERE IsBranchDefault = 1 AND IsActive = 1
          AND NOT ((Id = @ExpectedBranchDefaultId1 AND SupportAgentCode = @ExpectedBranchDefaultCode1)
                OR (Id = @ExpectedBranchDefaultId2 AND SupportAgentCode = @ExpectedBranchDefaultCode2)))
        THROW 50016, N'Phase F1.1 refuse: unexpected active branch-default beyond the approved Id/agent pairs.', 1;

    /* 5.5 Group-mapping integrity. */
    IF EXISTS (
        SELECT 1 FROM itsm.MST_SupportGroupMapping
        WHERE IsActive = 1
        GROUP BY CompanyId, CategoryId, SubCategoryId
        HAVING COUNT(*) > 1)
        THROW 50017, N'Phase F1.1 refuse: duplicate active group mapping at company/taxonomy node (pre BranchId removal from keys).', 1;

    IF EXISTS (
        SELECT 1
        FROM itsm.MST_SupportGroupMapping AS gm
        WHERE NOT EXISTS (SELECT 1 FROM itsm.MST_SupportGroup AS g WHERE g.Id = gm.SupportGroupId))
        THROW 50018, N'Phase F1.1 refuse: group mapping references a missing group.', 1;

    IF EXISTS (
        SELECT 1
        FROM itsm.MST_SupportGroupMapping AS gm
        INNER JOIN itsm.MST_SupportGroup AS g ON g.Id = gm.SupportGroupId
        WHERE gm.CompanyId IS NULL OR g.CompanyId IS NULL OR gm.CompanyId <> g.CompanyId)
        THROW 50019, N'Phase F1.1 refuse: group/group-mapping CompanyId NULL or mismatch.', 1;

    /* 5.6 Group 1 / Server mapping / Group 2. */
    IF NOT EXISTS (
        SELECT 1 FROM itsm.MST_SupportGroup
        WHERE Id = @ExpectedGroup1Id AND IsActive = 1 AND CompanyId = @ExpectedCompanyId)
        THROW 50020, N'Phase F1.1 refuse: Group 1 is not active with expected CompanyId.', 1;

    IF NOT EXISTS (
        SELECT 1 FROM itsm.MST_SupportGroupMapping
        WHERE Id = @ExpectedServerMappingId
          AND SupportGroupId = @ExpectedGroup1Id
          AND CategoryId = @ExpectedServerCategoryId
          AND SubCategoryId IS NULL
          AND IsActive = 1
          AND CompanyId = @ExpectedCompanyId)
        THROW 50021, N'Phase F1.1 refuse: interim Server parent mapping to Group 1 missing or altered.', 1;

    IF NOT EXISTS (
        SELECT 1 FROM itsm.MST_SupportGroup
        WHERE Id = @ExpectedGroup2Id AND IsActive = 0 AND CompanyId = @ExpectedCompanyId)
        THROW 50022, N'Phase F1.1 refuse: Group 2 is not inactive with expected CompanyId (Pan India must remain untouched).', 1;

    /* 5.7 Fingerprint vs declared snapshot. */
    IF (SELECT COUNT(*) FROM itsm.MST_SupportMapping) <> @ExpectedMappingCount
       OR (SELECT COUNT(*) FROM itsm.MST_SupportGroup) <> @ExpectedGroupCount
       OR (SELECT COUNT(*) FROM itsm.MST_SupportGroupMapping) <> @ExpectedGroupMappingCount
        THROW 50023, N'Phase F1.1 refuse: routing configuration counts differ from declared pre-cutover fingerprint. Refresh checklist and parameters.', 1;

    /* 5.8 BranchId ALTER blockers that this script must not "fix" by dropping. */
    SELECT @n = COUNT(*)
    FROM sys.indexes AS ix
    INNER JOIN sys.columns AS col ON col.object_id = ix.object_id AND col.name = N'BranchId'
    WHERE ix.object_id IN (
            OBJECT_ID(N'itsm.MST_SupportMapping'),
            OBJECT_ID(N'itsm.MST_SupportGroup'),
            OBJECT_ID(N'itsm.MST_SupportGroupMapping'))
      AND col.is_nullable = 0
      AND (
            EXISTS (SELECT 1 FROM sys.index_columns AS ic
                    WHERE ic.object_id = ix.object_id AND ic.index_id = ix.index_id
                      AND ic.column_id = col.column_id AND ic.is_included_column = 1)
         OR ((ix.is_primary_key = 1 OR ix.is_unique_constraint = 1)
             AND EXISTS (SELECT 1 FROM sys.index_columns AS ic
                         WHERE ic.object_id = ix.object_id AND ic.index_id = ix.index_id
                           AND ic.column_id = col.column_id AND ic.is_included_column = 0)));
    IF @n > 0
        THROW 50024, N'Phase F1.1 refuse: BranchId is an INCLUDED column of an index (or part of a PK/unique constraint) on a routing table. ALTER COLUMN BranchId NULL cannot proceed and this script must not drop such indexes. Owner/DBA decision required.', 1;

    /* ================================================================== */
    /* 6. Backups (4 tables) + run metadata                                */
    /* ================================================================== */
    IF OBJECT_ID(N'itsm._migmeta_run_20261204', N'U') IS NULL
    BEGIN
        CREATE TABLE itsm._migmeta_run_20261204 (
            RunId INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
            DbName SYSNAME NOT NULL,
            StartedAtUtc DATETIME2 NOT NULL,
            BackupReused BIT NOT NULL,
            MappingCount INT NOT NULL,
            GroupCount INT NOT NULL,
            GroupMappingCount INT NOT NULL,
            TicketCount INT NOT NULL,
            Notes NVARCHAR(400) NULL
        );
    END;

    SET @bakPreExisting = 0;
    IF OBJECT_ID(N'itsm._bak_SupportMapping_20261204', N'U') IS NOT NULL SET @bakPreExisting = @bakPreExisting + 1;
    IF OBJECT_ID(N'itsm._bak_SupportGroup_20261204', N'U') IS NOT NULL SET @bakPreExisting = @bakPreExisting + 1;
    IF OBJECT_ID(N'itsm._bak_SupportGroupMapping_20261204', N'U') IS NOT NULL SET @bakPreExisting = @bakPreExisting + 1;
    IF OBJECT_ID(N'itsm._bak_SupportGroupMember_20261204', N'U') IS NOT NULL SET @bakPreExisting = @bakPreExisting + 1;

    -- All four must be absent (fresh) or all four present (reuse+validate). Partial is ambiguous.
    IF @bakPreExisting NOT IN (0, 4)
    BEGIN
        SET @msg = N'Phase F1.1 refuse: ambiguous/partial backup set (' + CAST(@bakPreExisting AS NVARCHAR(12))
                 + N' of 4 itsm._bak_*_20261204 tables present). Restore a complete consistent set or drop all four under DBA review, then re-run.';
        THROW 50080, @msg, 1;
    END;

    IF @bakPreExisting = 0
    BEGIN
        EXEC sys.sp_executesql N'SELECT * INTO itsm._bak_SupportMapping_20261204 FROM itsm.MST_SupportMapping;';
        EXEC sys.sp_executesql N'SELECT * INTO itsm._bak_SupportGroup_20261204 FROM itsm.MST_SupportGroup;';
        EXEC sys.sp_executesql N'SELECT * INTO itsm._bak_SupportGroupMapping_20261204 FROM itsm.MST_SupportGroupMapping;';
        EXEC sys.sp_executesql N'SELECT * INTO itsm._bak_SupportGroupMember_20261204 FROM itsm.MST_SupportGroupMember;';
        SET @backupCreatedThisRun = 1;
    END
    ELSE
        SET @backupCreatedThisRun = 0;

    -- Full content compare of all four backups (reused ones are validated;
    -- fresh ones are a copy-integrity check). Divergent backup => refuse.
    SET @pass = 3;
    GOTO state_check;

pass3_done:
    IF @fail IS NOT NULL
    BEGIN
        SET @msg = N'Phase F1.1 refuse: divergent or stale backup. ' + @fail
                 + N'. Nothing committed; do not reuse stale backups. Recover manually.';
        THROW 50081, @msg, 1;
    END;

    IF @backupCreatedThisRun = 1
        PRINT N'Phase F1.1: fresh backups created for all four tables (BackupReused=0).';
    ELSE
        PRINT N'Phase F1.1: all 4 backups pre-existed and passed full content validation; reusing (BackupReused=1).';

    SET @runNotes = N'Phase F1.1 apply begin; server=' + @@SERVERNAME + N'; actor=' + @ActorCode
                  + N'; backups=' + CASE WHEN @backupCreatedThisRun = 1 THEN N'fresh' ELSE N'reused' END;

    INSERT INTO itsm._migmeta_run_20261204
        (DbName, StartedAtUtc, BackupReused, MappingCount, GroupCount, GroupMappingCount, TicketCount, Notes)
    SELECT DB_NAME(), SYSUTCDATETIME(),
           CASE WHEN @backupCreatedThisRun = 1 THEN 0 ELSE 1 END,  -- 0 = fresh; 1 = reused
           (SELECT COUNT(*) FROM itsm.MST_SupportMapping),
           (SELECT COUNT(*) FROM itsm.MST_SupportGroup),
           (SELECT COUNT(*) FROM itsm.MST_SupportGroupMapping),
           (SELECT COUNT(*) FROM itsm.Tickets),
           @runNotes;

    /* ================================================================== */
    /* 7. Ticket routing snapshot (create if missing; else must match live) */
    /* ================================================================== */
    IF OBJECT_ID(N'itsm._migmeta_ticket_routing_20261204', N'U') IS NULL
    BEGIN
        CREATE TABLE itsm._migmeta_ticket_routing_20261204 (
            TicketId INT NOT NULL PRIMARY KEY,
            AssigneeCode NVARCHAR(50) NULL,
            SupportGroupId INT NULL,
            BranchId INT NULL,
            CompanyId INT NULL
        );

        INSERT INTO itsm._migmeta_ticket_routing_20261204 (TicketId, AssigneeCode, SupportGroupId, BranchId, CompanyId)
        SELECT t.Id, t.AssigneeCode, t.SupportGroupId, t.BranchId, t.CompanyId
        FROM itsm.Tickets AS t;
    END
    ELSE
    BEGIN
        IF EXISTS (
            SELECT 1
            FROM itsm.Tickets AS t
            FULL OUTER JOIN itsm._migmeta_ticket_routing_20261204 AS s ON s.TicketId = t.Id
            WHERE t.Id IS NULL OR s.TicketId IS NULL
               OR ISNULL(t.AssigneeCode, NCHAR(1)) <> ISNULL(s.AssigneeCode, NCHAR(1))
               OR ISNULL(t.SupportGroupId, -1) <> ISNULL(s.SupportGroupId, -1)
               OR ISNULL(t.BranchId, -1) <> ISNULL(s.BranchId, -1)
               OR ISNULL(t.CompanyId, -1) <> ISNULL(s.CompanyId, -1))
            THROW 50082, N'Phase F1.1 refuse: existing ticket routing snapshot diverges from live tickets.', 1;
    END;

    /* ================================================================== */
    /* 8. Index / FK inventory (KeyColumns and IncludeColumns separate)    */
    /* ================================================================== */
    IF OBJECT_ID(N'itsm._migmeta_indexes_20261204', N'U') IS NULL
    BEGIN
        CREATE TABLE itsm._migmeta_indexes_20261204 (
            ObjectSchema SYSNAME NOT NULL,
            ObjectName SYSNAME NOT NULL,
            IndexName SYSNAME NOT NULL,
            IsUnique BIT NOT NULL,
            IsPrimaryKey BIT NOT NULL,
            HasFilter BIT NOT NULL,
            FilterDefinition NVARCHAR(MAX) NULL,
            KeyColumns NVARCHAR(MAX) NOT NULL,
            IncludeColumns NVARCHAR(MAX) NULL,
            IndexType TINYINT NOT NULL,
            CapturedAt DATETIME2 NOT NULL CONSTRAINT DF_migmeta_ix_cap DEFAULT (SYSUTCDATETIME())
        );
    END;

    IF OBJECT_ID(N'itsm._migmeta_fks_20261204', N'U') IS NULL
    BEGIN
        CREATE TABLE itsm._migmeta_fks_20261204 (
            FkName SYSNAME NOT NULL,
            ParentSchema SYSNAME NOT NULL,
            ParentTable SYSNAME NOT NULL,
            ParentColumns NVARCHAR(MAX) NOT NULL,
            RefSchema SYSNAME NOT NULL,
            RefTable SYSNAME NOT NULL,
            RefColumns NVARCHAR(MAX) NOT NULL,
            CapturedAt DATETIME2 NOT NULL CONSTRAINT DF_migmeta_fk_cap DEFAULT (SYSUTCDATETIME())
        );
    END;

    -- Refresh inventory for the three routing tables (taken before any drop).
    DELETE FROM itsm._migmeta_indexes_20261204
    WHERE ObjectName IN (N'MST_SupportMapping', N'MST_SupportGroup', N'MST_SupportGroupMapping');
    DELETE FROM itsm._migmeta_fks_20261204
    WHERE ParentTable IN (N'MST_SupportMapping', N'MST_SupportGroup', N'MST_SupportGroupMapping');

    INSERT INTO itsm._migmeta_indexes_20261204
        (ObjectSchema, ObjectName, IndexName, IsUnique, IsPrimaryKey, HasFilter, FilterDefinition, KeyColumns, IncludeColumns, IndexType)
    SELECT
        OBJECT_SCHEMA_NAME(i.object_id),
        OBJECT_NAME(i.object_id),
        i.name,
        i.is_unique,
        i.is_primary_key,
        i.has_filter,
        i.filter_definition,
        ISNULL(STUFF((
            SELECT N',' + c.name
            FROM sys.index_columns AS ic
            INNER JOIN sys.columns AS c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
            WHERE ic.object_id = i.object_id AND ic.index_id = i.index_id AND ic.is_included_column = 0
            ORDER BY ic.key_ordinal, ic.index_column_id
            FOR XML PATH(N''), TYPE).value(N'.[1]', N'nvarchar(max)'), 1, 1, N''), N''),
        STUFF((
            SELECT N',' + c.name
            FROM sys.index_columns AS ic
            INNER JOIN sys.columns AS c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
            WHERE ic.object_id = i.object_id AND ic.index_id = i.index_id AND ic.is_included_column = 1
            ORDER BY ic.index_column_id
            FOR XML PATH(N''), TYPE).value(N'.[1]', N'nvarchar(max)'), 1, 1, N''),
        i.type
    FROM sys.indexes AS i
    WHERE i.object_id IN (
            OBJECT_ID(N'itsm.MST_SupportMapping'),
            OBJECT_ID(N'itsm.MST_SupportGroup'),
            OBJECT_ID(N'itsm.MST_SupportGroupMapping'))
      AND i.type > 0
      AND i.name IS NOT NULL;

    INSERT INTO itsm._migmeta_fks_20261204
        (FkName, ParentSchema, ParentTable, ParentColumns, RefSchema, RefTable, RefColumns)
    SELECT
        fk.name,
        OBJECT_SCHEMA_NAME(fk.parent_object_id),
        OBJECT_NAME(fk.parent_object_id),
        ISNULL(STUFF((
            SELECT N',' + c.name
            FROM sys.foreign_key_columns AS fkc
            INNER JOIN sys.columns AS c ON c.object_id = fkc.parent_object_id AND c.column_id = fkc.parent_column_id
            WHERE fkc.constraint_object_id = fk.object_id
            ORDER BY fkc.constraint_column_id
            FOR XML PATH(N''), TYPE).value(N'.[1]', N'nvarchar(max)'), 1, 1, N''), N''),
        OBJECT_SCHEMA_NAME(fk.referenced_object_id),
        OBJECT_NAME(fk.referenced_object_id),
        ISNULL(STUFF((
            SELECT N',' + c.name
            FROM sys.foreign_key_columns AS fkc
            INNER JOIN sys.columns AS c ON c.object_id = fkc.referenced_object_id AND c.column_id = fkc.referenced_column_id
            WHERE fkc.constraint_object_id = fk.object_id
            ORDER BY fkc.constraint_column_id
            FOR XML PATH(N''), TYPE).value(N'.[1]', N'nvarchar(max)'), 1, 1, N''), N'')
    FROM sys.foreign_keys AS fk
    WHERE fk.parent_object_id IN (
            OBJECT_ID(N'itsm.MST_SupportMapping'),
            OBJECT_ID(N'itsm.MST_SupportGroup'),
            OBJECT_ID(N'itsm.MST_SupportGroupMapping'));

    /* ================================================================== */
    /* 9. Schema / data / indexes                                          */
    /* ================================================================== */

    /* ---------------- 9.1 New columns ---------------- */
    IF COL_LENGTH(N'itsm.MST_SupportMapping', N'CompanyId') IS NULL
        ALTER TABLE itsm.MST_SupportMapping ADD CompanyId INT NULL;
    IF COL_LENGTH(N'itsm.MST_SupportMapping', N'CreatedByCode') IS NULL
        ALTER TABLE itsm.MST_SupportMapping ADD CreatedByCode NVARCHAR(50) NULL;
    IF COL_LENGTH(N'itsm.MST_SupportMapping', N'ModifiedByCode') IS NULL
        ALTER TABLE itsm.MST_SupportMapping ADD ModifiedByCode NVARCHAR(50) NULL;

    IF COL_LENGTH(N'itsm.MST_SupportGroup', N'IsCompanyDefault') IS NULL
        ALTER TABLE itsm.MST_SupportGroup
            ADD IsCompanyDefault BIT NOT NULL
                CONSTRAINT DF_MST_SupportGroup_IsCompanyDefault DEFAULT (0);

    IF COL_LENGTH(N'itsm.MST_SupportGroupMapping', N'ItemId') IS NULL
        ALTER TABLE itsm.MST_SupportGroupMapping ADD ItemId INT NULL;
    IF COL_LENGTH(N'itsm.MST_SupportGroupMapping', N'CreatedByCode') IS NULL
        ALTER TABLE itsm.MST_SupportGroupMapping ADD CreatedByCode NVARCHAR(50) NULL;
    IF COL_LENGTH(N'itsm.MST_SupportGroupMapping', N'ModifiedByCode') IS NULL
        ALTER TABLE itsm.MST_SupportGroupMapping ADD ModifiedByCode NVARCHAR(50) NULL;

    /* Item FK (column-validated, dynamic: names the new ItemId column). */
    IF NOT EXISTS (
        SELECT 1
        FROM sys.foreign_keys AS fk
        INNER JOIN sys.foreign_key_columns AS fkc ON fkc.constraint_object_id = fk.object_id
        INNER JOIN sys.columns AS pc ON pc.object_id = fkc.parent_object_id AND pc.column_id = fkc.parent_column_id
        INNER JOIN sys.columns AS rc ON rc.object_id = fkc.referenced_object_id AND rc.column_id = fkc.referenced_column_id
        WHERE fk.parent_object_id = OBJECT_ID(N'itsm.MST_SupportGroupMapping')
          AND fk.referenced_object_id = OBJECT_ID(N'itsm.MST_Item')
          AND pc.name = N'ItemId' AND rc.name = N'Id')
        EXEC sys.sp_executesql N'ALTER TABLE itsm.MST_SupportGroupMapping WITH CHECK ADD CONSTRAINT [FK_itsm.MST_SupportGroupMapping_itsm.MST_Item_ItemId] FOREIGN KEY (ItemId) REFERENCES itsm.MST_Item (Id);';

    IF NOT EXISTS (
        SELECT 1 FROM sys.indexes
        WHERE object_id = OBJECT_ID(N'itsm.MST_SupportGroupMapping') AND name = N'IX_ItemId')
        EXEC sys.sp_executesql N'CREATE INDEX IX_ItemId ON itsm.MST_SupportGroupMapping (ItemId);';

    /* ---------------- 9.2 Data ---------------- */
    EXEC sys.sp_executesql N'
UPDATE m
SET m.CompanyId = u.CompanyId
FROM itsm.MST_SupportMapping AS m
INNER JOIN dbo.MST_UserMaster AS u ON u.EmployeeCode = m.SupportAgentCode
WHERE m.CompanyId IS NULL AND u.CompanyId IS NOT NULL;';

    EXEC sys.sp_executesql
        N'SELECT @c = COUNT(*) FROM itsm.MST_SupportMapping WHERE CompanyId IS NULL;',
        N'@c INT OUTPUT', @c = @n OUTPUT;
    IF @n > 0
        THROW 50030, N'Phase F1.1 refuse: unresolved SupportMapping.CompanyId remains after backfill.', 1;

    EXEC sys.sp_executesql N'
SELECT @c = COUNT(*)
FROM itsm.MST_SupportMapping AS m
INNER JOIN dbo.MST_UserMaster AS u ON u.EmployeeCode = m.SupportAgentCode
WHERE m.CompanyId <> u.CompanyId;',
        N'@c INT OUTPUT', @c = @n OUTPUT;
    IF @n > 0
        THROW 50031, N'Phase F1.1 refuse: SupportMapping.CompanyId does not match agent CompanyId after backfill.', 1;

    /* ---------------- 9.2b SupportMapping CompanyId snapshot (F1.3) ---------------- */
    /* Complete post-backfill CompanyId state for rollback CompanyId-only drift.     */
    /* Never silently recreate: if the table already exists it must match live.      */
    IF OBJECT_ID(N'itsm._migmeta_supportmapping_company_20261204', N'U') IS NULL
    BEGIN
        CREATE TABLE itsm._migmeta_supportmapping_company_20261204 (
            SupportMappingId INT NOT NULL,
            CompanyId INT NOT NULL,
            CapturedAtUtc DATETIME2 NOT NULL CONSTRAINT DF_migmeta_sm_co_cap DEFAULT (SYSUTCDATETIME()),
            CONSTRAINT PK_migmeta_supportmapping_company_20261204 PRIMARY KEY (SupportMappingId)
        );

        EXEC sys.sp_executesql N'
INSERT INTO itsm._migmeta_supportmapping_company_20261204 (SupportMappingId, CompanyId, CapturedAtUtc)
SELECT m.Id, m.CompanyId, SYSUTCDATETIME()
FROM itsm.MST_SupportMapping AS m;';

        PRINT N'Phase F1.3: created itsm._migmeta_supportmapping_company_20261204 with post-backfill CompanyId for all SupportMapping rows.';
    END
    ELSE
    BEGIN
        EXEC sys.sp_executesql N'
SELECT @d = COUNT(*)
FROM itsm.MST_SupportMapping AS m
FULL OUTER JOIN itsm._migmeta_supportmapping_company_20261204 AS s ON s.SupportMappingId = m.Id
WHERE m.Id IS NULL OR s.SupportMappingId IS NULL
   OR EXISTS (SELECT m.CompanyId EXCEPT SELECT s.CompanyId)
   OR s.CompanyId IS NULL;',
            N'@d INT OUTPUT', @d = @n OUTPUT;

        IF @n > 0
            THROW 50033, N'Phase F1.3 refuse: existing itsm._migmeta_supportmapping_company_20261204 is incomplete or diverges from live SupportMapping.CompanyId. Evidence is not silently recreated; DBA review required.', 1;

        PRINT N'Phase F1.3: existing SupportMapping CompanyId snapshot matches live post-backfill state; kept as is.';
    END;

    /* Deactivate exactly the two approved branch defaults (pairwise Id + agent). */
    SET @sql = N'
UPDATE itsm.MST_SupportMapping
SET IsActive = 0,
    ModifiedOn = GETDATE(),
    ModifiedByCode = @actor
WHERE IsBranchDefault = 1
  AND IsActive = 1
  AND ((Id = @i1 AND SupportAgentCode = @a1) OR (Id = @i4 AND SupportAgentCode = @a4));
SET @r = @@ROWCOUNT;';
    EXEC sys.sp_executesql
        @sql,
        N'@actor NVARCHAR(50), @i1 INT, @a1 NVARCHAR(50), @i4 INT, @a4 NVARCHAR(50), @r INT OUTPUT',
        @actor = @ActorCode,
        @i1 = @ExpectedBranchDefaultId1, @a1 = @ExpectedBranchDefaultCode1,
        @i4 = @ExpectedBranchDefaultId2, @a4 = @ExpectedBranchDefaultCode2,
        @r = @deactivatedCount OUTPUT;

    IF @deactivatedCount <> 2
    BEGIN
        SET @msg = N'Phase F1.1 refuse: expected exactly 2 branch-default deactivations on first apply; got '
                 + CAST(@deactivatedCount AS NVARCHAR(20)) + N'.';
        THROW 50032, @msg, 1;
    END;

    /* No company-default group is created or activated; IsCompanyDefault stays 0 (column default). */

    /* ---------------- 9.3 BranchId nullable: drop BranchId-KEYED indexes only ---------------- */
    /* Intentionally removed (routing uniqueness no longer branch-scoped), only
       when BranchId is a KEY column (ic.is_included_column = 0):
         IX_MST_SupportGroup_Company_Branch
         IX_MST_SupportGroupMapping_Company_Branch
         UIX_MST_SupportGroupMapping_ActiveParent   (old: CompanyId,BranchId,CategoryId)
         UIX_MST_SupportGroupMapping_ActiveCategory (old: CompanyId,BranchId,SubCategoryId)
         IX_BranchId on the three tables (recreated plain below)
       Never dropped: indexes where BranchId is only INCLUDED (step 5.8 refuses
       instead if that would block the ALTER), PKs, unique constraints, and
       non-Branch FKs. Pre-drop definitions are in the _migmeta_* tables. */
    DECLARE tbl_cursor CURSOR LOCAL FAST_FORWARD FOR
        SELECT v FROM (VALUES (N'itsm.MST_SupportMapping'), (N'itsm.MST_SupportGroup'), (N'itsm.MST_SupportGroupMapping')) AS x (v);
    OPEN tbl_cursor;
    FETCH NEXT FROM tbl_cursor INTO @tbl;
    WHILE @@FETCH_STATUS = 0
    BEGIN
        SET @sql = N'';

        -- FKs: BranchId -> MST_Branch.Id
        SELECT @sql = @sql
            + N'ALTER TABLE ' + QUOTENAME(OBJECT_SCHEMA_NAME(fk.parent_object_id))
            + N'.' + QUOTENAME(OBJECT_NAME(fk.parent_object_id))
            + N' DROP CONSTRAINT ' + QUOTENAME(fk.name) + N';'
        FROM sys.foreign_keys AS fk
        INNER JOIN sys.foreign_key_columns AS fkc ON fkc.constraint_object_id = fk.object_id
        INNER JOIN sys.columns AS pc ON pc.object_id = fkc.parent_object_id AND pc.column_id = fkc.parent_column_id
        INNER JOIN sys.columns AS rc ON rc.object_id = fkc.referenced_object_id AND rc.column_id = fkc.referenced_column_id
        WHERE fk.parent_object_id = OBJECT_ID(@tbl)
          AND pc.name = N'BranchId'
          AND OBJECT_NAME(fk.referenced_object_id) = N'MST_Branch'
          AND rc.name = N'Id';

        -- Indexes: BranchId must be a KEY column.
        SELECT @sql = @sql
            + N'DROP INDEX ' + QUOTENAME(ix.name)
            + N' ON ' + QUOTENAME(OBJECT_SCHEMA_NAME(ix.object_id))
            + N'.' + QUOTENAME(OBJECT_NAME(ix.object_id)) + N';'
        FROM sys.indexes AS ix
        WHERE ix.object_id = OBJECT_ID(@tbl)
          AND ix.is_primary_key = 0
          AND ix.is_unique_constraint = 0
          AND ix.type > 0
          AND ix.name IS NOT NULL
          AND EXISTS (
              SELECT 1
              FROM sys.index_columns AS ic
              INNER JOIN sys.columns AS col ON col.object_id = ic.object_id AND col.column_id = ic.column_id
              WHERE ic.object_id = ix.object_id AND ic.index_id = ix.index_id
                AND col.name = N'BranchId'
                AND ic.is_included_column = 0);  -- KEY only

        IF LEN(@sql) > 0
            EXEC sys.sp_executesql @sql;

        IF EXISTS (
            SELECT 1 FROM sys.columns
            WHERE object_id = OBJECT_ID(@tbl) AND name = N'BranchId' AND is_nullable = 0)
        BEGIN
            SET @sql = N'ALTER TABLE ' + @tbl + N' ALTER COLUMN BranchId INT NULL;';
            EXEC sys.sp_executesql @sql;
        END;

        FETCH NEXT FROM tbl_cursor INTO @tbl;
    END;
    CLOSE tbl_cursor;
    DEALLOCATE tbl_cursor;

    /* Recreate plain BranchId indexes + Branch FKs (column-validated). */
    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportMapping') AND name = N'IX_BranchId')
        CREATE INDEX IX_BranchId ON itsm.MST_SupportMapping (BranchId);
    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportGroup') AND name = N'IX_BranchId')
        CREATE INDEX IX_BranchId ON itsm.MST_SupportGroup (BranchId);
    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportGroupMapping') AND name = N'IX_BranchId')
        CREATE INDEX IX_BranchId ON itsm.MST_SupportGroupMapping (BranchId);

    IF NOT EXISTS (
        SELECT 1 FROM sys.foreign_keys AS fk
        INNER JOIN sys.foreign_key_columns AS fkc ON fkc.constraint_object_id = fk.object_id
        INNER JOIN sys.columns AS pc ON pc.object_id = fkc.parent_object_id AND pc.column_id = fkc.parent_column_id
        INNER JOIN sys.columns AS rc ON rc.object_id = fkc.referenced_object_id AND rc.column_id = fkc.referenced_column_id
        WHERE fk.parent_object_id = OBJECT_ID(N'itsm.MST_SupportMapping')
          AND pc.name = N'BranchId' AND rc.name = N'Id'
          AND fk.referenced_object_id = OBJECT_ID(N'dbo.MST_Branch'))
        ALTER TABLE itsm.MST_SupportMapping WITH CHECK
            ADD CONSTRAINT [FK_itsm.MST_SupportMapping_dbo.MST_Branch_BranchId]
            FOREIGN KEY (BranchId) REFERENCES dbo.MST_Branch (Id);

    IF NOT EXISTS (
        SELECT 1 FROM sys.foreign_keys AS fk
        INNER JOIN sys.foreign_key_columns AS fkc ON fkc.constraint_object_id = fk.object_id
        INNER JOIN sys.columns AS pc ON pc.object_id = fkc.parent_object_id AND pc.column_id = fkc.parent_column_id
        INNER JOIN sys.columns AS rc ON rc.object_id = fkc.referenced_object_id AND rc.column_id = fkc.referenced_column_id
        WHERE fk.parent_object_id = OBJECT_ID(N'itsm.MST_SupportGroup')
          AND pc.name = N'BranchId' AND rc.name = N'Id'
          AND fk.referenced_object_id = OBJECT_ID(N'dbo.MST_Branch'))
        ALTER TABLE itsm.MST_SupportGroup WITH CHECK
            ADD CONSTRAINT [FK_itsm.MST_SupportGroup_dbo.MST_Branch_BranchId]
            FOREIGN KEY (BranchId) REFERENCES dbo.MST_Branch (Id);

    IF NOT EXISTS (
        SELECT 1 FROM sys.foreign_keys AS fk
        INNER JOIN sys.foreign_key_columns AS fkc ON fkc.constraint_object_id = fk.object_id
        INNER JOIN sys.columns AS pc ON pc.object_id = fkc.parent_object_id AND pc.column_id = fkc.parent_column_id
        INNER JOIN sys.columns AS rc ON rc.object_id = fkc.referenced_object_id AND rc.column_id = fkc.referenced_column_id
        WHERE fk.parent_object_id = OBJECT_ID(N'itsm.MST_SupportGroupMapping')
          AND pc.name = N'BranchId' AND rc.name = N'Id'
          AND fk.referenced_object_id = OBJECT_ID(N'dbo.MST_Branch'))
        ALTER TABLE itsm.MST_SupportGroupMapping WITH CHECK
            ADD CONSTRAINT [FK_itsm.MST_SupportGroupMapping_dbo.MST_Branch_BranchId]
            FOREIGN KEY (BranchId) REFERENCES dbo.MST_Branch (Id);

    /* ---------------- 9.4 CompanyId NOT NULL + company-scoped indexes ---------------- */
    EXEC sys.sp_executesql N'ALTER TABLE itsm.MST_SupportMapping ALTER COLUMN CompanyId INT NOT NULL;';

    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportMapping') AND name = N'IX_MST_SupportMapping_Company')
        EXEC sys.sp_executesql N'CREATE INDEX IX_MST_SupportMapping_Company ON itsm.MST_SupportMapping (CompanyId);';
    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportGroup') AND name = N'IX_MST_SupportGroup_Company')
        CREATE INDEX IX_MST_SupportGroup_Company ON itsm.MST_SupportGroup (CompanyId);
    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportGroupMapping') AND name = N'IX_MST_SupportGroupMapping_Company')
        CREATE INDEX IX_MST_SupportGroupMapping_Company ON itsm.MST_SupportGroupMapping (CompanyId);

    /* ---------------- 9.5 Duplicate guard, then filtered unique indexes ---------------- */
    SET @fail = NULL;
    EXEC sys.sp_executesql N'
SET @f = CASE
    WHEN EXISTS (SELECT 1 FROM itsm.MST_SupportMapping
                 WHERE IsActive = 1 AND SubCategoryId IS NULL AND ItemId IS NULL AND CategoryId IS NOT NULL
                 GROUP BY CompanyId, CategoryId HAVING COUNT(*) > 1)
        THEN N''duplicate active Parent agent nodes''
    WHEN EXISTS (SELECT 1 FROM itsm.MST_SupportMapping
                 WHERE IsActive = 1 AND SubCategoryId IS NOT NULL AND ItemId IS NULL
                 GROUP BY CompanyId, CategoryId, SubCategoryId HAVING COUNT(*) > 1)
        THEN N''duplicate active Category agent nodes''
    WHEN EXISTS (SELECT 1 FROM itsm.MST_SupportMapping
                 WHERE IsActive = 1 AND ItemId IS NOT NULL
                 GROUP BY CompanyId, CategoryId, SubCategoryId, ItemId HAVING COUNT(*) > 1)
        THEN N''duplicate active Item agent nodes''
    WHEN EXISTS (SELECT 1 FROM itsm.MST_SupportGroup
                 WHERE IsActive = 1 AND IsCompanyDefault = 1
                 GROUP BY CompanyId HAVING COUNT(*) > 1)
        THEN N''more than one active company default group''
    WHEN EXISTS (SELECT 1 FROM itsm.MST_SupportGroupMapping
                 WHERE IsActive = 1 AND SubCategoryId IS NULL AND ItemId IS NULL
                 GROUP BY CompanyId, CategoryId HAVING COUNT(*) > 1)
        THEN N''duplicate active Parent group nodes''
    WHEN EXISTS (SELECT 1 FROM itsm.MST_SupportGroupMapping
                 WHERE IsActive = 1 AND SubCategoryId IS NOT NULL AND ItemId IS NULL
                 GROUP BY CompanyId, CategoryId, SubCategoryId HAVING COUNT(*) > 1)
        THEN N''duplicate active Category group nodes''
    WHEN EXISTS (SELECT 1 FROM itsm.MST_SupportGroupMapping
                 WHERE IsActive = 1 AND ItemId IS NOT NULL
                 GROUP BY CompanyId, CategoryId, SubCategoryId, ItemId HAVING COUNT(*) > 1)
        THEN N''duplicate active Item group nodes''
    ELSE NULL
END;',
        N'@f NVARCHAR(500) OUTPUT', @f = @fail OUTPUT;

    IF @fail IS NOT NULL
    BEGIN
        SET @msg = N'Phase F1.1 refuse: ' + @fail + N' before unique index creation.';
        THROW 50040, @msg, 1;
    END;

    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportMapping') AND name = N'UIX_MST_SupportMapping_ActiveParent')
        EXEC sys.sp_executesql N'CREATE UNIQUE INDEX UIX_MST_SupportMapping_ActiveParent ON itsm.MST_SupportMapping (CompanyId, CategoryId) WHERE IsActive = 1 AND SubCategoryId IS NULL AND ItemId IS NULL AND CategoryId IS NOT NULL;';

    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportMapping') AND name = N'UIX_MST_SupportMapping_ActiveCategory')
        EXEC sys.sp_executesql N'CREATE UNIQUE INDEX UIX_MST_SupportMapping_ActiveCategory ON itsm.MST_SupportMapping (CompanyId, CategoryId, SubCategoryId) WHERE IsActive = 1 AND SubCategoryId IS NOT NULL AND ItemId IS NULL;';

    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportMapping') AND name = N'UIX_MST_SupportMapping_ActiveItem')
        EXEC sys.sp_executesql N'CREATE UNIQUE INDEX UIX_MST_SupportMapping_ActiveItem ON itsm.MST_SupportMapping (CompanyId, CategoryId, SubCategoryId, ItemId) WHERE IsActive = 1 AND ItemId IS NOT NULL;';

    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportGroup') AND name = N'UIX_MST_SupportGroup_OneActiveCompanyDefault')
        EXEC sys.sp_executesql N'CREATE UNIQUE INDEX UIX_MST_SupportGroup_OneActiveCompanyDefault ON itsm.MST_SupportGroup (CompanyId) WHERE IsActive = 1 AND IsCompanyDefault = 1;';

    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportGroupMapping') AND name = N'UIX_MST_SupportGroupMapping_ActiveParent')
        EXEC sys.sp_executesql N'CREATE UNIQUE INDEX UIX_MST_SupportGroupMapping_ActiveParent ON itsm.MST_SupportGroupMapping (CompanyId, CategoryId) WHERE IsActive = 1 AND SubCategoryId IS NULL AND ItemId IS NULL;';

    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportGroupMapping') AND name = N'UIX_MST_SupportGroupMapping_ActiveCategory')
        EXEC sys.sp_executesql N'CREATE UNIQUE INDEX UIX_MST_SupportGroupMapping_ActiveCategory ON itsm.MST_SupportGroupMapping (CompanyId, CategoryId, SubCategoryId) WHERE IsActive = 1 AND SubCategoryId IS NOT NULL AND ItemId IS NULL;';

    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportGroupMapping') AND name = N'UIX_MST_SupportGroupMapping_ActiveItem')
        EXEC sys.sp_executesql N'CREATE UNIQUE INDEX UIX_MST_SupportGroupMapping_ActiveItem ON itsm.MST_SupportGroupMapping (CompanyId, CategoryId, SubCategoryId, ItemId) WHERE IsActive = 1 AND ItemId IS NOT NULL;';

    /* ================================================================== */
    /* 10. Full postconditions before COMMIT                               */
    /* ================================================================== */
    -- Pass 4 re-runs the complete already-applied condition set (schema,
    -- indexes, FKs, data) plus the POST backup comparisons.
    SET @pass = 4;
    GOTO state_check;

pass4_done:
    IF @fail IS NOT NULL
    BEGIN
        SET @msg = N'Phase F1.1 postcondition failed: ' + @fail + N'. Rolling back.';
        THROW 50090, @msg, 1;
    END;

    IF ISNULL(@deactivatedCount, -1) <> 2
        THROW 50091, N'Phase F1.1 postcondition failed: first-apply deactivation count was not exactly 2.', 1;

    -- Tickets unchanged vs snapshot (row-level, not checksum alone).
    IF EXISTS (
        SELECT 1
        FROM itsm.Tickets AS t
        FULL OUTER JOIN itsm._migmeta_ticket_routing_20261204 AS s ON s.TicketId = t.Id
        WHERE t.Id IS NULL OR s.TicketId IS NULL
           OR ISNULL(t.AssigneeCode, NCHAR(1)) <> ISNULL(s.AssigneeCode, NCHAR(1))
           OR ISNULL(t.SupportGroupId, -1) <> ISNULL(s.SupportGroupId, -1)
           OR ISNULL(t.BranchId, -1) <> ISNULL(s.BranchId, -1)
           OR ISNULL(t.CompanyId, -1) <> ISNULL(s.CompanyId, -1))
        THROW 50092, N'Phase F1.1 postcondition failed: ticket routing values changed (or tickets were added/removed) during the migration.', 1;

    -- Deactivated-default agents remain Active employees (accounts untouched).
    IF NOT EXISTS (SELECT 1 FROM dbo.MST_UserMaster WHERE EmployeeCode = @ExpectedBranchDefaultCode1 AND EmployeeStatus = N'Active')
       OR NOT EXISTS (SELECT 1 FROM dbo.MST_UserMaster WHERE EmployeeCode = @ExpectedBranchDefaultCode2 AND EmployeeStatus = N'Active')
        THROW 50093, N'Phase F1.1 postcondition failed: B0704/AHO085 employee accounts are not Active.', 1;

    -- F1.3: CompanyId snapshot must remain complete and equal to live before COMMIT.
    IF OBJECT_ID(N'itsm._migmeta_supportmapping_company_20261204', N'U') IS NULL
        THROW 50094, N'Phase F1.3 postcondition failed: itsm._migmeta_supportmapping_company_20261204 missing before COMMIT.', 1;

    EXEC sys.sp_executesql N'
SELECT @d = COUNT(*)
FROM itsm.MST_SupportMapping AS m
FULL OUTER JOIN itsm._migmeta_supportmapping_company_20261204 AS s ON s.SupportMappingId = m.Id
WHERE m.Id IS NULL OR s.SupportMappingId IS NULL
   OR EXISTS (SELECT m.CompanyId EXCEPT SELECT s.CompanyId)
   OR s.CompanyId IS NULL;',
        N'@d INT OUTPUT', @d = @n OUTPUT;
    IF @n > 0
        THROW 50095, N'Phase F1.3 postcondition failed: SupportMapping CompanyId snapshot incomplete or diverges from live before COMMIT.', 1;

    /* ================================================================== */
    /* 11. COMMIT                                                          */
    /* ================================================================== */
    COMMIT TRANSACTION;
    SET @committed = 1;
    PRINT N'Phase F1.3: COMMIT succeeded. Migration applied atomically (CompanyId snapshot preserved).';

post_commit_verify:
    /* ---------------------------------------------------------------- */
    /* Informational only. A failure here happens AFTER the commit (or  */
    /* on the already-applied path with no transaction at all) and does */
    /* NOT mean anything was rolled back.                               */
    /* ---------------------------------------------------------------- */
    BEGIN TRY
        SELECT N'F1.1 VERIFY status' AS ResultSet,
               @@SERVERNAME AS ServerName,
               DB_NAME() AS DbName,
               SYSUTCDATETIME() AS VerifiedAtUtc,
               @alreadyApplied AS WasAlreadyApplied,
               @committed AS CommittedByThisRun;

        EXEC sys.sp_executesql N'
SELECT N''F1.1 VERIFY agent mappings'' AS ResultSet,
       m.Id, m.CompanyId, m.BranchId, m.IsBranchDefault, m.IsActive,
       m.CategoryId, m.SubCategoryId, m.ItemId, m.SupportAgentCode,
       u.EmployeeStatus, u.CompanyId AS AgentCompanyId
FROM itsm.MST_SupportMapping AS m
LEFT JOIN dbo.MST_UserMaster AS u ON u.EmployeeCode = m.SupportAgentCode
ORDER BY m.Id;';

        EXEC sys.sp_executesql N'
SELECT N''F1.1 VERIFY groups'' AS ResultSet,
       g.Id, g.CompanyId, g.BranchId, g.Name, g.IsActive, g.IsCompanyDefault
FROM itsm.MST_SupportGroup AS g
ORDER BY g.Id;';

        SELECT N'F1.1 VERIFY group mappings' AS ResultSet, *
        FROM itsm.MST_SupportGroupMapping
        ORDER BY Id;

        SELECT N'F1.1 VERIFY Phase E indexes' AS ResultSet,
               OBJECT_NAME(i.object_id) AS TableName, i.name, i.is_unique, i.has_filter, i.filter_definition
        FROM sys.indexes AS i
        WHERE i.object_id IN (
                OBJECT_ID(N'itsm.MST_SupportMapping'),
                OBJECT_ID(N'itsm.MST_SupportGroup'),
                OBJECT_ID(N'itsm.MST_SupportGroupMapping'))
          AND (i.name LIKE N'UIX[_]%' OR i.name LIKE N'IX[_]%Company%' OR i.name = N'IX_BranchId' OR i.name = N'IX_ItemId')
        ORDER BY TableName, i.name;

        SELECT N'F1.1 VERIFY migration history note' AS ResultSet,
               CASE WHEN OBJECT_ID(N'itsm.__MigrationHistory', N'U') IS NULL
                    THEN N'itsm.__MigrationHistory absent'
                    ELSE N'itsm.__MigrationHistory present - DBA path must NOT insert 202612041200000; do not run EF Update-Database for this migration on this DB'
               END AS Guidance;
    END TRY
    BEGIN CATCH
        PRINT N'Post-commit verification query failed (transaction already committed): ' + ERROR_MESSAGE();
    END CATCH;
END TRY
BEGIN CATCH
    -- Outer CATCH is for pre-commit failures (guards, refusals, work, postconditions).
    SET @err = ERROR_MESSAGE();
    SET @errNumber = ERROR_NUMBER();

    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;

    IF @committed = 0
    BEGIN
        RAISERROR(N'Phase F1.1 FAILED before COMMIT; any open transaction was rolled back and nothing was committed (error %d): %s', 16, 1, @errNumber, @err);
    END
    ELSE
    BEGIN
        -- Not expected: the COMMIT already succeeded, so the migration IS applied.
        RAISERROR(N'Phase F1.1 unexpected error AFTER COMMIT (error %d): %s. The migration transaction was already committed; nothing was rolled back. Re-run to confirm the already-applied path.', 16, 1, @errNumber, @err);
    END;

    THROW;
END CATCH;
