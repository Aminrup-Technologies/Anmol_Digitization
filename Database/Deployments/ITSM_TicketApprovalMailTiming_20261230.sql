-- ========================================================================
-- When: 2026-12-30
-- What: itsm.TicketApprovalMailTiming — company flag for L2 approval mail.
--       Missing row = sequential (mail L2 after L1). Bit 1 = parallel.
-- Why:  Owner choice: default sequential for SR and MD. Do not run unless
--       the named environment is authorized.
-- ========================================================================

SET NOCOUNT ON;

IF OBJECT_ID(N'itsm.TicketApprovalMailTiming', N'U') IS NULL
BEGIN
    CREATE TABLE itsm.TicketApprovalMailTiming
    (
        CompanyId int NOT NULL CONSTRAINT PK_TicketApprovalMailTiming PRIMARY KEY,
        NotifyLaterApproverInParallel bit NOT NULL
            CONSTRAINT DF_TicketApprovalMailTiming_Parallel DEFAULT (0),
        ModifiedOn datetime NOT NULL,
        ModifiedByCode varchar(50) NULL
    );

    PRINT N'Created itsm.TicketApprovalMailTiming.';
END
ELSE
BEGIN
    PRINT N'itsm.TicketApprovalMailTiming already exists.';
END
GO
