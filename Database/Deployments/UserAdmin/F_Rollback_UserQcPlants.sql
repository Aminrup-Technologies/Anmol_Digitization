/*
    F_Rollback_UserQcPlants.sql

    Purpose : Remove dbo.USR_QcPlantAccess and dbo.USR_QcPlantScope created by
              C_Apply_UserQcPlants.sql.
    Rollout : Run only on the environment where the apply script ran. The
              application tolerates the missing tables (every employee falls back
              to the HR plant -> SAP code bridge), so the order is not critical.
              Every saved assignment is discarded with the tables.

    Scope limits enforced below:
      - returns before any catalog read while @Execute is not 1;
      - returns without COMMIT or ROLLBACK when a caller transaction is open;
      - aborts unless DB_NAME() is AnmolDristiDev (UAT) or AnmolDristi (LIVE);
      - aborts when any assignment exists unless @AllowDataLoss = 1;
      - removes ONLY dbo.USR_QcPlantAccess and dbo.USR_QcPlantScope;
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
    PRINT N'NOT RUN | @Execute is 0. No QA/QC plant object was removed.';
    RETURN;
END;

IF @@TRANCOUNT <> 0
BEGIN
    PRINT N'ABORT 59780: @@TRANCOUNT is not 0. Start with no open transaction. No object was removed.';
    RETURN;
END;

DECLARE @Db sysname = DB_NAME();

IF @Db NOT IN (N'AnmolDristiDev', N'AnmolDristi')
    THROW 59781, N'ABORT: connected database must be AnmolDristiDev (UAT) or AnmolDristi (LIVE). No object removed.', 1;

IF @AllowDataLoss <> 1
   AND OBJECT_ID(N'dbo.USR_QcPlantScope', N'U') IS NOT NULL
   AND EXISTS (SELECT 1 FROM dbo.USR_QcPlantScope)
    THROW 59782, N'ABORT: dbo.USR_QcPlantScope contains assignments. Set @AllowDataLoss = 1 to proceed.', 1;

BEGIN TRY
    BEGIN TRAN;

    IF OBJECT_ID(N'dbo.USR_QcPlantAccess', N'U') IS NOT NULL DROP TABLE dbo.USR_QcPlantAccess;
    IF OBJECT_ID(N'dbo.USR_QcPlantScope', N'U') IS NOT NULL DROP TABLE dbo.USR_QcPlantScope;

    COMMIT TRAN;
    PRINT N'COMMITTED | dbo.USR_QcPlantAccess and dbo.USR_QcPlantScope removed from ' + @Db + N'.';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRAN;
    THROW;
END CATCH;
