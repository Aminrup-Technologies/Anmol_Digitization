/*
    A_Apply_UserAdmin.sql

    Purpose : Support the enriched EditEmployee.aspx (single-user administration):
              - a session signal table so an administrator can make a user's open
                portal session reload its roles and permissions (remote refresh),
                and so forced logouts are recorded;
              - the Users.Roles.Manage permission that gates role tagging.
    Rollout : Staged — UAT (AnmolDristiDev) first, followed by LIVE (AnmolDristi)
              after UAT verification and owner sign-off.
              Guards below restrict execution to AnmolDristiDev or AnmolDristi and
              do NOT grant permission to execute on their own.

    Objects created (and nothing else):
      dbo.USR_SessionSignal    one row per refresh request or forced logout
      dbo.Permission row       PermissionKey = 'Users.Roles.Manage'
      dbo.RolePermission row   ONLY when @GrantRoleKey is set (default NULL = no grant)

    Scope limits enforced below:
      - returns before any catalog read while @Execute is not 1;
      - returns without COMMIT or ROLLBACK when a caller transaction is open;
      - aborts unless DB_NAME() is AnmolDristiDev (UAT) or AnmolDristi (LIVE);
      - if dbo.USR_SessionSignal already exists with the expected column count,
        table creation is skipped (idempotent re-run); if the column count
        differs, aborts without ALTER, DROP, or repair;
      - aborts if 'Users.Roles.Manage' exists only as an obsolete permission;
      - touches no existing table other than inserting into dbo.Permission and,
        when requested, dbo.RolePermission;
      - all work runs in one transaction and rolls back if the post-check fails.

    Execution: DISABLED by default (@Execute = 0).
    Status   : PREPARED - not executed by the authoring session.
*/

SET NOCOUNT ON;
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET XACT_ABORT ON;

DECLARE @Execute bit = 0;

-- Optional: RoleKey (dbo.Role.RoleKey) to receive Users.Roles.Manage. Leave NULL to
-- grant it later through RolePermissionManager.aspx.
DECLARE @GrantRoleKey nvarchar(100) = NULL;

IF @Execute <> 1
BEGIN
    PRINT N'NOT RUN | @Execute is 0. No User Admin object was created or altered.';
    RETURN;
END;

/*
    THROW under XACT_ABORT ON would roll back a caller-owned transaction.
    Return instead so only a transaction started by this script is managed here.
*/
IF @@TRANCOUNT <> 0
BEGIN
    PRINT N'ABORT 59710: @@TRANCOUNT is not 0. Start with no open transaction. No object was created or altered.';
    RETURN;
END;

DECLARE @Db sysname = DB_NAME();

IF @Db NOT IN (N'AnmolDristiDev', N'AnmolDristi')
    THROW 59711, N'ABORT: connected database must be AnmolDristiDev (UAT) or AnmolDristi (LIVE). No object created.', 1;

DECLARE @TableExists bit =
    CASE WHEN OBJECT_ID(N'dbo.USR_SessionSignal', N'U') IS NOT NULL THEN 1 ELSE 0 END;

IF @TableExists = 1
   AND (SELECT COUNT(*) FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.USR_SessionSignal')) <> 8
    THROW 59712, N'ABORT: dbo.USR_SessionSignal exists with a different column count than this script creates. No object altered.', 1;

IF EXISTS (SELECT 1 FROM dbo.Permission WHERE PermissionKey = N'Users.Roles.Manage' AND IsObsolete = 1)
    THROW 59713, N'ABORT: Users.Roles.Manage exists only as an obsolete permission. Resolve it manually; no object created.', 1;

DECLARE @GrantRoleId int = NULL;
IF @GrantRoleKey IS NOT NULL
BEGIN
    SELECT @GrantRoleId = RoleId FROM dbo.Role WHERE RoleKey = @GrantRoleKey;
    IF @GrantRoleId IS NULL
        THROW 59714, N'ABORT: @GrantRoleKey was not found in dbo.Role. No object created.', 1;
END;

BEGIN TRY
    BEGIN TRAN;

    IF @TableExists = 0
    BEGIN
        CREATE TABLE dbo.USR_SessionSignal (
            SignalId        bigint IDENTITY(1,1) NOT NULL,
            UserId          int                  NOT NULL,
            EmployeeCode    varchar(50)          NOT NULL,
            SignalType      varchar(20)          NOT NULL,
            Reason          nvarchar(200)        NULL,
            RequestedBy     varchar(50)          NOT NULL,
            RequestedByName nvarchar(100)        NULL,
            RequestedOn     datetime             NOT NULL
                            CONSTRAINT DF_USR_SessionSignal_RequestedOn DEFAULT (GETDATE()),
            CONSTRAINT PK_USR_SessionSignal PRIMARY KEY CLUSTERED (SignalId ASC),
            CONSTRAINT CK_USR_SessionSignal_Type CHECK (SignalType IN ('REFRESH_PERMS', 'FORCE_LOGOUT'))
        );

        -- Serves the once-a-minute "is there a newer refresh for me?" lookup in BasePage.
        CREATE NONCLUSTERED INDEX IX_USR_SessionSignal_User
            ON dbo.USR_SessionSignal (UserId, SignalType, SignalId);
    END;

    IF NOT EXISTS (SELECT 1 FROM dbo.Permission WHERE PermissionKey = N'Users.Roles.Manage')
    BEGIN
        INSERT INTO dbo.Permission
            (PermissionKey, PermissionName, PermissionType, PagePath, ControlId, IsObsolete)
        VALUES
            (N'Users.Roles.Manage',
             N'Grant or revoke roles for an individual user on Edit Employee',
             N'Business',
             N'EditEmployee.aspx',
             NULL,
             0);
    END;

    IF @GrantRoleId IS NOT NULL
       AND NOT EXISTS (
            SELECT 1 FROM dbo.RolePermission rp
            INNER JOIN dbo.Permission p ON p.PermissionId = rp.PermissionId
            WHERE rp.RoleId = @GrantRoleId AND p.PermissionKey = N'Users.Roles.Manage')
    BEGIN
        INSERT INTO dbo.RolePermission (RoleId, PermissionId)
        SELECT @GrantRoleId, PermissionId
        FROM dbo.Permission
        WHERE PermissionKey = N'Users.Roles.Manage';
    END;

    /* ---- Post-check ---- */
    IF NOT (
            (SELECT COUNT(*) FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.USR_SessionSignal')) = 8
        AND EXISTS (SELECT 1 FROM sys.indexes
                     WHERE object_id = OBJECT_ID(N'dbo.USR_SessionSignal')
                       AND name = N'IX_USR_SessionSignal_User')
        AND EXISTS (SELECT 1 FROM dbo.Permission
                     WHERE PermissionKey = N'Users.Roles.Manage' AND IsObsolete = 0)
    )
    BEGIN
        ROLLBACK TRAN;
        THROW 59715, N'ABORT: User Admin post-check failed. Transaction rolled back.', 1;
    END;

    COMMIT TRAN;

    PRINT N'COMMITTED | dbo.USR_SessionSignal '
        + CASE WHEN @TableExists = 0 THEN N'created' ELSE N'already present (unchanged)' END
        + N' in ' + @Db + N'. Permission Users.Roles.Manage registered'
        + CASE WHEN @GrantRoleId IS NULL THEN N' (no role grant).' ELSE N' and granted to ' + @GrantRoleKey + N'.' END;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRAN;
    THROW;
END CATCH;
