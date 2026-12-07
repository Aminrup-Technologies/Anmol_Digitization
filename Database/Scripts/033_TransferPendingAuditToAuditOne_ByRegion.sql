/*
    Move pending monthly claims from auditor login Audit to AuditOne.

    This follows the regional rule used by ClaimAuditorRouting:
      East or South  -> stay on Audit
      any other region, or no region -> AuditOne

    Set @Year and @Month before running. The claim period is
    SalesApprovalRequest.YearNo / MonthNo.

    What moves
      SalesApprovalRequestApprover.ApproverLoginId, when that Auditor row
      is still Pending, still login Audit, and has not been actioned.
      SalesApprovalRequest.CurrentApproverLoginId, only when it is
      currently Audit.
      A claim still with its L1 manager keeps that manager. Only the
      auditor login stored for the later stage changes.
      ModifiedOn and ModifiedBy are not written.

    What does not move
      East and South.
      A region that matches both an East/South description and some other
      description. Those rows are listed and left unchanged.
      Returned, completed, or already actioned auditor rows.
      L1 and any other non-auditor approver row.
      Amounts, status, approver level, and approval history.

    COMMIT SWITCH
      0 = preview. The update runs inside a transaction and is rolled back.
      1 = commit. Set this only after the preview result sets are accepted.

    The first execution must leave @CommitChanges = 0.
    This file does not connect to a server and does not choose a database.
    Set @PermittedDatabase to the database already selected in the session.
*/
DECLARE @PermittedDatabase nvarchar(128) = NULL;
DECLARE @Year int = NULL;          -- claim year, for example 2026
DECLARE @Month int = NULL;         -- claim month, 1 through 12
DECLARE @CommitChanges bit = 0;

SET NOCOUNT ON;
SET XACT_ABORT ON;

IF @PermittedDatabase IS NULL OR NULLIF(LTRIM(RTRIM(@PermittedDatabase)), N'') IS NULL
    THROW 52020, 'Set @PermittedDatabase to the database already selected. No update was started.', 1;

IF DB_NAME() <> @PermittedDatabase
    THROW 52021, 'Connected database does not match @PermittedDatabase. No update was started.', 1;

IF @@TRANCOUNT <> 0
    THROW 52022, 'A transaction is already open. This script will not join or roll it back.', 1;

IF @Year IS NULL OR @Month IS NULL OR @Month < 1 OR @Month > 12
BEGIN
    SELECT
        N'SetYearAndMonth' AS ResultSetName,
        N'Set @Year and @Month, then execute again. No rows were read for update.' AS Message;
    RETURN;
END;

DECLARE @Work TABLE
(
    ApprovalRequestId int NOT NULL PRIMARY KEY,
    RequesterLoginId nvarchar(100) NOT NULL,
    YearNo int NOT NULL,
    MonthNo int NOT NULL,
    RequestStatus nvarchar(50) NOT NULL,
    CurrentApproverLoginId nvarchar(100) NULL,
    CurrentApproverLevel int NULL,
    RegionId int NULL,
    RegionMatchCount int NOT NULL,
    RegionDescription nvarchar(50) NULL,
    Disposition nvarchar(20) NOT NULL,
    AuditorRowId int NULL,
    AuditorLogin nvarchar(100) NULL,
    AuditorRole nvarchar(100) NULL,
    AuditorLevel int NULL,
    AuditorStatus nvarchar(50) NULL,
    AuditorActionBy nvarchar(100) NULL,
    AuditorActionDate datetime2 NULL,
    AuditorRemarks nvarchar(1000) NULL,
    ApproverRowCount int NOT NULL
);

INSERT INTO @Work
(
    ApprovalRequestId, RequesterLoginId, YearNo, MonthNo, RequestStatus,
    CurrentApproverLoginId, CurrentApproverLevel, RegionId, RegionMatchCount,
    RegionDescription, Disposition, AuditorRowId, AuditorLogin, AuditorRole,
    AuditorLevel, AuditorStatus, AuditorActionBy, AuditorActionDate,
    AuditorRemarks, ApproverRowCount
)
SELECT
    r.ApprovalRequestId,
    r.RequesterLoginId,
    r.YearNo,
    r.MonthNo,
    r.Status,
    r.CurrentApproverLoginId,
    r.CurrentApproverLevel,
    u.RegionId,
    ISNULL(region.MatchCount, 0),
    region.RegionDescription,
    CASE
        WHEN u.EmployeeCode IS NULL THEN N'Exclude'
        WHEN ISNULL(auditorRows.AuditorRows, 0) <> 1 THEN N'Exclude'
        WHEN ISNULL(a.ApproverLoginId, N'') <> N'Audit'
          OR ISNULL(a.Status, N'') <> N'Pending'
          OR a.ActionBy IS NOT NULL
          OR a.ActionDate IS NOT NULL THEN N'Exclude'
        WHEN ISNULL(region.EastSouthCount, 0) > 0
         AND ISNULL(region.EastSouthCount, 0) < ISNULL(region.NonBlankCount, 0) THEN N'Exclude'
        WHEN ISNULL(region.NonBlankCount, 0) > 0
         AND ISNULL(region.EastSouthCount, 0) = ISNULL(region.NonBlankCount, 0) THEN N'Keep'
        ELSE N'Transfer'
    END,
    a.ApprovalRequestApproverId,
    a.ApproverLoginId,
    a.ApproverRole,
    a.ApproverLevel,
    a.Status,
    a.ActionBy,
    a.ActionDate,
    a.Remarks,
    ISNULL(rows.ApproverRowCount, 0)
FROM dbo.SalesApprovalRequest r
LEFT JOIN dbo.MST_UserMaster u
    ON u.EmployeeCode = r.RequesterLoginId
OUTER APPLY
(
    SELECT TOP (1)
        a1.ApprovalRequestApproverId,
        a1.ApproverLoginId,
        a1.ApproverRole,
        a1.ApproverLevel,
        a1.Status,
        a1.ActionBy,
        a1.ActionDate,
        a1.Remarks
    FROM dbo.SalesApprovalRequestApprover a1
    WHERE a1.ApprovalRequestId = r.ApprovalRequestId
      AND a1.ApproverRole = N'Auditor'
    ORDER BY a1.ApprovalRequestApproverId
) a
OUTER APPLY
(
    SELECT COUNT(*) AS AuditorRows
    FROM dbo.SalesApprovalRequestApprover a2
    WHERE a2.ApprovalRequestId = r.ApprovalRequestId
      AND a2.ApproverRole = N'Auditor'
) auditorRows
OUTER APPLY
(
    SELECT COUNT(*) AS ApproverRowCount
    FROM dbo.SalesApprovalRequestApprover a3
    WHERE a3.ApprovalRequestId = r.ApprovalRequestId
) rows
OUTER APPLY
(
    SELECT
        COUNT(*) AS MatchCount,
        SUM(CASE
                WHEN NULLIF(LTRIM(RTRIM(reg.Region_Description)), N'') IS NULL THEN 0
                ELSE 1
            END) AS NonBlankCount,
        SUM(CASE
                WHEN UPPER(LTRIM(RTRIM(reg.Region_Description))) IN (N'EAST', N'SOUTH') THEN 1
                ELSE 0
            END) AS EastSouthCount,
        MAX(LTRIM(RTRIM(reg.Region_Description))) AS RegionDescription
    FROM dbo.MST_Region reg
    WHERE u.EmployeeCode IS NOT NULL
      AND u.RegionId IS NOT NULL
      AND reg.Region_ID = CONVERT(varchar(50), u.RegionId)
) region
WHERE r.YearNo = @Year
  AND r.MonthNo = @Month
  AND r.Status = N'Pending'
  AND ISNULL(auditorRows.AuditorRows, 0) >= 1
  AND UPPER(LTRIM(RTRIM(ISNULL(a.ApproverLoginId, N'')))) = N'AUDIT';

DECLARE @Target TABLE
(
    ApprovalRequestId int NOT NULL PRIMARY KEY
);

INSERT INTO @Target (ApprovalRequestId)
SELECT ApprovalRequestId
FROM @Work
WHERE Disposition = N'Transfer';

DECLARE @Failure TABLE
(
    ApprovalRequestId int NULL,
    Reason nvarchar(300) NOT NULL
);

IF NOT EXISTS (
    SELECT 1
    FROM dbo.MST_UserMaster
    WHERE EmployeeCode = N'Audit'
      AND EmployeeStatus = N'Active'
)
    INSERT INTO @Failure (ApprovalRequestId, Reason)
    VALUES (NULL, N'Audit is missing or not Active.');

IF NOT EXISTS (
    SELECT 1
    FROM dbo.MST_UserMaster
    WHERE EmployeeCode = N'AuditOne'
      AND EmployeeStatus = N'Active'
)
    INSERT INTO @Failure (ApprovalRequestId, Reason)
    VALUES (NULL, N'AuditOne is missing or not Active.');

IF NOT EXISTS (
    SELECT 1
    FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.SalesApprovalRequestApprover')
      AND name = N'UX_SAR_Auditor_Once'
      AND is_unique = 1
      AND has_filter = 1
)
    INSERT INTO @Failure (ApprovalRequestId, Reason)
    VALUES (NULL, N'Unique filtered index UX_SAR_Auditor_Once was not found.');

INSERT INTO @Failure (ApprovalRequestId, Reason)
SELECT w.ApprovalRequestId, N'Transfer row is not an unactioned Pending Audit auditor row.'
FROM @Work w
WHERE w.Disposition = N'Transfer'
  AND (
        w.AuditorRowId IS NULL
        OR w.AuditorLogin <> N'Audit'
        OR w.AuditorStatus <> N'Pending'
        OR w.AuditorActionBy IS NOT NULL
        OR w.AuditorActionDate IS NOT NULL
        OR w.RequestStatus <> N'Pending'
      );

SELECT
    N'Session' AS ResultSetName,
    @@SERVERNAME AS ServerName,
    DB_NAME() AS DatabaseName,
    @PermittedDatabase AS PermittedDatabase,
    SYSDATETIMEOFFSET() AS SessionTime,
    @Year AS ClaimYear,
    @Month AS ClaimMonth,
    @CommitChanges AS CommitChanges;

SELECT
    N'Accounts' AS ResultSetName,
    EmployeeCode,
    Id,
    EmployeeName,
    EmployeeStatus
FROM dbo.MST_UserMaster
WHERE EmployeeCode IN (N'Audit', N'AuditOne')
ORDER BY EmployeeCode;

SELECT
    N'Summary' AS ResultSetName,
    (SELECT COUNT(*) FROM @Work) AS PendingWithAuditAuditor,
    (SELECT COUNT(*) FROM @Work WHERE Disposition = N'Transfer') AS ToAuditOne,
    (SELECT COUNT(*) FROM @Work WHERE Disposition = N'Keep') AS StayOnAudit,
    (SELECT COUNT(*) FROM @Work WHERE Disposition = N'Exclude') AS Excluded,
    (SELECT COUNT(*) FROM @Work WHERE Disposition = N'Transfer' AND UPPER(LTRIM(RTRIM(ISNULL(CurrentApproverLoginId, N'')))) = N'AUDIT') AS QueueMovesWithAuditor;

SELECT
    N'Transfer' AS ResultSetName,
    w.ApprovalRequestId,
    w.RequesterLoginId,
    w.RegionId,
    w.RegionDescription,
    w.CurrentApproverLoginId,
    w.CurrentApproverLevel,
    CASE
        WHEN UPPER(LTRIM(RTRIM(ISNULL(w.CurrentApproverLoginId, N'')))) = N'AUDIT' THEN N'AuditOne'
        ELSE w.CurrentApproverLoginId
    END AS CurrentApproverAfter,
    w.AuditorRowId,
    w.AuditorLogin AS AuditorLoginBefore,
    N'AuditOne' AS AuditorLoginAfter,
    w.AuditorLevel
FROM @Work w
WHERE w.Disposition = N'Transfer'
ORDER BY w.ApprovalRequestId;

SELECT
    N'StayOnAudit' AS ResultSetName,
    w.ApprovalRequestId,
    w.RequesterLoginId,
    w.RegionId,
    w.RegionDescription,
    w.CurrentApproverLoginId,
    w.CurrentApproverLevel,
    w.AuditorLogin
FROM @Work w
WHERE w.Disposition = N'Keep'
ORDER BY w.ApprovalRequestId;

SELECT
    N'Excluded' AS ResultSetName,
    w.ApprovalRequestId,
    w.RequesterLoginId,
    w.RegionId,
    w.RegionDescription,
    w.CurrentApproverLoginId,
    w.AuditorLogin,
    w.AuditorStatus,
    w.AuditorActionBy,
    CASE
        WHEN NOT EXISTS (
            SELECT 1 FROM dbo.MST_UserMaster u WHERE u.EmployeeCode = w.RequesterLoginId
        ) THEN N'Requester is missing from MST_UserMaster.'
        WHEN (
            SELECT COUNT(*)
            FROM dbo.SalesApprovalRequestApprover a
            WHERE a.ApprovalRequestId = w.ApprovalRequestId
              AND a.ApproverRole = N'Auditor'
        ) <> 1 THEN N'Auditor row count is not exactly one.'
        WHEN ISNULL(w.RegionMatchCount, 0) > 0
         AND EXISTS (
            SELECT 1
            FROM dbo.MST_UserMaster u
            INNER JOIN dbo.MST_Region reg
                ON reg.Region_ID = CONVERT(varchar(50), u.RegionId)
            WHERE u.EmployeeCode = w.RequesterLoginId
         )
         AND EXISTS (
            SELECT 1
            FROM dbo.MST_UserMaster u
            INNER JOIN dbo.MST_Region reg
                ON reg.Region_ID = CONVERT(varchar(50), u.RegionId)
            WHERE u.EmployeeCode = w.RequesterLoginId
              AND UPPER(LTRIM(RTRIM(reg.Region_Description))) IN (N'EAST', N'SOUTH')
         )
         AND EXISTS (
            SELECT 1
            FROM dbo.MST_UserMaster u
            INNER JOIN dbo.MST_Region reg
                ON reg.Region_ID = CONVERT(varchar(50), u.RegionId)
            WHERE u.EmployeeCode = w.RequesterLoginId
              AND NULLIF(LTRIM(RTRIM(reg.Region_Description)), N'') IS NOT NULL
              AND UPPER(LTRIM(RTRIM(reg.Region_Description))) NOT IN (N'EAST', N'SOUTH')
         ) THEN N'Region descriptions disagree. Left unchanged.'
        ELSE N'Auditor row is not an unactioned Pending Audit row.'
    END AS Reason
FROM @Work w
WHERE w.Disposition = N'Exclude'
ORDER BY w.ApprovalRequestId;

SELECT
    N'EligibilityFailures' AS ResultSetName,
    f.ApprovalRequestId,
    f.Reason
FROM @Failure f
ORDER BY f.ApprovalRequestId, f.Reason;

IF EXISTS (SELECT 1 FROM @Failure)
    THROW 52010, 'Eligibility failed. No transaction was started.', 1;

IF NOT EXISTS (SELECT 1 FROM @Target)
BEGIN
    SELECT
        N'NothingToTransfer' AS ResultSetName,
        @Year AS ClaimYear,
        @Month AS ClaimMonth,
        N'No pending Audit claims in this month qualify for AuditOne.' AS Message;
    RETURN;
END;

BEGIN TRY
    BEGIN TRANSACTION;

    DECLARE @ExpectedAuditor int = (SELECT COUNT(*) FROM @Target);
    DECLARE @ExpectedQueue int = (
        SELECT COUNT(*)
        FROM @Work w
        INNER JOIN @Target t ON t.ApprovalRequestId = w.ApprovalRequestId
        WHERE UPPER(LTRIM(RTRIM(ISNULL(w.CurrentApproverLoginId, N'')))) = N'AUDIT'
    );

    DECLARE @LockedHeader TABLE
    (
        ApprovalRequestId int NOT NULL PRIMARY KEY,
        CurrentApproverLoginId nvarchar(100) NULL,
        CurrentApproverLevel int NULL,
        RequestStatus nvarchar(50) NOT NULL
    );

    INSERT INTO @LockedHeader
    SELECT
        r.ApprovalRequestId,
        r.CurrentApproverLoginId,
        r.CurrentApproverLevel,
        r.Status
    FROM dbo.SalesApprovalRequest r WITH (UPDLOCK, HOLDLOCK)
    INNER JOIN @Target t
        ON t.ApprovalRequestId = r.ApprovalRequestId;

    IF (SELECT COUNT(*) FROM @LockedHeader) <> @ExpectedAuditor
       OR EXISTS (
            SELECT w.ApprovalRequestId, w.CurrentApproverLoginId, w.CurrentApproverLevel, w.RequestStatus
            FROM @Work w
            INNER JOIN @Target t ON t.ApprovalRequestId = w.ApprovalRequestId
            EXCEPT
            SELECT h.ApprovalRequestId, h.CurrentApproverLoginId, h.CurrentApproverLevel, h.RequestStatus
            FROM @LockedHeader h
          )
        THROW 52011, 'Locked headers no longer match the preview. No update was applied.', 1;

    DECLARE @BeforeOther TABLE
    (
        ApprovalRequestApproverId int NOT NULL PRIMARY KEY,
        ApprovalRequestId int NOT NULL,
        ApproverLoginId nvarchar(100) NULL,
        ApproverRole nvarchar(100) NULL,
        ApproverLevel int NULL,
        Status nvarchar(50) NOT NULL,
        ActionBy nvarchar(100) NULL,
        ActionDate datetime2 NULL,
        Remarks nvarchar(1000) NULL
    );

    INSERT INTO @BeforeOther
    (
        ApprovalRequestApproverId, ApprovalRequestId, ApproverLoginId, ApproverRole,
        ApproverLevel, Status, ActionBy, ActionDate, Remarks
    )
    SELECT
        a.ApprovalRequestApproverId,
        a.ApprovalRequestId,
        a.ApproverLoginId,
        a.ApproverRole,
        a.ApproverLevel,
        a.Status,
        a.ActionBy,
        a.ActionDate,
        a.Remarks
    FROM dbo.SalesApprovalRequestApprover a WITH (UPDLOCK, HOLDLOCK)
    INNER JOIN @Target t
        ON t.ApprovalRequestId = a.ApprovalRequestId
    WHERE a.ApproverRole <> N'Auditor';

    DECLARE @LockedAuditor TABLE
    (
        ApprovalRequestApproverId int NOT NULL PRIMARY KEY,
        ApprovalRequestId int NOT NULL,
        ApproverLoginId nvarchar(100) NULL,
        ApproverRole nvarchar(100) NULL,
        ApproverLevel int NULL,
        Status nvarchar(50) NOT NULL,
        ActionBy nvarchar(100) NULL,
        ActionDate datetime2 NULL,
        Remarks nvarchar(1000) NULL,
        ModifiedOn datetime2 NULL,
        ModifiedBy nvarchar(100) NULL
    );

    INSERT INTO @LockedAuditor
    (
        ApprovalRequestApproverId, ApprovalRequestId, ApproverLoginId, ApproverRole,
        ApproverLevel, Status, ActionBy, ActionDate, Remarks, ModifiedOn, ModifiedBy
    )
    SELECT
        a.ApprovalRequestApproverId,
        a.ApprovalRequestId,
        a.ApproverLoginId,
        a.ApproverRole,
        a.ApproverLevel,
        a.Status,
        a.ActionBy,
        a.ActionDate,
        a.Remarks,
        a.ModifiedOn,
        a.ModifiedBy
    FROM dbo.SalesApprovalRequestApprover a WITH (UPDLOCK, HOLDLOCK)
    INNER JOIN @Work w
        ON w.AuditorRowId = a.ApprovalRequestApproverId
       AND w.ApprovalRequestId = a.ApprovalRequestId
    INNER JOIN @Target t
        ON t.ApprovalRequestId = w.ApprovalRequestId
    WHERE a.ApproverRole = N'Auditor';

    IF (SELECT COUNT(*) FROM @LockedAuditor) <> @ExpectedAuditor
       OR EXISTS (
            SELECT w.AuditorRowId, w.ApprovalRequestId, w.AuditorLogin, w.AuditorRole, w.AuditorLevel, w.AuditorStatus, w.AuditorActionBy, w.AuditorActionDate, w.AuditorRemarks
            FROM @Work w
            INNER JOIN @Target t ON t.ApprovalRequestId = w.ApprovalRequestId
            EXCEPT
            SELECT la.ApprovalRequestApproverId, la.ApprovalRequestId, la.ApproverLoginId, la.ApproverRole, la.ApproverLevel, la.Status, la.ActionBy, la.ActionDate, la.Remarks
            FROM @LockedAuditor la
          )
        THROW 52023, 'Locked Auditor rows no longer match the preview. No update was applied.', 1;

    SELECT
        N'BeforeSnapshotInsideTransaction' AS ResultSetName,
        h.ApprovalRequestId,
        w.RequesterLoginId,
        h.RequestStatus,
        h.CurrentApproverLoginId,
        h.CurrentApproverLevel,
        la.ApprovalRequestApproverId AS AuditorRowId,
        la.ApproverLoginId AS AuditorLogin,
        la.ApproverLevel AS AuditorLevel,
        la.Status AS AuditorStatus,
        la.ActionBy AS AuditorActionBy,
        la.ActionDate AS AuditorActionDate,
        la.ModifiedOn,
        la.ModifiedBy
    FROM @LockedHeader h
    INNER JOIN @LockedAuditor la
        ON la.ApprovalRequestId = h.ApprovalRequestId
    INNER JOIN @Work w
        ON w.ApprovalRequestId = h.ApprovalRequestId;

    DECLARE @AuditorUpdates int;

    UPDATE a
       SET a.ApproverLoginId = N'AuditOne'
    FROM dbo.SalesApprovalRequestApprover a
    INNER JOIN @Work w
        ON w.AuditorRowId = a.ApprovalRequestApproverId
       AND w.ApprovalRequestId = a.ApprovalRequestId
    INNER JOIN @Target t
        ON t.ApprovalRequestId = w.ApprovalRequestId
    WHERE a.ApproverRole = N'Auditor'
      AND a.ApproverLoginId = N'Audit'
      AND a.Status = N'Pending'
      AND a.ActionBy IS NULL
      AND a.ActionDate IS NULL;

    SET @AuditorUpdates = @@ROWCOUNT;

    DECLARE @QueueUpdates int;

    UPDATE r
       SET r.CurrentApproverLoginId = N'AuditOne'
    FROM dbo.SalesApprovalRequest r
    INNER JOIN @LockedHeader h
        ON h.ApprovalRequestId = r.ApprovalRequestId
    WHERE UPPER(LTRIM(RTRIM(ISNULL(h.CurrentApproverLoginId, N'')))) = N'AUDIT'
      AND r.Status = N'Pending'
      AND UPPER(LTRIM(RTRIM(ISNULL(r.CurrentApproverLoginId, N'')))) = N'AUDIT';

    SET @QueueUpdates = @@ROWCOUNT;

    IF @AuditorUpdates <> @ExpectedAuditor OR @QueueUpdates <> @ExpectedQueue
    BEGIN
        SELECT
            N'UpdateCounts' AS ResultSetName,
            @AuditorUpdates AS AuditorLoginUpdates,
            @ExpectedAuditor AS ExpectedAuditorLoginUpdates,
            @QueueUpdates AS QueueOwnerUpdates,
            @ExpectedQueue AS ExpectedQueueOwnerUpdates;
        THROW 52012, 'Update counts did not match the preview.', 1;
    END;

    IF EXISTS (
        SELECT h.ApprovalRequestId
        FROM @LockedHeader h
        INNER JOIN dbo.SalesApprovalRequest r
            ON r.ApprovalRequestId = h.ApprovalRequestId
        WHERE UPPER(LTRIM(RTRIM(ISNULL(h.CurrentApproverLoginId, N'')))) <> N'AUDIT'
          AND (
                ISNULL(r.CurrentApproverLoginId, N'') <> ISNULL(h.CurrentApproverLoginId, N'')
                OR ISNULL(r.CurrentApproverLevel, -1) <> ISNULL(h.CurrentApproverLevel, -1)
                OR r.Status <> h.RequestStatus
              )
    )
        THROW 52013, 'A header that is not currently with Audit changed.', 1;

    IF EXISTS (
        SELECT h.ApprovalRequestId
        FROM @LockedHeader h
        INNER JOIN dbo.SalesApprovalRequest r
            ON r.ApprovalRequestId = h.ApprovalRequestId
        WHERE UPPER(LTRIM(RTRIM(ISNULL(h.CurrentApproverLoginId, N'')))) = N'AUDIT'
          AND (
                r.CurrentApproverLoginId <> N'AuditOne'
                OR ISNULL(r.CurrentApproverLevel, -1) <> ISNULL(h.CurrentApproverLevel, -1)
                OR r.Status <> N'Pending'
              )
    )
        THROW 52014, 'A claim currently with Audit did not move to AuditOne at the same level.', 1;

    IF EXISTS (
        SELECT w.ApprovalRequestId
        FROM @Work w
        INNER JOIN @Target t
            ON t.ApprovalRequestId = w.ApprovalRequestId
        INNER JOIN dbo.SalesApprovalRequestApprover a
            ON a.ApprovalRequestApproverId = w.AuditorRowId
        WHERE a.ApproverLoginId <> N'AuditOne'
           OR ISNULL(a.ApproverRole, N'') <> ISNULL(w.AuditorRole, N'')
           OR ISNULL(a.ApproverLevel, -1) <> ISNULL(w.AuditorLevel, -1)
           OR a.Status <> w.AuditorStatus
           OR ISNULL(a.ActionBy, N'') <> ISNULL(w.AuditorActionBy, N'')
           OR ISNULL(a.ActionDate, CONVERT(datetime2, '19000101', 112)) <> ISNULL(w.AuditorActionDate, CONVERT(datetime2, '19000101', 112))
           OR ISNULL(a.Remarks, N'') <> ISNULL(w.AuditorRemarks, N'')
    )
        THROW 52015, 'An Auditor row changed a field other than ApproverLoginId.', 1;

    IF EXISTS (
        SELECT b.ApprovalRequestApproverId, b.ApprovalRequestId, b.ApproverLoginId, b.ApproverRole, b.ApproverLevel, b.Status, b.ActionBy, b.ActionDate, b.Remarks
        FROM @BeforeOther b
        EXCEPT
        SELECT a.ApprovalRequestApproverId, a.ApprovalRequestId, a.ApproverLoginId, a.ApproverRole, a.ApproverLevel, a.Status, a.ActionBy, a.ActionDate, a.Remarks
        FROM dbo.SalesApprovalRequestApprover a
        INNER JOIN @Target t
            ON t.ApprovalRequestId = a.ApprovalRequestId
        WHERE a.ApproverRole <> N'Auditor'
    )
    OR EXISTS (
        SELECT a.ApprovalRequestApproverId
        FROM dbo.SalesApprovalRequestApprover a
        INNER JOIN @Target t
            ON t.ApprovalRequestId = a.ApprovalRequestId
        WHERE a.ApproverRole <> N'Auditor'
        EXCEPT
        SELECT b.ApprovalRequestApproverId
        FROM @BeforeOther b
    )
        THROW 52016, 'A non-auditor approver row changed.', 1;

    SELECT
        N'AfterSnapshotInsideTransaction' AS ResultSetName,
        r.ApprovalRequestId,
        r.RequesterLoginId,
        r.Status AS RequestStatus,
        r.CurrentApproverLoginId,
        r.CurrentApproverLevel,
        a.ApprovalRequestApproverId AS AuditorRowId,
        a.ApproverLoginId AS AuditorLogin,
        a.ApproverLevel AS AuditorLevel,
        a.Status AS AuditorStatus,
        a.ModifiedBy,
        a.ModifiedOn
    FROM dbo.SalesApprovalRequest r
    INNER JOIN dbo.SalesApprovalRequestApprover a
        ON a.ApprovalRequestId = r.ApprovalRequestId
       AND a.ApproverRole = N'Auditor'
    INNER JOIN @Target t
        ON t.ApprovalRequestId = r.ApprovalRequestId
    ORDER BY r.ApprovalRequestId;

    SELECT
        N'ValidationOutcome' AS ResultSetName,
        @AuditorUpdates AS AuditorLoginUpdates,
        @QueueUpdates AS QueueOwnerUpdates,
        CASE
            WHEN @CommitChanges = 1 THEN N'Assertions passed. Commit requested.'
            ELSE N'Assertions passed. Preview will roll back.'
        END AS ValidationMessage;

    IF @CommitChanges = 1
    BEGIN
        COMMIT TRANSACTION;
        PRINT N'COMMITTED. Pending regional auditor logins were saved.';
    END
    ELSE
    BEGIN
        ROLLBACK TRANSACTION;
        PRINT N'ROLLED BACK (preview). Set @CommitChanges = 1 only after reviewing these result sets.';
    END
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;
    THROW;
END CATCH;

SELECT
    N'TransactionOutcome' AS ResultSetName,
    CASE
        WHEN @CommitChanges = 1 THEN N'COMMITTED'
        ELSE N'ROLLED BACK (preview)'
    END AS TransactionOutcome,
    @CommitChanges AS CommitChanges,
    @@TRANCOUNT AS OpenTransactions;

SELECT
    N'PostTransactionState' AS ResultSetName,
    r.ApprovalRequestId,
    r.Status AS RequestStatus,
    r.CurrentApproverLoginId,
    r.CurrentApproverLevel,
    a.ApproverLoginId AS AuditorLogin,
    a.Status AS AuditorStatus,
    a.ModifiedBy,
    a.ModifiedOn
FROM dbo.SalesApprovalRequest r
INNER JOIN dbo.SalesApprovalRequestApprover a
    ON a.ApprovalRequestId = r.ApprovalRequestId
   AND a.ApproverRole = N'Auditor'
INNER JOIN @Target t
    ON t.ApprovalRequestId = r.ApprovalRequestId
ORDER BY r.ApprovalRequestId;
