/* =============================================================================
   STATUS: NOT APPROVED FOR EXECUTION
   08_RBAC_RegisterPermissions_LIVE.sql
   Registers ITSM Permission keys only (no RolePermission grants).
   Sources: navigation + Ticket.View + category admin keys + phase1b keys + SLA keys.
   ============================================================================= */
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

DECLARE @ExpectedServer sysname = N'MUMANMOAPP01\SQLEXPRESS';
DECLARE @ExpectedDatabase sysname = N'AnmolDristi';
DECLARE @ConfirmApply bit = 0;

IF @@SERVERNAME <> @ExpectedServer OR DB_NAME() <> @ExpectedDatabase
BEGIN RAISERROR(N'PermReg REFUSE: wrong server/database', 16, 1); RETURN; END;
IF @ConfirmApply <> 1
BEGIN RAISERROR(N'PermReg REFUSE: set @ConfirmApply = 1 after authorization', 16, 1); RETURN; END;
GO

BEGIN TRAN;

IF NOT EXISTS (SELECT 1 FROM dbo.Permission WHERE PermissionKey = N'UI.ITSM_Module.View')
INSERT INTO dbo.Permission (PermissionKey, PermissionName, PermissionType, PagePath, ControlId, IsObsolete)
VALUES (N'UI.ITSM_Module.View', N'ITSM sidebar module', N'UI', N'ITSM/UI/TicketList.aspx', N'ITSM_Module', 0);

IF NOT EXISTS (SELECT 1 FROM dbo.Permission WHERE PermissionKey = N'UI.ITSM_TicketList.View')
INSERT INTO dbo.Permission (PermissionKey, PermissionName, PermissionType, PagePath, ControlId, IsObsolete)
VALUES (N'UI.ITSM_TicketList.View', N'ITSM ticket queue', N'UI', N'ITSM/UI/TicketList.aspx', N'ITSM_TicketList', 0);

IF NOT EXISTS (SELECT 1 FROM dbo.Permission WHERE PermissionKey = N'UI.ITSM_CreateTicket.View')
INSERT INTO dbo.Permission (PermissionKey, PermissionName, PermissionType, PagePath, ControlId, IsObsolete)
VALUES (N'UI.ITSM_CreateTicket.View', N'ITSM create ticket', N'UI', N'ITSM/UI/CreateTicket.aspx', N'ITSM_CreateTicket', 0);

IF NOT EXISTS (SELECT 1 FROM dbo.Permission WHERE PermissionKey = N'UI.ITSM_ApprovalConfig.View')
INSERT INTO dbo.Permission (PermissionKey, PermissionName, PermissionType, PagePath, ControlId, IsObsolete)
VALUES (N'UI.ITSM_ApprovalConfig.View', N'ITSM approval config navigation', N'UI', N'ITSM/UI/ApprovalConfig.aspx', N'ITSM_ApprovalConfig', 0);

IF NOT EXISTS (SELECT 1 FROM dbo.Permission WHERE PermissionKey = N'UI.ITSM_SlaConfig.View')
INSERT INTO dbo.Permission (PermissionKey, PermissionName, PermissionType, PagePath, ControlId, IsObsolete)
VALUES (N'UI.ITSM_SlaConfig.View', N'ITSM SLA configuration navigation', N'UI', N'ITSM/UI/SlaConfig.aspx', N'ITSM_SlaConfig', 0);

IF NOT EXISTS (SELECT 1 FROM dbo.Permission WHERE PermissionKey = N'UI.ITSM_CategoryConfig.View')
INSERT INTO dbo.Permission (PermissionKey, PermissionName, PermissionType, PagePath, ControlId, IsObsolete)
VALUES (N'UI.ITSM_CategoryConfig.View', N'ITSM category configuration navigation', N'UI', N'ITSM/UI/CategoryConfig.aspx', N'ITSM_CategoryConfig', 0);

IF NOT EXISTS (SELECT 1 FROM dbo.Permission WHERE PermissionKey = N'ITSM.Ticket.View')
INSERT INTO dbo.Permission (PermissionKey, PermissionName, PermissionType, PagePath, ControlId, IsObsolete)
VALUES (N'ITSM.Ticket.View', N'ITSM Ticket View', N'ITSM', N'~/ITSM/UI/TicketDetail.aspx', NULL, 0);

IF NOT EXISTS (SELECT 1 FROM dbo.Permission WHERE PermissionKey = N'ITSM.ApprovalConfig.Manage')
INSERT INTO dbo.Permission (PermissionKey, PermissionName, PermissionType, PagePath, ControlId, IsObsolete)
VALUES (N'ITSM.ApprovalConfig.Manage', N'ITSM approval configuration management', N'ITSM', N'ITSM/UI/ApprovalConfig.aspx', NULL, 0);

IF NOT EXISTS (SELECT 1 FROM dbo.Permission WHERE PermissionKey = N'ITSM.SlaConfig.Manage')
INSERT INTO dbo.Permission (PermissionKey, PermissionName, PermissionType, PagePath, ControlId, IsObsolete)
VALUES (N'ITSM.SlaConfig.Manage', N'ITSM SLA configuration management', N'ITSM', N'ITSM/UI/SlaConfig.aspx', NULL, 0);

IF NOT EXISTS (SELECT 1 FROM dbo.Permission WHERE PermissionKey = N'ITSM.CategoryConfig.Manage')
INSERT INTO dbo.Permission (PermissionKey, PermissionName, PermissionType, PagePath, ControlId, IsObsolete)
VALUES (N'ITSM.CategoryConfig.Manage', N'ITSM category configuration management', N'ITSM', N'ITSM/UI/CategoryConfig.aspx', NULL, 0);

IF NOT EXISTS (SELECT 1 FROM dbo.Permission WHERE PermissionKey = N'ITSM.Queue.View')
INSERT INTO dbo.Permission (PermissionKey, PermissionName, PermissionType, PagePath, ControlId, IsObsolete)
VALUES (N'ITSM.Queue.View', N'ITSM Queue View', N'Business', N'~/ITSM/UI/TicketList.aspx', NULL, 0);

IF NOT EXISTS (SELECT 1 FROM dbo.Permission WHERE PermissionKey = N'ITSM.Approval.View')
INSERT INTO dbo.Permission (PermissionKey, PermissionName, PermissionType, PagePath, ControlId, IsObsolete)
VALUES (N'ITSM.Approval.View', N'ITSM Approval View', N'Business', N'~/ITSM/UI/TicketList.aspx', NULL, 0);

COMMIT TRAN;

SELECT PermissionKey, PermissionName, PermissionType, IsObsolete
FROM dbo.Permission
WHERE PermissionKey LIKE N'%ITSM%' OR PermissionKey LIKE N'UI.ITSM%'
ORDER BY PermissionKey;
GO
