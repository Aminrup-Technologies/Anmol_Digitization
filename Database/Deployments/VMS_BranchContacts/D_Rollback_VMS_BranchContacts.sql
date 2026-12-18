/*
    D_Rollback_VMS_BranchContacts.sql

    Purpose : Undo A_Apply_VMS_BranchContacts.sql ONLY when dbo.VMS_BranchContacts is empty.
    Rollout : Staged — UAT (AnmolDristiDev) or LIVE (AnmolDristi), matching where apply ran.
              Guards below do NOT grant permission to execute on their own.

    DROP TABLE dbo.VMS_BranchContacts removes that table and every index and
    constraint belonging to it. An exclusive table lock (TABLOCKX, HOLDLOCK) is
    held across the row-count check and DROP inside one script-owned transaction.
    If any rows exist (active or inactive), the script aborts and rolls back so
    configured contact history is never silently deleted.

    Execution: DISABLED by default (@Execute = 0).
    Status   : PREPARED - not executed by the authoring session.
*/

SET NOCOUNT ON;
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET XACT_ABORT ON;

DECLARE @Execute bit = 0;

IF @Execute <> 1
BEGIN
    PRINT N'NOT RUN | @Execute is 0. dbo.VMS_BranchContacts was not dropped.';
    RETURN;
END;

IF @@TRANCOUNT <> 0
BEGIN
    PRINT N'ABORT 59610: @@TRANCOUNT is not 0. Start with no open transaction. Nothing was dropped.';
    RETURN;
END;

DECLARE @Db sysname = DB_NAME();

IF @Db NOT IN (N'AnmolDristiDev', N'AnmolDristi')
    THROW 59611, N'ABORT: connected database must be AnmolDristiDev (UAT) or AnmolDristi (LIVE). Nothing dropped.', 1;

BEGIN TRY
    DECLARE @ExistingRows int;

    BEGIN TRAN;

    IF OBJECT_ID(N'dbo.VMS_BranchContacts', N'U') IS NULL
    BEGIN
        ROLLBACK TRAN;
        PRINT N'SKIPPED | dbo.VMS_BranchContacts does not exist in ' + @Db + N'. Nothing to roll back.';
        RETURN;
    END;

    SELECT @ExistingRows = COUNT(*)
    FROM dbo.VMS_BranchContacts WITH (TABLOCKX, HOLDLOCK);

    IF @ExistingRows <> 0
    BEGIN
        ROLLBACK TRAN;
        THROW 59613, N'ABORT: dbo.VMS_BranchContacts contains rows. Owner decision required before dropping. Transaction rolled back; no rows deleted.', 1;
    END;

    DROP TABLE dbo.VMS_BranchContacts;

    IF OBJECT_ID(N'dbo.VMS_BranchContacts', N'U') IS NOT NULL
    BEGIN
        ROLLBACK TRAN;
        THROW 59614, N'ABORT: dbo.VMS_BranchContacts still present after DROP. Transaction rolled back.', 1;
    END;

    COMMIT TRAN;
    PRINT N'COMMITTED | dbo.VMS_BranchContacts dropped from ' + @Db + N' (table was empty; no rows deleted).';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRAN;
    THROW;
END CATCH;
