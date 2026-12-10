/* =============================================================================
   NOT APPROVED FOR EXECUTION
   Package: ITSM_LIVE_FINAL_NOT_APPROVED
   03_R8_ResolutionAttachment_FINAL.sql

   EF 202611271610000_AddResolutionAttachmentPurpose:
   - AttachmentPurpose NVARCHAR(20) NOT NULL
   - DF_itsm_TicketAttachments_AttachmentPurpose DEFAULT (N'Create')
   - CK_itsm_TicketAttachments_AttachmentPurpose CHECK (Create|Resolution)
   - UX_itsm_TicketAttachments_OneResolution UNIQUE (TicketId)
     WHERE AttachmentPurpose = N'Resolution'

   Preserves existing attachment rows and IDs. Rerun-safe.
   ============================================================================= */
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

/* FB-05: drop stale gate before any confirmation decision */
IF OBJECT_ID(N'tempdb..#FinalR8Ok') IS NOT NULL DROP TABLE #FinalR8Ok;

DECLARE @ExpectedServer sysname = N'MUMANMOAPP01\SQLEXPRESS';
DECLARE @ExpectedDatabase sysname = N'AnmolDristi_ITSM_FinalVal_20261210';
DECLARE @ConfirmApply bit = 1;
DECLARE @BeforeCnt int;

IF @@SERVERNAME <> @ExpectedServer OR DB_NAME() <> @ExpectedDatabase
BEGIN RAISERROR(N'R8-FINAL REFUSE: wrong server/database', 16, 1); RETURN; END;
IF @ConfirmApply <> 1
BEGIN RAISERROR(N'R8-FINAL REFUSE: set @ConfirmApply = 1 after authorization', 16, 1); RETURN; END;
IF OBJECT_ID(N'itsm.TicketAttachments', N'U') IS NULL
BEGIN RAISERROR(N'R8-FINAL REFUSE: TicketAttachments missing', 16, 1); RETURN; END;

SET @BeforeCnt = (SELECT COUNT(*) FROM itsm.TicketAttachments);
SELECT N'R8 before attachment count' AS Step, @BeforeCnt AS AttachmentRows;

CREATE TABLE #FinalR8Ok (Ok bit NOT NULL, BeforeCnt int NOT NULL);
INSERT INTO #FinalR8Ok (Ok, BeforeCnt) VALUES (1, @BeforeCnt);
GO

IF OBJECT_ID(N'tempdb..#FinalR8Ok') IS NULL
BEGIN RAISERROR(N'R8-FINAL REFUSE: confirmation guard missing — aborting subsequent batches', 16, 1); RETURN; END;

IF COL_LENGTH(N'itsm.TicketAttachments', N'AttachmentPurpose') IS NULL
BEGIN
    ALTER TABLE itsm.TicketAttachments
        ADD AttachmentPurpose NVARCHAR(20) NOT NULL
            CONSTRAINT DF_itsm_TicketAttachments_AttachmentPurpose DEFAULT (N'Create');
END
ELSE
BEGIN
    IF NOT EXISTS (
        SELECT 1 FROM sys.columns c
        INNER JOIN sys.types ty ON ty.user_type_id = c.user_type_id
        WHERE c.object_id = OBJECT_ID(N'itsm.TicketAttachments')
          AND c.name = N'AttachmentPurpose'
          AND ty.name = N'nvarchar'
          AND c.max_length = 40 -- nvarchar(20)
          AND c.is_nullable = 0)
    BEGIN
        IF OBJECT_ID(N'tempdb..#FinalR8Ok') IS NOT NULL DROP TABLE #FinalR8Ok;
        RAISERROR(N'R8-FINAL REFUSE: AttachmentPurpose exists with incompatible definition', 16, 1);
        RETURN;
    END;
END;
GO

IF OBJECT_ID(N'tempdb..#FinalR8Ok') IS NULL
BEGIN RAISERROR(N'R8-FINAL REFUSE: confirmation guard missing — aborting subsequent batches', 16, 1); RETURN; END;

/* Default constraint must exist with definition containing Create */
IF OBJECT_ID(N'itsm.DF_itsm_TicketAttachments_AttachmentPurpose', N'D') IS NULL
BEGIN
    /* Column may already exist without DF (unexpected) — refuse rather than invent */
    IF COL_LENGTH(N'itsm.TicketAttachments', N'AttachmentPurpose') IS NOT NULL
    BEGIN
        IF OBJECT_ID(N'tempdb..#FinalR8Ok') IS NOT NULL DROP TABLE #FinalR8Ok;
        RAISERROR(N'R8-FINAL REFUSE: AttachmentPurpose present without DF_itsm_TicketAttachments_AttachmentPurpose', 16, 1);
        RETURN;
    END;
END
ELSE IF NOT EXISTS (
    SELECT 1
    FROM sys.default_constraints dc
    WHERE dc.parent_object_id = OBJECT_ID(N'itsm.TicketAttachments')
      AND dc.name = N'DF_itsm_TicketAttachments_AttachmentPurpose'
      AND dc.definition LIKE N'%Create%')
BEGIN
    IF OBJECT_ID(N'tempdb..#FinalR8Ok') IS NOT NULL DROP TABLE #FinalR8Ok;
    RAISERROR(N'R8-FINAL REFUSE: DF_itsm_TicketAttachments_AttachmentPurpose definition unexpected', 16, 1);
    RETURN;
END;
GO

IF OBJECT_ID(N'tempdb..#FinalR8Ok') IS NULL
BEGIN RAISERROR(N'R8-FINAL REFUSE: confirmation guard missing — aborting subsequent batches', 16, 1); RETURN; END;

IF OBJECT_ID(N'itsm.CK_itsm_TicketAttachments_AttachmentPurpose', N'C') IS NULL
BEGIN
    ALTER TABLE itsm.TicketAttachments WITH CHECK
        ADD CONSTRAINT CK_itsm_TicketAttachments_AttachmentPurpose
        CHECK (AttachmentPurpose IN (N'Create', N'Resolution'));
END
ELSE
BEGIN
    IF NOT EXISTS (
        SELECT 1 FROM sys.check_constraints ck
        WHERE ck.parent_object_id = OBJECT_ID(N'itsm.TicketAttachments')
          AND ck.name = N'CK_itsm_TicketAttachments_AttachmentPurpose'
          AND ck.is_disabled = 0
          AND ck.definition LIKE N'%Create%'
          AND ck.definition LIKE N'%Resolution%')
    BEGIN
        IF OBJECT_ID(N'tempdb..#FinalR8Ok') IS NOT NULL DROP TABLE #FinalR8Ok;
        RAISERROR(N'R8-FINAL REFUSE: CK_itsm_TicketAttachments_AttachmentPurpose definition/enabled unexpected', 16, 1);
        RETURN;
    END;
    IF EXISTS (
        SELECT 1 FROM sys.check_constraints ck
        WHERE ck.parent_object_id = OBJECT_ID(N'itsm.TicketAttachments')
          AND ck.name = N'CK_itsm_TicketAttachments_AttachmentPurpose'
          AND ck.is_not_trusted = 1)
    BEGIN
        ALTER TABLE itsm.TicketAttachments WITH CHECK
            CHECK CONSTRAINT CK_itsm_TicketAttachments_AttachmentPurpose;
    END;
END;
GO

IF OBJECT_ID(N'tempdb..#FinalR8Ok') IS NULL
BEGIN RAISERROR(N'R8-FINAL REFUSE: confirmation guard missing — aborting subsequent batches', 16, 1); RETURN; END;

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'itsm.TicketAttachments')
      AND name = N'UX_itsm_TicketAttachments_OneResolution')
BEGIN
    CREATE UNIQUE INDEX UX_itsm_TicketAttachments_OneResolution
        ON itsm.TicketAttachments (TicketId)
        WHERE AttachmentPurpose = N'Resolution';
END
ELSE IF NOT EXISTS (
    SELECT 1
    FROM sys.indexes i
    INNER JOIN sys.index_columns ic ON ic.object_id = i.object_id AND ic.index_id = i.index_id AND ic.key_ordinal = 1
    INNER JOIN sys.columns c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
    WHERE i.object_id = OBJECT_ID(N'itsm.TicketAttachments')
      AND i.name = N'UX_itsm_TicketAttachments_OneResolution'
      AND i.is_unique = 1
      AND i.has_filter = 1
      AND c.name = N'TicketId'
      AND REPLACE(REPLACE(i.filter_definition, N'[', N''), N']', N'') LIKE N'%AttachmentPurpose%=%Resolution%'
      AND NOT EXISTS (
          SELECT 1 FROM sys.index_columns ic2
          WHERE ic2.object_id = i.object_id AND ic2.index_id = i.index_id AND ic2.key_ordinal > 1))
BEGIN
    IF OBJECT_ID(N'tempdb..#FinalR8Ok') IS NOT NULL DROP TABLE #FinalR8Ok;
    RAISERROR(N'R8-FINAL REFUSE: UX_itsm_TicketAttachments_OneResolution key/filter incompatible', 16, 1);
    RETURN;
END;
GO

IF OBJECT_ID(N'tempdb..#FinalR8Ok') IS NULL
BEGIN RAISERROR(N'R8-FINAL REFUSE: confirmation guard missing — post-check aborted', 16, 1); RETURN; END;

DECLARE @Fail int = 0;
DECLARE @AfterCnt int = (SELECT COUNT(*) FROM itsm.TicketAttachments);
DECLARE @BeforeCnt int = (SELECT BeforeCnt FROM #FinalR8Ok);

IF COL_LENGTH(N'itsm.TicketAttachments', N'AttachmentPurpose') IS NULL SET @Fail += 1;
IF OBJECT_ID(N'itsm.DF_itsm_TicketAttachments_AttachmentPurpose', N'D') IS NULL SET @Fail += 1;
IF NOT EXISTS (
    SELECT 1 FROM sys.default_constraints dc
    WHERE dc.parent_object_id = OBJECT_ID(N'itsm.TicketAttachments')
      AND dc.name = N'DF_itsm_TicketAttachments_AttachmentPurpose'
      AND dc.definition LIKE N'%Create%') SET @Fail += 1;
IF NOT EXISTS (
    SELECT 1 FROM sys.check_constraints ck
    WHERE ck.parent_object_id = OBJECT_ID(N'itsm.TicketAttachments')
      AND ck.name = N'CK_itsm_TicketAttachments_AttachmentPurpose'
      AND ck.is_disabled = 0
      AND ck.is_not_trusted = 0
      AND ck.definition LIKE N'%Create%'
      AND ck.definition LIKE N'%Resolution%') SET @Fail += 1;
IF NOT EXISTS (
    SELECT 1
    FROM sys.indexes i
    INNER JOIN sys.index_columns ic ON ic.object_id = i.object_id AND ic.index_id = i.index_id AND ic.key_ordinal = 1
    INNER JOIN sys.columns c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
    WHERE i.object_id = OBJECT_ID(N'itsm.TicketAttachments')
      AND i.name = N'UX_itsm_TicketAttachments_OneResolution'
      AND i.is_unique = 1
      AND i.has_filter = 1
      AND c.name = N'TicketId') SET @Fail += 1;
IF EXISTS (SELECT 1 FROM itsm.TicketAttachments WHERE AttachmentPurpose IS NULL) SET @Fail += 1;
IF @AfterCnt <> @BeforeCnt SET @Fail += 1;

SELECT N'R8-FINAL post-check' AS Step, @Fail AS FailCount,
       @BeforeCnt AS AttachmentRowsBefore, @AfterCnt AS AttachmentRowsAfter;
IF @Fail > 0
    RAISERROR(N'R8-FINAL FAIL: %d checks failed', 16, 1, @Fail);
ELSE
    PRINT N'R8-FINAL post-check PASS — attachment rows/IDs preserved';
GO
