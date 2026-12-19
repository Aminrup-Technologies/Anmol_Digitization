/*
    E_Rollback_UserPendingActions.sql

    Purpose : Remove dbo.USR_PendingAction created by B_Apply_UserPendingActions.sql.
    Rollout : Run only on the environment where the apply script ran, after the
              application build that uses it has been withdrawn. The application
              tolerates a missing table (no action is enforced), so the order is
              not critical. Any pending request is discarded with the table.

    Scope limits enforced below:
      - returns before any catalog read while @Execute is not 1;
      - returns without COMMIT or ROLLBACK when a caller transaction is open;
      - aborts unless DB_NAME() is AnmolDristiDev (UAT) or AnmolDristi (LIVE);
      - aborts when history exists unless @AllowDataLoss = 1;
      - removes ONLY dbo.USR_PendingAction;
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
    PRINT N'NOT RUN | @Execute is 0. No pending-action object was removed.';
    RETURN;
END;

IF @@TRANCOUNT <> 0
BEGIN
    PRINT N'ABORT 59770: @@TRANCOUNT is not 0. Start with no open transaction. No object was removed.';
    RETURN;
END;

DECLARE @Db sysname = DB_NAME();

IF @Db NOT IN (N'AnmolDristiDev', N'AnmolDristi')
    THROW 59771, N'ABORT: connected database must be AnmolDristiDev (UAT) or AnmolDristi (LIVE). No object removed.', 1;

IF @AllowDataLoss <> 1
   AND OBJECT_ID(N'dbo.USR_PendingAction', N'U') IS NOT NULL
   AND EXISTS (SELECT 1 FROM dbo.USR_PendingAction)
    THROW 59772, N'ABORT: dbo.USR_PendingAction contains history. Set @AllowDataLoss = 1 to proceed.', 1;

BEGIN TRY
    BEGIN TRAN;

    IF OBJECT_ID(N'dbo.USR_PendingAction', N'U') IS NOT NULL DROP TABLE dbo.USR_PendingAction;

    COMMIT TRAN;
    PRINT N'COMMITTED | dbo.USR_PendingAction removed from ' + @Db + N'.';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRAN;
    THROW;
END CATCH;
