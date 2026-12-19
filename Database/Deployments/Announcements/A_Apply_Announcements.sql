/*
    A_Apply_Announcements.sql

    Purpose : Create the Announcements & Surveys schema used by the portal modal
              (AnnouncementHandler.ashx, Dristi.Master) and the admin pages
              (AnnouncementList.aspx, AnnouncementCompose.aspx, AnnouncementResults.aspx),
              and register the Announcements.Manage permission.
    Rollout : Staged — UAT (AnmolDristiDev) first, followed by LIVE (AnmolDristi)
              after UAT verification and owner sign-off.
              Guards below restrict execution to AnmolDristiDev or AnmolDristi and
              do NOT grant permission to execute on their own.

    Objects created (and nothing else):
      dbo.ANN_Announcement     one row per announcement or survey
      dbo.ANN_Question         survey questions
      dbo.ANN_QuestionOption   choices for SINGLE / MULTI questions
      dbo.ANN_Recipient        recipient list frozen at publish time + delivery state
      dbo.ANN_Response         survey answers (one row per option / rating / text)
      dbo.Permission row       PermissionKey = 'Announcements.Manage'
      dbo.RolePermission row   ONLY when @GrantRoleKey is set (default NULL = no grant)

    Scope limits enforced below:
      - returns before any catalog read while @Execute is not 1;
      - returns without COMMIT or ROLLBACK when a caller transaction is open;
      - aborts unless DB_NAME() is AnmolDristiDev (UAT) or AnmolDristi (LIVE);
      - if all five ANN_ tables already exist with the expected column counts,
        table creation is skipped (idempotent re-run); if only some exist, or a
        column count differs, aborts without ALTER, DROP, or repair;
      - aborts if 'Announcements.Manage' exists only as an obsolete permission;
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

-- Optional: RoleKey (dbo.Role.RoleKey) to receive Announcements.Manage. Leave NULL to
-- grant it later through RolePermissionManager.aspx.
DECLARE @GrantRoleKey nvarchar(100) = NULL;

IF @Execute <> 1
BEGIN
    PRINT N'NOT RUN | @Execute is 0. No Announcements object was created or altered.';
    RETURN;
END;

/*
    THROW under XACT_ABORT ON would roll back a caller-owned transaction.
    Return instead so only a transaction started by this script is managed here.
*/
IF @@TRANCOUNT <> 0
BEGIN
    PRINT N'ABORT 59700: @@TRANCOUNT is not 0. Start with no open transaction. No object was created or altered.';
    RETURN;
END;

DECLARE @Db sysname = DB_NAME();

IF @Db NOT IN (N'AnmolDristiDev', N'AnmolDristi')
    THROW 59701, N'ABORT: connected database must be AnmolDristiDev (UAT) or AnmolDristi (LIVE). No object created.', 1;

DECLARE @ExistingTables int =
      CASE WHEN OBJECT_ID(N'dbo.ANN_Announcement',   N'U') IS NOT NULL THEN 1 ELSE 0 END
    + CASE WHEN OBJECT_ID(N'dbo.ANN_Question',       N'U') IS NOT NULL THEN 1 ELSE 0 END
    + CASE WHEN OBJECT_ID(N'dbo.ANN_QuestionOption', N'U') IS NOT NULL THEN 1 ELSE 0 END
    + CASE WHEN OBJECT_ID(N'dbo.ANN_Recipient',      N'U') IS NOT NULL THEN 1 ELSE 0 END
    + CASE WHEN OBJECT_ID(N'dbo.ANN_Response',       N'U') IS NOT NULL THEN 1 ELSE 0 END;

IF @ExistingTables NOT IN (0, 5)
    THROW 59702, N'ABORT: only some ANN_ tables exist. Investigate the partial install; this script does not repair it.', 1;

IF @ExistingTables = 5
   AND (   (SELECT COUNT(*) FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.ANN_Announcement'))   <> 14
        OR (SELECT COUNT(*) FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.ANN_Question'))       <> 6
        OR (SELECT COUNT(*) FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.ANN_QuestionOption')) <> 4
        OR (SELECT COUNT(*) FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.ANN_Recipient'))      <> 8
        OR (SELECT COUNT(*) FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.ANN_Response'))       <> 7)
    THROW 59703, N'ABORT: ANN_ tables exist with a different column count than this script creates. No object altered.', 1;

IF EXISTS (SELECT 1 FROM dbo.Permission WHERE PermissionKey = N'Announcements.Manage' AND IsObsolete = 1)
    THROW 59704, N'ABORT: Announcements.Manage exists only as an obsolete permission. Resolve it manually; no object created.', 1;

DECLARE @GrantRoleId int = NULL;
IF @GrantRoleKey IS NOT NULL
BEGIN
    SELECT @GrantRoleId = RoleId FROM dbo.Role WHERE RoleKey = @GrantRoleKey;
    IF @GrantRoleId IS NULL
        THROW 59705, N'ABORT: @GrantRoleKey was not found in dbo.Role. No object created.', 1;
END;

BEGIN TRY
    BEGIN TRAN;

    IF @ExistingTables = 0
    BEGIN
        CREATE TABLE dbo.ANN_Announcement (
            AnnouncementId  int IDENTITY(1,1) NOT NULL,
            Title           nvarchar(200)     NOT NULL,
            Body            nvarchar(4000)    NOT NULL
                            CONSTRAINT DF_ANN_Announcement_Body DEFAULT (N''),
            ItemType        varchar(20)       NOT NULL,
            IsMandatory     bit               NOT NULL
                            CONSTRAINT DF_ANN_Announcement_IsMandatory DEFAULT ((0)),
            Status          varchar(20)       NOT NULL
                            CONSTRAINT DF_ANN_Announcement_Status DEFAULT ('PUBLISHED'),
            OnlineOnly      bit               NOT NULL
                            CONSTRAINT DF_ANN_Announcement_OnlineOnly DEFAULT ((0)),
            TargetSummary   nvarchar(2000)    NULL,
            RecipientCount  int               NOT NULL
                            CONSTRAINT DF_ANN_Announcement_RecipientCount DEFAULT ((0)),
            CreatedBy       varchar(50)       NOT NULL,
            CreatedByName   nvarchar(100)     NULL,
            CreatedOn       datetime          NOT NULL
                            CONSTRAINT DF_ANN_Announcement_CreatedOn DEFAULT (GETDATE()),
            ClosedBy        varchar(50)       NULL,
            ClosedOn        datetime          NULL,
            CONSTRAINT PK_ANN_Announcement PRIMARY KEY CLUSTERED (AnnouncementId ASC),
            CONSTRAINT CK_ANN_Announcement_ItemType CHECK (ItemType IN ('ANNOUNCEMENT', 'SURVEY')),
            CONSTRAINT CK_ANN_Announcement_Status   CHECK (Status IN ('PUBLISHED', 'CLOSED'))
        );

        CREATE NONCLUSTERED INDEX IX_ANN_Announcement_Status
            ON dbo.ANN_Announcement (Status, AnnouncementId);

        CREATE TABLE dbo.ANN_Question (
            QuestionId      int IDENTITY(1,1) NOT NULL,
            AnnouncementId  int               NOT NULL,
            SortOrder       int               NOT NULL,
            QuestionText    nvarchar(500)     NOT NULL,
            QuestionType    varchar(10)       NOT NULL,
            IsRequired      bit               NOT NULL
                            CONSTRAINT DF_ANN_Question_IsRequired DEFAULT ((1)),
            CONSTRAINT PK_ANN_Question PRIMARY KEY CLUSTERED (QuestionId ASC),
            CONSTRAINT FK_ANN_Question_Announcement FOREIGN KEY (AnnouncementId)
                REFERENCES dbo.ANN_Announcement (AnnouncementId),
            CONSTRAINT CK_ANN_Question_Type CHECK (QuestionType IN ('SINGLE', 'MULTI', 'RATING', 'TEXT'))
        );

        CREATE NONCLUSTERED INDEX IX_ANN_Question_Announcement
            ON dbo.ANN_Question (AnnouncementId, SortOrder);

        CREATE TABLE dbo.ANN_QuestionOption (
            OptionId        int IDENTITY(1,1) NOT NULL,
            QuestionId      int               NOT NULL,
            SortOrder       int               NOT NULL,
            OptionText      nvarchar(200)     NOT NULL,
            CONSTRAINT PK_ANN_QuestionOption PRIMARY KEY CLUSTERED (OptionId ASC),
            CONSTRAINT FK_ANN_QuestionOption_Question FOREIGN KEY (QuestionId)
                REFERENCES dbo.ANN_Question (QuestionId)
        );

        CREATE NONCLUSTERED INDEX IX_ANN_QuestionOption_Question
            ON dbo.ANN_QuestionOption (QuestionId, SortOrder);

        CREATE TABLE dbo.ANN_Recipient (
            RecipientId     int IDENTITY(1,1) NOT NULL,
            AnnouncementId  int               NOT NULL,
            EmployeeCode    varchar(50)       NOT NULL,
            FirstShownOn    datetime          NULL,
            LastShownOn     datetime          NULL,
            ShowCount       int               NOT NULL
                            CONSTRAINT DF_ANN_Recipient_ShowCount DEFAULT ((0)),
            SnoozedUntil    datetime          NULL,
            CompletedOn     datetime          NULL,
            CONSTRAINT PK_ANN_Recipient PRIMARY KEY CLUSTERED (RecipientId ASC),
            CONSTRAINT FK_ANN_Recipient_Announcement FOREIGN KEY (AnnouncementId)
                REFERENCES dbo.ANN_Announcement (AnnouncementId),
            CONSTRAINT UQ_ANN_Recipient_Announcement_Employee UNIQUE (AnnouncementId, EmployeeCode)
        );

        -- Serves the per-minute pending lookup from the portal modal.
        CREATE NONCLUSTERED INDEX IX_ANN_Recipient_Pending
            ON dbo.ANN_Recipient (EmployeeCode, CompletedOn)
            INCLUDE (AnnouncementId, SnoozedUntil);

        CREATE TABLE dbo.ANN_Response (
            ResponseId      bigint IDENTITY(1,1) NOT NULL,
            RecipientId     int                  NOT NULL,
            QuestionId      int                  NOT NULL,
            OptionId        int                  NULL,
            RatingValue     tinyint              NULL,
            AnswerText      nvarchar(2000)       NULL,
            CreatedOn       datetime             NOT NULL
                            CONSTRAINT DF_ANN_Response_CreatedOn DEFAULT (GETDATE()),
            CONSTRAINT PK_ANN_Response PRIMARY KEY CLUSTERED (ResponseId ASC),
            CONSTRAINT FK_ANN_Response_Recipient FOREIGN KEY (RecipientId)
                REFERENCES dbo.ANN_Recipient (RecipientId),
            CONSTRAINT FK_ANN_Response_Question FOREIGN KEY (QuestionId)
                REFERENCES dbo.ANN_Question (QuestionId),
            CONSTRAINT FK_ANN_Response_Option FOREIGN KEY (OptionId)
                REFERENCES dbo.ANN_QuestionOption (OptionId),
            CONSTRAINT CK_ANN_Response_Rating CHECK (RatingValue IS NULL OR RatingValue BETWEEN 1 AND 5)
        );

        CREATE NONCLUSTERED INDEX IX_ANN_Response_Question
            ON dbo.ANN_Response (QuestionId)
            INCLUDE (OptionId, RatingValue);

        CREATE NONCLUSTERED INDEX IX_ANN_Response_Recipient
            ON dbo.ANN_Response (RecipientId);
    END;

    IF NOT EXISTS (SELECT 1 FROM dbo.Permission WHERE PermissionKey = N'Announcements.Manage')
    BEGIN
        INSERT INTO dbo.Permission
            (PermissionKey, PermissionName, PermissionType, PagePath, ControlId, IsObsolete)
        VALUES
            (N'Announcements.Manage',
             N'Create, publish, close and view results of announcements and surveys',
             N'Business',
             N'AnnouncementList.aspx',
             NULL,
             0);
    END;

    IF @GrantRoleId IS NOT NULL
       AND NOT EXISTS (
            SELECT 1 FROM dbo.RolePermission rp
            INNER JOIN dbo.Permission p ON p.PermissionId = rp.PermissionId
            WHERE rp.RoleId = @GrantRoleId AND p.PermissionKey = N'Announcements.Manage')
    BEGIN
        INSERT INTO dbo.RolePermission (RoleId, PermissionId)
        SELECT @GrantRoleId, PermissionId
        FROM dbo.Permission
        WHERE PermissionKey = N'Announcements.Manage';
    END;

    /* ---- Post-check ---- */
    IF NOT (
            (SELECT COUNT(*) FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.ANN_Announcement'))   = 14
        AND (SELECT COUNT(*) FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.ANN_Question'))       = 6
        AND (SELECT COUNT(*) FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.ANN_QuestionOption')) = 4
        AND (SELECT COUNT(*) FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.ANN_Recipient'))      = 8
        AND (SELECT COUNT(*) FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.ANN_Response'))       = 7
        AND EXISTS (SELECT 1 FROM sys.indexes
                     WHERE object_id = OBJECT_ID(N'dbo.ANN_Recipient')
                       AND name = N'IX_ANN_Recipient_Pending')
        AND EXISTS (SELECT 1 FROM sys.key_constraints
                     WHERE parent_object_id = OBJECT_ID(N'dbo.ANN_Recipient')
                       AND name = N'UQ_ANN_Recipient_Announcement_Employee')
        AND EXISTS (SELECT 1 FROM dbo.Permission
                     WHERE PermissionKey = N'Announcements.Manage' AND IsObsolete = 0)
    )
    BEGIN
        ROLLBACK TRAN;
        THROW 59706, N'ABORT: Announcements post-check failed. Transaction rolled back.', 1;
    END;

    COMMIT TRAN;

    PRINT N'COMMITTED | Announcements schema '
        + CASE WHEN @ExistingTables = 0 THEN N'created' ELSE N'already present (unchanged)' END
        + N' in ' + @Db + N'. Permission Announcements.Manage registered'
        + CASE WHEN @GrantRoleId IS NULL THEN N' (no role grant).' ELSE N' and granted to ' + @GrantRoleKey + N'.' END;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRAN;
    THROW;
END CATCH;
