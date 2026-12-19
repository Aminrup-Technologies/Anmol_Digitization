/*
    G_Apply_PlantSapMapping.sql

    Purpose : Load MST_Plant.SAP_Code for the HR plant ids in the Super Employee
              dump, so the HR plant -> SAP code -> MST_PlantDetails bridge used by
              plant auto-select (and shown on EditEmployee.aspx) links again.
              The HRMS import (usp_HSE_SynchronizeMasters) inserts and renames
              MST_Plant rows but never writes SAP_Code, so the code is maintained
              here and afterwards on add_plants.aspx.
    Source  : Super Employee dump, non-duplicate PlantID_ID -> SAP plant pairs
              (17 pairs; PlantID_ID 0 / blank excluded).
    Rollout : Staged - UAT (AnmolDristiDev) first, followed by LIVE (AnmolDristi)
              after UAT verification and owner sign-off.
              Rollback: H_Rollback_PlantSapMapping.sql with the Ids this script prints.
              Guards below restrict execution to AnmolDristiDev or AnmolDristi and
              do NOT grant permission to execute on their own.

    Rows written (and nothing else): dbo.MST_Plant.SAP_Code, only where it IS NULL.

    Scope limits enforced below:
      - returns before any catalog read while @Execute is not 1;
      - returns without COMMIT or ROLLBACK when a caller transaction is open;
      - aborts unless DB_NAME() is AnmolDristiDev (UAT) or AnmolDristi (LIVE);
      - aborts, changing nothing, when any mapped row holds a DIFFERENT SAP code
        (an owner must decide which code is right);
      - skips a PlantID_ID with no row or with more than one row (e.g. LIVE 3274,
        UAT 3277) - fix the duplicate first, then re-run;
      - skips rows that already hold the mapped code (idempotent re-run);
      - maps SAP codes that have no MST_PlantDetails row too (they link once that
        plant is added) and lists them;
      - all work runs in one transaction and rolls back if the post-check fails.

    Execution: DISABLED by default (@Execute = 0).
    Status   : PREPARED - not executed by the authoring session.
*/

SET NOCOUNT ON;
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET XACT_ABORT ON;

DECLARE @Execute bit = 0;

IF @Execute <> 1
BEGIN
    PRINT N'NOT RUN | @Execute is 0. No SAP code was written.';
    RETURN;
END;

IF @@TRANCOUNT <> 0
BEGIN
    PRINT N'ABORT 59740: @@TRANCOUNT is not 0. Start with no open transaction. No SAP code was written.';
    RETURN;
END;

DECLARE @Db sysname = DB_NAME();

IF @Db NOT IN (N'AnmolDristiDev', N'AnmolDristi')
    THROW 59741, N'ABORT: connected database must be AnmolDristiDev (UAT) or AnmolDristi (LIVE). No SAP code written.', 1;

DECLARE @Map TABLE (PlantID_ID varchar(50) NOT NULL PRIMARY KEY, SapCode int NOT NULL);
INSERT INTO @Map (PlantID_ID, SapCode) VALUES
    ('3269', 7521), ('1791', 7511), ('3270', 7500), ('1918', 7061), ('1785', 7061),
    ('3275', 7035), ('3272', 7010), ('1796', 7011), ('1919', 7301), ('3271', 7342),
    ('3278', 7302), ('3279', 7012), ('3277', 7519), ('3281', 7015), ('3282', 7021),
    ('3283', 7013), ('3274', 7031);

IF OBJECT_ID(N'tempdb..#SapPlan') IS NOT NULL DROP TABLE #SapPlan;

SELECT  m.PlantID_ID,
        m.SapCode,
        r.MatchRows,
        r.RowId,
        r.CurrentSap,
        r.Description,
        CASE WHEN EXISTS (SELECT 1 FROM dbo.MST_PlantDetails d WHERE TRY_CONVERT(int, d.sap_code) = m.SapCode)
             THEN 1 ELSE 0 END AS HasQcPlant,
        CASE
            WHEN r.MatchRows = 0               THEN 'SKIP-NO-ROW'
            WHEN r.MatchRows > 1               THEN 'SKIP-DUPLICATE'
            WHEN r.CurrentSap = m.SapCode      THEN 'ALREADY-SET'
            WHEN r.CurrentSap IS NOT NULL      THEN 'CONFLICT'
            ELSE 'SET'
        END AS Action
INTO    #SapPlan
FROM    @Map m
CROSS APPLY (
        SELECT  COUNT(*)                                      AS MatchRows,
                CASE WHEN COUNT(*) = 1 THEN MIN(p.Id) END     AS RowId,
                CASE WHEN COUNT(*) = 1 THEN MIN(p.SAP_Code) END AS CurrentSap,
                MIN(p.PlantID_Description)                    AS Description
        FROM    dbo.MST_Plant p
        WHERE   LTRIM(RTRIM(p.PlantID_ID)) = m.PlantID_ID
     ) r;

SELECT PlantID_ID, Description, MatchRows, RowId, CurrentSap, SapCode AS MappedSap, HasQcPlant, Action
FROM #SapPlan ORDER BY Action, PlantID_ID;

IF EXISTS (SELECT 1 FROM #SapPlan WHERE Action = 'CONFLICT')
BEGIN
    DECLARE @Conflicts nvarchar(2000) = STUFF((
        SELECT N', ' + PlantID_ID + N' holds ' + CAST(CurrentSap AS nvarchar(10)) + N' (dump ' + CAST(SapCode AS nvarchar(10)) + N')'
        FROM #SapPlan WHERE Action = 'CONFLICT' ORDER BY PlantID_ID
        FOR XML PATH(''), TYPE).value('.', 'nvarchar(2000)'), 1, 2, N'');
    PRINT N'CONFLICT: ' + @Conflicts;
    THROW 59742, N'ABORT: a mapped MST_Plant row already holds a different SAP code (see CONFLICT above). Nothing written.', 1;
END;

DECLARE @Expected int = (SELECT COUNT(*) FROM #SapPlan WHERE Action = 'SET');

DECLARE @Skipped nvarchar(2000) = STUFF((
    SELECT N', ' + PlantID_ID + N' (' + Action + N')'
    FROM #SapPlan WHERE Action LIKE 'SKIP%' ORDER BY PlantID_ID
    FOR XML PATH(''), TYPE).value('.', 'nvarchar(2000)'), 1, 2, N'');
IF @Skipped IS NOT NULL
    PRINT N'SKIPPED: ' + @Skipped;

DECLARE @NoQcPlant nvarchar(2000) = STUFF((
    SELECT DISTINCT N', ' + CAST(SapCode AS nvarchar(10))
    FROM #SapPlan WHERE HasQcPlant = 0
    FOR XML PATH(''), TYPE).value('.', 'nvarchar(2000)'), 1, 2, N'');
IF @NoQcPlant IS NOT NULL
    PRINT N'NO QA/QC PLANT YET (mapped anyway): SAP ' + @NoQcPlant;

IF @Expected = 0
BEGIN
    PRINT N'NOTHING TO WRITE | every mappable row already holds its SAP code in ' + @Db + N'.';
    RETURN;
END;

BEGIN TRY
    BEGIN TRAN;

    UPDATE  p
    SET     p.SAP_Code = s.SapCode
    FROM    dbo.MST_Plant p
    JOIN    #SapPlan s ON s.RowId = p.Id
    WHERE   s.Action = 'SET'
      AND   p.SAP_Code IS NULL;

    /* ---- Post-check ---- */
    IF @@ROWCOUNT <> @Expected
       OR EXISTS (SELECT 1 FROM #SapPlan s
                  JOIN dbo.MST_Plant p ON p.Id = s.RowId
                  WHERE s.Action = 'SET' AND ISNULL(p.SAP_Code, -1) <> s.SapCode)
    BEGIN
        ROLLBACK TRAN;
        THROW 59743, N'ABORT: SAP code post-check failed (row changed during the run?). Transaction rolled back.', 1;
    END;

    COMMIT TRAN;

    DECLARE @SetIds nvarchar(2000) = STUFF((
        SELECT N', (' + CAST(RowId AS nvarchar(10)) + N')'
        FROM #SapPlan WHERE Action = 'SET' ORDER BY RowId
        FOR XML PATH(''), TYPE).value('.', 'nvarchar(2000)'), 1, 2, N'');

    PRINT N'COMMITTED | SAP_Code written on ' + CAST(@Expected AS nvarchar(10)) + N' MST_Plant row(s) in ' + @Db + N'.';
    PRINT N'KEEP FOR ROLLBACK (paste into H_Rollback_PlantSapMapping.sql): INSERT INTO @SetIds (Id) VALUES ' + @SetIds + N';';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRAN;
    THROW;
END CATCH;
