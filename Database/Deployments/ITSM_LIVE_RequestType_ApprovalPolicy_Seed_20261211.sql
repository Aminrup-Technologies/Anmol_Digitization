-- =============================================================================
-- ITSM LIVE — seed Request Type Approval Policy from UAT (AnmolDristiDev)
-- Authorized: 2026-12-11 — LIVE seed of itsm.MST_RequestType on AnmolDristi
-- Target: AnmolDristi (LIVE). Do not run against AnmolDristiDev.
-- Scope: MST_RequestType rows only. Does not change MST_ApprovalConfiguration.
-- Idempotent by Code.
-- =============================================================================

SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @CurrentDb sysname = DB_NAME();
IF @CurrentDb <> N'AnmolDristi'
BEGIN
    RAISERROR(N'Refusing to run: expected database AnmolDristi, current is %s.', 16, 1, @CurrentDb);
    RETURN;
END;

BEGIN TRANSACTION;

DECLARE @Seed TABLE (
    Id INT NOT NULL PRIMARY KEY,
    Code NVARCHAR(10) NOT NULL UNIQUE,
    Name NVARCHAR(100) NOT NULL,
    Prefix NVARCHAR(10) NOT NULL,
    RequiresManagerApproval BIT NOT NULL,
    RequiresItHeadApproval BIT NOT NULL,
    IsActive BIT NOT NULL
);

-- UAT snapshot 2026-12-11 (AnmolDristiDev)
INSERT INTO @Seed (Id, Code, Name, Prefix, RequiresManagerApproval, RequiresItHeadApproval, IsActive)
VALUES
    (1, N'IR', N'Incident Request', N'IR', 0, 0, 1),
    (2, N'SR', N'Service Request', N'SR', 1, 1, 1),
    (3, N'CR', N'Change Request', N'CR', 0, 1, 1);

-- Update existing Codes to UAT policy values
UPDATE t
SET
    t.Name = s.Name,
    t.Prefix = s.Prefix,
    t.RequiresManagerApproval = s.RequiresManagerApproval,
    t.RequiresItHeadApproval = s.RequiresItHeadApproval,
    t.IsActive = s.IsActive
FROM itsm.MST_RequestType AS t
INNER JOIN @Seed AS s ON s.Code = t.Code;

-- Insert missing Codes with UAT Ids when those Ids are free
SET IDENTITY_INSERT itsm.MST_RequestType ON;

INSERT INTO itsm.MST_RequestType (
    Id, Code, Name, Prefix, RequiresManagerApproval, RequiresItHeadApproval, IsActive
)
SELECT
    s.Id, s.Code, s.Name, s.Prefix, s.RequiresManagerApproval, s.RequiresItHeadApproval, s.IsActive
FROM @Seed AS s
WHERE NOT EXISTS (SELECT 1 FROM itsm.MST_RequestType t WHERE t.Code = s.Code)
  AND NOT EXISTS (SELECT 1 FROM itsm.MST_RequestType t WHERE t.Id = s.Id);

SET IDENTITY_INSERT itsm.MST_RequestType OFF;

-- Insert any still-missing Codes without forcing Id (Id already taken case)
INSERT INTO itsm.MST_RequestType (
    Code, Name, Prefix, RequiresManagerApproval, RequiresItHeadApproval, IsActive
)
SELECT
    s.Code, s.Name, s.Prefix, s.RequiresManagerApproval, s.RequiresItHeadApproval, s.IsActive
FROM @Seed AS s
WHERE NOT EXISTS (SELECT 1 FROM itsm.MST_RequestType t WHERE t.Code = s.Code);

IF (
    SELECT COUNT(*)
    FROM itsm.MST_RequestType
    WHERE Code IN (N'IR', N'SR', N'CR') AND IsActive = 1
) <> 3
BEGIN
    RAISERROR(N'Post-seed guard failed: expected 3 active IR/SR/CR rows.', 16, 1);
END;

-- Flag shape must match UAT / R10 mandatory matrix display
IF EXISTS (
    SELECT 1 FROM itsm.MST_RequestType
    WHERE Code = N'SR' AND (RequiresManagerApproval <> 1 OR RequiresItHeadApproval <> 1)
)
OR EXISTS (
    SELECT 1 FROM itsm.MST_RequestType
    WHERE Code = N'CR' AND (RequiresManagerApproval <> 0 OR RequiresItHeadApproval <> 1)
)
OR EXISTS (
    SELECT 1 FROM itsm.MST_RequestType
    WHERE Code = N'IR' AND (RequiresManagerApproval <> 0 OR RequiresItHeadApproval <> 0)
)
BEGIN
    RAISERROR(N'Post-seed guard failed: approval flags do not match UAT policy.', 16, 1);
END;

COMMIT TRANSACTION;

SELECT Id, Code, Name, Prefix, RequiresManagerApproval, RequiresItHeadApproval, IsActive
FROM itsm.MST_RequestType
ORDER BY Code;
