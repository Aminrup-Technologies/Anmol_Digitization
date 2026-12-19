/*
    B_Apply_UserPendingActions.sql

    Purpose : Support two administrator-triggered actions on EditEmployee.aspx:
              - force a password change at the user's next page load / sign-in;
              - re-request DPDP consent at the user's next page load / sign-in.
              The user is sent to AccountActionRequired.aspx until each pending
              action is completed. Requests and their outcome are kept as history.
    Rollout : Staged — UAT (AnmolDristiDev) first, followed by LIVE (AnmolDristi)
              after UAT verification and owner sign-off.
              Independent of A_Apply_UserAdmin.sql; either may be applied first.
              Guards below restrict execution to AnmolDristiDev or AnmolDristi and
              do NOT grant permission to execute on their own.

    Objects created (and nothing else):
      dbo.USR_PendingAction    one row per administrator request (pending until CompletedOn is set)

    Scope limits enforced below:
      - returns before any catalog read while @Execute is not 1;
      - returns without COMMIT or ROLLBACK when a caller transaction is open;
      - aborts unless DB_NAME() is AnmolDristiDev (UAT) or AnmolDristi (LIVE);
      - if dbo.USR_PendingAction already exists with the expected column count,
        creation is skipped (idempotent re-run); if the column count differs,
        aborts without ALTER, DROP, or repair;
      - touches no existing table;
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
    PRINT N'NOT RUN | @Execute is 0. No pending-action object was created.';
    RETURN;
END;

/*
    THROW under XACT_ABORT ON would roll back a caller-owned transaction.
    Return instead so only a transaction started by this script is managed here.
*/
IF @@TRANCOUNT <> 0
BEGIN
    PRINT N'ABORT 59720: @@TRANCOUNT is not 0. Start with no open transaction. No object was created.';
    RETURN;
END;

DECLARE @Db sysname = DB_NAME();

IF @Db NOT IN (N'AnmolDristiDev', N'AnmolDristi')
    THROW 59721, N'ABORT: connected database must be AnmolDristiDev (UAT) or AnmolDristi (LIVE). No object created.', 1;

DECLARE @TableExists bit =
    CASE WHEN OBJECT_ID(N'dbo.USR_PendingAction', N'U') IS NOT NULL THEN 1 ELSE 0 END;

IF @TableExists = 1
   AND (SELECT COUNT(*) FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.USR_PendingAction')) <> 10
    THROW 59722, N'ABORT: dbo.USR_PendingAction exists with a different column count than this script creates. No object altered.', 1;

BEGIN TRY
    BEGIN TRAN;

    IF @TableExists = 0
    BEGIN
        CREATE TABLE dbo.USR_PendingAction (
            ActionId        bigint IDENTITY(1,1) NOT NULL,
            UserId          int                  NOT NULL,
            EmployeeCode    varchar(50)          NOT NULL,
            ActionType      varchar(20)          NOT NULL,
            Reason          nvarchar(200)        NULL,
            RequestedBy     varchar(50)          NOT NULL,
            RequestedByName nvarchar(100)        NULL,
            RequestedOn     datetime             NOT NULL
                            CONSTRAINT DF_USR_PendingAction_RequestedOn DEFAULT (GETDATE()),
            CompletedOn     datetime             NULL,
            CompletedNote   nvarchar(200)        NULL,
            CONSTRAINT PK_USR_PendingAction PRIMARY KEY CLUSTERED (ActionId ASC),
            CONSTRAINT CK_USR_PendingAction_Type CHECK (ActionType IN ('FORCE_PWD_CHANGE', 'DPDP_RECONSENT'))
        );

        -- Serves the "does this user have anything pending?" lookup at sign-in and on the heartbeat.
        CREATE NONCLUSTERED INDEX IX_USR_PendingAction_User
            ON dbo.USR_PendingAction (UserId, CompletedOn)
            INCLUDE (ActionType);

        -- At most one open request per user and type; repeat requests are rejected by the application.
        CREATE UNIQUE NONCLUSTERED INDEX UX_USR_PendingAction_Open
            ON dbo.USR_PendingAction (UserId, ActionType)
            WHERE CompletedOn IS NULL;
    END;

    /* ---- Post-check ---- */
    IF NOT (
            (SELECT COUNT(*) FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.USR_PendingAction')) = 10
        AND EXISTS (SELECT 1 FROM sys.indexes
                     WHERE object_id = OBJECT_ID(N'dbo.USR_PendingAction')
                       AND name = N'IX_USR_PendingAction_User')
        AND EXISTS (SELECT 1 FROM sys.indexes
                     WHERE object_id = OBJECT_ID(N'dbo.USR_PendingAction')
                       AND name = N'UX_USR_PendingAction_Open'
                       AND is_unique = 1)
    )
    BEGIN
        ROLLBACK TRAN;
        THROW 59723, N'ABORT: pending-action post-check failed. Transaction rolled back.', 1;
    END;

    COMMIT TRAN;

    PRINT N'COMMITTED | dbo.USR_PendingAction '
        + CASE WHEN @TableExists = 0 THEN N'created' ELSE N'already present (unchanged)' END
        + N' in ' + @Db + N'.';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRAN;
    THROW;
END CATCH;
