-- =============================================================================
-- ITSM — add MST_RequestType.IsVisibleOnCreate (CreateTicket visibility)
-- Date: 2026-12-11
-- Authorized for LIVE AnmolDristi and UAT AnmolDristiDev parity.
-- Defaults after apply: IR=1, SR=1, CR=0 (hidden on CreateTicket).
-- Idempotent. Does not change approval-routing flags or IT Head config.
-- =============================================================================

SET NOCOUNT ON;
SET XACT_ABORT ON;

IF DB_NAME() NOT IN (N'AnmolDristi', N'AnmolDristiDev')
BEGIN
    DECLARE @db sysname = DB_NAME();
    RAISERROR(N'Refusing to run: expected AnmolDristi or AnmolDristiDev, current is %s.', 16, 1, @db);
    RETURN;
END;
GO

IF COL_LENGTH(N'itsm.MST_RequestType', N'IsVisibleOnCreate') IS NULL
BEGIN
    ALTER TABLE itsm.MST_RequestType
    ADD IsVisibleOnCreate BIT NOT NULL
        CONSTRAINT DF_MST_RequestType_IsVisibleOnCreate DEFAULT (1);
END;
GO

-- Confirmed defaults: IR/SR visible; CR hidden on CreateTicket
UPDATE itsm.MST_RequestType SET IsVisibleOnCreate = 1 WHERE Code IN (N'IR', N'SR');
UPDATE itsm.MST_RequestType SET IsVisibleOnCreate = 0 WHERE Code = N'CR';
GO

IF COL_LENGTH(N'itsm.MST_RequestType', N'IsVisibleOnCreate') IS NULL
BEGIN
    RAISERROR(N'Post-apply guard failed: IsVisibleOnCreate column missing.', 16, 1);
END;

IF EXISTS (
    SELECT 1 FROM itsm.MST_RequestType
    WHERE Code = N'CR' AND IsVisibleOnCreate <> 0
)
OR EXISTS (
    SELECT 1 FROM itsm.MST_RequestType
    WHERE Code IN (N'IR', N'SR') AND IsVisibleOnCreate <> 1
)
BEGIN
    RAISERROR(N'Post-apply guard failed: visibility defaults not applied.', 16, 1);
END;

SELECT Id, Code, Name, RequiresManagerApproval, RequiresItHeadApproval, IsVisibleOnCreate, IsActive
FROM itsm.MST_RequestType
ORDER BY Code;
GO
