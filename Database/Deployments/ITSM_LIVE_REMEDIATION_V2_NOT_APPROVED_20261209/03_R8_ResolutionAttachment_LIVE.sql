/* =============================================================================
   STATUS: NOT APPROVED FOR EXECUTION
   Package: ITSM_LIVE_REMEDIATION_V2_NOT_APPROVED_20261209
   03_R8_ResolutionAttachment_LIVE.sql

   Preserves existing attachment rows: NOT NULL DEFAULT N'Create' backfills
   existing rows as Create. Filtered unique index applies only to Resolution.
   Guarded / GO-batched. Idempotent.
   ============================================================================= */
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

DECLARE @ExpectedServer sysname = N'MUMANMOAPP01\SQLEXPRESS';
DECLARE @ExpectedDatabase sysname = N'AnmolDristi';
DECLARE @ConfirmApply bit = 0;

IF @@SERVERNAME <> @ExpectedServer OR DB_NAME() <> @ExpectedDatabase
BEGIN RAISERROR(N'R8 REFUSE: wrong server/database', 16, 1); RETURN; END;
IF @ConfirmApply <> 1
BEGIN RAISERROR(N'R8 REFUSE: set @ConfirmApply = 1 after authorization', 16, 1); RETURN; END;
IF OBJECT_ID(N'itsm.TicketAttachments', N'U') IS NULL
BEGIN RAISERROR(N'R8 REFUSE: itsm.TicketAttachments missing', 16, 1); RETURN; END;

DECLARE @BeforeCnt int = (SELECT COUNT(*) FROM itsm.TicketAttachments);
SELECT N'R8 before attachment count' AS Step, @BeforeCnt AS AttachmentRows;
GO

IF COL_LENGTH(N'itsm.TicketAttachments', N'AttachmentPurpose') IS NULL
BEGIN
    ALTER TABLE itsm.TicketAttachments
        ADD AttachmentPurpose NVARCHAR(20) NOT NULL
            CONSTRAINT DF_itsm_TicketAttachments_AttachmentPurpose DEFAULT (N'Create');
END
GO

IF COL_LENGTH(N'itsm.TicketAttachments', N'AttachmentPurpose') IS NOT NULL
   AND OBJECT_ID(N'itsm.CK_itsm_TicketAttachments_AttachmentPurpose', N'C') IS NULL
BEGIN
    ALTER TABLE itsm.TicketAttachments
        ADD CONSTRAINT CK_itsm_TicketAttachments_AttachmentPurpose
        CHECK (AttachmentPurpose IN (N'Create', N'Resolution'));
END
GO

IF COL_LENGTH(N'itsm.TicketAttachments', N'AttachmentPurpose') IS NOT NULL
   AND NOT EXISTS (
        SELECT 1 FROM sys.indexes
        WHERE name = N'UX_itsm_TicketAttachments_OneResolution'
          AND object_id = OBJECT_ID(N'itsm.TicketAttachments'))
BEGIN
    CREATE UNIQUE INDEX UX_itsm_TicketAttachments_OneResolution
        ON itsm.TicketAttachments (TicketId)
        WHERE AttachmentPurpose = N'Resolution';
END
GO

DECLARE @Fail int = 0;
DECLARE @AfterCnt int = (SELECT COUNT(*) FROM itsm.TicketAttachments);
DECLARE @NullPurpose int = (
    SELECT COUNT(*) FROM itsm.TicketAttachments WHERE AttachmentPurpose IS NULL);

IF COL_LENGTH(N'itsm.TicketAttachments', N'AttachmentPurpose') IS NULL SET @Fail += 1;
IF OBJECT_ID(N'itsm.CK_itsm_TicketAttachments_AttachmentPurpose', N'C') IS NULL SET @Fail += 1;
IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = N'UX_itsm_TicketAttachments_OneResolution'
      AND object_id = OBJECT_ID(N'itsm.TicketAttachments')) SET @Fail += 1;
IF @NullPurpose > 0 SET @Fail += 1;

-- Default must be Create for backfilled rows
IF EXISTS (
    SELECT 1 FROM sys.default_constraints dc
    INNER JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
    WHERE dc.parent_object_id = OBJECT_ID(N'itsm.TicketAttachments')
      AND c.name = N'AttachmentPurpose'
      AND dc.definition NOT LIKE N'%Create%')
    SET @Fail += 1;

SELECT N'R8 post-check' AS Step, @Fail AS FailCount, @AfterCnt AS AttachmentRowsAfter;
IF @Fail > 0
    RAISERROR(N'R8 FAIL: %d required checks failed (attachment count after=%d)', 16, 1, @Fail, @AfterCnt);
ELSE
    PRINT N'R8 post-check PASS — existing attachment rows preserved';
GO
