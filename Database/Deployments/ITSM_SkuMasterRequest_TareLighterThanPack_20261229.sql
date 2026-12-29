-- =============================================================================
-- ITSM - SKU and tare weight requests: refuse a tare that is not lighter
-- than the pack
-- Date: 2026-12-29
-- What: Replaces dbo.usp_ApplyApprovedSkuRequest so a fully approved request
--       is not applied when the requested packet tare is equal to or heavier
--       than the SKU weight. Result code 9. No table, SKU, ticket or user row
--       is changed by this script.
-- Why:  LIVE request MD26120001 showed that the master can hold a tare heavier
--       than the pack (SKU1178, 47 g, tare 50.00). The request path must not
--       write another such value. Decision: requester, chat, 2026-12-29.
-- Before: ITSM_SkuMasterRequest_Schema_20261228.sql has already created
--       dbo.usp_ApplyApprovedSkuRequest. The application build that refuses
--       the same request when it is raised must be deployed with this script.
--       A request already waiting is checked again on final approval.
-- Does NOT authorize deployment by itself - run only when the environment is
-- named and authorized.
-- =============================================================================

SET NOCOUNT ON;
SET XACT_ABORT ON;

IF OBJECT_ID(N'dbo.usp_ApplyApprovedSkuRequest', N'P') IS NULL
BEGIN
    RAISERROR(N'Refusing to run: dbo.usp_ApplyApprovedSkuRequest is not present. Run ITSM_SkuMasterRequest_Schema_20261228.sql first.', 16, 1);
    RETURN;
END;

BEGIN TRY
    BEGIN TRANSACTION;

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

    COMMIT TRANSACTION;
    PRINT N'dbo.usp_ApplyApprovedSkuRequest now refuses a tare that is not lighter than the pack.';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    DECLARE @error nvarchar(2048) = ERROR_MESSAGE();
    RAISERROR(@error, 16, 1);
END CATCH;
