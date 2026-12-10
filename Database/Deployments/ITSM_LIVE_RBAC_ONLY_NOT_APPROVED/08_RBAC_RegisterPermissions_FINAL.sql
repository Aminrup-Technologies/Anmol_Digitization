/* =============================================================================
   NOT APPROVED FOR EXECUTION
   Package: ITSM_LIVE_RBAC_ONLY_NOT_APPROVED
   Source baseline: ITSM_LIVE_FINAL_NOT_APPROVED (08_RBAC_RegisterPermissions_FINAL.sql)
   08_RBAC_RegisterPermissions_FINAL.sql

   Registers approved ITSM Permission keys only. Preserves unrelated permissions.
   Fails if any required key remains absent or non-ITSM permission count changes.
   Refuses when a required key already exists with IsObsolete = 1 (N-11).
   Stage 09 independently refuses obsolete grant targets (F-03) — do not rely
   exclusively on this stage having run.
   ============================================================================= */
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

DECLARE @ExpectedServer sysname = N'MUMANMOAPP01\SQLEXPRESS';
DECLARE @ExpectedDatabase sysname = N'AnmolDristi';
DECLARE @ConfirmApply bit = 0;
DECLARE @CreatedBy nvarchar(200) = N'ITSM_LIVE_RBAC_ONLY_NOT_APPROVED';
DECLARE @BeforeNonItsm int;

IF @@SERVERNAME <> @ExpectedServer OR DB_NAME() <> @ExpectedDatabase
BEGIN RAISERROR(N'PermReg-FINAL REFUSE: wrong server/database', 16, 1); RETURN; END;
IF @ConfirmApply <> 1
BEGIN RAISERROR(N'PermReg-FINAL REFUSE: set @ConfirmApply = 1 after authorization', 16, 1); RETURN; END;

/* Columns evidenced from LIVE dbo.Permission describe_table 2026-12-10 */
IF COL_LENGTH(N'dbo.Permission', N'PermissionKey') IS NULL
   OR COL_LENGTH(N'dbo.Permission', N'PermissionName') IS NULL
   OR COL_LENGTH(N'dbo.Permission', N'PermissionType') IS NULL
   OR COL_LENGTH(N'dbo.Permission', N'PagePath') IS NULL
   OR COL_LENGTH(N'dbo.Permission', N'ControlId') IS NULL
   OR COL_LENGTH(N'dbo.Permission', N'IsObsolete') IS NULL
   OR COL_LENGTH(N'dbo.Permission', N'CreatedBy') IS NULL
BEGIN
    RAISERROR(N'PermReg-FINAL REFUSE: dbo.Permission required columns missing', 16, 1);
    RETURN;
END;

SELECT @BeforeNonItsm = COUNT(*)
FROM dbo.Permission
WHERE PermissionKey NOT LIKE N'%ITSM%'
  AND PermissionKey NOT LIKE N'UI.ITSM%';

BEGIN TRAN;

DECLARE @Keys TABLE (
    PermissionKey nvarchar(200) NOT NULL PRIMARY KEY,
    PermissionName nvarchar(200) NOT NULL,
    PermissionType nvarchar(50) NULL,
    PagePath nvarchar(260) NULL,
    ControlId nvarchar(200) NULL
);

INSERT INTO @Keys (PermissionKey, PermissionName, PermissionType, PagePath, ControlId) VALUES
(N'UI.ITSM_Module.View', N'ITSM sidebar module', N'UI', N'ITSM/UI/TicketList.aspx', N'ITSM_Module'),
(N'UI.ITSM_TicketList.View', N'ITSM ticket list', N'UI', N'ITSM/UI/TicketList.aspx', N'ITSM_TicketList'),
(N'UI.ITSM_CreateTicket.View', N'ITSM create ticket', N'UI', N'ITSM/UI/CreateTicket.aspx', N'ITSM_CreateTicket'),
(N'UI.ITSM_ApprovalConfig.View', N'ITSM approval config navigation', N'UI', N'ITSM/UI/ApprovalConfig.aspx', N'ITSM_ApprovalConfig'),
(N'UI.ITSM_SlaConfig.View', N'ITSM SLA configuration navigation', N'UI', N'ITSM/UI/SlaConfig.aspx', N'ITSM_SlaConfig'),
(N'UI.ITSM_CategoryConfig.View', N'ITSM category configuration navigation', N'UI', N'ITSM/UI/CategoryConfig.aspx', N'ITSM_CategoryConfig'),
(N'ITSM.Ticket.View', N'ITSM Ticket View', N'ITSM', N'~/ITSM/UI/TicketDetail.aspx', NULL),
(N'ITSM.ApprovalConfig.Manage', N'ITSM approval configuration management', N'ITSM', N'ITSM/UI/ApprovalConfig.aspx', NULL),
(N'ITSM.SlaConfig.Manage', N'ITSM SLA configuration management', N'ITSM', N'ITSM/UI/SlaConfig.aspx', NULL),
(N'ITSM.CategoryConfig.Manage', N'ITSM category configuration management', N'ITSM', N'ITSM/UI/CategoryConfig.aspx', NULL),
(N'ITSM.Queue.View', N'ITSM Queue View', N'Business', N'~/ITSM/UI/TicketList.aspx', NULL),
(N'ITSM.Approval.View', N'ITSM Approval View', N'Business', N'~/ITSM/UI/TicketList.aspx', NULL);

INSERT INTO dbo.Permission (PermissionKey, PermissionName, PermissionType, PagePath, ControlId, IsObsolete, CreatedBy)
SELECT k.PermissionKey, k.PermissionName, k.PermissionType, k.PagePath, k.ControlId, 0, @CreatedBy
FROM @Keys AS k
WHERE NOT EXISTS (SELECT 1 FROM dbo.Permission p WHERE p.PermissionKey = k.PermissionKey);

/* N-11: refuse if a required key exists only as obsolete */
IF EXISTS (
    SELECT 1
    FROM @Keys AS k
    INNER JOIN dbo.Permission AS p ON p.PermissionKey = k.PermissionKey
    WHERE p.IsObsolete = 1)
BEGIN
    ROLLBACK TRAN;
    RAISERROR(N'PermReg-FINAL REFUSE: required ITSM PermissionKey exists with IsObsolete = 1', 16, 1);
    RETURN;
END;

DECLARE @Missing int = (
    SELECT COUNT(*) FROM @Keys k
    WHERE NOT EXISTS (
        SELECT 1 FROM dbo.Permission p
        WHERE p.PermissionKey = k.PermissionKey AND p.IsObsolete = 0));

DECLARE @AfterNonItsm int = (
    SELECT COUNT(*) FROM dbo.Permission
    WHERE PermissionKey NOT LIKE N'%ITSM%'
      AND PermissionKey NOT LIKE N'UI.ITSM%');

IF @Missing > 0 OR @AfterNonItsm <> @BeforeNonItsm
BEGIN
    ROLLBACK TRAN;
    RAISERROR(N'PermReg-FINAL FAIL: missing=%d nonItsmBefore=%d nonItsmAfter=%d', 16, 1, @Missing, @BeforeNonItsm, @AfterNonItsm);
    RETURN;
END;

COMMIT TRAN;

SELECT PermissionKey, PermissionName, PermissionType, IsObsolete
FROM dbo.Permission
WHERE PermissionKey LIKE N'%ITSM%' OR PermissionKey LIKE N'UI.ITSM%'
ORDER BY PermissionKey;

PRINT N'PermReg-FINAL post-check PASS';
GO
