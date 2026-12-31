-- ========================================================================
-- When: 2026-12-31
-- What: itsm.MST_SupportMapping.AllowOtherHomeBranch and
--       OtherHomeBranchReason. Default remains O-3: a branch mapping
--       names an agent based in that branch. AllowOtherHomeBranch = 1
--       records a case-by-case admin override with a required reason.
-- Why:  Category Config admins asked to map an agent whose home branch
--       differs from the mapping branch, without making that the default.
--       Do not run unless the named environment is authorized.
-- ========================================================================

SET NOCOUNT ON;

IF OBJECT_ID(N'itsm.MST_SupportMapping', N'U') IS NULL
BEGIN
    PRINT N'itsm.MST_SupportMapping is missing; override columns were not added.';
END
ELSE
BEGIN
    IF COL_LENGTH(N'itsm.MST_SupportMapping', N'AllowOtherHomeBranch') IS NULL
    BEGIN
        ALTER TABLE itsm.MST_SupportMapping ADD
            AllowOtherHomeBranch bit NOT NULL
                CONSTRAINT DF_MST_SupportMapping_AllowOtherHomeBranch DEFAULT (0);
        PRINT N'Added itsm.MST_SupportMapping.AllowOtherHomeBranch.';
    END
    ELSE
    BEGIN
        PRINT N'itsm.MST_SupportMapping.AllowOtherHomeBranch already exists.';
    END

    IF COL_LENGTH(N'itsm.MST_SupportMapping', N'OtherHomeBranchReason') IS NULL
    BEGIN
        ALTER TABLE itsm.MST_SupportMapping ADD
            OtherHomeBranchReason nvarchar(1000) NULL;
        PRINT N'Added itsm.MST_SupportMapping.OtherHomeBranchReason.';
    END
    ELSE
    BEGIN
        PRINT N'itsm.MST_SupportMapping.OtherHomeBranchReason already exists.';
    END
END
GO
