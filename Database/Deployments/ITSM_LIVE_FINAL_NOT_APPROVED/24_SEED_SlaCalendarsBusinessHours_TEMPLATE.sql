/* =============================================================================
   NOT APPROVED FOR EXECUTION — DISPOSABLE DATABASE VALIDATION REQUIRED
   24_SEED_SlaCalendarsBusinessHours_TEMPLATE.sql
   Owner-supplied calendars, versions, business hours, holidays for CompanyId 1094.
   ============================================================================= */
SET NOCOUNT ON;
GO
DECLARE @ExpectedServer sysname = N'MUMANMOAPP01\SQLEXPRESS';
DECLARE @ExpectedDatabase sysname = N'AnmolDristi';
DECLARE @ApprovedCompanyId int = 1094;
DECLARE @ConfirmApply bit = 0;
IF @@SERVERNAME <> @ExpectedServer OR DB_NAME() <> @ExpectedDatabase
BEGIN RAISERROR(N'SeedCal REFUSE: wrong server/database', 16, 1); RETURN; END;
IF @ConfirmApply <> 1
BEGIN RAISERROR(N'SeedCal REFUSE: not authorized', 16, 1); RETURN; END;
IF OBJECT_ID(N'itsm.MST_SlaCalendar', N'U') IS NULL
BEGIN RAISERROR(N'SeedCal REFUSE: R7 tables missing', 16, 1); RETURN; END;

/*
-- INSERT MST_SlaCalendar (CompanyId=1094, Name=N'REPLACE_CAL_NAME', TimeZoneId=N'REPLACE_TZ', ...)
-- INSERT MST_SlaCalendarVersion (... EffectiveFrom=...)
-- INSERT MST_SlaBusinessHours (... DayOfWeek, OpenTime, CloseTime) with OpenTime < CloseTime
-- INSERT MST_SlaCalendarHoliday (... HolidayDate, Name)
-- Stop on unexpected row counts. Run itsm_r7_validate_business_hours_overlap after fill.
*/

RAISERROR(N'SeedCal: template only — no DML executed', 16, 1);
GO

