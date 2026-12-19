/*
    J_Rollback_QcPlantSeed.sql

    Purpose : Undo I_Seed_QcPlantAssignments.sql. Removes the assignments that still
              carry the seed marker (UpdatedBy = 'SEED-QC-HISTORY'); those employees
              fall back to the automatic HR plant rule on QC pages.
              An assignment an administrator saved on EditEmployee.aspx after the
              seed carries the administrator's code and is left unchanged.
    Rollout : Run only on the environment where the seed ran. The tables from
              C_Apply_UserQcPlants.sql stay in place.

    Scope limits enforced below:
      - returns before any catalog read while @Execute is not 1;
      - returns without COMMIT or ROLLBACK when a caller transaction is open;
      - aborts unless DB_NAME() is AnmolDristiDev (UAT) or AnmolDristi (LIVE);
      - removes ONLY dbo.USR_QcPlantScope rows with the seed marker and their
        dbo.USR_QcPlantAccess rows;
      - all work runs in one transaction and rolls back if the post-check fails.

    Execution: DISABLED by default (@Execute = 0).
    Status   : PREPARED - not executed by the authoring session.
*/

SET NOCOUNT ON;
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET XACT_ABORT ON;

DECLARE @Execute bit = 0;

DECLARE @SeedMarker varchar(50) = 'SEED-QC-HISTORY';

IF @Execute <> 1
BEGIN
    PRINT N'NOT RUN | @Execute is 0. No seeded QA/QC plant assignment was removed.';
    RETURN;
END;

IF @@TRANCOUNT <> 0
BEGIN
    PRINT N'ABORT 59800: @@TRANCOUNT is not 0. Start with no open transaction. Nothing was removed.';
    RETURN;
END;

DECLARE @Db sysname = DB_NAME();

IF @Db NOT IN (N'AnmolDristiDev', N'AnmolDristi')
    THROW 59801, N'ABORT: connected database must be AnmolDristiDev (UAT) or AnmolDristi (LIVE). Nothing removed.', 1;

IF OBJECT_ID(N'dbo.USR_QcPlantScope', N'U') IS NULL OR OBJECT_ID(N'dbo.USR_QcPlantAccess', N'U') IS NULL
BEGIN
    PRINT N'NOTHING TO DO | the QA/QC plant assignment tables do not exist in ' + @Db + N'.';
    RETURN;
END;

DECLARE @Seeded int = (SELECT COUNT(*) FROM dbo.USR_QcPlantScope WHERE UpdatedBy = @SeedMarker);
DECLARE @Kept int = (SELECT COUNT(*) FROM dbo.USR_QcPlantScope WHERE UpdatedBy <> @SeedMarker);

IF @Seeded = 0
BEGIN
    PRINT N'NOTHING TO DO | no assignment carries the seed marker in ' + @Db + N'.';
    RETURN;
END;

BEGIN TRY
    BEGIN TRAN;

    DELETE a
    FROM dbo.USR_QcPlantAccess a
    JOIN dbo.USR_QcPlantScope s ON s.UserId = a.UserId
    WHERE s.UpdatedBy = @SeedMarker;

    DELETE FROM dbo.USR_QcPlantScope WHERE UpdatedBy = @SeedMarker;

    /* ---- Post-check ---- */
    IF EXISTS (SELECT 1 FROM dbo.USR_QcPlantScope WHERE UpdatedBy = @SeedMarker)
       OR (SELECT COUNT(*) FROM dbo.USR_QcPlantScope) <> @Kept
    BEGIN
        ROLLBACK TRAN;
        THROW 59802, N'ABORT: seed rollback post-check failed. Transaction rolled back.', 1;
    END;

    COMMIT TRAN;
    PRINT N'COMMITTED | removed ' + CAST(@Seeded AS nvarchar(10)) + N' seeded assignment(s) from ' + @Db + N'; '
        + CAST(@Kept AS nvarchar(10)) + N' administrator assignment(s) left unchanged.';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRAN;
    THROW;
END CATCH;
