/*
  Copy itsm.MST_Impact and itsm.MST_Urgency onto LIVE.
  Source read 2026-12-15 from AnmolDristiDev (the UAT reader catalog):
    Impact  1 Low    Low - Single User              sort 1 active
            2 Medium Medium - Department            sort 2 active
            3 High   High - Entire Plant/Company    sort 3 active
    Urgency 1 Low    Low - Workaround available     sort 1 active
            2 Medium Medium - Productivity degraded sort 2 active
            3 High   High - Work halted             sort 3 active
  Ids are preserved because tickets and the priority matrix reference them.
  Does not copy MST_Priority or MST_PriorityMatrix.
  Refuses every database other than AnmolDristi.
  Refuses when an existing row uses one of these ids or codes with different values.
  A matching row is left in place, so a second run inserts nothing.
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;

IF DB_NAME() <> N'AnmolDristi'
BEGIN
    RAISERROR(N'ITSM_LIVE_ImpactUrgency_20261215: refused — database must be AnmolDristi.', 16, 1);
    RETURN;
END;

BEGIN TRANSACTION;

IF EXISTS (
    SELECT 1
    FROM itsm.MST_Impact AS live
    WHERE (live.Id = 1 AND NOT (live.Code = N'Low' AND live.Name = N'Low - Single User' AND live.SortOrder = 1 AND live.IsActive = 1))
       OR (live.Id = 2 AND NOT (live.Code = N'Medium' AND live.Name = N'Medium - Department' AND live.SortOrder = 2 AND live.IsActive = 1))
       OR (live.Id = 3 AND NOT (live.Code = N'High' AND live.Name = N'High - Entire Plant/Company' AND live.SortOrder = 3 AND live.IsActive = 1))
       OR (live.Code IN (N'Low', N'Medium', N'High') AND live.Id NOT IN (1, 2, 3))
)
BEGIN
    RAISERROR(N'ITSM_LIVE_ImpactUrgency_20261215: refused — itsm.MST_Impact already has a different Low, Medium, or High row.', 16, 1);
END;

IF EXISTS (
    SELECT 1
    FROM itsm.MST_Urgency AS live
    WHERE (live.Id = 1 AND NOT (live.Code = N'Low' AND live.Name = N'Low - Workaround available' AND live.SortOrder = 1 AND live.IsActive = 1))
       OR (live.Id = 2 AND NOT (live.Code = N'Medium' AND live.Name = N'Medium - Productivity degraded' AND live.SortOrder = 2 AND live.IsActive = 1))
       OR (live.Id = 3 AND NOT (live.Code = N'High' AND live.Name = N'High - Work halted' AND live.SortOrder = 3 AND live.IsActive = 1))
       OR (live.Code IN (N'Low', N'Medium', N'High') AND live.Id NOT IN (1, 2, 3))
)
BEGIN
    RAISERROR(N'ITSM_LIVE_ImpactUrgency_20261215: refused — itsm.MST_Urgency already has a different Low, Medium, or High row.', 16, 1);
END;

SET IDENTITY_INSERT itsm.MST_Impact ON;

INSERT INTO itsm.MST_Impact (Id, Code, Name, SortOrder, IsActive)
SELECT v.Id, v.Code, v.Name, v.SortOrder, v.IsActive
FROM (VALUES
    (1, N'Low', N'Low - Single User', 1, CAST(1 AS bit)),
    (2, N'Medium', N'Medium - Department', 2, CAST(1 AS bit)),
    (3, N'High', N'High - Entire Plant/Company', 3, CAST(1 AS bit))
) AS v (Id, Code, Name, SortOrder, IsActive)
WHERE NOT EXISTS (
    SELECT 1 FROM itsm.MST_Impact AS live WHERE live.Id = v.Id
);

SET IDENTITY_INSERT itsm.MST_Impact OFF;

SET IDENTITY_INSERT itsm.MST_Urgency ON;

INSERT INTO itsm.MST_Urgency (Id, Code, Name, SortOrder, IsActive)
SELECT v.Id, v.Code, v.Name, v.SortOrder, v.IsActive
FROM (VALUES
    (1, N'Low', N'Low - Workaround available', 1, CAST(1 AS bit)),
    (2, N'Medium', N'Medium - Productivity degraded', 2, CAST(1 AS bit)),
    (3, N'High', N'High - Work halted', 3, CAST(1 AS bit))
) AS v (Id, Code, Name, SortOrder, IsActive)
WHERE NOT EXISTS (
    SELECT 1 FROM itsm.MST_Urgency AS live WHERE live.Id = v.Id
);

SET IDENTITY_INSERT itsm.MST_Urgency OFF;

DECLARE @ImpactMax int = (SELECT MAX(Id) FROM itsm.MST_Impact);
DECLARE @UrgencyMax int = (SELECT MAX(Id) FROM itsm.MST_Urgency);

IF @ImpactMax IS NOT NULL
    DBCC CHECKIDENT (N'itsm.MST_Impact', RESEED, @ImpactMax);

IF @UrgencyMax IS NOT NULL
    DBCC CHECKIDENT (N'itsm.MST_Urgency', RESEED, @UrgencyMax);

COMMIT TRANSACTION;

SELECT N'Impact' AS RecordSet, Id, Code, Name, SortOrder, IsActive
FROM itsm.MST_Impact
UNION ALL
SELECT N'Urgency', Id, Code, Name, SortOrder, IsActive
FROM itsm.MST_Urgency
ORDER BY RecordSet, Id;
