-- =============================================================================
-- ITSM - SKU and tare weight requests: schema, master data and procedure
-- Date: 2026-12-28
-- What: 1. itsm.MST_MasterDataOwner   QA owner per company (one active row).
--       2. itsm.ApprovalDelegation    QA owner delegation periods.
--       3. itsm.SkuMasterRequest      one row per SKU / tare request ticket.
--       4. Request type MD (Master Data Request), hidden on Create Ticket.
--       5. Category "SKU Master Data" under Parent Category "Non-SAP Apps"
--          (UAT) or "Non-SAP Applications" (LIVE), whichever is active.
--       6. An MD availability row for that parent, only when the availability
--          catalog is already enforced (it has active rows).
--       7. dbo.usp_ApplyApprovedSkuRequest, the only path by which ITSM
--          changes dbo.MST_Brand_SKU.
--       8. dbo.GetBrandSKUs reads the current database instead of the
--          hard-coded [AnmolDristi] (only when that text is present).
-- Why:  QA forms are blocked when a SKU or its tare weight is missing. The
--       request goes Reporting Manager -> QA owner and is applied on final
--       approval. Decisions: requester, chat, 2026-12-28 (docs/INDEX.md).
-- Data: adds or reactivates one request type, one category and at most one
--       availability row. No SKU, ticket, approval or user row is touched.
-- Naming: itsm.MST_Category is the Parent Category and itsm.MST_SubCategory
--       is the Category on the ITSM pages.
-- After: an ITSM admin sets the QA owner per company on Approval Config.
--       Until then the request popup says requests are not available.
-- Idempotent. Single batch, one transaction: nothing is applied on failure.
-- Does NOT authorize deployment by itself - run only when the environment is
-- named and authorized. Apply BEFORE the application build that uses it;
-- until then the build keeps the feature off and nothing else changes.
-- Rollback: ITSM_SkuMasterRequest_Rollback_20261228.sql
-- =============================================================================

SET NOCOUNT ON;
SET XACT_ABORT ON;
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET NUMERIC_ROUNDABORT OFF;

IF DB_NAME() NOT IN (N'AnmolDristi', N'AnmolDristiDev')
BEGIN
    DECLARE @db sysname = DB_NAME();
    RAISERROR(N'Refusing to run: expected AnmolDristi or AnmolDristiDev, current is %s.', 16, 1, @db);
    RETURN;
END;

IF OBJECT_ID(N'itsm.Tickets', N'U') IS NULL
   OR OBJECT_ID(N'itsm.TicketApprovals', N'U') IS NULL
   OR OBJECT_ID(N'itsm.MST_RequestType', N'U') IS NULL
   OR OBJECT_ID(N'itsm.MST_Category', N'U') IS NULL
   OR OBJECT_ID(N'itsm.MST_SubCategory', N'U') IS NULL
   OR OBJECT_ID(N'itsm.MST_RequestTypeTaxonomyAvailability', N'U') IS NULL
   OR COL_LENGTH(N'itsm.MST_RequestType', N'IsVisibleOnCreate') IS NULL
   OR COL_LENGTH(N'dbo.MST_UserMaster', N'Id') IS NULL
   OR OBJECT_ID(N'dbo.MST_Brand_SKU', N'U') IS NULL
   OR OBJECT_ID(N'dbo.TBL_TareWeight_RevisionHistory', N'U') IS NULL
   OR OBJECT_ID(N'dbo.UpdateTareWeightAndLog', N'P') IS NULL
BEGIN
    RAISERROR(N'Refusing to run: a required ITSM or SKU master object is missing.', 16, 1);
    RETURN;
END;

-- UAT names this Parent Category "Non-SAP Apps", LIVE "Non-SAP Applications".
IF (SELECT COUNT(*) FROM itsm.MST_Category
    WHERE Name IN (N'Non-SAP Apps', N'Non-SAP Applications') AND IsActive = 1) <> 1
BEGIN
    SELECT Id, Name, IsActive FROM itsm.MST_Category ORDER BY Name;
    RAISERROR(N'Refusing to run: expected exactly one active Parent Category named "Non-SAP Apps" or "Non-SAP Applications" (list above).', 16, 1);
    RETURN;
END;

DECLARE @parentName nvarchar(200) =
    (SELECT Name FROM itsm.MST_Category
     WHERE Name IN (N'Non-SAP Apps', N'Non-SAP Applications') AND IsActive = 1);

IF EXISTS (SELECT 1 FROM itsm.MST_RequestType
           WHERE Code <> N'MD' AND LTRIM(RTRIM(Prefix)) = 'MD')
BEGIN
    RAISERROR(N'Refusing to run: another request type already uses the ticket number prefix MD.', 16, 1);
    RETURN;
END;

BEGIN TRY
    BEGIN TRANSACTION;

    -- 1. itsm.MST_MasterDataOwner ----------------------------------------------
    IF OBJECT_ID(N'itsm.MST_MasterDataOwner', N'U') IS NULL
    BEGIN
        EXEC (N'
        CREATE TABLE itsm.MST_MasterDataOwner
        (
            Id            int IDENTITY(1,1) NOT NULL,
            CompanyId     int               NOT NULL,
            OwnerCode     varchar(50)       NOT NULL,
            IsActive      bit               NOT NULL,
            CreatedOn     datetime          NOT NULL,
            CreatedByCode varchar(50)       NOT NULL,
            EndedOn       datetime          NULL,
            EndedByCode   varchar(50)       NULL,
            CONSTRAINT PK_MST_MasterDataOwner PRIMARY KEY CLUSTERED (Id),
            CONSTRAINT FK_MST_MasterDataOwner_Owner
                FOREIGN KEY (OwnerCode) REFERENCES dbo.MST_UserMaster (EmployeeCode)
        );');
        PRINT N'Created itsm.MST_MasterDataOwner.';
    END;

    IF NOT EXISTS (SELECT 1 FROM sys.indexes
                   WHERE object_id = OBJECT_ID(N'itsm.MST_MasterDataOwner')
                     AND name = N'UX_MST_MasterDataOwner_ActiveCompany')
    BEGIN
        EXEC (N'CREATE UNIQUE INDEX UX_MST_MasterDataOwner_ActiveCompany
                ON itsm.MST_MasterDataOwner (CompanyId) WHERE IsActive = 1;');
    END;

    -- 2. itsm.ApprovalDelegation -----------------------------------------------
    -- Rows are ended, never deleted. One open row per owner at a time.
    IF OBJECT_ID(N'itsm.ApprovalDelegation', N'U') IS NULL
    BEGIN
        EXEC (N'
        CREATE TABLE itsm.ApprovalDelegation
        (
            Id            int IDENTITY(1,1) NOT NULL,
            CompanyId     int               NOT NULL,
            OwnerCode     varchar(50)       NOT NULL,
            DelegateCode  varchar(50)       NOT NULL,
            FromDate      date              NOT NULL,
            ToDate        date              NOT NULL,
            Reason        nvarchar(400)     NOT NULL,
            CreatedOn     datetime          NOT NULL,
            CreatedByCode varchar(50)       NOT NULL,
            EndedOn       datetime          NULL,
            EndedByCode   varchar(50)       NULL,
            EndReason     nvarchar(400)     NULL,
            CONSTRAINT PK_ApprovalDelegation PRIMARY KEY CLUSTERED (Id),
            CONSTRAINT CK_ApprovalDelegation_Period CHECK (ToDate >= FromDate),
            CONSTRAINT CK_ApprovalDelegation_People CHECK (OwnerCode <> DelegateCode),
            CONSTRAINT FK_ApprovalDelegation_Owner
                FOREIGN KEY (OwnerCode) REFERENCES dbo.MST_UserMaster (EmployeeCode),
            CONSTRAINT FK_ApprovalDelegation_Delegate
                FOREIGN KEY (DelegateCode) REFERENCES dbo.MST_UserMaster (EmployeeCode)
        );');
        PRINT N'Created itsm.ApprovalDelegation.';
    END;

    IF NOT EXISTS (SELECT 1 FROM sys.indexes
                   WHERE object_id = OBJECT_ID(N'itsm.ApprovalDelegation')
                     AND name = N'UX_ApprovalDelegation_OpenOwner')
    BEGIN
        EXEC (N'CREATE UNIQUE INDEX UX_ApprovalDelegation_OpenOwner
                ON itsm.ApprovalDelegation (CompanyId, OwnerCode) WHERE EndedOn IS NULL;');
    END;

    IF NOT EXISTS (SELECT 1 FROM sys.indexes
                   WHERE object_id = OBJECT_ID(N'itsm.ApprovalDelegation')
                     AND name = N'IX_ApprovalDelegation_Delegate')
    BEGIN
        EXEC (N'CREATE INDEX IX_ApprovalDelegation_Delegate
                ON itsm.ApprovalDelegation (DelegateCode, FromDate, ToDate)
                INCLUDE (CompanyId, OwnerCode, EndedOn);');
    END;

    -- 3. itsm.SkuMasterRequest -------------------------------------------------
    IF OBJECT_ID(N'itsm.SkuMasterRequest', N'U') IS NULL
    BEGIN
        EXEC (N'
        CREATE TABLE itsm.SkuMasterRequest
        (
            Id                int IDENTITY(1,1) NOT NULL,
            TicketId          int               NOT NULL,
            RequestKind       varchar(20)       NOT NULL,
            SourcePage        varchar(100)      NOT NULL,
            PlantId           int               NOT NULL,
            PlantName         nvarchar(255)     NULL,
            LineId            int               NOT NULL,
            LineName          nvarchar(255)     NULL,
            ProductCategoryId int               NOT NULL,
            ProductCategoryName nvarchar(255)   NULL,
            BrandId           int               NOT NULL,
            BrandName         nvarchar(255)     NOT NULL,
            TargetSkuId       varchar(50)       NULL,
            SkuName           varchar(50)       NOT NULL,
            SkuWeight         decimal(18,4)     NULL,
            SkuOrientation    varchar(50)       NULL,
            OldTareWeight     decimal(18,2)     NULL,
            NewTareWeight     decimal(18,2)     NOT NULL,
            Reason            nvarchar(500)     NULL,
            RequestedByCode   varchar(50)       NOT NULL,
            RequestedOn       datetime          NOT NULL,
            FinalAction       varchar(20)       NULL,
            FinalActionByCode varchar(50)       NULL,
            OnBehalfOfCode    varchar(50)       NULL,
            FinalActionOn     datetime          NULL,
            AppliedSkuId      varchar(50)       NULL,
            AppliedOn         datetime          NULL,
            CONSTRAINT PK_SkuMasterRequest PRIMARY KEY CLUSTERED (Id),
            CONSTRAINT UQ_SkuMasterRequest_TicketId UNIQUE (TicketId),
            CONSTRAINT CK_SkuMasterRequest_Kind CHECK
                ((RequestKind = ''NewSku'' AND TargetSkuId IS NULL AND SkuWeight IS NOT NULL AND SkuWeight > 0)
                 OR (RequestKind = ''TareCorrection'' AND TargetSkuId IS NOT NULL)),
            CONSTRAINT CK_SkuMasterRequest_Tare CHECK (NewTareWeight > 0),
            CONSTRAINT FK_SkuMasterRequest_Ticket
                FOREIGN KEY (TicketId) REFERENCES itsm.Tickets (Id)
        );');
        PRINT N'Created itsm.SkuMasterRequest.';
    END;

    IF NOT EXISTS (SELECT 1 FROM sys.indexes
                   WHERE object_id = OBJECT_ID(N'itsm.SkuMasterRequest')
                     AND name = N'IX_SkuMasterRequest_Brand')
    BEGIN
        EXEC (N'CREATE INDEX IX_SkuMasterRequest_Brand
                ON itsm.SkuMasterRequest (BrandId, AppliedOn)
                INCLUDE (TicketId, RequestKind, TargetSkuId, SkuWeight);');
    END;

    -- 4. Request type MD -------------------------------------------------------
    -- The approval route of MD is fixed in code (Reporting Manager, then QA
    -- owner); the two flags are stored for reference only.
    IF NOT EXISTS (SELECT 1 FROM itsm.MST_RequestType WHERE Code = N'MD')
    BEGIN
        INSERT INTO itsm.MST_RequestType
            (Code, Name, Prefix, RequiresManagerApproval, RequiresItHeadApproval, IsVisibleOnCreate, IsActive)
        VALUES
            (N'MD', N'Master Data Request', 'MD', 1, 0, 0, 1);
        PRINT N'Added request type MD.';
    END
    ELSE
    BEGIN
        UPDATE itsm.MST_RequestType
        SET IsVisibleOnCreate = 0, IsActive = 1
        WHERE Code = N'MD' AND (IsVisibleOnCreate <> 0 OR IsActive <> 1);
    END;

    DECLARE @requestTypeId int = (SELECT Id FROM itsm.MST_RequestType WHERE Code = N'MD');

    -- 5. Category under the Non-SAP Parent Category ----------------------------
    DECLARE @parentId int =
        (SELECT Id FROM itsm.MST_Category WHERE Name = @parentName AND IsActive = 1);

    IF NOT EXISTS (SELECT 1 FROM itsm.MST_SubCategory
                   WHERE CategoryId = @parentId AND Name = N'SKU Master Data')
    BEGIN
        INSERT INTO itsm.MST_SubCategory (CategoryId, Name, SortOrder, IsActive)
        SELECT @parentId, N'SKU Master Data', ISNULL(MAX(SortOrder), 0) + 1, 1
        FROM itsm.MST_SubCategory
        WHERE CategoryId = @parentId;
        PRINT N'Added category "SKU Master Data" under "' + @parentName + N'".';
    END
    ELSE
    BEGIN
        UPDATE itsm.MST_SubCategory
        SET IsActive = 1
        WHERE CategoryId = @parentId AND Name = N'SKU Master Data' AND IsActive <> 1;
    END;

    -- 6. Availability ----------------------------------------------------------
    -- Adding the first active row would switch enforcement on for every
    -- request type, so a row is added only when the catalog is already in use.
    IF EXISTS (SELECT 1 FROM itsm.MST_RequestTypeTaxonomyAvailability WHERE IsActive = 1)
       AND NOT EXISTS (SELECT 1 FROM itsm.MST_RequestTypeTaxonomyAvailability
                       WHERE RequestTypeId = @requestTypeId AND CategoryId = @parentId
                         AND SubCategoryId IS NULL AND ItemId IS NULL AND IsActive = 1)
    BEGIN
        INSERT INTO itsm.MST_RequestTypeTaxonomyAvailability
            (RequestTypeId, CategoryId, SubCategoryId, ItemId, IsActive, CreatedOn)
        VALUES (@requestTypeId, @parentId, NULL, NULL, 1, GETDATE());
        PRINT N'Added the MD availability row for "' + @parentName + N'".';
    END;

    -- 7. dbo.usp_ApplyApprovedSkuRequest ---------------------------------------
    IF OBJECT_ID(N'dbo.usp_ApplyApprovedSkuRequest', N'P') IS NULL
        EXEC (N'CREATE PROCEDURE dbo.usp_ApplyApprovedSkuRequest AS RETURN 0;');

    EXEC (N'
ALTER PROCEDURE dbo.usp_ApplyApprovedSkuRequest
    @TicketId     int,
    @ApproverCode varchar(50)
AS
/* 2026-12-29. Applies one fully approved SKU / tare request to the SKU master.
   The packet tare must be lighter than the SKU weight.
   Called by TicketUpdateService.ApproveTicket inside its transaction. Returns
   one row; ResultCode 0 = applied, otherwise the caller rolls back and shows
   Message. Safe to run twice: an applied request returns its stored result. */
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @@TRANCOUNT = 0
    BEGIN
        RAISERROR(N''usp_ApplyApprovedSkuRequest must run inside the approval transaction.'', 16, 1);
        RETURN;
    END;

    DECLARE @lock int;
    EXEC @lock = sys.sp_getapplock
        @Resource = N''ITSM.SkuMaster'', @LockMode = ''Exclusive'',
        @LockOwner = ''Transaction'', @LockTimeout = 15000;
    IF @lock < 0
    BEGIN
        SELECT 1 AS ResultCode, CAST(N''The SKU master is busy. Please try again.'' AS nvarchar(400)) AS Message,
               CAST(NULL AS varchar(50)) AS SkuId, CAST(NULL AS decimal(18,2)) AS OldTareWeight,
               CAST(NULL AS decimal(18,2)) AS NewTareWeight, CAST(0 AS bit) AS AlreadyApplied;
        RETURN;
    END;

    DECLARE @kind varchar(20), @brandId int, @brandName nvarchar(255), @targetSkuId varchar(50),
            @skuName varchar(50), @weight decimal(18,4), @orientation varchar(50),
            @oldTare decimal(18,2), @newTare decimal(18,2),
            @appliedSkuId varchar(50), @appliedOn datetime,
            @currentTare decimal(18,2), @userId int, @next int, @ticketNumber nvarchar(50),
            @code int = 0, @message nvarchar(400) = NULL;

    SELECT @kind = r.RequestKind, @brandId = r.BrandId, @brandName = r.BrandName,
           @targetSkuId = r.TargetSkuId, @skuName = r.SkuName, @weight = r.SkuWeight,
           @orientation = r.SkuOrientation, @oldTare = r.OldTareWeight, @newTare = r.NewTareWeight,
           @appliedSkuId = r.AppliedSkuId, @appliedOn = r.AppliedOn, @ticketNumber = t.TicketNumber
    FROM itsm.SkuMasterRequest r WITH (UPDLOCK, HOLDLOCK)
    INNER JOIN itsm.Tickets t ON t.Id = r.TicketId
    WHERE r.TicketId = @TicketId;

    IF @kind IS NULL
        SELECT @code = 2, @message = N''No SKU request details were found for this ticket.'';
    ELSE IF @appliedOn IS NOT NULL
    BEGIN
        SELECT 0 AS ResultCode, CAST(NULL AS nvarchar(400)) AS Message, @appliedSkuId AS SkuId,
               @oldTare AS OldTareWeight, @newTare AS NewTareWeight, CAST(1 AS bit) AS AlreadyApplied;
        RETURN;
    END
    ELSE IF EXISTS (SELECT 1 FROM itsm.TicketApprovals WHERE TicketId = @TicketId AND ApprovalStatus = N''Pending'')
         OR NOT EXISTS (SELECT 1 FROM itsm.TicketApprovals WHERE TicketId = @TicketId AND ApprovalStatus = N''Approved'')
        SELECT @code = 3, @message = N''The request is not fully approved, so the SKU master was not changed.'';
    ELSE IF @kind = ''NewSku''
    BEGIN
        IF EXISTS (SELECT 1 FROM dbo.MST_Brand_SKU WITH (UPDLOCK, HOLDLOCK)
                   WHERE brand_id = @brandId AND ViewMode = 1
                     AND TRY_CONVERT(decimal(18,4), SKU_name) = @weight)
            SELECT @code = 4, @message = N''An active SKU of '' + @skuName
                + N'' g already exists for this brand. Reject this request, or remove the existing SKU first.'';
        ELSE IF @weight IS NULL OR @weight <= 0 OR @newTare >= @weight
            SELECT @code = 9, @message = N''The packet tare weight must be less than the SKU weight. Reject this request and raise a new one.'';
        ELSE
        BEGIN
            SELECT @next = ISNULL(MAX(TRY_CONVERT(int, SUBSTRING(SKUId, 4, LEN(SKUId)))), 0) + 1
            FROM dbo.MST_Brand_SKU WITH (UPDLOCK, HOLDLOCK)
            WHERE SKUId LIKE ''SKU%'';

            SET @appliedSkuId = ''SKU'' + CAST(@next AS varchar(20));

            INSERT INTO dbo.MST_Brand_SKU
                (SKUId, brand_id, brand_name, SKU_name, SKU_descp, SKU_orientation,
                 SKU_details1, SKU_details2, ViewMode, [TimeStamp])
            VALUES
                (@appliedSkuId, @brandId, CAST(LEFT(@brandName, 50) AS varchar(50)), @skuName,
                 CAST(N''Added by ITSM request '' + @ticketNumber AS varchar(100)), @orientation,
                 CONVERT(varchar(50), @newTare), NULL, 1, GETDATE());
        END;
    END
    ELSE
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.MST_Brand_SKU WITH (UPDLOCK, HOLDLOCK)
                       WHERE SKUId = @targetSkuId AND brand_id = @brandId AND ViewMode = 1)
            SELECT @code = 5, @message = N''The SKU is no longer active in the SKU master, so its tare weight was not changed.'';
        ELSE
        BEGIN
            SELECT @currentTare = ISNULL(TRY_CONVERT(decimal(18,2), SKU_details1), 0)
            FROM dbo.MST_Brand_SKU WHERE SKUId = @targetSkuId;
            -- The application also reads a negative stored value as "no tare weight".
            IF @currentTare < 0 SET @currentTare = 0;

            SELECT @userId = Id FROM dbo.MST_UserMaster WHERE EmployeeCode = @ApproverCode;

            IF @currentTare <> ISNULL(@oldTare, 0)
                SELECT @code = 6, @message = N''The tare weight in the SKU master is now ''
                    + CONVERT(nvarchar(30), @currentTare) + N'' g. It was '' + CONVERT(nvarchar(30), ISNULL(@oldTare, 0))
                    + N'' g when this request was raised. Reject this request and raise a new one if it is still needed.'';
            ELSE IF NOT EXISTS (SELECT 1 FROM dbo.MST_Brand_SKU
                                WHERE SKUId = @targetSkuId
                                  AND TRY_CONVERT(decimal(18,4), SKU_name) > @newTare)
                SELECT @code = 9, @message = N''The packet tare weight must be less than the SKU weight. Reject this request and raise a new one.'';
            ELSE IF @userId IS NULL
                SELECT @code = 7, @message = N''The approver was not found in the employee master, so the tare log cannot be written.'';
            ELSE
            BEGIN
                EXEC dbo.UpdateTareWeightAndLog
                    @SKUId = @targetSkuId, @OldWeight = @currentTare, @NewWeight = @newTare, @UserId = @userId;

                -- That procedure reports nothing, so confirm the new value is stored.
                IF EXISTS (SELECT 1 FROM dbo.MST_Brand_SKU
                           WHERE SKUId = @targetSkuId AND TRY_CONVERT(decimal(18,2), SKU_details1) = @newTare)
                    SET @appliedSkuId = @targetSkuId;
                ELSE
                    SELECT @code = 8, @message = N''The tare weight could not be saved in the SKU master. Please contact IT.'';
            END;
        END;
    END;

    IF @code = 0
        UPDATE itsm.SkuMasterRequest
        SET AppliedSkuId = @appliedSkuId, AppliedOn = GETDATE()
        WHERE TicketId = @TicketId;

    SELECT @code AS ResultCode, @message AS Message, @appliedSkuId AS SkuId,
           @oldTare AS OldTareWeight, @newTare AS NewTareWeight, CAST(0 AS bit) AS AlreadyApplied;
END;');
    PRINT N'dbo.usp_ApplyApprovedSkuRequest is in place.';

    -- 8. dbo.GetBrandSKUs ------------------------------------------------------
    -- Changes only the three-part table name; the rest of whatever body is
    -- deployed here is kept. Skipped when the text is not present.
    DECLARE @body nvarchar(max) = OBJECT_DEFINITION(OBJECT_ID(N'dbo.GetBrandSKUs', N'P'));
    DECLARE @hardCoded nvarchar(100) = N'[AnmolDristi].[dbo].[MST_Brand_SKU]';
    DECLARE @createAt int = CHARINDEX(N'CREATE PROCEDURE', @body);

    IF @body IS NOT NULL AND CHARINDEX(@hardCoded, @body) > 0 AND @createAt > 0
    BEGIN
        SET @body = STUFF(@body, @createAt, LEN(N'CREATE'), N'ALTER');
        SET @body = REPLACE(@body, @hardCoded, N'[dbo].[MST_Brand_SKU]');
        EXEC (@body);
        PRINT N'dbo.GetBrandSKUs now reads the current database.';
    END
    ELSE
        PRINT N'dbo.GetBrandSKUs was left unchanged (the hard-coded database name was not found).';

    COMMIT TRANSACTION;
    PRINT N'ITSM SKU and tare weight requests are in place.';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    DECLARE @error nvarchar(2048) = ERROR_MESSAGE();
    RAISERROR(N'SKU request schema failed and was rolled back: %s', 16, 1, @error);
END CATCH;
