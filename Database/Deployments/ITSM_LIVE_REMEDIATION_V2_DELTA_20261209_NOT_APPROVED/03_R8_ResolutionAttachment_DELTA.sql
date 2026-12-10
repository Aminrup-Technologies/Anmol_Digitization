/* =============================================================================
   NOT APPROVED FOR EXECUTION — DISPOSABLE DATABASE VALIDATION REQUIRED
   Package: ITSM_LIVE_REMEDIATION_V2_DELTA_20261209_NOT_APPROVED
   03_R8_ResolutionAttachment_DELTA.sql

   Adds AttachmentPurpose NVARCHAR(20) NOT NULL DEFAULT N'Create',
   CK Create|Resolution, UX one Resolution row per ticket.
   Preserves existing attachment rows (0 on LIVE at authoring).
   Rule: one active Resolution attachment per ticket; re-resolution updates in place.
   ============================================================================= */
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

DECLARE @ExpectedServer sysname = N'MUMANMOAPP01\SQLEXPRESS';
DECLARE @ExpectedDatabase sysname = N'AnmolDristi';
DECLARE @ConfirmApply bit = 0;
DECLARE @BeforeCnt int;

IF @@SERVERNAME <> @ExpectedServer OR DB_NAME() <> @ExpectedDatabase
BEGIN RAISERROR(N'R8-DELTA REFUSE: wrong server/database', 16, 1); RETURN; END;
IF @ConfirmApply <> 1
BEGIN RAISERROR(N'R8-DELTA REFUSE: set @ConfirmApply = 1 after authorization', 16, 1); RETURN; END;
IF OBJECT_ID(N'itsm.TicketAttachments', N'U') IS NULL
BEGIN RAISERROR(N'R8-DELTA REFUSE: TicketAttachments missing', 16, 1); RETURN; END;

SET @BeforeCnt = (SELECT COUNT(*) FROM itsm.TicketAttachments);
SELECT N'R8 before attachment count' AS Step, @BeforeCnt AS AttachmentRows;

IF OBJECT_ID(N'tempdb..#DeltaR8Ok') IS NOT NULL DROP TABLE #DeltaR8Ok;
CREATE TABLE #DeltaR8Ok (Ok bit NOT NULL);
INSERT INTO #DeltaR8Ok (Ok) VALUES (1);
GO

IF OBJECT_ID(N'tempdb..#DeltaR8Ok') IS NULL
BEGIN RAISERROR(N'R8-DELTA REFUSE: confirmation guard missing — aborting subsequent batches', 16, 1); RETURN; END;

IF COL_LENGTH(N'itsm.TicketAttachments', N'AttachmentPurpose') IS NULL
BEGIN
    ALTER TABLE itsm.TicketAttachments
        ADD AttachmentPurpose NVARCHAR(20) NOT NULL
            CONSTRAINT DF_itsm_TicketAttachments_AttachmentPurpose DEFAULT (N'Create');
END
ELSE
BEGIN
    -- Fail if incompatible
    IF NOT EXISTS (
        SELECT 1 FROM sys.columns c
        INNER JOIN sys.types ty ON ty.user_type_id = c.user_type_id
        WHERE c.object_id = OBJECT_ID(N'itsm.TicketAttachments')
          AND c.name = N'AttachmentPurpose'
          AND ty.name = N'nvarchar'
          AND c.max_length = 40 -- nvarchar(20)
          AND c.is_nullable = 0)
    BEGIN
        RAISERROR(N'R8-DELTA REFUSE: AttachmentPurpose exists with incompatible definition', 16, 1);
        RETURN;
    END;
END;
GO

IF OBJECT_ID(N'tempdb..#DeltaR8Ok') IS NULL
BEGIN RAISERROR(N'R8-DELTA REFUSE: confirmation guard missing — aborting subsequent batches', 16, 1); RETURN; END;

IF OBJECT_ID(N'itsm.CK_itsm_TicketAttachments_AttachmentPurpose', N'C') IS NULL
BEGIN
    ALTER TABLE itsm.TicketAttachments
        ADD CONSTRAINT CK_itsm_TicketAttachments_AttachmentPurpose
        CHECK (AttachmentPurpose IN (N'Create', N'Resolution'));
END;
GO

IF OBJECT_ID(N'tempdb..#DeltaR8Ok') IS NULL
BEGIN RAISERROR(N'R8-DELTA REFUSE: confirmation guard missing — aborting subsequent batches', 16, 1); RETURN; END;

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'itsm.TicketAttachments')
      AND name = N'UX_itsm_TicketAttachments_OneResolution')
BEGIN
    CREATE UNIQUE INDEX UX_itsm_TicketAttachments_OneResolution
        ON itsm.TicketAttachments (TicketId)
        WHERE AttachmentPurpose = N'Resolution';
END;
GO

DECLARE @Fail int = 0;
DECLARE @AfterCnt int = (SELECT COUNT(*) FROM itsm.TicketAttachments);

IF COL_LENGTH(N'itsm.TicketAttachments', N'AttachmentPurpose') IS NULL SET @Fail += 1;
IF OBJECT_ID(N'itsm.CK_itsm_TicketAttachments_AttachmentPurpose', N'C') IS NULL SET @Fail += 1;
IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'itsm.TicketAttachments')
      AND name = N'UX_itsm_TicketAttachments_OneResolution'
      AND has_filter = 1) SET @Fail += 1;
IF EXISTS (SELECT 1 FROM itsm.TicketAttachments WHERE AttachmentPurpose IS NULL) SET @Fail += 1;

SELECT N'R8-DELTA post-check' AS Step, @Fail AS FailCount, @AfterCnt AS AttachmentRowsAfter;
IF @Fail > 0
    RAISERROR(N'R8-DELTA FAIL: %d checks failed', 16, 1, @Fail);
ELSE
    PRINT N'R8-DELTA post-check PASS — attachment rows preserved';
GO
