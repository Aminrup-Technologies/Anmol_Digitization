/*
    C_Apply_UserQcPlants.sql

    Purpose : Let administrators maintain, on EditEmployee.aspx (Profile tab), which
              QA/QC plants (dbo.MST_PlantDetails.plant_id) an employee works for.
              The assignment is owned by the portal: the HRMS import writes
              MST_UserMaster.PlantId but never touches these tables.
              Pages with plant auto-select (first: qaqc_inspector_rpt.aspx) use the
              assignment when present and otherwise fall back to the existing
              MST_UserMaster.PlantId -> MST_Plant.SAP_Code -> MST_PlantDetails bridge.
    Rollout : Staged - UAT (AnmolDristiDev) first, followed by LIVE (AnmolDristi)
              after UAT verification and owner sign-off.
              Independent of A_Apply_UserAdmin.sql and B_Apply_UserPendingActions.sql.
              Guards below restrict execution to AnmolDristiDev or AnmolDristi and
              do NOT grant permission to execute on their own.

    Objects created (and nothing else):
      dbo.USR_QcPlantScope    one row per employee with an explicit assignment
                              (AllPlants flag, optional default plant, last change)
      dbo.USR_QcPlantAccess   the plants of a "selected plants" assignment

    Scope limits enforced below:
      - returns before any catalog read while @Execute is not 1;
      - returns without COMMIT or ROLLBACK when a caller transaction is open;
      - aborts unless DB_NAME() is AnmolDristiDev (UAT) or AnmolDristi (LIVE);
      - if a table already exists with the expected column count, its creation is
        skipped (idempotent re-run); if the column count differs, aborts without
        ALTER, DROP, or repair;
      - touches no existing table and seeds no data, so no employee's behaviour
        changes until an administrator saves an assignment;
      - all work runs in one transaction and rolls back if the post-check fails.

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
    PRINT N'NOT RUN | @Execute is 0. No QA/QC plant object was created.';
    RETURN;
END;

/*
    THROW under XACT_ABORT ON would roll back a caller-owned transaction.
    Return instead so only a transaction started by this script is managed here.
*/
IF @@TRANCOUNT <> 0
BEGIN
    PRINT N'ABORT 59730: @@TRANCOUNT is not 0. Start with no open transaction. No object was created.';
    RETURN;
END;

DECLARE @Db sysname = DB_NAME();

IF @Db NOT IN (N'AnmolDristiDev', N'AnmolDristi')
    THROW 59731, N'ABORT: connected database must be AnmolDristiDev (UAT) or AnmolDristi (LIVE). No object created.', 1;

DECLARE @ScopeExists bit =
    CASE WHEN OBJECT_ID(N'dbo.USR_QcPlantScope', N'U') IS NOT NULL THEN 1 ELSE 0 END;
DECLARE @AccessExists bit =
    CASE WHEN OBJECT_ID(N'dbo.USR_QcPlantAccess', N'U') IS NOT NULL THEN 1 ELSE 0 END;

IF @ScopeExists = 1
   AND (SELECT COUNT(*) FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.USR_QcPlantScope')) <> 7
    THROW 59732, N'ABORT: dbo.USR_QcPlantScope exists with a different column count than this script creates. No object altered.', 1;

IF @AccessExists = 1
   AND (SELECT COUNT(*) FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.USR_QcPlantAccess')) <> 4
    THROW 59733, N'ABORT: dbo.USR_QcPlantAccess exists with a different column count than this script creates. No object altered.', 1;

BEGIN TRY
    BEGIN TRAN;

    IF @ScopeExists = 0
    BEGIN
        CREATE TABLE dbo.USR_QcPlantScope (
            UserId          int            NOT NULL,
            EmployeeCode    varchar(50)    NOT NULL,
            AllPlants       bit            NOT NULL
                            CONSTRAINT DF_USR_QcPlantScope_AllPlants DEFAULT (0),
            DefaultPlantId  int            NULL,
            UpdatedBy       varchar(50)    NOT NULL,
            UpdatedByName   nvarchar(100)  NULL,
            UpdatedOn       datetime       NOT NULL
                            CONSTRAINT DF_USR_QcPlantScope_UpdatedOn DEFAULT (GETDATE()),
            CONSTRAINT PK_USR_QcPlantScope PRIMARY KEY CLUSTERED (UserId ASC)
        );
    END;

    IF @AccessExists = 0
    BEGIN
        CREATE TABLE dbo.USR_QcPlantAccess (
            UserId      int          NOT NULL,
            PlantId     int          NOT NULL,
            AssignedBy  varchar(50)  NOT NULL,
            AssignedOn  datetime     NOT NULL
                        CONSTRAINT DF_USR_QcPlantAccess_AssignedOn DEFAULT (GETDATE()),
            CONSTRAINT PK_USR_QcPlantAccess PRIMARY KEY CLUSTERED (UserId ASC, PlantId ASC),
            CONSTRAINT FK_USR_QcPlantAccess_Scope FOREIGN KEY (UserId)
                REFERENCES dbo.USR_QcPlantScope (UserId) ON DELETE CASCADE
        );
    END;

    /* ---- Post-check ---- */
    IF NOT (
            (SELECT COUNT(*) FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.USR_QcPlantScope')) = 7
        AND (SELECT COUNT(*) FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.USR_QcPlantAccess')) = 4
        AND EXISTS (SELECT 1 FROM sys.foreign_keys
                     WHERE parent_object_id = OBJECT_ID(N'dbo.USR_QcPlantAccess')
                       AND referenced_object_id = OBJECT_ID(N'dbo.USR_QcPlantScope'))
    )
    BEGIN
        ROLLBACK TRAN;
        THROW 59734, N'ABORT: QA/QC plant post-check failed. Transaction rolled back.', 1;
    END;

    COMMIT TRAN;

    PRINT N'COMMITTED | dbo.USR_QcPlantScope '
        + CASE WHEN @ScopeExists = 0 THEN N'created' ELSE N'already present (unchanged)' END
        + N', dbo.USR_QcPlantAccess '
        + CASE WHEN @AccessExists = 0 THEN N'created' ELSE N'already present (unchanged)' END
        + N' in ' + @Db + N'.';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRAN;
    THROW;
END CATCH;
