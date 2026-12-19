/*
    D_Rollback_Announcements.sql

    Purpose : Remove the Announcements & Surveys schema created by
              A_Apply_Announcements.sql and unregister Announcements.Manage.
    Rollout : Run only on the environment where the apply script ran, after the
              application build that uses these objects has been withdrawn.

    Scope limits enforced below:
      - returns before any catalog read while @Execute is not 1;
      - returns without COMMIT or ROLLBACK when a caller transaction is open;
      - aborts unless DB_NAME() is AnmolDristiDev (UAT) or AnmolDristi (LIVE);
      - aborts when any announcement data exists unless @AllowDataLoss = 1;
      - removes ONLY the five ANN_ tables, the Announcements.Manage permission row,
        and RolePermission rows that reference it;
      - all work runs in one transaction.

    Execution: DISABLED by default (@Execute = 0).
    Status   : PREPARED - not executed by the authoring session.
*/

SET NOCOUNT ON;
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET XACT_ABORT ON;

DECLARE @Execute bit = 0;
DECLARE @AllowDataLoss bit = 0;

IF @Execute <> 1
BEGIN
    PRINT N'NOT RUN | @Execute is 0. No Announcements object was removed.';
    RETURN;
END;

IF @@TRANCOUNT <> 0
BEGIN
    PRINT N'ABORT 59750: @@TRANCOUNT is not 0. Start with no open transaction. No object was removed.';
    RETURN;
END;

DECLARE @Db sysname = DB_NAME();

IF @Db NOT IN (N'AnmolDristiDev', N'AnmolDristi')
    THROW 59751, N'ABORT: connected database must be AnmolDristiDev (UAT) or AnmolDristi (LIVE). No object removed.', 1;

IF @AllowDataLoss <> 1
   AND OBJECT_ID(N'dbo.ANN_Announcement', N'U') IS NOT NULL
   AND EXISTS (SELECT 1 FROM dbo.ANN_Announcement)
    THROW 59752, N'ABORT: dbo.ANN_Announcement contains data. Export results first, then set @AllowDataLoss = 1 to proceed.', 1;

BEGIN TRY
    BEGIN TRAN;

    IF OBJECT_ID(N'dbo.ANN_Response', N'U') IS NOT NULL       DROP TABLE dbo.ANN_Response;
    IF OBJECT_ID(N'dbo.ANN_Recipient', N'U') IS NOT NULL      DROP TABLE dbo.ANN_Recipient;
    IF OBJECT_ID(N'dbo.ANN_QuestionOption', N'U') IS NOT NULL DROP TABLE dbo.ANN_QuestionOption;
    IF OBJECT_ID(N'dbo.ANN_Question', N'U') IS NOT NULL       DROP TABLE dbo.ANN_Question;
    IF OBJECT_ID(N'dbo.ANN_Announcement', N'U') IS NOT NULL   DROP TABLE dbo.ANN_Announcement;

    DELETE rp
    FROM dbo.RolePermission rp
    INNER JOIN dbo.Permission p ON p.PermissionId = rp.PermissionId
    WHERE p.PermissionKey = N'Announcements.Manage';

    DELETE FROM dbo.Permission WHERE PermissionKey = N'Announcements.Manage';

    COMMIT TRAN;
    PRINT N'COMMITTED | Announcements schema and permission removed from ' + @Db + N'.';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRAN;
    THROW;
END CATCH;
