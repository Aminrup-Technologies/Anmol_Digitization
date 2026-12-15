/*
  LIVE seed for the two masters that block the first IR and SR save:
    itsm.MST_TicketStatus
    itsm.MST_Priority
  The priority master is usable only with its lookup, so this script also
  fills itsm.MST_PriorityMatrix. That lookup is not a third master.

  Source read 2026-12-15 from AnmolDristiDev. Ids match that catalog.
  LIVE Impact and Urgency must already be Ids 1–3 (Low, Medium, High).

  Status names the first save looks up:
    IR  → New
    SR  → Pending Approval
  Resolved is not terminal on the source catalog. Closed, Cancelled, and
  Rejected are terminal.

  MST_Priority.SlaResolutionHours is the queue sort window. It is not the
  Closure (16h) or Resolution (4h) clock seeded for IR and SR.

  Refuses every database other than AnmolDristi.
  Refuses a row that already uses one of these ids or names with different values.
  A matching row is left in place, so a second run inserts nothing.
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;

IF DB_NAME() <> N'AnmolDristi'
BEGIN
    THROW 50001, N'ITSM_LIVE_StatusPriority_20261215: refused — database must be AnmolDristi.', 1;
END;

IF NOT EXISTS (SELECT 1 FROM itsm.MST_Impact WHERE Id = 1 AND Code = N'Low' AND IsActive = 1)
   OR NOT EXISTS (SELECT 1 FROM itsm.MST_Impact WHERE Id = 2 AND Code = N'Medium' AND IsActive = 1)
   OR NOT EXISTS (SELECT 1 FROM itsm.MST_Impact WHERE Id = 3 AND Code = N'High' AND IsActive = 1)
   OR NOT EXISTS (SELECT 1 FROM itsm.MST_Urgency WHERE Id = 1 AND Code = N'Low' AND IsActive = 1)
   OR NOT EXISTS (SELECT 1 FROM itsm.MST_Urgency WHERE Id = 2 AND Code = N'Medium' AND IsActive = 1)
   OR NOT EXISTS (SELECT 1 FROM itsm.MST_Urgency WHERE Id = 3 AND Code = N'High' AND IsActive = 1)
BEGIN
    THROW 50001, N'ITSM_LIVE_StatusPriority_20261215: refused — Impact and Urgency Ids 1–3 must already be Low, Medium, and High.', 1;
END;

BEGIN TRANSACTION;

IF EXISTS (
    SELECT 1
    FROM itsm.MST_TicketStatus AS live
    WHERE (live.Id = 1 AND NOT (live.Name = N'New' AND live.IsTerminal = 0 AND live.IsActive = 1))
       OR (live.Id = 2 AND NOT (live.Name = N'Pending Approval' AND live.IsTerminal = 0 AND live.IsActive = 1))
       OR (live.Id = 3 AND NOT (live.Name = N'In Progress' AND live.IsTerminal = 0 AND live.IsActive = 1))
       OR (live.Id = 4 AND NOT (live.Name = N'Resolved' AND live.IsTerminal = 0 AND live.IsActive = 1))
       OR (live.Id = 5 AND NOT (live.Name = N'Closed' AND live.IsTerminal = 1 AND live.IsActive = 1))
       OR (live.Id = 6 AND NOT (live.Name = N'On Hold' AND live.IsTerminal = 0 AND live.IsActive = 1))
       OR (live.Id = 7 AND NOT (live.Name = N'Cancelled' AND live.IsTerminal = 1 AND live.IsActive = 1))
       OR (live.Id = 8 AND NOT (live.Name = N'Rejected' AND live.IsTerminal = 1 AND live.IsActive = 1))
       OR (live.Name IN (N'New', N'Pending Approval', N'In Progress', N'Resolved', N'Closed', N'On Hold', N'Cancelled', N'Rejected')
           AND live.Id NOT IN (1, 2, 3, 4, 5, 6, 7, 8))
)
BEGIN
    ROLLBACK TRANSACTION;
    THROW 50001, N'ITSM_LIVE_StatusPriority_20261215: refused — a ticket status already differs from the source names.', 1;
END;

IF EXISTS (
    SELECT 1
    FROM itsm.MST_Priority AS live
    WHERE (live.Id = 1 AND NOT (live.Code = N'P1' AND live.Name = N'P1 - Critical' AND live.SlaResolutionHours = 4 AND live.IsActive = 1))
       OR (live.Id = 2 AND NOT (live.Code = N'P2' AND live.Name = N'P2 - High' AND live.SlaResolutionHours = 8 AND live.IsActive = 1))
       OR (live.Id = 3 AND NOT (live.Code = N'P3' AND live.Name = N'P3 - Medium' AND live.SlaResolutionHours = 24 AND live.IsActive = 1))
       OR (live.Id = 4 AND NOT (live.Code = N'P4' AND live.Name = N'P4 - Low' AND live.SlaResolutionHours = 72 AND live.IsActive = 1))
       OR (live.Code IN (N'P1', N'P2', N'P3', N'P4') AND live.Id NOT IN (1, 2, 3, 4))
)
BEGIN
    ROLLBACK TRANSACTION;
    THROW 50001, N'ITSM_LIVE_StatusPriority_20261215: refused — a priority already differs from the source P1–P4 rows.', 1;
END;

SET IDENTITY_INSERT itsm.MST_TicketStatus ON;

INSERT INTO itsm.MST_TicketStatus (Id, Name, IsTerminal, IsActive)
SELECT v.Id, v.Name, v.IsTerminal, v.IsActive
FROM (VALUES
    (1, N'New', CAST(0 AS bit), CAST(1 AS bit)),
    (2, N'Pending Approval', CAST(0 AS bit), CAST(1 AS bit)),
    (3, N'In Progress', CAST(0 AS bit), CAST(1 AS bit)),
    (4, N'Resolved', CAST(0 AS bit), CAST(1 AS bit)),
    (5, N'Closed', CAST(1 AS bit), CAST(1 AS bit)),
    (6, N'On Hold', CAST(0 AS bit), CAST(1 AS bit)),
    (7, N'Cancelled', CAST(1 AS bit), CAST(1 AS bit)),
    (8, N'Rejected', CAST(1 AS bit), CAST(1 AS bit))
) AS v (Id, Name, IsTerminal, IsActive)
WHERE NOT EXISTS (
    SELECT 1 FROM itsm.MST_TicketStatus AS live WHERE live.Id = v.Id
);

SET IDENTITY_INSERT itsm.MST_TicketStatus OFF;

SET IDENTITY_INSERT itsm.MST_Priority ON;

INSERT INTO itsm.MST_Priority (Id, Code, Name, SlaResolutionHours, IsActive)
SELECT v.Id, v.Code, v.Name, v.SlaResolutionHours, v.IsActive
FROM (VALUES
    (1, N'P1', N'P1 - Critical', 4, CAST(1 AS bit)),
    (2, N'P2', N'P2 - High', 8, CAST(1 AS bit)),
    (3, N'P3', N'P3 - Medium', 24, CAST(1 AS bit)),
    (4, N'P4', N'P4 - Low', 72, CAST(1 AS bit))
) AS v (Id, Code, Name, SlaResolutionHours, IsActive)
WHERE NOT EXISTS (
    SELECT 1 FROM itsm.MST_Priority AS live WHERE live.Id = v.Id
);

SET IDENTITY_INSERT itsm.MST_Priority OFF;

DECLARE @Matrix TABLE (
    Id int NOT NULL,
    ImpactCode nvarchar(20) NOT NULL,
    UrgencyCode nvarchar(20) NOT NULL,
    PriorityCode nvarchar(20) NOT NULL
);

INSERT INTO @Matrix (Id, ImpactCode, UrgencyCode, PriorityCode)
VALUES
    (1, N'Low', N'Low', N'P4'),
    (2, N'Low', N'Medium', N'P3'),
    (3, N'Low', N'High', N'P3'),
    (4, N'Medium', N'Low', N'P3'),
    (5, N'Medium', N'Medium', N'P2'),
    (6, N'Medium', N'High', N'P2'),
    (7, N'High', N'Low', N'P3'),
    (8, N'High', N'Medium', N'P1'),
    (9, N'High', N'High', N'P1');

IF EXISTS (
    SELECT 1
    FROM itsm.MST_PriorityMatrix AS live
    INNER JOIN itsm.MST_Impact AS impact ON impact.Id = live.ImpactId
    INNER JOIN itsm.MST_Urgency AS urgency ON urgency.Id = live.UrgencyId
    INNER JOIN itsm.MST_Priority AS priority ON priority.Id = live.PriorityId
    INNER JOIN @Matrix AS wanted
        ON wanted.ImpactCode = impact.Code
       AND wanted.UrgencyCode = urgency.Code
    WHERE priority.Code <> wanted.PriorityCode
       OR live.Id <> wanted.Id
)
BEGIN
    ROLLBACK TRANSACTION;
    THROW 50001, N'ITSM_LIVE_StatusPriority_20261215: refused — an Impact and Urgency pair already points at a different priority.', 1;
END;

SET IDENTITY_INSERT itsm.MST_PriorityMatrix ON;

INSERT INTO itsm.MST_PriorityMatrix (Id, ImpactId, UrgencyId, PriorityId)
SELECT wanted.Id, impact.Id, urgency.Id, priority.Id
FROM @Matrix AS wanted
INNER JOIN itsm.MST_Impact AS impact ON impact.Code = wanted.ImpactCode
INNER JOIN itsm.MST_Urgency AS urgency ON urgency.Code = wanted.UrgencyCode
INNER JOIN itsm.MST_Priority AS priority ON priority.Code = wanted.PriorityCode
WHERE NOT EXISTS (
    SELECT 1
    FROM itsm.MST_PriorityMatrix AS live
    WHERE live.ImpactId = impact.Id
      AND live.UrgencyId = urgency.Id
);

SET IDENTITY_INSERT itsm.MST_PriorityMatrix OFF;

IF (SELECT COUNT(*) FROM itsm.MST_TicketStatus WHERE Id BETWEEN 1 AND 8) <> 8
   OR (SELECT COUNT(*) FROM itsm.MST_Priority WHERE Id BETWEEN 1 AND 4) <> 4
   OR (SELECT COUNT(*) FROM itsm.MST_PriorityMatrix WHERE Id BETWEEN 1 AND 9) <> 9
BEGIN
    ROLLBACK TRANSACTION;
    THROW 50001, N'ITSM_LIVE_StatusPriority_20261215: refused — status, priority, or matrix rows were not all present after insert.', 1;
END;

DECLARE @StatusMax int = (SELECT MAX(Id) FROM itsm.MST_TicketStatus);
DECLARE @PriorityMax int = (SELECT MAX(Id) FROM itsm.MST_Priority);
DECLARE @MatrixMax int = (SELECT MAX(Id) FROM itsm.MST_PriorityMatrix);

IF @StatusMax IS NOT NULL
    DBCC CHECKIDENT (N'itsm.MST_TicketStatus', RESEED, @StatusMax);

IF @PriorityMax IS NOT NULL
    DBCC CHECKIDENT (N'itsm.MST_Priority', RESEED, @PriorityMax);

IF @MatrixMax IS NOT NULL
    DBCC CHECKIDENT (N'itsm.MST_PriorityMatrix', RESEED, @MatrixMax);

COMMIT TRANSACTION;

SELECT N'Status' AS RecordSet, Id, Name AS Label, CASE WHEN IsTerminal = 1 THEN N'terminal' ELSE N'open' END AS Detail
FROM itsm.MST_TicketStatus
UNION ALL
SELECT N'Priority', Id, Name, CONCAT(N'queue ', SlaResolutionHours, N'h')
FROM itsm.MST_Priority
ORDER BY RecordSet, Id;

SELECT impact.Code AS Impact, urgency.Code AS Urgency, priority.Code AS Priority
FROM itsm.MST_PriorityMatrix AS matrix
INNER JOIN itsm.MST_Impact AS impact ON impact.Id = matrix.ImpactId
INNER JOIN itsm.MST_Urgency AS urgency ON urgency.Id = matrix.UrgencyId
INNER JOIN itsm.MST_Priority AS priority ON priority.Id = matrix.PriorityId
ORDER BY impact.Id, urgency.Id;
