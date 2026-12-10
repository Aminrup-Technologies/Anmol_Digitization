/* =============================================================================
   NOT APPROVED FOR EXECUTION — DISPOSABLE DATABASE VALIDATION REQUIRED
   Package: ITSM_LIVE_REMEDIATION_V2_DELTA_20261209_NOT_APPROVED
   08_RBAC_RegisterPermissions_DELTA.sql

   Registers ITSM Permission keys only. Preserves all unrelated permissions.
   CreatedBy optional (nullable on LIVE). CreatedAtUTC has default.
   Fails if any required key is still absent after apply.
   ============================================================================= */
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

DECLARE @ExpectedServer sysname = N'MUMANMOAPP01\SQLEXPRESS';
DECLARE @ExpectedDatabase sysname = N'AnmolDristi';
DECLARE @ConfirmApply bit = 0;
DECLARE @CreatedBy nvarchar(200) = N'ITSM_LIVE_REMEDIATION_V2_DELTA_20261209';
DECLARE @BeforeNonItsm int;

IF @@SERVERNAME <> @ExpectedServer OR DB_NAME() <> @ExpectedDatabase
BEGIN RAISERROR(N'PermReg REFUSE: wrong server/database', 16, 1); RETURN; END;
IF @ConfirmApply <> 1
BEGIN RAISERROR(N'PermReg REFUSE: set @ConfirmApply = 1 after authorization', 16, 1); RETURN; END;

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

DECLARE @Missing int = (
    SELECT COUNT(*) FROM @Keys k
    WHERE NOT EXISTS (SELECT 1 FROM dbo.Permission p WHERE p.PermissionKey = k.PermissionKey));

DECLARE @AfterNonItsm int = (
    SELECT COUNT(*) FROM dbo.Permission
    WHERE PermissionKey NOT LIKE N'%ITSM%'
      AND PermissionKey NOT LIKE N'UI.ITSM%');

IF @Missing > 0 OR @AfterNonItsm <> @BeforeNonItsm
BEGIN
    ROLLBACK TRAN;
    RAISERROR(N'PermReg FAIL: missing=%d nonItsmBefore=%d nonItsmAfter=%d', 16, 1, @Missing, @BeforeNonItsm, @AfterNonItsm);
    RETURN;
END;

COMMIT TRAN;

SELECT PermissionKey, PermissionName, PermissionType, IsObsolete
FROM dbo.Permission
WHERE PermissionKey LIKE N'%ITSM%' OR PermissionKey LIKE N'UI.ITSM%'
ORDER BY PermissionKey;

PRINT N'PermReg post-check PASS';
GO

