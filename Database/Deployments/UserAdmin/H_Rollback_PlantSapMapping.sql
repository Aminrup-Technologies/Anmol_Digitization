/*
    H_Rollback_PlantSapMapping.sql

    Purpose : Undo G_Apply_PlantSapMapping.sql: set MST_Plant.SAP_Code back to NULL
              on the rows G wrote.
    Input   : the "KEEP FOR ROLLBACK" line G printed, pasted below as the INSERT
              into @SetIds. G only lists rows it changed, so a SAP code that was
              already present before G (e.g. LIVE 1785 = 7061) is never cleared.
    Rollout : Run only on the environment where G ran. Employees on these HR plants
              lose the SAP code link (QC pages show N/A unless they have an
              assignment saved on EditEmployee.aspx or seeded by script I).

    Scope limits enforced below:
      - returns before any catalog read while @Execute is not 1;
      - returns without COMMIT or ROLLBACK when a caller transaction is open;
      - aborts unless DB_NAME() is AnmolDristiDev (UAT) or AnmolDristi (LIVE);
      - aborts when @SetIds is empty;
      - clears a row only when its Id is listed AND it still holds the code G
        loaded for its PlantID_ID (a code changed since, e.g. on add_plants.aspx,
        is left unchanged and reported);
      - all work runs in one transaction and rolls back if the post-check fails.

    Execution: DISABLED by default (@Execute = 0).
    Status   : PREPARED - not executed by the authoring session.
*/

SET NOCOUNT ON;
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET XACT_ABORT ON;

DECLARE @Execute bit = 0;

DECLARE @SetIds TABLE (Id int NOT NULL PRIMARY KEY);
/* Paste the line G printed here, for example:
   INSERT INTO @SetIds (Id) VALUES (14), (20), (24);  */

IF @Execute <> 1
BEGIN
    PRINT N'NOT RUN | @Execute is 0. No SAP code was cleared.';
    RETURN;
END;

IF @@TRANCOUNT <> 0
BEGIN
    PRINT N'ABORT 59750: @@TRANCOUNT is not 0. Start with no open transaction. No SAP code was cleared.';
    RETURN;
END;

DECLARE @Db sysname = DB_NAME();

IF @Db NOT IN (N'AnmolDristiDev', N'AnmolDristi')
    THROW 59751, N'ABORT: connected database must be AnmolDristiDev (UAT) or AnmolDristi (LIVE). Nothing cleared.', 1;

IF NOT EXISTS (SELECT 1 FROM @SetIds)
    THROW 59752, N'ABORT: @SetIds is empty. Paste the KEEP FOR ROLLBACK line printed by G_Apply_PlantSapMapping.sql. Nothing cleared.', 1;

DECLARE @Map TABLE (PlantID_ID varchar(50) NOT NULL PRIMARY KEY, SapCode int NOT NULL);
INSERT INTO @Map (PlantID_ID, SapCode) VALUES
    ('3269', 7521), ('1791', 7511), ('3270', 7500), ('1918', 7061), ('1785', 7061),
    ('3275', 7035), ('3272', 7010), ('1796', 7011), ('1919', 7301), ('3271', 7342),
    ('3278', 7302), ('3279', 7012), ('3277', 7519), ('3281', 7015), ('3282', 7021),
    ('3283', 7013), ('3274', 7031);

IF OBJECT_ID(N'tempdb..#SapUndo') IS NOT NULL DROP TABLE #SapUndo;

SELECT  i.Id,
        p.PlantID_ID,
        p.SAP_Code AS CurrentSap,
        m.SapCode  AS LoadedSap,
        CASE
            WHEN p.Id IS NULL              THEN 'SKIP-NO-ROW'
            WHEN m.SapCode IS NULL         THEN 'SKIP-NOT-MAPPED'
            WHEN p.SAP_Code IS NULL        THEN 'ALREADY-NULL'
            WHEN p.SAP_Code <> m.SapCode   THEN 'SKIP-CHANGED'
            ELSE 'CLEAR'
        END AS Action
INTO    #SapUndo
FROM    @SetIds i
LEFT JOIN dbo.MST_Plant p ON p.Id = i.Id
LEFT JOIN @Map m ON m.PlantID_ID = LTRIM(RTRIM(p.PlantID_ID));

SELECT Id, PlantID_ID, CurrentSap, LoadedSap, Action FROM #SapUndo ORDER BY Action, Id;

DECLARE @Expected int = (SELECT COUNT(*) FROM #SapUndo WHERE Action = 'CLEAR');

IF @Expected = 0
BEGIN
    PRINT N'NOTHING TO CLEAR | no listed row still holds the code G loaded in ' + @Db + N'.';
    RETURN;
END;

BEGIN TRY
    BEGIN TRAN;

    UPDATE  p
    SET     p.SAP_Code = NULL
    FROM    dbo.MST_Plant p
    JOIN    #SapUndo u ON u.Id = p.Id
    WHERE   u.Action = 'CLEAR'
      AND   p.SAP_Code = u.LoadedSap;

    /* ---- Post-check ---- */
    IF @@ROWCOUNT <> @Expected
    BEGIN
        ROLLBACK TRAN;
        THROW 59753, N'ABORT: SAP code rollback post-check failed (row changed during the run?). Transaction rolled back.', 1;
    END;

    COMMIT TRAN;
    PRINT N'COMMITTED | SAP_Code cleared on ' + CAST(@Expected AS nvarchar(10)) + N' MST_Plant row(s) in ' + @Db + N'.';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRAN;
    THROW;
END CATCH;
