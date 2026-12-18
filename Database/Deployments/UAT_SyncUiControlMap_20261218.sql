/*
  Why:
    dbo.UiControlMap in UAT (AnmolDristiDev) has 0 rows, whereas LIVE
    (AnmolDristi) has 97 rows (87 on ~/datamastering_home.aspx mapped to
    UI.DataMST.View, including btn_ManageUser, and 10 on
    ~/qualitydatamastering_home.aspx mapped to UI.QualityAdmin.View).
    Because UiControlMap is empty in UAT, viewusers.aspx redirects to
    AccessDenied.aspx?perm=btn_ManageUser and datamastering_home.aspx hides
    all panels.

  Scope:
    Guarded for AnmolDristiDev (UAT) ONLY. Refuses to run on any other DB.
    Idempotent: inserts only missing (PagePath, ControlId, PermissionId) rows.

  How to apply:
    1. Connect to AnmolDristiDev in SSMS.
    2. Set @Execute = 1 below and execute.
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @Execute bit = 0; -- Change to 1 to apply on AnmolDristiDev

IF @@TRANCOUNT <> 0
BEGIN
    THROW 59800, 'Refusing to run inside an open transaction.', 1;
END;

IF DB_NAME() <> N'AnmolDristiDev'
BEGIN
    THROW 59801, 'UAT_SyncUiControlMap_20261218: refused — database must be AnmolDristiDev.', 1;
END;

IF OBJECT_ID(N'dbo.UiControlMap', N'U') IS NULL OR OBJECT_ID(N'dbo.Permission', N'U') IS NULL
BEGIN
    THROW 59802, 'Required tables dbo.UiControlMap / dbo.Permission are missing.', 1;
END;

DECLARE @DataMstPermId int = (SELECT PermissionId FROM dbo.Permission WHERE PermissionKey = N'UI.DataMST.View');
DECLARE @QualityAdminPermId int = (SELECT PermissionId FROM dbo.Permission WHERE PermissionKey = N'UI.QualityAdmin.View');

IF @DataMstPermId IS NULL OR @QualityAdminPermId IS NULL
BEGIN
    THROW 59803, 'Permission keys UI.DataMST.View or UI.QualityAdmin.View are missing in dbo.Permission.', 1;
END;

DECLARE @Seed TABLE
(
    SortOrder    int           NOT NULL PRIMARY KEY,
    PagePath     nvarchar(260) NOT NULL,
    ControlId    nvarchar(200) NOT NULL,
    PermissionId int           NOT NULL
);

INSERT INTO @Seed (SortOrder, PagePath, ControlId, PermissionId)
VALUES
    -- ~/datamastering_home.aspx -> UI.DataMST.View (87 rows, matching LIVE AnmolDristi)
    ( 1, N'~/datamastering_home.aspx', N'PAGE_ROOT',              @DataMstPermId),
    ( 2, N'~/datamastering_home.aspx', N'Content1',               @DataMstPermId),
    ( 3, N'~/datamastering_home.aspx', N'Content2',               @DataMstPermId),
    ( 4, N'~/datamastering_home.aspx', N'Org_MST',                @DataMstPermId),
    ( 5, N'~/datamastering_home.aspx', N'btn_AddCompany',         @DataMstPermId),
    ( 6, N'~/datamastering_home.aspx', N'lbl_add_company',        @DataMstPermId),
    ( 7, N'~/datamastering_home.aspx', N'btn_AddRegion',          @DataMstPermId),
    ( 8, N'~/datamastering_home.aspx', N'lbl_add_region',         @DataMstPermId),
    ( 9, N'~/datamastering_home.aspx', N'btn_AddBranch',          @DataMstPermId),
    (10, N'~/datamastering_home.aspx', N'lbl_add_branch',         @DataMstPermId),
    (11, N'~/datamastering_home.aspx', N'btn_AddPlants',          @DataMstPermId),
    (12, N'~/datamastering_home.aspx', N'lbl_add_plants',         @DataMstPermId),
    (13, N'~/datamastering_home.aspx', N'HRMS_MST',               @DataMstPermId),
    (14, N'~/datamastering_home.aspx', N'btn_HrmsDivision',       @DataMstPermId),
    (15, N'~/datamastering_home.aspx', N'Label1',                 @DataMstPermId),
    (16, N'~/datamastering_home.aspx', N'btn_HrmsCategory',       @DataMstPermId),
    (17, N'~/datamastering_home.aspx', N'Label2',                 @DataMstPermId),
    (18, N'~/datamastering_home.aspx', N'btn_HrmsGrade',          @DataMstPermId),
    (19, N'~/datamastering_home.aspx', N'Label6',                 @DataMstPermId),
    (20, N'~/datamastering_home.aspx', N'btn_HrmsDept',           @DataMstPermId),
    (21, N'~/datamastering_home.aspx', N'Label8',                 @DataMstPermId),
    (22, N'~/datamastering_home.aspx', N'btn_HrmsSubDept',        @DataMstPermId),
    (23, N'~/datamastering_home.aspx', N'Label9',                 @DataMstPermId),
    (24, N'~/datamastering_home.aspx', N'User_Mgmnt',             @DataMstPermId),
    (25, N'~/datamastering_home.aspx', N'btn_NewUser',            @DataMstPermId),
    (26, N'~/datamastering_home.aspx', N'Label17',                @DataMstPermId),
    (27, N'~/datamastering_home.aspx', N'btn_ManageUser',         @DataMstPermId),
    (28, N'~/datamastering_home.aspx', N'Label18',                @DataMstPermId),
    (29, N'~/datamastering_home.aspx', N'btn_UserRoles',          @DataMstPermId),
    (30, N'~/datamastering_home.aspx', N'Label19',                @DataMstPermId),
    (31, N'~/datamastering_home.aspx', N'btn_UserAccess',         @DataMstPermId),
    (32, N'~/datamastering_home.aspx', N'Label20',                @DataMstPermId),
    (33, N'~/datamastering_home.aspx', N'Production_MST',         @DataMstPermId),
    (34, N'~/datamastering_home.aspx', N'btn_ProdPlants',         @DataMstPermId),
    (35, N'~/datamastering_home.aspx', N'Label10',                @DataMstPermId),
    (36, N'~/datamastering_home.aspx', N'btn_ProdLines',          @DataMstPermId),
    (37, N'~/datamastering_home.aspx', N'Label11',                @DataMstPermId),
    (38, N'~/datamastering_home.aspx', N'btn_ProdCategory',       @DataMstPermId),
    (39, N'~/datamastering_home.aspx', N'Label12',                @DataMstPermId),
    (40, N'~/datamastering_home.aspx', N'btn_ProdBrands',         @DataMstPermId),
    (41, N'~/datamastering_home.aspx', N'Label13',                @DataMstPermId),
    (42, N'~/datamastering_home.aspx', N'btn_ProdSKU',            @DataMstPermId),
    (43, N'~/datamastering_home.aspx', N'Label14',                @DataMstPermId),
    (44, N'~/datamastering_home.aspx', N'QC_Forms_CTRL',          @DataMstPermId),
    (45, N'~/datamastering_home.aspx', N'btn_FormGlobal',         @DataMstPermId),
    (46, N'~/datamastering_home.aspx', N'Label28',                @DataMstPermId),
    (47, N'~/datamastering_home.aspx', N'btn_FormQci',            @DataMstPermId),
    (48, N'~/datamastering_home.aspx', N'Label15',                @DataMstPermId),
    (49, N'~/datamastering_home.aspx', N'btn_FormRm0',            @DataMstPermId),
    (50, N'~/datamastering_home.aspx', N'Label22',                @DataMstPermId),
    (51, N'~/datamastering_home.aspx', N'btn_FormRm1',            @DataMstPermId),
    (52, N'~/datamastering_home.aspx', N'Label23',                @DataMstPermId),
    (53, N'~/datamastering_home.aspx', N'btn_FormRm2',            @DataMstPermId),
    (54, N'~/datamastering_home.aspx', N'Label24',                @DataMstPermId),
    (55, N'~/datamastering_home.aspx', N'btn_FormRm3',            @DataMstPermId),
    (56, N'~/datamastering_home.aspx', N'Label25',                @DataMstPermId),
    (57, N'~/datamastering_home.aspx', N'btn_FormRm4',            @DataMstPermId),
    (58, N'~/datamastering_home.aspx', N'Label26',                @DataMstPermId),
    (59, N'~/datamastering_home.aspx', N'btn_FormRm5',            @DataMstPermId),
    (60, N'~/datamastering_home.aspx', N'Label27',                @DataMstPermId),
    (61, N'~/datamastering_home.aspx', N'QC_Approval_Matrix',     @DataMstPermId),
    (62, N'~/datamastering_home.aspx', N'btn_FormsMaster',        @DataMstPermId),
    (63, N'~/datamastering_home.aspx', N'Label21',                @DataMstPermId),
    (64, N'~/datamastering_home.aspx', N'btn_FormsApprover',      @DataMstPermId),
    (65, N'~/datamastering_home.aspx', N'Label16',                @DataMstPermId),
    (66, N'~/datamastering_home.aspx', N'Authorization_Panel',    @DataMstPermId),
    (67, N'~/datamastering_home.aspx', N'btn_SecRoles',           @DataMstPermId),
    (68, N'~/datamastering_home.aspx', N'Label29',                @DataMstPermId),
    (69, N'~/datamastering_home.aspx', N'btn_SecPermissions',     @DataMstPermId),
    (70, N'~/datamastering_home.aspx', N'Label30',                @DataMstPermId),
    (71, N'~/datamastering_home.aspx', N'btn_SecRolePermMap',     @DataMstPermId),
    (72, N'~/datamastering_home.aspx', N'Label34',                @DataMstPermId),
    (73, N'~/datamastering_home.aspx', N'btn_SecUserRoleMap',     @DataMstPermId),
    (74, N'~/datamastering_home.aspx', N'Label35',                @DataMstPermId),
    (75, N'~/datamastering_home.aspx', N'btn_SecUiMapper',        @DataMstPermId),
    (76, N'~/datamastering_home.aspx', N'Label37',                @DataMstPermId),
    (77, N'~/datamastering_home.aspx', N'btn_ViewUiCtrlMappings', @DataMstPermId),
    (78, N'~/datamastering_home.aspx', N'Label3',                 @DataMstPermId),
    (79, N'~/datamastering_home.aspx', N'btn_SecAuditTrails',     @DataMstPermId),
    (80, N'~/datamastering_home.aspx', N'Label36',                @DataMstPermId),
    (81, N'~/datamastering_home.aspx', N'SelfSessions_Panel',     @DataMstPermId),
    (82, N'~/datamastering_home.aspx', N'btn_SessPermissions',    @DataMstPermId),
    (83, N'~/datamastering_home.aspx', N'Label31',                @DataMstPermId),
    (84, N'~/datamastering_home.aspx', N'btn_SessPermJson',       @DataMstPermId),
    (85, N'~/datamastering_home.aspx', N'Label32',                @DataMstPermId),
    (86, N'~/datamastering_home.aspx', N'btn_SessRefresh',        @DataMstPermId),
    (87, N'~/datamastering_home.aspx', N'Label33',                @DataMstPermId),

    -- ~/qualitydatamastering_home.aspx -> UI.QualityAdmin.View (10 rows, matching LIVE AnmolDristi)
    (88, N'~/qualitydatamastering_home.aspx', N'Content1',         @QualityAdminPermId),
    (89, N'~/qualitydatamastering_home.aspx', N'Content2',         @QualityAdminPermId),
    (90, N'~/qualitydatamastering_home.aspx', N'Production_MST',   @QualityAdminPermId),
    (91, N'~/qualitydatamastering_home.aspx', N'Label10',          @QualityAdminPermId),
    (92, N'~/qualitydatamastering_home.aspx', N'Label11',          @QualityAdminPermId),
    (93, N'~/qualitydatamastering_home.aspx', N'Label12',          @QualityAdminPermId),
    (94, N'~/qualitydatamastering_home.aspx', N'btn_managevariety',@QualityAdminPermId),
    (95, N'~/qualitydatamastering_home.aspx', N'lbl_VarietyCount', @QualityAdminPermId),
    (96, N'~/qualitydatamastering_home.aspx', N'btn_managesku',    @QualityAdminPermId),
    (97, N'~/qualitydatamastering_home.aspx', N'lbl_SKUCount',     @QualityAdminPermId);

IF @Execute = 0
BEGIN
    DECLARE @Missing int = (
        SELECT COUNT(*)
        FROM @Seed s
        WHERE NOT EXISTS (
            SELECT 1
            FROM dbo.UiControlMap m
            WHERE m.PagePath = s.PagePath
              AND m.ControlId = s.ControlId
              AND m.PermissionId = s.PermissionId
        )
    );
    PRINT N'DRY RUN | @Execute = 0. Missing UiControlMap rows in ' + DB_NAME() + N': ' + CAST(@Missing AS nvarchar(20)) + N'. Set @Execute = 1 to apply.';
    RETURN;
END;

BEGIN TRY
    BEGIN TRANSACTION;

    INSERT INTO dbo.UiControlMap (PagePath, ControlId, PermissionId)
    SELECT s.PagePath, s.ControlId, s.PermissionId
    FROM @Seed s
    WHERE NOT EXISTS (
        SELECT 1
        FROM dbo.UiControlMap m
        WHERE m.PagePath = s.PagePath
          AND m.ControlId = s.ControlId
          AND m.PermissionId = s.PermissionId
    )
    ORDER BY s.SortOrder;

    DECLARE @Inserted int = @@ROWCOUNT;

    IF NOT EXISTS (SELECT 1 FROM dbo.UiControlMap WHERE ControlId = N'btn_ManageUser' AND PermissionId = @DataMstPermId)
    BEGIN
        THROW 59804, 'Post-check failed: btn_ManageUser mapping is still missing.', 1;
    END;

    COMMIT TRANSACTION;
    PRINT N'COMMITTED | Inserted ' + CAST(@Inserted AS nvarchar(20)) + N' UiControlMap row(s) into ' + DB_NAME() + N'.';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;

SELECT m.PagePath, p.PermissionKey, COUNT(*) AS MappedControls
FROM dbo.UiControlMap m
INNER JOIN dbo.Permission p ON p.PermissionId = m.PermissionId
GROUP BY m.PagePath, p.PermissionKey
ORDER BY m.PagePath;
