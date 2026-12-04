-- =============================================================================
-- When: 2026-12-04 (Phase F1.3 corrective)
-- Why:  Atomic rollback companion for the Phase E company-wide category routing
--       apply script. F1.3 requires itsm._migmeta_supportmapping_company_20261204
--       and parks CompanyId-only SupportMapping drift. Retains F1.2 behaviour:
--       before any restore, park ADDED and MODIFIED live SupportMapping /
--       SupportGroup / SupportGroupMapping rows (not only Id-not-in-backup
--       orphans), including Phase E-only column values that rollback will reset.
--       SupportGroupMember ADDED/MODIFIED/DELETED comparison and exact restore
--       are retained.
-- What: Baseline-compatible rollback of routing data + BranchId NOT NULL indexes
--       and FKs from itsm._bak_*_20261204. Preserves every backup / _migmeta /
--       _rb_ table. Default keeps Phase E columns (@DropPhaseEColumns=0) — this
--       is NOT an exact baseline schema reconstruction unless that flag is 1.
-- Branch/Baseline (carried unchanged from the F1 header; NOT re-verified here):
--       Branch   cursor/itsm-phase1b-controlled-uat-consolidated
--       Baseline 783846816e7c4b8617c743f97be82e576ab73843
-- Target site: appsuat.anmolindustries.com (NOT executed by the agent)
-- =============================================================================
--
-- OPERATOR MUST SET BOTH @ExpectedServerName AND @ExpectedDatabaseName below to
-- the approved UAT values (exact @@SERVERNAME and exact DB_NAME(); binary,
-- case-sensitive comparison). Leaving either as REPLACE_ME forces a refuse.
-- Roll the application back to baseline 7838468 (or stop it) before running.
--
-- Evidence the apply script leaves behind (this script needs the first six):
--   REQUIRED  itsm._bak_SupportMapping_20261204
--             itsm._bak_SupportGroup_20261204
--             itsm._bak_SupportGroupMapping_20261204
--             itsm._bak_SupportGroupMember_20261204
--             itsm._migmeta_ticket_routing_20261204
--             itsm._migmeta_supportmapping_company_20261204  (F1.3 CompanyId snap;
--               Id set must equal _bak_SupportMapping, not post-UAT live)
--   OPTIONAL  itsm._migmeta_run_20261204, itsm._migmeta_indexes_20261204,
--             itsm._migmeta_fks_20261204 (never read, never dropped).
-- If ANY required table is missing the script REFUSES. It never creates an
-- empty stand-in, because an empty backup would "restore" nothing and look
-- like success.
--
-- What this script does (all inside ONE transaction):
--   1. Parks divergent live configuration into itsm._rb_* BEFORE restore:
--        _rb_SupportMapping_20261204        ADDED or MODIFIED vs backup
--                                           (common columns + Phase E values
--                                           that rollback will clear/reset +
--                                           CompanyId-only drift vs apply snap)
--        _rb_SupportGroup_20261204          MODIFIED vs backup / Phase E reset
--                                           (ADDED groups still REFUSE — manual
--                                           review; never silently deleted)
--        _rb_SupportGroupMapping_20261204   ADDED or MODIFIED vs backup
--                                           (includes ItemId / audit columns)
--        _rb_SupportGroupMember_20261204    ADDED or MODIFIED vs backup
--      Each holding table carries RbChangeKind (ADDED / MODIFIED) and
--      RbNotedAtUtc and preserves the live Id. Existing _rb_* tables must match
--      the freshly computed divergence set or the script THROWS stale. Never
--      appends to, truncates or drops an _rb_ table.
--   2. Restores MST_SupportGroupMember from backup (park -> delete extras ->
--      insert missing -> update) and verifies exact equality on SupportGroupId,
--      EmployeeCode, IsTeamLeader, IsActive, CreatedOn, ModifiedOn + row count.
--   3. Builds itsm._rb_PhaseE_UatTickets_20261204 for MANUAL review (NEW /
--      ASSIGNEE / GROUP / BRANCH / COMPANY / MULTI vs apply-time ticket snap).
--      Tickets / approvals / audits are NEVER rewritten.
--   4. Restores Mapping / Group / GroupMapping from backup (backup column list),
--      forces IsCompanyDefault = 0 and clears GroupMapping.ItemId ONLY AFTER
--      those live values were parked when divergent.
--   5. Restores baseline-compatible schema: BranchId NOT NULL; IX_BranchId;
--      Company_Branch indexes; BranchId-keyed R6 UIXes; Branch FKs. Phase E
--      indexes dropped by name. Phase E columns KEPT unless
--      @DropPhaseEColumns = 1 (owner-approved).
--   6. Verifies every postcondition before COMMIT.
--
-- BranchId index rule: only indexes where BranchId is a KEY column
-- (is_included_column = 0) are dropped for the ALTER COLUMN. If BranchId is
-- only an INCLUDED column of an index (or is part of a PK / unique constraint,
-- or keys a clustered index) the script REFUSES (51009) instead of guessing.
--
-- Phase E columns (Mapping.CompanyId, Mapping/GroupMapping CreatedByCode and
-- ModifiedByCode, Group.IsCompanyDefault, GroupMapping.ItemId) are KEPT by
-- default so history survives. @DropPhaseEColumns = 1 drops only columns that
-- are NOT present in the corresponding _bak_ table, and needs explicit owner
-- approval. SupportMapping.CompanyId is NEVER modified by baseline-compatible
-- rollback; CompanyId-only UAT drift is parked using the apply-time snapshot.
-- SupportMapping.ModifiedByCode is cleared to NULL for all rows (the apply
-- script stamped the actor on the two deactivated defaults and their
-- ModifiedOn is restored from the backup) — but only after parking divergent
-- live images.
--
-- Does NOT: rewrite tickets / approvals / audits, drop any _bak_ / _migmeta_
-- table, drop any _rb_ table, touch itsm.__MigrationHistory, change employees,
-- silently delete a newly created SupportGroup, or resolve the open
-- Auditor-finalization procedure conflict.
--
-- Transaction model:
--   Single batch (no GO). SET XACT_ABORT ON. Identity + evidence + schema
--   guards (catalog / existence only, no locks) run BEFORE BEGIN TRANSACTION.
--   One BEGIN TRANSACTION, one COMMIT. Destructive work, membership restore,
--   ticket evidence capture, schema restore and ALL postconditions are inside
--   the transaction. Any failure before COMMIT rolls everything back (including
--   holding tables created in it). Post-COMMIT verification runs in its own
--   TRY/CATCH and can only PRINT that verification failed AFTER commit; it never
--   claims a rollback. The outer CATCH says "rolled back" only when this batch
--   actually issued a ROLLBACK, and says "nothing changed" for pre-transaction
--   refusals.
--
-- Single-batch implementation notes (read before editing):
--   * Statements naming Phase E columns, _rb_ tables or columns discovered from
--     the backup tables are dynamic SQL on purpose, so batch compilation does
--     not depend on the current schema shape.
--   * Ticket rows are not locked (would stall the live app). A ticket change
--     between the in-transaction snapshot and the final check fails the final
--     check and rolls back; re-run in a quiet window.
--   * This file has not been executed by the author. Review it, then dry-run it
--     on a restored copy before appsuat.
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
    RAISERROR(N'Phase F1.2 rollback refuse: run this script on a connection with no open transaction. Nothing changed.', 16, 1);
    RETURN;
END;

/* ========== OPERATOR PARAMETERS (edit before running) ========== */
DECLARE @ExpectedServerName SYSNAME = N'REPLACE_ME';   -- exact @@SERVERNAME
DECLARE @ExpectedDatabaseName SYSNAME = N'REPLACE_ME'; -- exact DB_NAME()
DECLARE @ConfirmMaintenanceWindow BIT = 0;             -- must be 1; approved quiet window only
DECLARE @DropPhaseEColumns BIT = 0;                    -- keep Phase E columns unless owner approves

/* ========== WORKING VARIABLES (do not edit) ========== */
DECLARE @committed BIT = 0;
DECLARE @rolledBack BIT = 0;
DECLARE @sql NVARCHAR(MAX);
DECLARE @msg NVARCHAR(2048);
DECLARE @fail NVARCHAR(500);
DECLARE @missing NVARCHAR(1000);
DECLARE @n INT;
DECLARE @d INT;
DECLARE @r INT;
DECLARE @err NVARCHAR(2048);
DECLARE @errNumber INT;

DECLARE @jobId INT;
DECLARE @label NVARCHAR(100);
DECLARE @live NVARCHAR(128);
DECLARE @bak NVARCHAR(128);
DECLARE @rb NVARCHAR(128);
DECLARE @isMember BIT;
DECLARE @refuseIfAdded BIT;
DECLARE @colsA NVARCHAR(MAX);
DECLARE @liveColsA NVARCHAR(MAX);
DECLARE @phaseEForceSql NVARCHAR(MAX);
DECLARE @setList NVARCHAR(MAX);
DECLARE @insCols NVARCHAR(MAX);
DECLARE @fresh NVARCHAR(MAX);
DECLARE @identOn BIT;
DECLARE @cfgAdded INT;
DECLARE @cfgModified INT;

DECLARE @tbl SYSNAME;
DECLARE @col SYSNAME;
DECLARE @seq INT;

DECLARE @memAdded INT = 0;
DECLARE @memModified INT = 0;
DECLARE @memDeleted INT = 0;
DECLARE @tkEvidence INT = 0;
DECLARE @tkGone INT = 0;

-- Restore / park / compare jobs. Restore columns come from the BACKUP table.
-- LiveColsA includes backup columns plus live Phase E-only columns so holding
-- freshness and MODIFIED detection cover values rollback will overwrite/reset.
DECLARE @Job TABLE (
    JobId INT NOT NULL PRIMARY KEY,
    Label NVARCHAR(100) NOT NULL,
    LiveObj NVARCHAR(128) NOT NULL,
    BakObj NVARCHAR(128) NOT NULL,
    RbObj NVARCHAR(128) NULL,
    IsMembership BIT NOT NULL,
    RefuseIfAdded BIT NOT NULL,     -- 1 = ADDED live rows must be refused (SupportGroup)
    ColsA NVARCHAR(MAX) NULL,      -- backup∩live comparable columns '{A}.[c1],…'
    LiveColsA NVARCHAR(MAX) NULL,  -- all live comparable columns (incl. Phase E)
    PhaseEForceSql NVARCHAR(MAX) NULL, -- extra MODIFIED predicates (Phase E resets)
    SetList NVARCHAR(MAX) NULL,    -- 'l.[c] = b.[c]' for updatable columns (not Id)
    InsCols NVARCHAR(MAX) NULL     -- '{A}.[c]' for insertable columns (incl. Id)
);

INSERT INTO @Job (JobId, Label, LiveObj, BakObj, RbObj, IsMembership, RefuseIfAdded)
VALUES
 (1, N'SupportMapping',      N'itsm.MST_SupportMapping',      N'itsm._bak_SupportMapping_20261204',      N'itsm._rb_SupportMapping_20261204',      0, 0),
 (2, N'SupportGroup',        N'itsm.MST_SupportGroup',        N'itsm._bak_SupportGroup_20261204',        N'itsm._rb_SupportGroup_20261204',        0, 1),
 (3, N'SupportGroupMapping', N'itsm.MST_SupportGroupMapping', N'itsm._bak_SupportGroupMapping_20261204', N'itsm._rb_SupportGroupMapping_20261204', 0, 0),
 (4, N'SupportGroupMember',  N'itsm.MST_SupportGroupMember',  N'itsm._bak_SupportGroupMember_20261204',  N'itsm._rb_SupportGroupMember_20261204',  1, 0);

-- Baseline index expectations (filter tokens are stored normalised: brackets,
-- parentheses and spaces removed).
DECLARE @IdxExpect TABLE (
    TableName SYSNAME NOT NULL,
    IndexName SYSNAME NOT NULL,
    IsUnique BIT NOT NULL,
    HasFilter BIT NOT NULL,
    KeyCols NVARCHAR(400) NOT NULL,
    Tok1 NVARCHAR(100) NULL,
    Tok2 NVARCHAR(100) NULL,
    Forbid NVARCHAR(100) NULL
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

INSERT INTO @IdxExpect (TableName, IndexName, IsUnique, HasFilter, KeyCols, Tok1, Tok2, Forbid)
VALUES
 (N'MST_SupportMapping',      N'IX_BranchId', 0, 0, N'BranchId', NULL, NULL, NULL),
 (N'MST_SupportGroup',        N'IX_BranchId', 0, 0, N'BranchId', NULL, NULL, NULL),
 (N'MST_SupportGroupMapping', N'IX_BranchId', 0, 0, N'BranchId', NULL, NULL, NULL),
 (N'MST_SupportGroup',        N'IX_MST_SupportGroup_Company_Branch',        0, 0, N'CompanyId,BranchId', NULL, NULL, NULL),
 (N'MST_SupportGroupMapping', N'IX_MST_SupportGroupMapping_Company_Branch', 0, 0, N'CompanyId,BranchId', NULL, NULL, NULL),
 (N'MST_SupportGroupMapping', N'UIX_MST_SupportGroupMapping_ActiveParent',   1, 1, N'CompanyId,BranchId,CategoryId',
    N'IsActive=1', N'SubCategoryIdISNULL', N'ItemId'),
 (N'MST_SupportGroupMapping', N'UIX_MST_SupportGroupMapping_ActiveCategory', 1, 1, N'CompanyId,BranchId,SubCategoryId',
    N'IsActive=1', N'SubCategoryIdISNOTNULL', N'ItemId');

-- Phase E columns eligible for the optional drop (only if absent from the backup).
DECLARE @PhaseECol TABLE (
    Seq INT NOT NULL PRIMARY KEY,
    TableName SYSNAME NOT NULL,
    BakName SYSNAME NOT NULL,
    ColName SYSNAME NOT NULL
);

INSERT INTO @PhaseECol (Seq, TableName, BakName, ColName)
VALUES
 (1, N'itsm.MST_SupportGroupMapping', N'itsm._bak_SupportGroupMapping_20261204', N'ItemId'),
 (2, N'itsm.MST_SupportGroupMapping', N'itsm._bak_SupportGroupMapping_20261204', N'CreatedByCode'),
 (3, N'itsm.MST_SupportGroupMapping', N'itsm._bak_SupportGroupMapping_20261204', N'ModifiedByCode'),
 (4, N'itsm.MST_SupportMapping',      N'itsm._bak_SupportMapping_20261204',      N'CompanyId'),
 (5, N'itsm.MST_SupportMapping',      N'itsm._bak_SupportMapping_20261204',      N'CreatedByCode'),
 (6, N'itsm.MST_SupportMapping',      N'itsm._bak_SupportMapping_20261204',      N'ModifiedByCode'),
 (7, N'itsm.MST_SupportGroup',        N'itsm._bak_SupportGroup_20261204',        N'IsCompanyDefault');

BEGIN TRY
    /* ================================================================== */
    /* 1. Identity guards (outside any transaction)                        */
    /* ================================================================== */
    IF @ExpectedServerName IS NULL
       OR LTRIM(RTRIM(@ExpectedServerName)) = N''
       OR CHARINDEX(N'REPLACE_ME', @ExpectedServerName) > 0
        THROW 51001, N'Phase F1.1 rollback refuse: set @ExpectedServerName to the exact approved @@SERVERNAME (REPLACE_ME is not accepted). Nothing changed.', 1;

    IF @ExpectedDatabaseName IS NULL
       OR LTRIM(RTRIM(@ExpectedDatabaseName)) = N''
       OR CHARINDEX(N'REPLACE_ME', @ExpectedDatabaseName) > 0
        THROW 51003, N'Phase F1.1 rollback refuse: set @ExpectedDatabaseName to the exact approved DB_NAME() (REPLACE_ME is not accepted). Nothing changed.', 1;

    IF ISNULL(@@SERVERNAME, N'') COLLATE Latin1_General_BIN2 <> @ExpectedServerName COLLATE Latin1_General_BIN2
    BEGIN
        SET @msg = N'Phase F1.1 rollback refuse: @@SERVERNAME=[' + ISNULL(@@SERVERNAME, N'<NULL>')
                 + N'] does not match @ExpectedServerName=[' + @ExpectedServerName + N']. Nothing changed.';
        THROW 51002, @msg, 1;
    END;

    IF ISNULL(DB_NAME(), N'') COLLATE Latin1_General_BIN2 <> @ExpectedDatabaseName COLLATE Latin1_General_BIN2
    BEGIN
        SET @msg = N'Phase F1.1 rollback refuse: DB_NAME()=[' + ISNULL(DB_NAME(), N'<NULL>')
                 + N'] does not match @ExpectedDatabaseName=[' + @ExpectedDatabaseName + N']. Nothing changed.';
        THROW 51004, @msg, 1;
    END;

    IF ISNULL(@ConfirmMaintenanceWindow, 0) <> 1
        THROW 51005, N'Phase F1.1 rollback refuse: @ConfirmMaintenanceWindow must be set to 1. Run only inside the approved quiet/maintenance window. Nothing changed.', 1;

    PRINT N'Phase F1.1 rollback: identity guards passed. Server=[' + @@SERVERNAME + N'] Database=[' + DB_NAME() + N'].';

    /* ================================================================== */
    /* 2. Evidence + schema guards (catalog only, no locks, no writes)     */
    /* ================================================================== */
    -- 2.1 Live tables must exist.
    SET @missing = N'';
    SELECT @missing = @missing + v.nm + N'; '
    FROM (VALUES
        (N'itsm.MST_SupportMapping'), (N'itsm.MST_SupportGroup'), (N'itsm.MST_SupportGroupMapping'),
        (N'itsm.MST_SupportGroupMember'), (N'itsm.Tickets'), (N'dbo.MST_Branch')
    ) AS v (nm)
    WHERE OBJECT_ID(v.nm, N'U') IS NULL;

    IF LEN(@missing) > 0
    BEGIN
        SET @msg = N'Phase F1.1 rollback refuse: live table(s) missing: ' + @missing + N'Nothing changed.';
        THROW 51006, @msg, 1;
    END;

    -- 2.2 ALL required evidence must exist. Nothing is created to stand in for it.
    SET @missing = N'';
    SELECT @missing = @missing + v.nm + N'; '
    FROM (VALUES
        (N'itsm._bak_SupportMapping_20261204'),
        (N'itsm._bak_SupportGroup_20261204'),
        (N'itsm._bak_SupportGroupMapping_20261204'),
        (N'itsm._bak_SupportGroupMember_20261204'),
        (N'itsm._migmeta_ticket_routing_20261204'),
        (N'itsm._migmeta_supportmapping_company_20261204')
    ) AS v (nm)
    WHERE OBJECT_ID(v.nm, N'U') IS NULL;

    IF LEN(@missing) > 0
    BEGIN
        SET @msg = N'Phase F1.3 rollback refuse: required evidence table(s) missing: ' + @missing
                 + N'No empty stand-in is created and nothing changed. Recover the apply-run evidence (incl. CompanyId snapshot) before rolling back.';
        THROW 51007, @msg, 1;
    END;

    -- 2.3 Required columns on live, backup and snapshot tables.
    SET @missing = N'';
    SELECT @missing = @missing + v.t + N'.' + v.c + N'; '
    FROM (VALUES
        (N'itsm.MST_SupportMapping', N'Id'), (N'itsm.MST_SupportMapping', N'BranchId'), (N'itsm.MST_SupportMapping', N'CompanyId'),
        (N'itsm.MST_SupportGroup', N'Id'), (N'itsm.MST_SupportGroup', N'BranchId'), (N'itsm.MST_SupportGroup', N'CompanyId'),
        (N'itsm.MST_SupportGroupMapping', N'Id'), (N'itsm.MST_SupportGroupMapping', N'BranchId'),
        (N'itsm.MST_SupportGroupMapping', N'CompanyId'), (N'itsm.MST_SupportGroupMapping', N'CategoryId'),
        (N'itsm.MST_SupportGroupMapping', N'SubCategoryId'), (N'itsm.MST_SupportGroupMapping', N'IsActive'),
        (N'itsm.MST_SupportGroupMember', N'Id'), (N'itsm.MST_SupportGroupMember', N'SupportGroupId'),
        (N'itsm.MST_SupportGroupMember', N'EmployeeCode'), (N'itsm.MST_SupportGroupMember', N'IsTeamLeader'),
        (N'itsm.MST_SupportGroupMember', N'IsActive'), (N'itsm.MST_SupportGroupMember', N'CreatedOn'),
        (N'itsm.MST_SupportGroupMember', N'ModifiedOn'),
        (N'itsm.Tickets', N'Id'), (N'itsm.Tickets', N'TicketNumber'), (N'itsm.Tickets', N'AssigneeCode'),
        (N'itsm.Tickets', N'SupportGroupId'), (N'itsm.Tickets', N'BranchId'), (N'itsm.Tickets', N'CompanyId'),
        (N'itsm.Tickets', N'CreatedOn'),
        (N'dbo.MST_Branch', N'Id'),
        (N'itsm._bak_SupportMapping_20261204', N'Id'), (N'itsm._bak_SupportMapping_20261204', N'BranchId'),
        (N'itsm._bak_SupportGroup_20261204', N'Id'), (N'itsm._bak_SupportGroup_20261204', N'BranchId'),
        (N'itsm._bak_SupportGroupMapping_20261204', N'Id'), (N'itsm._bak_SupportGroupMapping_20261204', N'BranchId'),
        (N'itsm._bak_SupportGroupMember_20261204', N'Id'), (N'itsm._bak_SupportGroupMember_20261204', N'SupportGroupId'),
        (N'itsm._bak_SupportGroupMember_20261204', N'EmployeeCode'), (N'itsm._bak_SupportGroupMember_20261204', N'IsTeamLeader'),
        (N'itsm._bak_SupportGroupMember_20261204', N'IsActive'), (N'itsm._bak_SupportGroupMember_20261204', N'CreatedOn'),
        (N'itsm._bak_SupportGroupMember_20261204', N'ModifiedOn'),
        (N'itsm._migmeta_ticket_routing_20261204', N'TicketId'), (N'itsm._migmeta_ticket_routing_20261204', N'AssigneeCode'),
        (N'itsm._migmeta_ticket_routing_20261204', N'SupportGroupId'), (N'itsm._migmeta_ticket_routing_20261204', N'BranchId'),
        (N'itsm._migmeta_ticket_routing_20261204', N'CompanyId'),
        (N'itsm._migmeta_supportmapping_company_20261204', N'SupportMappingId'),
        (N'itsm._migmeta_supportmapping_company_20261204', N'CompanyId'),
        (N'itsm._migmeta_supportmapping_company_20261204', N'CapturedAtUtc')
    ) AS v (t, c)
    WHERE COL_LENGTH(v.t, v.c) IS NULL;

    IF LEN(@missing) > 0
    BEGIN
        SET @msg = N'Phase F1.1 rollback refuse: required column(s) missing (schema not recognised): ' + @missing + N'Nothing changed.';
        THROW 51008, @msg, 1;
    END;

    -- 2.4 Schema drift: every backup column must exist live; live-only columns must
    --     be Phase E additions (membership: live and backup column sets must be equal).
    SELECT @n = COUNT(*)
    FROM (VALUES
        (N'itsm.MST_SupportMapping',      N'itsm._bak_SupportMapping_20261204'),
        (N'itsm.MST_SupportGroup',        N'itsm._bak_SupportGroup_20261204'),
        (N'itsm.MST_SupportGroupMapping', N'itsm._bak_SupportGroupMapping_20261204'),
        (N'itsm.MST_SupportGroupMember',  N'itsm._bak_SupportGroupMember_20261204')
    ) AS v (lv, bk)
    INNER JOIN sys.columns AS bc ON bc.object_id = OBJECT_ID(v.bk)
    WHERE NOT EXISTS (
        SELECT 1 FROM sys.columns AS lc
        WHERE lc.object_id = OBJECT_ID(v.lv) AND lc.name = bc.name);

    IF @n > 0
    BEGIN
        SET @msg = N'Phase F1.1 rollback refuse: ' + CAST(@n AS NVARCHAR(12))
                 + N' backup column(s) no longer exist on the live table. Schema drift; DBA review required. Nothing changed.';
        THROW 51008, @msg, 1;
    END;

    SELECT @n = COUNT(*)
    FROM (VALUES
        (N'itsm.MST_SupportMapping',      N'itsm._bak_SupportMapping_20261204'),
        (N'itsm.MST_SupportGroup',        N'itsm._bak_SupportGroup_20261204'),
        (N'itsm.MST_SupportGroupMapping', N'itsm._bak_SupportGroupMapping_20261204'),
        (N'itsm.MST_SupportGroupMember',  N'itsm._bak_SupportGroupMember_20261204')
    ) AS v (lv, bk)
    INNER JOIN sys.columns AS lc ON lc.object_id = OBJECT_ID(v.lv)
    WHERE NOT EXISTS (
            SELECT 1 FROM sys.columns AS bc
            WHERE bc.object_id = OBJECT_ID(v.bk) AND bc.name = lc.name)
      AND NOT EXISTS (
            SELECT 1
            FROM (VALUES
                (N'MST_SupportMapping', N'CompanyId'),
                (N'MST_SupportMapping', N'CreatedByCode'),
                (N'MST_SupportMapping', N'ModifiedByCode'),
                (N'MST_SupportGroup', N'IsCompanyDefault'),
                (N'MST_SupportGroupMapping', N'ItemId'),
                (N'MST_SupportGroupMapping', N'CreatedByCode'),
                (N'MST_SupportGroupMapping', N'ModifiedByCode')
            ) AS pe (t, c)
            WHERE pe.t = OBJECT_NAME(lc.object_id) AND pe.c = lc.name);

    IF @n > 0
    BEGIN
        SET @msg = N'Phase F1.1 rollback refuse: ' + CAST(@n AS NVARCHAR(12))
                 + N' live column(s) are neither in the backup nor known Phase E additions. Schema drift; DBA review required. Nothing changed.';
        THROW 51008, @msg, 1;
    END;

    -- 2.5 BranchId ALTER blockers that this script must not "fix" by dropping.
    SELECT @n = COUNT(*)
    FROM sys.indexes AS ix
    INNER JOIN sys.index_columns AS ic ON ic.object_id = ix.object_id AND ic.index_id = ix.index_id
    INNER JOIN sys.columns AS col ON col.object_id = ic.object_id AND col.column_id = ic.column_id
    WHERE ix.object_id IN (
            OBJECT_ID(N'itsm.MST_SupportMapping'),
            OBJECT_ID(N'itsm.MST_SupportGroup'),
            OBJECT_ID(N'itsm.MST_SupportGroupMapping'))
      AND ix.type > 0
      AND col.name = N'BranchId'
      AND (   ic.is_included_column = 1                       -- INCLUDED only: refuse
           OR ix.is_primary_key = 1                           -- PK / unique constraint: cannot drop
           OR ix.is_unique_constraint = 1
           OR (ic.is_included_column = 0 AND ix.type = 1));   -- clustered KEY index: dropping would heap the table
    IF @n > 0
        THROW 51009, N'Phase F1.1 rollback refuse: BranchId is an INCLUDED column of an index, part of a PK/unique constraint, or keys a clustered index on a routing table. ALTER COLUMN BranchId NOT NULL cannot proceed and this script drops only non-clustered indexes where BranchId is a KEY column. DBA decision required. Nothing changed.', 1;

    -- 2.6 Column discovery from the BACKUP tables (restore / compare lists).
    UPDATE j
    SET j.ColsA = STUFF((
            SELECT N',{A}.' + QUOTENAME(bc.name)
            FROM sys.columns AS bc
            INNER JOIN sys.columns AS lc ON lc.object_id = OBJECT_ID(j.LiveObj) AND lc.name = bc.name
            WHERE bc.object_id = OBJECT_ID(j.BakObj)
              AND bc.system_type_id NOT IN (34, 35, 99, 189, 240, 241)
            ORDER BY bc.column_id
            FOR XML PATH(N''), TYPE).value(N'.[1]', N'nvarchar(max)'), 1, 1, N''),
        j.LiveColsA = STUFF((
            SELECT N',{A}.' + QUOTENAME(lc.name)
            FROM sys.columns AS lc
            WHERE lc.object_id = OBJECT_ID(j.LiveObj)
              AND lc.system_type_id NOT IN (34, 35, 99, 189, 240, 241)
            ORDER BY lc.column_id
            FOR XML PATH(N''), TYPE).value(N'.[1]', N'nvarchar(max)'), 1, 1, N''),
        j.SetList = STUFF((
            SELECT N',l.' + QUOTENAME(bc.name) + N' = b.' + QUOTENAME(bc.name)
            FROM sys.columns AS bc
            INNER JOIN sys.columns AS lc ON lc.object_id = OBJECT_ID(j.LiveObj) AND lc.name = bc.name
            WHERE bc.object_id = OBJECT_ID(j.BakObj)
              AND bc.name <> N'Id'
              AND lc.is_computed = 0
              AND lc.is_identity = 0
              AND lc.system_type_id <> 189
            ORDER BY bc.column_id
            FOR XML PATH(N''), TYPE).value(N'.[1]', N'nvarchar(max)'), 1, 1, N''),
        j.InsCols = STUFF((
            SELECT N',{A}.' + QUOTENAME(bc.name)
            FROM sys.columns AS bc
            INNER JOIN sys.columns AS lc ON lc.object_id = OBJECT_ID(j.LiveObj) AND lc.name = bc.name
            WHERE bc.object_id = OBJECT_ID(j.BakObj)
              AND lc.is_computed = 0
              AND lc.system_type_id <> 189
            ORDER BY bc.column_id
            FOR XML PATH(N''), TYPE).value(N'.[1]', N'nvarchar(max)'), 1, 1, N'')
    FROM @Job AS j;

    -- Phase E-only values this script mutates after parking (capture those only),
    -- plus SupportMapping CompanyId-only drift vs the apply-time snapshot (F1.3).
    -- CompanyId itself is NOT modified by baseline-compatible rollback.
    UPDATE j
    SET j.PhaseEForceSql = STUFF((
            SELECT N' OR (' + pe.Pred + N')'
            FROM (VALUES
                (N'itsm.MST_SupportGroup',        N'IsCompanyDefault', N'ISNULL(l.IsCompanyDefault, 0) <> 0'),
                (N'itsm.MST_SupportGroupMapping', N'ItemId',           N'l.ItemId IS NOT NULL'),
                (N'itsm.MST_SupportMapping',      N'ModifiedByCode',   N'l.ModifiedByCode IS NOT NULL'),
                (N'itsm.MST_SupportMapping',      N'CompanyId',
                    N'EXISTS (SELECT 1 FROM itsm._migmeta_supportmapping_company_20261204 AS s WHERE s.SupportMappingId = l.Id AND EXISTS (SELECT l.CompanyId EXCEPT SELECT s.CompanyId))')
            ) AS pe (LiveObj, ColName, Pred)
            WHERE pe.LiveObj = j.LiveObj
              AND COL_LENGTH(j.LiveObj, pe.ColName) IS NOT NULL
              AND (
                    COL_LENGTH(j.BakObj, pe.ColName) IS NULL
                 OR pe.ColName = N'CompanyId'  -- CompanyId is Phase E on Mapping; bak lacks it; snap compares live
                  )
            FOR XML PATH(N''), TYPE).value(N'.[1]', N'nvarchar(max)'), 1, 4, N'')
    FROM @Job AS j;

    IF EXISTS (SELECT 1 FROM @Job WHERE ColsA IS NULL OR LiveColsA IS NULL OR SetList IS NULL OR InsCols IS NULL)
        THROW 51008, N'Phase F1.3 rollback refuse: could not derive restore/compare column lists from the backup/live tables. Nothing changed.', 1;

    PRINT N'Phase F1.3 rollback: evidence and schema guards passed; opening transaction.';

    /* ================================================================== */
    /* 3. BEGIN TRANSACTION + locks (before any data precondition is read) */
    /* ================================================================== */
    BEGIN TRANSACTION;

    SELECT @n = COUNT(*) FROM itsm.MST_SupportMapping WITH (UPDLOCK, HOLDLOCK);
    SELECT @n = COUNT(*) FROM itsm.MST_SupportGroup WITH (UPDLOCK, HOLDLOCK);
    SELECT @n = COUNT(*) FROM itsm.MST_SupportGroupMapping WITH (UPDLOCK, HOLDLOCK);
    SELECT @n = COUNT(*) FROM itsm.MST_SupportGroupMember WITH (UPDLOCK, HOLDLOCK);

    /* ================================================================== */
    /* 4. Data guards (under lock)                                         */
    /* ================================================================== */
    -- 4.1 Re-check the BranchId blocker under lock (catalog may have changed).
    SELECT @n = COUNT(*)
    FROM sys.indexes AS ix
    INNER JOIN sys.index_columns AS ic ON ic.object_id = ix.object_id AND ic.index_id = ix.index_id
    INNER JOIN sys.columns AS col ON col.object_id = ic.object_id AND col.column_id = ic.column_id
    WHERE ix.object_id IN (
            OBJECT_ID(N'itsm.MST_SupportMapping'),
            OBJECT_ID(N'itsm.MST_SupportGroup'),
            OBJECT_ID(N'itsm.MST_SupportGroupMapping'))
      AND ix.type > 0
      AND col.name = N'BranchId'
      AND (   ic.is_included_column = 1
           OR ix.is_primary_key = 1
           OR ix.is_unique_constraint = 1
           OR (ic.is_included_column = 0 AND ix.type = 1));
    IF @n > 0
        THROW 51009, N'Phase F1.1 rollback refuse: BranchId index blocker appeared after the pre-check. Rolled back; DBA decision required.', 1;

    -- 4.2 Newly created SupportGroups require explicit manual review (never auto-deleted).
    IF EXISTS (
        SELECT 1 FROM itsm.MST_SupportGroup AS g
        WHERE NOT EXISTS (SELECT 1 FROM itsm._bak_SupportGroup_20261204 AS b WHERE b.Id = g.Id))
        THROW 51020, N'Phase F1.2 rollback refuse: post-cutover SupportGroup rows exist (not in backup). Resolve manually before rollback; do not silently delete.', 1;

    -- 4.3 Baseline routing rows deleted since the backup cannot be re-created here.
    IF EXISTS (SELECT 1 FROM itsm._bak_SupportMapping_20261204 AS b
               WHERE NOT EXISTS (SELECT 1 FROM itsm.MST_SupportMapping AS l WHERE l.Id = b.Id))
       OR EXISTS (SELECT 1 FROM itsm._bak_SupportGroup_20261204 AS b
               WHERE NOT EXISTS (SELECT 1 FROM itsm.MST_SupportGroup AS l WHERE l.Id = b.Id))
       OR EXISTS (SELECT 1 FROM itsm._bak_SupportGroupMapping_20261204 AS b
               WHERE NOT EXISTS (SELECT 1 FROM itsm.MST_SupportGroupMapping AS l WHERE l.Id = b.Id))
        THROW 51021, N'Phase F1.1 rollback refuse: a baseline SupportMapping / SupportGroup / SupportGroupMapping row from the backup no longer exists live. It cannot be re-created by this script. DBA review required.', 1;

    -- 4.4 Backup BranchId must be restorable under NOT NULL.
    IF EXISTS (SELECT 1 FROM itsm._bak_SupportMapping_20261204 WHERE BranchId IS NULL)
       OR EXISTS (SELECT 1 FROM itsm._bak_SupportGroup_20261204 WHERE BranchId IS NULL)
       OR EXISTS (SELECT 1 FROM itsm._bak_SupportGroupMapping_20261204 WHERE BranchId IS NULL)
        THROW 51022, N'Phase F1.1 rollback refuse: a backup row has NULL BranchId; BranchId cannot be restored to NOT NULL.', 1;

    -- 4.5 F1.3: CompanyId snapshot must match the apply-time SupportMapping Id set
    --     recorded in _bak_SupportMapping_20261204 (not all current live rows).
    --     UAT-created SupportMapping rows are absent from bak/snap by design and
    --     must reach the ADDED parking path — do not refuse them here.
    --     Checks: every bak Id present in snap; no snap Id outside bak; no NULL CompanyId.
    IF EXISTS (
            SELECT 1
            FROM itsm._bak_SupportMapping_20261204 AS b
            FULL OUTER JOIN itsm._migmeta_supportmapping_company_20261204 AS s
                ON s.SupportMappingId = b.Id
            WHERE b.Id IS NULL               -- unexpected snap Id (not in bak)
               OR s.SupportMappingId IS NULL -- bak Id missing from snap
               OR s.CompanyId IS NULL)
        THROW 51023, N'Phase F1.3 rollback refuse: itsm._migmeta_supportmapping_company_20261204 does not match _bak_SupportMapping_20261204 (missing bak Ids, unexpected snap Ids, or NULL CompanyId). Live UAT-added mappings are not part of this check. Recover apply evidence before rollback.', 1;

    /* ================================================================== */
    /* 5. Ticket evidence (read-only on tickets)                           */
    /* ================================================================== */
    -- 5.1 In-transaction snapshot of live ticket routing for the final "tickets
    --     were not touched" postcondition.
    IF OBJECT_ID(N'tempdb..#RbTicketSnap') IS NOT NULL DROP TABLE #RbTicketSnap;
    SELECT t.Id AS TicketId, t.AssigneeCode, t.SupportGroupId, t.BranchId, t.CompanyId
    INTO #RbTicketSnap
    FROM itsm.Tickets AS t;

    -- 5.2 Freshly computed evidence set vs the apply-time snapshot.
    IF OBJECT_ID(N'tempdb..#RbFreshTickets') IS NOT NULL DROP TABLE #RbFreshTickets;

    SELECT
        t.Id AS TicketId,
        t.TicketNumber,
        t.AssigneeCode,
        t.SupportGroupId,
        t.BranchId,
        t.CompanyId,
        t.CreatedOn,
        s.AssigneeCode AS SnapAssigneeCode,
        s.SupportGroupId AS SnapSupportGroupId,
        s.BranchId AS SnapBranchId,
        s.CompanyId AS SnapCompanyId,
        CAST(CASE
                WHEN s.TicketId IS NULL THEN 'NEW'
                WHEN f.dA + f.dG + f.dB + f.dC > 1 THEN 'MULTI'
                WHEN f.dA = 1 THEN 'ASSIGNEE'
                WHEN f.dG = 1 THEN 'GROUP'
                WHEN f.dB = 1 THEN 'BRANCH'
                ELSE 'COMPANY'
             END AS VARCHAR(10)) AS ChangeKind,
        SYSUTCDATETIME() AS NotedAtUtc
    INTO #RbFreshTickets
    FROM itsm.Tickets AS t
    LEFT JOIN itsm._migmeta_ticket_routing_20261204 AS s ON s.TicketId = t.Id
    CROSS APPLY (
        SELECT
            CASE WHEN EXISTS (SELECT t.AssigneeCode EXCEPT SELECT s.AssigneeCode) THEN 1 ELSE 0 END AS dA,
            CASE WHEN EXISTS (SELECT t.SupportGroupId EXCEPT SELECT s.SupportGroupId) THEN 1 ELSE 0 END AS dG,
            CASE WHEN EXISTS (SELECT t.BranchId EXCEPT SELECT s.BranchId) THEN 1 ELSE 0 END AS dB,
            CASE WHEN EXISTS (SELECT t.CompanyId EXCEPT SELECT s.CompanyId) THEN 1 ELSE 0 END AS dC
    ) AS f
    WHERE s.TicketId IS NULL
       OR f.dA + f.dG + f.dB + f.dC > 0;

    SELECT @tkEvidence = COUNT(*) FROM #RbFreshTickets;

    -- Snapshot tickets that no longer exist live (informational; no live row to record).
    SELECT @tkGone = COUNT(*)
    FROM itsm._migmeta_ticket_routing_20261204 AS s
    WHERE NOT EXISTS (SELECT 1 FROM itsm.Tickets AS t WHERE t.Id = s.TicketId);

    -- 5.3 Holding table: create if absent; if present it must equal the fresh set.
    IF OBJECT_ID(N'itsm._rb_PhaseE_UatTickets_20261204', N'U') IS NULL
    BEGIN
        EXEC sys.sp_executesql N'SELECT * INTO itsm._rb_PhaseE_UatTickets_20261204 FROM #RbFreshTickets;';
        EXEC sys.sp_executesql N'ALTER TABLE itsm._rb_PhaseE_UatTickets_20261204 ADD CONSTRAINT [PK__rb_PhaseE_UatTickets_20261204] PRIMARY KEY (TicketId);';
        PRINT N'Phase F1.1 rollback: created itsm._rb_PhaseE_UatTickets_20261204 with ' + CAST(@tkEvidence AS NVARCHAR(12)) + N' ticket(s) for manual review.';
    END
    ELSE
    BEGIN
        SELECT @n = COUNT(*)
        FROM (VALUES
            (N'TicketId'), (N'TicketNumber'), (N'AssigneeCode'), (N'SupportGroupId'), (N'BranchId'), (N'CompanyId'),
            (N'CreatedOn'), (N'SnapAssigneeCode'), (N'SnapSupportGroupId'), (N'SnapBranchId'), (N'SnapCompanyId'),
            (N'ChangeKind'), (N'NotedAtUtc')
        ) AS v (c)
        WHERE COL_LENGTH(N'itsm._rb_PhaseE_UatTickets_20261204', v.c) IS NULL;

        IF @n > 0
           OR (SELECT COUNT(*) FROM sys.columns WHERE object_id = OBJECT_ID(N'itsm._rb_PhaseE_UatTickets_20261204')) <> 13
            THROW 51030, N'Phase F1.1 rollback refuse: stale holding table itsm._rb_PhaseE_UatTickets_20261204 (column set differs from the F1.1 layout, e.g. created by F1). Review and rename it, then re-run. Rolled back; nothing changed.', 1;

        EXEC sys.sp_executesql N'
SELECT @d = COUNT(*)
FROM #RbFreshTickets AS f
FULL OUTER JOIN itsm._rb_PhaseE_UatTickets_20261204 AS h ON h.TicketId = f.TicketId
WHERE f.TicketId IS NULL OR h.TicketId IS NULL
   OR EXISTS (
        SELECT f.TicketNumber, f.AssigneeCode, f.SupportGroupId, f.BranchId, f.CompanyId, f.CreatedOn,
               f.SnapAssigneeCode, f.SnapSupportGroupId, f.SnapBranchId, f.SnapCompanyId, f.ChangeKind
        EXCEPT
        SELECT h.TicketNumber, h.AssigneeCode, h.SupportGroupId, h.BranchId, h.CompanyId, h.CreatedOn,
               h.SnapAssigneeCode, h.SnapSupportGroupId, h.SnapBranchId, h.SnapCompanyId, h.ChangeKind);',
            N'@d INT OUTPUT', @d = @d OUTPUT;

        IF @d > 0
        BEGIN
            SET @msg = N'Phase F1.1 rollback refuse: stale holding table itsm._rb_PhaseE_UatTickets_20261204 differs from the freshly computed ticket evidence ('
                     + CAST(@d AS NVARCHAR(12)) + N' row difference(s)). Review and rename it, then re-run. Rolled back; nothing changed.';
            THROW 51031, @msg, 1;
        END;

        PRINT N'Phase F1.1 rollback: existing itsm._rb_PhaseE_UatTickets_20261204 matches the fresh evidence set (' + CAST(@tkEvidence AS NVARCHAR(12)) + N' ticket(s)); kept as is.';
    END;

    IF @tkGone > 0
        PRINT N'Phase F1.1 rollback WARNING: ' + CAST(@tkGone AS NVARCHAR(12)) + N' ticket(s) in the apply-time snapshot no longer exist in itsm.Tickets. Not rewritten; review manually.';

    /* ================================================================== */
    /* 6. Park ADDED/MODIFIED live config before any restore (freshness-checked) */
    /* ================================================================== */
    SET @jobId = 0;
    WHILE 1 = 1
    BEGIN
        SELECT TOP (1)
            @jobId = j.JobId, @label = j.Label, @live = j.LiveObj, @bak = j.BakObj,
            @rb = j.RbObj, @isMember = j.IsMembership, @refuseIfAdded = j.RefuseIfAdded,
            @colsA = j.ColsA, @liveColsA = j.LiveColsA, @phaseEForceSql = j.PhaseEForceSql
        FROM @Job AS j
        WHERE j.RbObj IS NOT NULL AND j.JobId > @jobId
        ORDER BY j.JobId;

        IF @@ROWCOUNT = 0
            BREAK;

        -- Fresh set = ADDED (Id not in backup) OR MODIFIED (common columns differ
        -- null-safe) OR Phase E values this script will reset OR SupportMapping
        -- CompanyId-only drift vs apply snapshot (F1.3). SupportGroup ADDED is
        -- refused in §4.2 and never reaches silent delete.
        SET @fresh = N'NOT EXISTS (SELECT 1 FROM ' + @bak + N' AS b WHERE b.Id = l.Id)'
                   + N' OR EXISTS (SELECT 1 FROM ' + @bak + N' AS b WHERE b.Id = l.Id AND EXISTS (SELECT '
                   + REPLACE(@colsA, N'{A}', N'l') + N' EXCEPT SELECT ' + REPLACE(@colsA, N'{A}', N'b') + N'))';
        IF @phaseEForceSql IS NOT NULL AND LEN(@phaseEForceSql) > 0
            SET @fresh = @fresh + N' OR (' + @phaseEForceSql + N')';
        SET @fresh = N'(' + @fresh + N')';

        IF @refuseIfAdded = 1
           AND EXISTS (
                SELECT 1
                FROM itsm.MST_SupportGroup AS g
                WHERE NOT EXISTS (SELECT 1 FROM itsm._bak_SupportGroup_20261204 AS b WHERE b.Id = g.Id))
            THROW 51020, N'Phase F1.2 rollback refuse: post-cutover SupportGroup rows exist (not in backup). Parked evidence cannot replace manual review; resolve/rename/remove the new group before rollback.', 1;

        IF OBJECT_ID(@rb, N'U') IS NULL
        BEGIN
            SET @sql = N'SELECT l.*, CAST(CASE WHEN NOT EXISTS (SELECT 1 FROM ' + @bak
                     + N' AS b WHERE b.Id = l.Id) THEN ''ADDED'' ELSE ''MODIFIED'' END AS VARCHAR(10)) AS RbChangeKind, '
                     + N'SYSUTCDATETIME() AS RbNotedAtUtc INTO ' + @rb
                     + N' FROM ' + @live + N' AS l WHERE ' + @fresh + N';';
            EXEC sys.sp_executesql @sql;

            SET @sql = N'SELECT @c = COUNT(*) FROM ' + @rb + N';';
            EXEC sys.sp_executesql @sql, N'@c INT OUTPUT', @c = @n OUTPUT;
            PRINT N'Phase F1.2 rollback: ' + @label + N': parked ' + CAST(@n AS NVARCHAR(12))
                + N' ADDED/MODIFIED row(s) into ' + @rb + N' (live Id and Phase E columns preserved).';
        END
        ELSE
        BEGIN
            -- Existing holding table must include every live column + RbChangeKind/RbNotedAtUtc
            -- and match the freshly computed ADDED/MODIFIED set exactly.
            SELECT @n = COUNT(*)
            FROM sys.columns AS lc
            WHERE lc.object_id = OBJECT_ID(@live)
              AND NOT EXISTS (
                    SELECT 1 FROM sys.columns AS rc
                    WHERE rc.object_id = OBJECT_ID(@rb) AND rc.name = lc.name);

            IF @n > 0
               OR COL_LENGTH(@rb, N'Id') IS NULL
               OR COL_LENGTH(@rb, N'RbChangeKind') IS NULL
               OR COL_LENGTH(@rb, N'RbNotedAtUtc') IS NULL
            BEGIN
                SET @msg = N'Phase F1.2 rollback refuse: stale holding table ' + @rb
                         + N' (column set does not match live + F1.2 layout). Review and rename it, then re-run. Rolled back; nothing changed.';
                THROW 51024, @msg, 1;
            END;

            -- Recompute RbChangeKind for freshness; compare all live columns + kind.
            SET @sql = N'SELECT @d = COUNT(*) FROM (SELECT l.*, CAST(CASE WHEN NOT EXISTS (SELECT 1 FROM '
                     + @bak + N' AS b WHERE b.Id = l.Id) THEN ''ADDED'' ELSE ''MODIFIED'' END AS VARCHAR(10)) AS RbChangeKind'
                     + N' FROM ' + @live + N' AS l WHERE ' + @fresh + N') AS f'
                     + N' FULL OUTER JOIN ' + @rb + N' AS r ON r.Id = f.Id'
                     + N' WHERE f.Id IS NULL OR r.Id IS NULL'
                     + N' OR EXISTS (SELECT ' + REPLACE(@liveColsA, N'{A}', N'f')
                     + N' EXCEPT SELECT ' + REPLACE(@liveColsA, N'{A}', N'r') + N')'
                     + N' OR EXISTS (SELECT f.RbChangeKind EXCEPT SELECT r.RbChangeKind);';
            EXEC sys.sp_executesql @sql, N'@d INT OUTPUT', @d = @d OUTPUT;

            IF @d > 0
            BEGIN
                SET @msg = N'Phase F1.2 rollback refuse: stale holding table ' + @rb
                         + N' differs from the freshly computed ADDED/MODIFIED set (' + CAST(@d AS NVARCHAR(12))
                         + N' difference(s)). Review and rename it, then re-run. Rolled back; nothing changed.';
                THROW 51025, @msg, 1;
            END;

            PRINT N'Phase F1.2 rollback: ' + @label + N': existing ' + @rb + N' matches the fresh ADDED/MODIFIED set; kept as is.';
        END;

        SET @sql = N'SELECT @a = COUNT(CASE WHEN RbChangeKind = ''ADDED'' THEN 1 END),'
                 + N' @m = COUNT(CASE WHEN RbChangeKind = ''MODIFIED'' THEN 1 END) FROM ' + @rb + N';';
        EXEC sys.sp_executesql @sql, N'@a INT OUTPUT, @m INT OUTPUT', @a = @cfgAdded OUTPUT, @m = @cfgModified OUTPUT;
        PRINT N'Phase F1.2 rollback: ' + @label + N' divergence summary: added=' + CAST(@cfgAdded AS NVARCHAR(12))
            + N', modified=' + CAST(@cfgModified AS NVARCHAR(12)) + N'.';
    END;

    -- Membership DELETED count (informational; restore re-inserts missing Ids).
    EXEC sys.sp_executesql
        N'SELECT @a = COUNT(CASE WHEN RbChangeKind = ''ADDED'' THEN 1 END),
                 @m = COUNT(CASE WHEN RbChangeKind = ''MODIFIED'' THEN 1 END)
          FROM itsm._rb_SupportGroupMember_20261204;',
        N'@a INT OUTPUT, @m INT OUTPUT', @a = @memAdded OUTPUT, @m = @memModified OUTPUT;

    SELECT @memDeleted = COUNT(*)
    FROM itsm._bak_SupportGroupMember_20261204 AS b
    WHERE NOT EXISTS (SELECT 1 FROM itsm.MST_SupportGroupMember AS l WHERE l.Id = b.Id);

    IF @memAdded + @memModified + @memDeleted > 0
        PRINT N'Phase F1.2 rollback: SupportGroupMember diverged from backup (added=' + CAST(@memAdded AS NVARCHAR(12))
            + N', modified=' + CAST(@memModified AS NVARCHAR(12)) + N', deleted=' + CAST(@memDeleted AS NVARCHAR(12))
            + N'). Live images are parked in itsm._rb_SupportGroupMember_20261204; membership will be restored from backup.';

    /* ================================================================== */
    /* 7. Destructive work                                                 */
    /* ================================================================== */
    -- 7.1 Remove post-cutover / divergent rows (already parked above).
    DELETE l FROM itsm.MST_SupportMapping AS l
    WHERE NOT EXISTS (SELECT 1 FROM itsm._bak_SupportMapping_20261204 AS b WHERE b.Id = l.Id);

    DELETE l FROM itsm.MST_SupportGroupMapping AS l
    WHERE NOT EXISTS (SELECT 1 FROM itsm._bak_SupportGroupMapping_20261204 AS b WHERE b.Id = l.Id);

    DELETE l FROM itsm.MST_SupportGroupMember AS l
    WHERE NOT EXISTS (SELECT 1 FROM itsm._bak_SupportGroupMember_20261204 AS b WHERE b.Id = l.Id);

    -- 7.2 Drop Phase E-only indexes by name. (The two legacy-named group-mapping
    --     UIXes are dropped too and re-created below in baseline form.)
    SET @sql = N'';
    SELECT @sql = @sql
        + N'DROP INDEX ' + QUOTENAME(ix.name)
        + N' ON ' + QUOTENAME(OBJECT_SCHEMA_NAME(ix.object_id))
        + N'.' + QUOTENAME(OBJECT_NAME(ix.object_id)) + N';'
    FROM sys.indexes AS ix
    INNER JOIN (VALUES
        (N'itsm.MST_SupportMapping',      N'UIX_MST_SupportMapping_ActiveParent'),
        (N'itsm.MST_SupportMapping',      N'UIX_MST_SupportMapping_ActiveCategory'),
        (N'itsm.MST_SupportMapping',      N'UIX_MST_SupportMapping_ActiveItem'),
        (N'itsm.MST_SupportMapping',      N'IX_MST_SupportMapping_Company'),
        (N'itsm.MST_SupportGroup',        N'UIX_MST_SupportGroup_OneActiveCompanyDefault'),
        (N'itsm.MST_SupportGroup',        N'IX_MST_SupportGroup_Company'),
        (N'itsm.MST_SupportGroupMapping', N'UIX_MST_SupportGroupMapping_ActiveParent'),
        (N'itsm.MST_SupportGroupMapping', N'UIX_MST_SupportGroupMapping_ActiveCategory'),
        (N'itsm.MST_SupportGroupMapping', N'UIX_MST_SupportGroupMapping_ActiveItem'),
        (N'itsm.MST_SupportGroupMapping', N'IX_MST_SupportGroupMapping_Company')
    ) AS v (t, nm) ON ix.object_id = OBJECT_ID(v.t) AND ix.name = v.nm;

    IF LEN(@sql) > 0
        EXEC sys.sp_executesql @sql;

    -- 7.3 Restore row values from the backup (membership: insert missing rows first).
    SET @jobId = 0;
    WHILE 1 = 1
    BEGIN
        SELECT TOP (1)
            @jobId = j.JobId, @label = j.Label, @live = j.LiveObj, @bak = j.BakObj,
            @isMember = j.IsMembership, @setList = j.SetList, @insCols = j.InsCols
        FROM @Job AS j
        WHERE j.JobId > @jobId
        ORDER BY j.JobId;

        IF @@ROWCOUNT = 0
            BREAK;

        IF @isMember = 1
        BEGIN
            SET @identOn = CASE WHEN COLUMNPROPERTY(OBJECT_ID(@live), N'Id', 'IsIdentity') = 1 THEN 1 ELSE 0 END;

            SET @sql = CASE WHEN @identOn = 1 THEN N'SET IDENTITY_INSERT ' + @live + N' ON;' ELSE N'' END
                     + N'INSERT INTO ' + @live + N' (' + REPLACE(@insCols, N'{A}.', N'') + N') SELECT '
                     + REPLACE(@insCols, N'{A}', N'b') + N' FROM ' + @bak
                     + N' AS b WHERE NOT EXISTS (SELECT 1 FROM ' + @live + N' AS l WHERE l.Id = b.Id);'
                     + N'SET @r = @@ROWCOUNT;'
                     + CASE WHEN @identOn = 1 THEN N'SET IDENTITY_INSERT ' + @live + N' OFF;' ELSE N'' END;
            EXEC sys.sp_executesql @sql, N'@r INT OUTPUT', @r = @r OUTPUT;

            IF @r <> @memDeleted
            BEGIN
                SET @msg = N'Phase F1.1 rollback refuse: ' + @label + N' re-inserted ' + CAST(@r AS NVARCHAR(12))
                         + N' row(s) but ' + CAST(@memDeleted AS NVARCHAR(12)) + N' were missing from live.';
                THROW 51040, @msg, 1;
            END;
        END;

        SET @sql = N'UPDATE l SET ' + @setList + N' FROM ' + @live + N' AS l INNER JOIN ' + @bak
                 + N' AS b ON b.Id = l.Id; SET @r = @@ROWCOUNT;';
        EXEC sys.sp_executesql @sql, N'@r INT OUTPUT', @r = @r OUTPUT;

        SET @sql = N'SELECT @c = COUNT(*) FROM ' + @bak + N';';
        EXEC sys.sp_executesql @sql, N'@c INT OUTPUT', @c = @n OUTPUT;

        IF @r <> @n
        BEGIN
            SET @msg = N'Phase F1.1 rollback refuse: ' + @label + N' restore rowcount (' + CAST(@r AS NVARCHAR(12))
                     + N') <> backup count (' + CAST(@n AS NVARCHAR(12)) + N').';
            THROW 51041, @msg, 1;
        END;
    END;

    -- 7.4 Phase E column values: baseline state.
    IF COL_LENGTH(N'itsm.MST_SupportGroup', N'IsCompanyDefault') IS NOT NULL
        EXEC sys.sp_executesql N'UPDATE itsm.MST_SupportGroup SET IsCompanyDefault = 0 WHERE IsCompanyDefault <> 0;';

    IF COL_LENGTH(N'itsm.MST_SupportGroupMapping', N'ItemId') IS NOT NULL
        EXEC sys.sp_executesql N'UPDATE itsm.MST_SupportGroupMapping SET ItemId = NULL WHERE ItemId IS NOT NULL;';

    IF COL_LENGTH(N'itsm.MST_SupportMapping', N'ModifiedByCode') IS NOT NULL
       AND COL_LENGTH(N'itsm._bak_SupportMapping_20261204', N'ModifiedByCode') IS NULL
        EXEC sys.sp_executesql N'UPDATE itsm.MST_SupportMapping SET ModifiedByCode = NULL WHERE ModifiedByCode IS NOT NULL;';

    IF EXISTS (SELECT 1 FROM itsm.MST_SupportMapping WHERE BranchId IS NULL)
       OR EXISTS (SELECT 1 FROM itsm.MST_SupportGroup WHERE BranchId IS NULL)
       OR EXISTS (SELECT 1 FROM itsm.MST_SupportGroupMapping WHERE BranchId IS NULL)
        THROW 51042, N'Phase F1.1 rollback refuse: NULL BranchId remains after restore; cannot set NOT NULL.', 1;

    /* ================================================================== */
    /* 8. Schema restore: BranchId NOT NULL, baseline indexes and FKs      */
    /* ================================================================== */
    -- 8.1 Drop BranchId -> MST_Branch FKs and BranchId-KEYED non-clustered indexes
    --     only (is_included_column = 0), then ALTER COLUMN.
    DECLARE rb_tbl_cursor CURSOR LOCAL FAST_FORWARD FOR
        SELECT v FROM (VALUES
            (N'itsm.MST_SupportMapping'),
            (N'itsm.MST_SupportGroup'),
            (N'itsm.MST_SupportGroupMapping')) AS x (v);
    OPEN rb_tbl_cursor;
    FETCH NEXT FROM rb_tbl_cursor INTO @tbl;
    WHILE @@FETCH_STATUS = 0
    BEGIN
        SET @sql = N'';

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
          AND fk.referenced_object_id = OBJECT_ID(N'dbo.MST_Branch')
          AND rc.name = N'Id';

        SELECT @sql = @sql
            + N'DROP INDEX ' + QUOTENAME(ix.name)
            + N' ON ' + QUOTENAME(OBJECT_SCHEMA_NAME(ix.object_id))
            + N'.' + QUOTENAME(OBJECT_NAME(ix.object_id)) + N';'
        FROM sys.indexes AS ix
        WHERE ix.object_id = OBJECT_ID(@tbl)
          AND ix.is_primary_key = 0
          AND ix.is_unique_constraint = 0
          AND ix.type > 1
          AND ix.name IS NOT NULL
          AND EXISTS (
              SELECT 1
              FROM sys.index_columns AS ic
              INNER JOIN sys.columns AS col ON col.object_id = ic.object_id AND col.column_id = ic.column_id
              WHERE ic.object_id = ix.object_id AND ic.index_id = ix.index_id
                AND col.name = N'BranchId'
                AND ic.is_included_column = 0);   -- KEY column only

        IF LEN(@sql) > 0
            EXEC sys.sp_executesql @sql;

        IF EXISTS (
            SELECT 1 FROM sys.columns
            WHERE object_id = OBJECT_ID(@tbl) AND name = N'BranchId' AND is_nullable = 1)
        BEGIN
            SET @sql = N'ALTER TABLE ' + @tbl + N' ALTER COLUMN BranchId INT NOT NULL;';
            EXEC sys.sp_executesql @sql;
        END;

        FETCH NEXT FROM rb_tbl_cursor INTO @tbl;
    END;
    CLOSE rb_tbl_cursor;
    DEALLOCATE rb_tbl_cursor;

    -- 8.2 Re-create baseline indexes.
    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportMapping') AND name = N'IX_BranchId')
        CREATE INDEX IX_BranchId ON itsm.MST_SupportMapping (BranchId);
    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportGroup') AND name = N'IX_BranchId')
        CREATE INDEX IX_BranchId ON itsm.MST_SupportGroup (BranchId);
    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportGroupMapping') AND name = N'IX_BranchId')
        CREATE INDEX IX_BranchId ON itsm.MST_SupportGroupMapping (BranchId);

    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportGroup') AND name = N'IX_MST_SupportGroup_Company_Branch')
        CREATE INDEX IX_MST_SupportGroup_Company_Branch ON itsm.MST_SupportGroup (CompanyId, BranchId);
    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportGroupMapping') AND name = N'IX_MST_SupportGroupMapping_Company_Branch')
        CREATE INDEX IX_MST_SupportGroupMapping_Company_Branch ON itsm.MST_SupportGroupMapping (CompanyId, BranchId);

    -- 8.3 Re-create Branch FKs (column-validated, WITH CHECK).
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

    -- 8.4 Baseline BranchId-keyed unique indexes (R6 / AddSupportGroups filters).
    IF NOT EXISTS (
        SELECT 1 FROM sys.indexes
        WHERE object_id = OBJECT_ID(N'itsm.MST_SupportGroupMapping')
          AND name = N'UIX_MST_SupportGroupMapping_ActiveParent')
        CREATE UNIQUE INDEX UIX_MST_SupportGroupMapping_ActiveParent
            ON itsm.MST_SupportGroupMapping (CompanyId, BranchId, CategoryId)
            WHERE IsActive = 1 AND SubCategoryId IS NULL;

    IF NOT EXISTS (
        SELECT 1 FROM sys.indexes
        WHERE object_id = OBJECT_ID(N'itsm.MST_SupportGroupMapping')
          AND name = N'UIX_MST_SupportGroupMapping_ActiveCategory')
        CREATE UNIQUE INDEX UIX_MST_SupportGroupMapping_ActiveCategory
            ON itsm.MST_SupportGroupMapping (CompanyId, BranchId, SubCategoryId)
            WHERE IsActive = 1 AND SubCategoryId IS NOT NULL;

    -- 8.5 Optional drop of Phase E columns (owner approval). Only columns that are
    --     NOT part of the backup are eligible; dependent FKs, defaults and
    --     non-PK indexes on the column are dropped first.
    IF @DropPhaseEColumns = 1
    BEGIN
        SET @seq = 0;
        WHILE 1 = 1
        BEGIN
            SELECT TOP (1)
                @seq = p.Seq, @tbl = p.TableName, @bak = p.BakName, @col = p.ColName
            FROM @PhaseECol AS p
            WHERE p.Seq > @seq
            ORDER BY p.Seq;

            IF @@ROWCOUNT = 0
                BREAK;

            IF COL_LENGTH(@tbl, @col) IS NULL OR COL_LENGTH(@bak, @col) IS NOT NULL
                CONTINUE;

            SET @sql = N'';

            SELECT @sql = @sql + N'ALTER TABLE ' + @tbl + N' DROP CONSTRAINT ' + QUOTENAME(fk.name) + N';'
            FROM sys.foreign_keys AS fk
            INNER JOIN sys.foreign_key_columns AS fkc ON fkc.constraint_object_id = fk.object_id
            INNER JOIN sys.columns AS pc ON pc.object_id = fkc.parent_object_id AND pc.column_id = fkc.parent_column_id
            WHERE fk.parent_object_id = OBJECT_ID(@tbl) AND pc.name = @col;

            SELECT @sql = @sql + N'ALTER TABLE ' + @tbl + N' DROP CONSTRAINT ' + QUOTENAME(dc.name) + N';'
            FROM sys.default_constraints AS dc
            INNER JOIN sys.columns AS c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
            WHERE dc.parent_object_id = OBJECT_ID(@tbl) AND c.name = @col;

            SELECT @sql = @sql
                + N'DROP INDEX ' + QUOTENAME(ix.name) + N' ON ' + @tbl + N';'
            FROM sys.indexes AS ix
            WHERE ix.object_id = OBJECT_ID(@tbl)
              AND ix.is_primary_key = 0
              AND ix.is_unique_constraint = 0
              AND ix.type > 0
              AND ix.name IS NOT NULL
              AND EXISTS (
                  SELECT 1
                  FROM sys.index_columns AS ic
                  INNER JOIN sys.columns AS c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
                  WHERE ic.object_id = ix.object_id AND ic.index_id = ix.index_id AND c.name = @col);

            SET @sql = @sql + N'ALTER TABLE ' + @tbl + N' DROP COLUMN ' + QUOTENAME(@col) + N';';
            EXEC sys.sp_executesql @sql;
        END;
    END;

    /* ================================================================== */
    /* 9. Postconditions (all inside the transaction)                      */
    /* ================================================================== */
    -- 9.1 BranchId NOT NULL on all three tables.
    IF EXISTS (
        SELECT 1 FROM sys.columns
        WHERE object_id IN (
                OBJECT_ID(N'itsm.MST_SupportMapping'),
                OBJECT_ID(N'itsm.MST_SupportGroup'),
                OBJECT_ID(N'itsm.MST_SupportGroupMapping'))
          AND name = N'BranchId' AND is_nullable = 1)
        THROW 51060, N'Phase F1.1 rollback postcondition failed: BranchId still nullable on a routing table.', 1;

    -- 9.2 Phase E-only indexes gone.
    SET @fail = NULL;
    SELECT TOP (1) @fail = v.t + N'.' + v.nm
    FROM sys.indexes AS ix
    INNER JOIN (VALUES
        (N'itsm.MST_SupportMapping',      N'UIX_MST_SupportMapping_ActiveParent'),
        (N'itsm.MST_SupportMapping',      N'UIX_MST_SupportMapping_ActiveCategory'),
        (N'itsm.MST_SupportMapping',      N'UIX_MST_SupportMapping_ActiveItem'),
        (N'itsm.MST_SupportMapping',      N'IX_MST_SupportMapping_Company'),
        (N'itsm.MST_SupportGroup',        N'UIX_MST_SupportGroup_OneActiveCompanyDefault'),
        (N'itsm.MST_SupportGroup',        N'IX_MST_SupportGroup_Company'),
        (N'itsm.MST_SupportGroupMapping', N'UIX_MST_SupportGroupMapping_ActiveItem'),
        (N'itsm.MST_SupportGroupMapping', N'IX_MST_SupportGroupMapping_Company')
    ) AS v (t, nm) ON ix.object_id = OBJECT_ID(v.t) AND ix.name = v.nm;
    IF @fail IS NOT NULL
    BEGIN
        SET @msg = N'Phase F1.1 rollback postcondition failed: Phase E index still present: ' + @fail + N'.';
        THROW 51061, @msg, 1;
    END;

    -- 9.3 Baseline index definitions (key columns, uniqueness, filter, enabled).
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

    SET @fail = NULL;
    SELECT TOP (1) @fail = e.TableName + N'.' + e.IndexName
    FROM @IdxExpect AS e
    WHERE NOT EXISTS (
        SELECT 1 FROM @IdxLive AS l
        WHERE l.TableName = e.TableName AND l.IndexName = e.IndexName
          AND l.IsUnique = e.IsUnique AND l.HasFilter = e.HasFilter
          AND l.IsDisabled = 0 AND l.KeyCols = e.KeyCols
          AND (e.Tok1 IS NULL OR CHARINDEX(e.Tok1, l.FilterNorm) > 0)
          AND (e.Tok2 IS NULL OR CHARINDEX(e.Tok2, l.FilterNorm) > 0)
          AND (e.Forbid IS NULL OR CHARINDEX(e.Forbid, l.FilterNorm) = 0))
    ORDER BY e.TableName, e.IndexName;
    IF @fail IS NOT NULL
    BEGIN
        SET @msg = N'Phase F1.1 rollback postcondition failed: baseline index missing or wrong definition: ' + @fail + N'.';
        THROW 51062, @msg, 1;
    END;

    -- 9.4 Branch FKs: exactly one single-column, enabled, trusted BranchId -> MST_Branch.Id per table.
    SELECT @n = COUNT(*)
    FROM (VALUES
        (N'itsm.MST_SupportMapping'),
        (N'itsm.MST_SupportGroup'),
        (N'itsm.MST_SupportGroupMapping')) AS v (t)
    WHERE EXISTS (
        SELECT 1
        FROM sys.foreign_keys AS fk
        INNER JOIN sys.foreign_key_columns AS fkc ON fkc.constraint_object_id = fk.object_id
        INNER JOIN sys.columns AS pc ON pc.object_id = fkc.parent_object_id AND pc.column_id = fkc.parent_column_id
        INNER JOIN sys.columns AS rc ON rc.object_id = fkc.referenced_object_id AND rc.column_id = fkc.referenced_column_id
        WHERE fk.parent_object_id = OBJECT_ID(v.t)
          AND fk.referenced_object_id = OBJECT_ID(N'dbo.MST_Branch')
          AND pc.name = N'BranchId' AND rc.name = N'Id'
          AND fk.is_disabled = 0 AND fk.is_not_trusted = 0
          AND (SELECT COUNT(*) FROM sys.foreign_key_columns AS x WHERE x.constraint_object_id = fk.object_id) = 1);
    IF @n <> 3
        THROW 51063, N'Phase F1.1 rollback postcondition failed: BranchId -> dbo.MST_Branch.Id foreign key missing, disabled, untrusted or multi-column on a routing table.', 1;

    -- 9.5 Live data equals the backup on every backup column (null-safe), all four tables.
    SET @jobId = 0;
    WHILE 1 = 1
    BEGIN
        SELECT TOP (1)
            @jobId = j.JobId, @label = j.Label, @live = j.LiveObj, @bak = j.BakObj, @colsA = j.ColsA
        FROM @Job AS j
        WHERE j.JobId > @jobId
        ORDER BY j.JobId;

        IF @@ROWCOUNT = 0
            BREAK;

        SET @sql = N'SELECT @d = COUNT(*) FROM ' + @live + N' AS l FULL OUTER JOIN ' + @bak
                 + N' AS b ON b.Id = l.Id WHERE l.Id IS NULL OR b.Id IS NULL OR EXISTS (SELECT '
                 + REPLACE(@colsA, N'{A}', N'l') + N' EXCEPT SELECT ' + REPLACE(@colsA, N'{A}', N'b') + N');';
        EXEC sys.sp_executesql @sql, N'@d INT OUTPUT', @d = @d OUTPUT;

        IF @d > 0
        BEGIN
            SET @msg = N'Phase F1.1 rollback postcondition failed: ' + @label + N' differs from backup ' + @bak
                     + N' (' + CAST(@d AS NVARCHAR(12)) + N' row difference(s)).';
            THROW 51064, @msg, 1;
        END;
    END;

    -- 9.6 Membership: exact match on the six reviewed columns (null-safe) + row count.
    IF EXISTS (
        SELECT 1
        FROM itsm.MST_SupportGroupMember AS l
        FULL OUTER JOIN itsm._bak_SupportGroupMember_20261204 AS b ON b.Id = l.Id
        WHERE l.Id IS NULL OR b.Id IS NULL
           OR EXISTS (
                SELECT l.SupportGroupId, l.EmployeeCode, l.IsTeamLeader, l.IsActive, l.CreatedOn, l.ModifiedOn
                EXCEPT
                SELECT b.SupportGroupId, b.EmployeeCode, b.IsTeamLeader, b.IsActive, b.CreatedOn, b.ModifiedOn))
       OR (SELECT COUNT(*) FROM itsm.MST_SupportGroupMember)
          <> (SELECT COUNT(*) FROM itsm._bak_SupportGroupMember_20261204)
        THROW 51065, N'Phase F1.1 rollback postcondition failed: SupportGroupMember does not exactly match the backup.', 1;

    -- 9.7 Phase E column state.
    IF COL_LENGTH(N'itsm.MST_SupportGroup', N'IsCompanyDefault') IS NOT NULL
    BEGIN
        EXEC sys.sp_executesql N'SELECT @c = COUNT(*) FROM itsm.MST_SupportGroup WHERE IsCompanyDefault <> 0;',
            N'@c INT OUTPUT', @c = @n OUTPUT;
        IF @n > 0
            THROW 51066, N'Phase F1.1 rollback postcondition failed: IsCompanyDefault not forced to 0.', 1;
    END;

    IF COL_LENGTH(N'itsm.MST_SupportGroupMapping', N'ItemId') IS NOT NULL
    BEGIN
        EXEC sys.sp_executesql N'SELECT @c = COUNT(*) FROM itsm.MST_SupportGroupMapping WHERE ItemId IS NOT NULL;',
            N'@c INT OUTPUT', @c = @n OUTPUT;
        IF @n > 0
            THROW 51067, N'Phase F1.1 rollback postcondition failed: SupportGroupMapping.ItemId not cleared to NULL.', 1;
    END;

    IF @DropPhaseEColumns = 1
    BEGIN
        SELECT @n = COUNT(*)
        FROM @PhaseECol AS p
        WHERE COL_LENGTH(p.TableName, p.ColName) IS NOT NULL
          AND COL_LENGTH(p.BakName, p.ColName) IS NULL;
        IF @n > 0
            THROW 51068, N'Phase F1.1 rollback postcondition failed: @DropPhaseEColumns = 1 but a Phase E column remains.', 1;
    END;

    -- 9.8 Tickets untouched during this run (row-level, vs the in-transaction snapshot).
    IF EXISTS (
        SELECT 1
        FROM itsm.Tickets AS t
        FULL OUTER JOIN #RbTicketSnap AS s ON s.TicketId = t.Id
        WHERE t.Id IS NULL OR s.TicketId IS NULL
           OR EXISTS (
                SELECT t.AssigneeCode, t.SupportGroupId, t.BranchId, t.CompanyId
                EXCEPT
                SELECT s.AssigneeCode, s.SupportGroupId, s.BranchId, s.CompanyId))
        THROW 51069, N'Phase F1.1 rollback postcondition failed: ticket routing values changed (or tickets were added/removed) during the rollback.', 1;

    -- 9.9 Evidence preserved: backups, snapshot and holding tables must all exist.
    SET @missing = N'';
    SELECT @missing = @missing + v.nm + N'; '
    FROM (VALUES
        (N'itsm._bak_SupportMapping_20261204'),
        (N'itsm._bak_SupportGroup_20261204'),
        (N'itsm._bak_SupportGroupMapping_20261204'),
        (N'itsm._bak_SupportGroupMember_20261204'),
        (N'itsm._migmeta_ticket_routing_20261204'),
        (N'itsm._migmeta_supportmapping_company_20261204'),
        (N'itsm._rb_SupportMapping_20261204'),
        (N'itsm._rb_SupportGroup_20261204'),
        (N'itsm._rb_SupportGroupMapping_20261204'),
        (N'itsm._rb_SupportGroupMember_20261204'),
        (N'itsm._rb_PhaseE_UatTickets_20261204')
    ) AS v (nm)
    WHERE OBJECT_ID(v.nm, N'U') IS NULL;
    IF LEN(@missing) > 0
    BEGIN
        SET @msg = N'Phase F1.3 rollback postcondition failed: evidence/holding table(s) missing (must be preserved): ' + @missing;
        THROW 51070, @msg, 1;
    END;

    /* ================================================================== */
    /* 10. COMMIT                                                          */
    /* ================================================================== */
    COMMIT TRANSACTION;
    SET @committed = 1;
    PRINT N'Phase F1.3 rollback: COMMIT succeeded. Baseline-compatible rollback applied atomically; CompanyId unchanged; all _bak_/_migmeta_/_rb_ evidence preserved (Phase E columns kept unless @DropPhaseEColumns=1).';

    /* ---------------------------------------------------------------- */
    /* Informational only. A failure here happens AFTER the commit and   */
    /* does NOT mean anything was rolled back.                           */
    /* ---------------------------------------------------------------- */
    BEGIN TRY
        SELECT N'F1.1 ROLLBACK VERIFY status' AS ResultSet,
               @@SERVERNAME AS ServerName,
               DB_NAME() AS DbName,
               SYSUTCDATETIME() AS VerifiedAtUtc,
               @committed AS CommittedByThisRun,
               @DropPhaseEColumns AS PhaseEColumnsDropped,
               @memAdded AS MembersAddedSinceBackup,
               @memModified AS MembersModifiedSinceBackup,
               @memDeleted AS MembersDeletedSinceBackup,
               @tkEvidence AS TicketsInHoldingTable;

        SELECT N'F1.1 ROLLBACK VERIFY baseline indexes' AS ResultSet,
               OBJECT_NAME(i.object_id) AS TableName, i.name, i.is_unique, i.has_filter, i.filter_definition
        FROM sys.indexes AS i
        WHERE i.object_id IN (
                OBJECT_ID(N'itsm.MST_SupportMapping'),
                OBJECT_ID(N'itsm.MST_SupportGroup'),
                OBJECT_ID(N'itsm.MST_SupportGroupMapping'))
          AND i.name IS NOT NULL
          AND (i.name = N'IX_BranchId' OR i.name LIKE N'IX[_]%Company%' OR i.name LIKE N'UIX[_]%')
        ORDER BY TableName, i.name;

        SELECT N'F1.1 ROLLBACK VERIFY BranchId nullability' AS ResultSet,
               OBJECT_NAME(c.object_id) AS TableName, c.name AS ColumnName, c.is_nullable AS IsNullable
        FROM sys.columns AS c
        WHERE c.object_id IN (
                OBJECT_ID(N'itsm.MST_SupportMapping'),
                OBJECT_ID(N'itsm.MST_SupportGroup'),
                OBJECT_ID(N'itsm.MST_SupportGroupMapping'))
          AND c.name = N'BranchId'
        ORDER BY TableName;

        SELECT N'F1.1 ROLLBACK VERIFY mappings' AS ResultSet, *
        FROM itsm.MST_SupportMapping
        ORDER BY Id;

        SELECT N'F1.1 ROLLBACK VERIFY phase E tickets for manual review (not rewritten)' AS ResultSet, *
        FROM itsm._rb_PhaseE_UatTickets_20261204
        ORDER BY TicketId;

        SELECT N'F1.1 ROLLBACK VERIFY parked SupportGroupMember rows' AS ResultSet, *
        FROM itsm._rb_SupportGroupMember_20261204
        ORDER BY Id;

        SELECT N'F1.3 ROLLBACK VERIFY CompanyId snapshot' AS ResultSet, *
        FROM itsm._migmeta_supportmapping_company_20261204
        ORDER BY SupportMappingId;

        SELECT N'F1.3 ROLLBACK VERIFY parked SupportMapping rows (incl. CompanyId-only drift)' AS ResultSet, *
        FROM itsm._rb_SupportMapping_20261204
        ORDER BY Id;

        SELECT N'F1.2 ROLLBACK VERIFY parked SupportGroup rows' AS ResultSet, *
        FROM itsm._rb_SupportGroup_20261204
        ORDER BY Id;

        SELECT N'F1.2 ROLLBACK VERIFY parked SupportGroupMapping rows' AS ResultSet, *
        FROM itsm._rb_SupportGroupMapping_20261204
        ORDER BY Id;
    END TRY
    BEGIN CATCH
        PRINT N'Phase F1.1 rollback: post-commit verification query FAILED AFTER COMMIT (error '
            + CAST(ERROR_NUMBER() AS NVARCHAR(12)) + N': ' + ISNULL(ERROR_MESSAGE(), N'')
            + N'). The rollback transaction was already COMMITTED and was NOT rolled back. Re-run the verification queries manually.';
    END CATCH;
END TRY
BEGIN CATCH
    -- Outer CATCH: pre-commit failures (guards, refusals, work, postconditions).
    SET @err = ERROR_MESSAGE();
    SET @errNumber = ERROR_NUMBER();

    IF @@TRANCOUNT > 0
    BEGIN
        ROLLBACK TRANSACTION;
        SET @rolledBack = 1;
    END;

    IF @committed = 1
    BEGIN
        -- Not expected: COMMIT already succeeded, so the rollback IS applied.
        RAISERROR(N'Phase F1.1 rollback unexpected error AFTER COMMIT (error %d): %s. The transaction was already committed; nothing was rolled back. Verify manually.', 16, 1, @errNumber, @err);
    END
    ELSE IF @rolledBack = 1
    BEGIN
        RAISERROR(N'Phase F1.1 rollback FAILED before COMMIT; the transaction was rolled back and nothing was committed (error %d): %s', 16, 1, @errNumber, @err);
    END
    ELSE
    BEGIN
        RAISERROR(N'Phase F1.1 rollback REFUSED before any transaction was opened; nothing changed (error %d): %s', 16, 1, @errNumber, @err);
    END;

    THROW;
END CATCH;
