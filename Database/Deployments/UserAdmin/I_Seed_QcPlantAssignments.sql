/*
    I_Seed_QcPlantAssignments.sql

    Purpose : Give every active QA/QC inspector an explicit plant assignment built
              from the plants they actually reported for, so QC pages keep
              preselecting the right plant after the HR plant ids changed (the
              MST_UserMaster.PlantId -> MST_Plant.SAP_Code bridge no longer matches
              for most inspectors). Administrators can change or clear a seeded
              assignment on EditEmployee.aspx (Profile tab, Plant Name).
    Source  : dbo.TRN_qcinspector rows submitted in the last @LookbackDays days
              (PlantName holds MST_PlantDetails.plant_id as text).
    Rollout : Staged - UAT (AnmolDristiDev) first, followed by LIVE (AnmolDristi)
              after UAT verification and owner sign-off.
              Requires C_Apply_UserQcPlants.sql. Rollback: J_Rollback_QcPlantSeed.sql.
              Guards below restrict execution to AnmolDristiDev or AnmolDristi and
              do NOT grant permission to execute on their own.

    Rows written (and nothing else):
      dbo.USR_QcPlantScope    one row per seeded employee: AllPlants = 0,
                              DefaultPlantId = the plant with the most reports
                              (ties: latest report, then lowest plant id),
                              UpdatedBy = 'SEED-QC-HISTORY'
      dbo.USR_QcPlantAccess   every plant the employee reported for

    Scope limits enforced below:
      - returns before any catalog read while @Execute is not 1;
      - returns without COMMIT or ROLLBACK when a caller transaction is open;
      - aborts unless DB_NAME() is AnmolDristiDev (UAT) or AnmolDristi (LIVE);
      - aborts unless both assignment tables exist with the columns C creates;
      - only employees with EmployeeStatus 'Active' and a unique EmployeeCode;
      - skips employees of the Dankuni branches (BranchId 1961, 2052): the automatic
        Dankuni branch rule already gives them the six Dankuni plants, and a seeded
        assignment would override it;
      - only plant ids that exist in dbo.MST_PlantDetails (inactive plants included,
        because inspectors still report for them);
      - skips every employee who already has a dbo.USR_QcPlantScope row, so an
        administrator's assignment (or an earlier seed) is never overwritten;
      - touches no other table; all work runs in one transaction and rolls back
        if the post-check fails.

    Execution: DISABLED by default (@Execute = 0).
    Status   : PREPARED - not executed by the authoring session.
*/

SET NOCOUNT ON;
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET XACT_ABORT ON;

DECLARE @Execute bit = 0;
DECLARE @LookbackDays int = 90;

DECLARE @SeedMarker varchar(50) = 'SEED-QC-HISTORY';

IF @Execute <> 1
BEGIN
    PRINT N'NOT RUN | @Execute is 0. No QA/QC plant assignment was seeded.';
    RETURN;
END;

IF @@TRANCOUNT <> 0
BEGIN
    PRINT N'ABORT 59790: @@TRANCOUNT is not 0. Start with no open transaction. Nothing was seeded.';
    RETURN;
END;

DECLARE @Db sysname = DB_NAME();

IF @Db NOT IN (N'AnmolDristiDev', N'AnmolDristi')
    THROW 59791, N'ABORT: connected database must be AnmolDristiDev (UAT) or AnmolDristi (LIVE). Nothing seeded.', 1;

IF OBJECT_ID(N'dbo.USR_QcPlantScope', N'U') IS NULL
   OR OBJECT_ID(N'dbo.USR_QcPlantAccess', N'U') IS NULL
   OR (SELECT COUNT(*) FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.USR_QcPlantScope')) <> 7
   OR (SELECT COUNT(*) FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.USR_QcPlantAccess')) <> 4
    THROW 59792, N'ABORT: run C_Apply_UserQcPlants.sql first (assignment tables missing or different). Nothing seeded.', 1;

IF @LookbackDays IS NULL OR @LookbackDays < 1 OR @LookbackDays > 730
    THROW 59793, N'ABORT: @LookbackDays must be between 1 and 730. Nothing seeded.', 1;

DECLARE @Since date = DATEADD(DAY, -@LookbackDays, CAST(GETDATE() AS date));

IF OBJECT_ID(N'tempdb..#SeedPairs') IS NOT NULL DROP TABLE #SeedPairs;

SELECT  u.Id            AS UserId,
        u.EmployeeCode,
        x.PlantId,
        x.Reports,
        x.LastReport,
        ROW_NUMBER() OVER (PARTITION BY u.Id
                           ORDER BY x.Reports DESC, x.LastReport DESC, x.PlantId ASC) AS PlantRank
INTO    #SeedPairs
FROM (
        SELECT  q.SubmittedByEmployeeCode         AS EmployeeCode,
                TRY_CONVERT(int, q.PlantName)     AS PlantId,
                COUNT(*)                          AS Reports,
                MAX(q.SubmittedDate)              AS LastReport
        FROM    dbo.TRN_qcinspector q
        WHERE   q.SubmittedDate >= @Since
          AND   ISNULL(q.DeleteMode, 0) = 0
          AND   NULLIF(LTRIM(RTRIM(q.SubmittedByEmployeeCode)), '') IS NOT NULL
          AND   TRY_CONVERT(int, q.PlantName) IS NOT NULL
        GROUP BY q.SubmittedByEmployeeCode, TRY_CONVERT(int, q.PlantName)
     ) x
JOIN    dbo.MST_UserMaster u ON u.EmployeeCode = x.EmployeeCode
WHERE   u.EmployeeStatus = 'Active'
  AND   ISNULL(TRY_CONVERT(int, u.BranchId), 0) NOT IN (1961, 2052)
  AND   (SELECT COUNT(*) FROM dbo.MST_UserMaster u2 WHERE u2.EmployeeCode = u.EmployeeCode) = 1
  AND   EXISTS (SELECT 1 FROM dbo.MST_PlantDetails d WHERE d.plant_id = x.PlantId)
  AND   NOT EXISTS (SELECT 1 FROM dbo.USR_QcPlantScope s WHERE s.UserId = u.Id);

DECLARE @ExpectedUsers int = (SELECT COUNT(DISTINCT UserId) FROM #SeedPairs);
DECLARE @ExpectedPlants int = (SELECT COUNT(*) FROM #SeedPairs);
DECLARE @SkippedExisting int = (
    SELECT COUNT(DISTINCT u.Id)
    FROM dbo.TRN_qcinspector q
    JOIN dbo.MST_UserMaster u ON u.EmployeeCode = q.SubmittedByEmployeeCode
    JOIN dbo.USR_QcPlantScope s ON s.UserId = u.Id
    WHERE q.SubmittedDate >= @Since AND ISNULL(q.DeleteMode, 0) = 0);

IF @ExpectedUsers = 0
BEGIN
    PRINT N'NOTHING TO SEED | no active reporter without an assignment since '
        + CONVERT(nvarchar(10), @Since, 120) + N' in ' + @Db + N'. '
        + CAST(@SkippedExisting AS nvarchar(10)) + N' reporter(s) already have an assignment.';
    RETURN;
END;

BEGIN TRY
    BEGIN TRAN;

    INSERT INTO dbo.USR_QcPlantScope (UserId, EmployeeCode, AllPlants, DefaultPlantId, UpdatedBy, UpdatedByName, UpdatedOn)
    SELECT  p.UserId, p.EmployeeCode, 0, p.PlantId, @SeedMarker,
            N'Seeded from QC reports since ' + CONVERT(nvarchar(10), @Since, 120),
            GETDATE()
    FROM    #SeedPairs p
    WHERE   p.PlantRank = 1;

    INSERT INTO dbo.USR_QcPlantAccess (UserId, PlantId, AssignedBy, AssignedOn)
    SELECT  p.UserId, p.PlantId, @SeedMarker, GETDATE()
    FROM    #SeedPairs p;

    /* ---- Post-check ---- */
    IF (SELECT COUNT(*) FROM dbo.USR_QcPlantScope s
         WHERE s.UpdatedBy = @SeedMarker
           AND EXISTS (SELECT 1 FROM #SeedPairs p WHERE p.UserId = s.UserId)) <> @ExpectedUsers
       OR (SELECT COUNT(*) FROM dbo.USR_QcPlantAccess a
            WHERE a.AssignedBy = @SeedMarker
              AND EXISTS (SELECT 1 FROM #SeedPairs p WHERE p.UserId = a.UserId AND p.PlantId = a.PlantId)) <> @ExpectedPlants
       OR EXISTS (SELECT 1 FROM dbo.USR_QcPlantScope s
                   WHERE s.UpdatedBy = @SeedMarker
                     AND NOT EXISTS (SELECT 1 FROM dbo.USR_QcPlantAccess a
                                      WHERE a.UserId = s.UserId AND a.PlantId = s.DefaultPlantId))
    BEGIN
        ROLLBACK TRAN;
        THROW 59794, N'ABORT: QA/QC plant seed post-check failed. Transaction rolled back.', 1;
    END;

    COMMIT TRAN;

    PRINT N'COMMITTED | seeded ' + CAST(@ExpectedUsers AS nvarchar(10)) + N' employee(s) with '
        + CAST(@ExpectedPlants AS nvarchar(10)) + N' plant row(s) from QC reports since '
        + CONVERT(nvarchar(10), @Since, 120) + N' in ' + @Db + N'. '
        + CAST(@SkippedExisting AS nvarchar(10)) + N' reporter(s) with an existing assignment were left unchanged.';

    SELECT  p.EmployeeCode, p.PlantId, d.plant_name, p.Reports, p.LastReport,
            CASE WHEN p.PlantRank = 1 THEN 'Default' ELSE '' END AS Seeded
    FROM    #SeedPairs p
    OUTER APPLY (SELECT TOP (1) pd.plant_name FROM dbo.MST_PlantDetails pd WHERE pd.plant_id = p.PlantId ORDER BY pd.id) d
    ORDER BY p.EmployeeCode, p.PlantRank;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRAN;
    THROW;
END CATCH;
