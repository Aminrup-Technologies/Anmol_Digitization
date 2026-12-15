/*
  LIVE SLA windows for Incident Request and Service Request.
  Read on AnmolDristi, 2026-12-15: IR is Id 1, SR is Id 2, one active
  calendar for company 1094 (Corporate East, Monday–Friday 09:00–18:00).

  The ticket page stores two clocks:
    Closure card  = metric Response
    Resolution card = metric Resolution
  Both request types:
    Closure   16 business hours
    Resolution 4 business hours
  Change Request is not given a policy.

  Warning is 80 percent of each target, the same warning the source
  catalog uses on Generic TAT. The clock pauses while status is On Hold.
  Does not insert ticket snapshots. Does not change the calendar.
  Refuses every database other than AnmolDristi.
  A second run inserts nothing when these names and hours are already present.
  Refuses when a named policy already has a different target.
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;

IF DB_NAME() <> N'AnmolDristi'
BEGIN
    THROW 50001, N'ITSM_LIVE_IrSrSla_20261215: refused — database must be AnmolDristi.', 1;
END;

IF NOT EXISTS (
    SELECT 1 FROM itsm.MST_RequestType
    WHERE Id = 1 AND Code = N'IR' AND IsActive = 1
)
BEGIN
    THROW 50001, N'ITSM_LIVE_IrSrSla_20261215: refused — active IR is not request type Id 1.', 1;
END;

IF NOT EXISTS (
    SELECT 1 FROM itsm.MST_RequestType
    WHERE Id = 2 AND Code = N'SR' AND IsActive = 1
)
BEGIN
    THROW 50001, N'ITSM_LIVE_IrSrSla_20261215: refused — active SR is not request type Id 2.', 1;
END;

DECLARE @CalendarCount int = (
    SELECT COUNT(*) FROM itsm.MST_SlaCalendar WHERE IsActive = 1
);
IF @CalendarCount <> 1
BEGIN
    THROW 50001, N'ITSM_LIVE_IrSrSla_20261215: refused — LIVE must have exactly one active SLA calendar.', 1;
END;

DECLARE @CompanyId int;
DECLARE @CalendarId int;
SELECT @CompanyId = CompanyId, @CalendarId = Id
FROM itsm.MST_SlaCalendar
WHERE IsActive = 1;

DECLARE @VersionId int;
DECLARE @EffectiveFrom datetime;
SELECT TOP (1)
    @VersionId = Id,
    @EffectiveFrom = EffectiveFrom
FROM itsm.MST_SlaCalendarVersion
WHERE CalendarId = @CalendarId
  AND EffectiveTo IS NULL
ORDER BY VersionNumber DESC;

IF @VersionId IS NULL
   OR NOT EXISTS (
        SELECT 1 FROM itsm.MST_SlaBusinessHours WHERE CalendarVersionId = @VersionId
   )
BEGIN
    THROW 50001, N'ITSM_LIVE_IrSrSla_20261215: refused — the active calendar has no open version with business hours.', 1;
END;

DECLARE @ClosureHours int = 16;
DECLARE @ResolutionHours int = 4;
DECLARE @WarningPercent int = 80;

BEGIN TRANSACTION;

IF NOT EXISTS (
    SELECT 1 FROM itsm.MST_SlaMetricDefinition
    WHERE CompanyId IS NULL AND Code = N'Response'
)
BEGIN
    INSERT INTO itsm.MST_SlaMetricDefinition (CompanyId, Code, Name, IsActive)
    VALUES (NULL, N'Response', N'Response', 1);
END;

IF NOT EXISTS (
    SELECT 1 FROM itsm.MST_SlaMetricDefinition
    WHERE CompanyId IS NULL AND Code = N'Resolution'
)
BEGIN
    INSERT INTO itsm.MST_SlaMetricDefinition (CompanyId, Code, Name, IsActive)
    VALUES (NULL, N'Resolution', N'Resolution', 1);
END;

DECLARE @Policies TABLE (
    PolicyName nvarchar(100) NOT NULL,
    RequestTypeId int NOT NULL
);

INSERT INTO @Policies (PolicyName, RequestTypeId)
VALUES
    (N'IR Closure and Resolution', 1),
    (N'SR Closure and Resolution', 2);

IF EXISTS (
    SELECT 1
    FROM @Policies AS wanted
    INNER JOIN itsm.MST_SlaPolicy AS policy
        ON policy.CompanyId = @CompanyId
       AND policy.Name = wanted.PolicyName
    INNER JOIN itsm.MST_SlaPolicyTarget AS target
        ON target.PolicyId = policy.Id
    WHERE (target.MetricCode = N'Response' AND target.TargetHours <> @ClosureHours)
       OR (target.MetricCode = N'Resolution' AND target.TargetHours <> @ResolutionHours)
       OR policy.CalendarId <> @CalendarId
       OR policy.WarningPercent <> @WarningPercent
       OR policy.IsActive <> 1
)
BEGIN
    ROLLBACK TRANSACTION;
    THROW 50001, N'ITSM_LIVE_IrSrSla_20261215: refused — an IR or SR policy already has different hours, calendar, or warning.', 1;
END;

INSERT INTO itsm.MST_SlaPolicy (
    CompanyId, Name, CalendarId, IsActive, EffectiveFrom, EffectiveTo,
    WarningPercent, CreatedOn, CreatedByCode
)
SELECT
    @CompanyId,
    wanted.PolicyName,
    @CalendarId,
    1,
    @EffectiveFrom,
    NULL,
    @WarningPercent,
    GETDATE(),
    NULL
FROM @Policies AS wanted
WHERE NOT EXISTS (
    SELECT 1
    FROM itsm.MST_SlaPolicy AS policy
    WHERE policy.CompanyId = @CompanyId
      AND policy.Name = wanted.PolicyName
);

IF (SELECT COUNT(*) FROM itsm.MST_SlaPolicy AS policy INNER JOIN @Policies AS wanted ON wanted.PolicyName = policy.Name WHERE policy.CompanyId = @CompanyId) <> 2
BEGIN
    ROLLBACK TRANSACTION;
    THROW 50001, N'ITSM_LIVE_IrSrSla_20261215: refused — IR and SR policies were not both available after insert.', 1;
END;

INSERT INTO itsm.MST_SlaPolicyTarget (PolicyId, MetricCode, TargetHours)
SELECT policy.Id, metric.MetricCode, metric.TargetHours
FROM itsm.MST_SlaPolicy AS policy
INNER JOIN @Policies AS wanted
    ON wanted.PolicyName = policy.Name
   AND policy.CompanyId = @CompanyId
CROSS JOIN (VALUES
    (N'Response', @ClosureHours),
    (N'Resolution', @ResolutionHours)
) AS metric (MetricCode, TargetHours)
WHERE NOT EXISTS (
    SELECT 1
    FROM itsm.MST_SlaPolicyTarget AS target
    WHERE target.PolicyId = policy.Id
      AND target.MetricCode = metric.MetricCode
);

INSERT INTO itsm.MST_SlaPolicyPauseStatus (PolicyId, StatusName)
SELECT policy.Id, N'On Hold'
FROM itsm.MST_SlaPolicy AS policy
INNER JOIN @Policies AS wanted
    ON wanted.PolicyName = policy.Name
   AND policy.CompanyId = @CompanyId
WHERE NOT EXISTS (
    SELECT 1
    FROM itsm.MST_SlaPolicyPauseStatus AS pause
    WHERE pause.PolicyId = policy.Id
      AND pause.StatusName = N'On Hold'
);

IF EXISTS (
    SELECT 1
    FROM itsm.MST_SlaApplicability AS other
    INNER JOIN @Policies AS wanted
        ON wanted.RequestTypeId = other.RequestTypeId
    INNER JOIN itsm.MST_SlaPolicy AS policy
        ON policy.CompanyId = @CompanyId
       AND policy.Name = wanted.PolicyName
    WHERE other.CompanyId = @CompanyId
      AND other.IsActive = 1
      AND other.PolicyId <> policy.Id
)
BEGIN
    ROLLBACK TRANSACTION;
    THROW 50001, N'ITSM_LIVE_IrSrSla_20261215: refused — IR or SR already points at a different SLA policy.', 1;
END;

INSERT INTO itsm.MST_SlaApplicability (
    PolicyId, CompanyId, BranchId, RequestTypeId, PriorityId,
    CategoryId, SubCategoryId, ItemId, SupportGroupId, IsActive
)
SELECT
    policy.Id, @CompanyId, NULL, wanted.RequestTypeId, NULL,
    NULL, NULL, NULL, NULL, 1
FROM itsm.MST_SlaPolicy AS policy
INNER JOIN @Policies AS wanted
    ON wanted.PolicyName = policy.Name
   AND policy.CompanyId = @CompanyId
WHERE NOT EXISTS (
    SELECT 1
    FROM itsm.MST_SlaApplicability AS row
    WHERE row.PolicyId = policy.Id
      AND row.CompanyId = @CompanyId
      AND row.RequestTypeId = wanted.RequestTypeId
      AND row.IsActive = 1
);

COMMIT TRANSACTION;

SELECT
    requestType.Code AS RequestType,
    policy.Name AS PolicyName,
    policy.WarningPercent,
    target.MetricCode,
    target.TargetHours,
    pause.StatusName AS PausesOn
FROM itsm.MST_SlaPolicy AS policy
INNER JOIN @Policies AS wanted
    ON wanted.PolicyName = policy.Name
   AND policy.CompanyId = @CompanyId
INNER JOIN itsm.MST_RequestType AS requestType
    ON requestType.Id = wanted.RequestTypeId
INNER JOIN itsm.MST_SlaPolicyTarget AS target
    ON target.PolicyId = policy.Id
LEFT JOIN itsm.MST_SlaPolicyPauseStatus AS pause
    ON pause.PolicyId = policy.Id
ORDER BY requestType.Code, target.MetricCode;
