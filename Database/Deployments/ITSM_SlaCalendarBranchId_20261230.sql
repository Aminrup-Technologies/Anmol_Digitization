-- ========================================================================
-- When: 2026-12-30
-- What: itsm.MST_SlaCalendar.BranchId — optional MST_Branch.Id for a
--       branch service calendar. NULL = company-default / fallback calendar.
-- Why:  Enrolled Company Branches can keep different working hours.
--       Do not run unless the named environment is authorized.
-- ========================================================================

SET NOCOUNT ON;

IF OBJECT_ID(N'itsm.MST_SlaCalendar', N'U') IS NULL
BEGIN
    PRINT N'itsm.MST_SlaCalendar is missing; BranchId was not added.';
END
ELSE IF COL_LENGTH(N'itsm.MST_SlaCalendar', N'BranchId') IS NULL
BEGIN
    ALTER TABLE itsm.MST_SlaCalendar ADD BranchId int NULL;
    PRINT N'Added itsm.MST_SlaCalendar.BranchId.';
END
ELSE
BEGIN
    PRINT N'itsm.MST_SlaCalendar.BranchId already exists.';
END
GO

IF OBJECT_ID(N'itsm.MST_SlaCalendar', N'U') IS NOT NULL
   AND COL_LENGTH(N'itsm.MST_SlaCalendar', N'BranchId') IS NOT NULL
   AND NOT EXISTS (
        SELECT 1
        FROM sys.indexes
        WHERE name = N'UX_MST_SlaCalendar_Company_Branch_Active'
          AND object_id = OBJECT_ID(N'itsm.MST_SlaCalendar'))
BEGIN
    CREATE UNIQUE INDEX UX_MST_SlaCalendar_Company_Branch_Active
        ON itsm.MST_SlaCalendar (CompanyId, BranchId)
        WHERE BranchId IS NOT NULL AND IsActive = 1;
    PRINT N'Created UX_MST_SlaCalendar_Company_Branch_Active.';
END
ELSE IF OBJECT_ID(N'itsm.MST_SlaCalendar', N'U') IS NOT NULL
    AND COL_LENGTH(N'itsm.MST_SlaCalendar', N'BranchId') IS NOT NULL
BEGIN
    PRINT N'UX_MST_SlaCalendar_Company_Branch_Active already exists or BranchId is absent.';
END
GO
