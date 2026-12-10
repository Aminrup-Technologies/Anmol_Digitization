-- ========================================================================
-- When:    2026-11-29
-- What:    R7 release pre-flight — detect overlapping business-hour intervals
--          on the same calendar version and same DayOfWeek (half-open rule:
--          Open < other.Close AND other.Open < Close).
-- Why:     FreeBuff F7 — repository-level validation without mutating data.
-- Safety:  READ-ONLY. SELECT only. Do NOT execute from build or agent unless
--          an authorized release operator names the environment.
-- Expected empty result set = no overlapping pairs on any version.
-- ========================================================================

SET NOCOUNT ON;

SELECT
    a.CalendarVersionId,
    a.DayOfWeek,
    a.Id AS HoursIdA,
    CONVERT(varchar(8), a.OpenTime, 108) AS OpenA,
    CONVERT(varchar(8), a.CloseTime, 108) AS CloseA,
    b.Id AS HoursIdB,
    CONVERT(varchar(8), b.OpenTime, 108) AS OpenB,
    CONVERT(varchar(8), b.CloseTime, 108) AS CloseB
FROM itsm.MST_SlaBusinessHours AS a
INNER JOIN itsm.MST_SlaBusinessHours AS b
    ON b.CalendarVersionId = a.CalendarVersionId
   AND b.DayOfWeek = a.DayOfWeek
   AND b.Id > a.Id
WHERE a.OpenTime < b.CloseTime
  AND b.OpenTime < a.CloseTime
ORDER BY a.CalendarVersionId, a.DayOfWeek, a.Id, b.Id;
GO
