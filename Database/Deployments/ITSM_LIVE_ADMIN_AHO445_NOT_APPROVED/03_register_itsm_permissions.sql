-- ============================================================================
-- When: 2026-12-10
-- Why:  Register every ITSM PermissionKey required by implemented pages/nav.
-- What: Idempotent insert of 12 keys; refuse obsolete required keys; preserve
--       non-ITSM permission rows.
-- ============================================================================
-- NOT_APPROVED_FOR_EXECUTION
-- Package: ITSM_LIVE_ADMIN_AHO445_NOT_APPROVED
-- Evidence: 00_permission_inventory.md
-- ============================================================================
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

DECLARE @ExpectedServer sysname = N'MUMANMOAPP01\SQLEXPRESS';
DECLARE @ExpectedDatabase sysname = N'AnmolDristi';
DECLARE @ConfirmApply bit = 0;
DECLARE @CreatedBy nvarchar(200) = N'ITSM_LIVE_ADMIN_AHO445_NOT_APPROVED';
DECLARE @BeforeNonItsm int;

IF @@SERVERNAME <> @ExpectedServer OR DB_NAME() <> @ExpectedDatabase
BEGIN RAISERROR(N'Admin-PermReg REFUSE: wrong server/database', 16, 1); RETURN; END;
IF @ConfirmApply <> 1
BEGIN RAISERROR(N'Admin-PermReg REFUSE: set @ConfirmApply = 1 after authorization', 16, 1); RETURN; END;

IF COL_LENGTH(N'dbo.Permission', N'PermissionKey') IS NULL
   OR COL_LENGTH(N'dbo.Permission', N'PermissionName') IS NULL
   OR COL_LENGTH(N'dbo.Permission', N'PermissionType') IS NULL
   OR COL_LENGTH(N'dbo.Permission', N'PagePath') IS NULL
   OR COL_LENGTH(N'dbo.Permission', N'ControlId') IS NULL
   OR COL_LENGTH(N'dbo.Permission', N'IsObsolete') IS NULL
   OR COL_LENGTH(N'dbo.Permission', N'CreatedBy') IS NULL
BEGIN
    RAISERROR(N'Admin-PermReg REFUSE: dbo.Permission required columns missing', 16, 1);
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

IF EXISTS (
    SELECT 1
    FROM @Keys AS k
    INNER JOIN dbo.Permission AS p ON p.PermissionKey = k.PermissionKey
    WHERE p.IsObsolete = 1)
BEGIN
    ROLLBACK TRAN;
    RAISERROR(N'Admin-PermReg REFUSE: required ITSM PermissionKey exists with IsObsolete = 1', 16, 1);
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
    RAISERROR(N'Admin-PermReg FAIL: missing=%d nonItsmBefore=%d nonItsmAfter=%d', 16, 1, @Missing, @BeforeNonItsm, @AfterNonItsm);
    RETURN;
END;

COMMIT TRAN;

SELECT PermissionKey, PermissionName, PermissionType, IsObsolete, CreatedBy
FROM dbo.Permission
WHERE PermissionKey IN (
    N'UI.ITSM_Module.View', N'UI.ITSM_TicketList.View', N'UI.ITSM_CreateTicket.View',
    N'UI.ITSM_ApprovalConfig.View', N'UI.ITSM_SlaConfig.View', N'UI.ITSM_CategoryConfig.View',
    N'ITSM.Ticket.View', N'ITSM.ApprovalConfig.Manage', N'ITSM.SlaConfig.Manage',
    N'ITSM.CategoryConfig.Manage', N'ITSM.Queue.View', N'ITSM.Approval.View')
ORDER BY PermissionKey;

PRINT N'Admin-PermReg post-check PASS';
GO
