/*
    A_Apply_VMS_BranchContacts.sql

    Purpose : Create per-branch VMS role contact configuration table dbo.VMS_BranchContacts
              supporting Factory Manager, HR Head, Security, and Receptionist tagging.
    Rollout : Staged — UAT (AnmolDristiDev) first, followed by LIVE (AnmolDristi)
              after UAT verification and owner sign-off.
              Guards below restrict execution to AnmolDristiDev or AnmolDristi and
              do NOT grant permission to execute on their own.

    Scope limits enforced below:
      - returns before any catalog read while @Execute is not 1;
      - returns without COMMIT or ROLLBACK when a caller transaction is open;
      - aborts unless DB_NAME() is AnmolDristiDev (UAT) or AnmolDristi (LIVE);
      - if dbo.VMS_BranchContacts already exists, validates the approved shape and
        aborts without ALTER, DROP, or repair when any part differs;
      - a matching existing table is left unchanged (idempotent re-run);
      - creates ONLY dbo.VMS_BranchContacts, its PK, check constraints, default
        constraints, and indexes; touches no other object and inserts no rows;
      - leaves legacy nullable VMS_OfficeSettings.EscalationEmailList untouched
        in SQL so rollout and rollback remain non-destructive;
      - DDL runs in one transaction and rolls back if the post-check fails.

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
    PRINT N'NOT RUN | @Execute is 0. dbo.VMS_BranchContacts was not created or altered.';
    RETURN;
END;

/*
    THROW under XACT_ABORT ON would roll back a caller-owned transaction.
    Return instead so only a transaction started by this script is managed here.
*/
IF @@TRANCOUNT <> 0
BEGIN
    PRINT N'ABORT 59600: @@TRANCOUNT is not 0. Start with no open transaction. No object was created or altered.';
    RETURN;
END;

DECLARE @Db sysname = DB_NAME();

IF @Db NOT IN (N'AnmolDristiDev', N'AnmolDristi')
    THROW 59601, N'ABORT: connected database must be AnmolDristiDev (UAT) or AnmolDristi (LIVE). No object created.', 1;

/* ---- Existing table: validate the approved shape. Never alter or recreate it. ---- */
IF OBJECT_ID(N'dbo.VMS_BranchContacts', N'U') IS NOT NULL
BEGIN
    DECLARE @ObjId int = OBJECT_ID(N'dbo.VMS_BranchContacts');
    DECLARE @ColumnMatch int;

    SELECT @ColumnMatch = COUNT(*)
    FROM sys.columns AS c
    INNER JOIN sys.types AS ty
        ON ty.user_type_id = c.user_type_id
       AND ty.is_user_defined = 0
    WHERE c.object_id = @ObjId
      AND c.is_computed = 0
      AND (
            (c.column_id = 1  AND c.name = N'ContactID'    AND ty.name = N'int'      AND c.max_length = 4   AND c.is_nullable = 0 AND c.is_identity = 1)
         OR (c.column_id = 2  AND c.name = N'Branch_ID'    AND ty.name = N'int'      AND c.max_length = 4   AND c.is_nullable = 0 AND c.is_identity = 0)
         OR (c.column_id = 3  AND c.name = N'RoleCode'     AND ty.name = N'varchar'  AND c.max_length = 30  AND c.is_nullable = 0 AND c.is_identity = 0)
         OR (c.column_id = 4  AND c.name = N'EmployeeCode' AND ty.name = N'varchar'  AND c.max_length = 50  AND c.is_nullable = 1 AND c.is_identity = 0)
         OR (c.column_id = 5  AND c.name = N'Email'        AND ty.name = N'varchar'  AND c.max_length = 200 AND c.is_nullable = 1 AND c.is_identity = 0)
         OR (c.column_id = 6  AND c.name = N'IsActive'     AND ty.name = N'bit'      AND c.max_length = 1   AND c.is_nullable = 0 AND c.is_identity = 0)
         OR (c.column_id = 7  AND c.name = N'CreatedBy'    AND ty.name = N'varchar'  AND c.max_length = 50  AND c.is_nullable = 1 AND c.is_identity = 0)
         OR (c.column_id = 8  AND c.name = N'CreatedOn'    AND ty.name = N'datetime' AND c.max_length = 8   AND c.is_nullable = 0 AND c.is_identity = 0)
         OR (c.column_id = 9  AND c.name = N'UpdatedBy'    AND ty.name = N'varchar'  AND c.max_length = 50  AND c.is_nullable = 1 AND c.is_identity = 0)
         OR (c.column_id = 10 AND c.name = N'UpdatedOn'    AND ty.name = N'datetime' AND c.max_length = 8   AND c.is_nullable = 1 AND c.is_identity = 0)
      );

    IF (SELECT COUNT(*) FROM sys.columns WHERE object_id = @ObjId) <> 10
       OR @ColumnMatch <> 10
        THROW 59604, N'ABORT: dbo.VMS_BranchContacts exists with a different column list, order, type, length, nullability, or identity flag.', 1;

    IF NOT EXISTS (
            SELECT 1 FROM sys.indexes
            WHERE object_id = @ObjId
              AND name = N'PK_VMS_BranchContacts'
              AND type_desc = N'CLUSTERED'
              AND is_primary_key = 1
          )
       OR NOT EXISTS (
            SELECT 1 FROM sys.check_constraints
            WHERE parent_object_id = @ObjId AND name = N'CK_VMS_BranchContacts_RoleCode'
          )
       OR NOT EXISTS (
            SELECT 1 FROM sys.check_constraints
            WHERE parent_object_id = @ObjId AND name = N'CK_VMS_BranchContacts_IdentityByRole'
          )
       OR NOT EXISTS (
            SELECT 1 FROM sys.default_constraints
            WHERE parent_object_id = @ObjId AND name = N'DF_VMS_BranchContacts_IsActive'
          )
       OR NOT EXISTS (
            SELECT 1 FROM sys.default_constraints
            WHERE parent_object_id = @ObjId AND name = N'DF_VMS_BranchContacts_CreatedOn'
          )
       OR NOT EXISTS (
            SELECT 1 FROM sys.indexes
            WHERE object_id = @ObjId
              AND name = N'UX_VMS_BranchContacts_ActiveEmp'
              AND is_unique = 1
              AND has_filter = 1
          )
       OR NOT EXISTS (
            SELECT 1 FROM sys.indexes
            WHERE object_id = @ObjId
              AND name = N'UX_VMS_BranchContacts_ActiveEmail'
              AND is_unique = 1
              AND has_filter = 1
          )
       OR NOT EXISTS (
            SELECT 1 FROM sys.indexes
            WHERE object_id = @ObjId
              AND name = N'IX_VMS_BranchContacts_Branch_Active'
              AND type_desc = N'NONCLUSTERED'
          )
        THROW 59604, N'ABORT: dbo.VMS_BranchContacts exists without one or more required constraints or indexes.', 1;

    PRINT N'SKIPPED | dbo.VMS_BranchContacts already exists in ' + @Db + N' and matches the approved shape.';
    RETURN;
END;

BEGIN TRY
    BEGIN TRAN;

    CREATE TABLE dbo.VMS_BranchContacts (
        ContactID    int IDENTITY(1,1) NOT NULL,
        Branch_ID    int               NOT NULL,
        RoleCode     varchar(30)       NOT NULL,
        EmployeeCode varchar(50)       NULL,
        Email        varchar(200)      NULL,
        IsActive     bit               NOT NULL
                     CONSTRAINT DF_VMS_BranchContacts_IsActive DEFAULT ((1)),
        CreatedBy    varchar(50)       NULL,
        CreatedOn    datetime          NOT NULL
                     CONSTRAINT DF_VMS_BranchContacts_CreatedOn DEFAULT (GETDATE()),
        UpdatedBy    varchar(50)       NULL,
        UpdatedOn    datetime          NULL,
        CONSTRAINT PK_VMS_BranchContacts PRIMARY KEY CLUSTERED (ContactID ASC),
        CONSTRAINT CK_VMS_BranchContacts_RoleCode CHECK (
            RoleCode IN ('FACTORY_MANAGER', 'HR_HEAD', 'SECURITY', 'RECEPTIONIST')
        ),
        CONSTRAINT CK_VMS_BranchContacts_IdentityByRole CHECK (
            (RoleCode = 'SECURITY'
                AND Email IS NOT NULL AND LTRIM(RTRIM(Email)) <> ''
                AND EmployeeCode IS NULL)
            OR
            (RoleCode IN ('FACTORY_MANAGER', 'HR_HEAD', 'RECEPTIONIST')
                AND EmployeeCode IS NOT NULL AND LTRIM(RTRIM(EmployeeCode)) <> ''
                AND Email IS NULL)
        )
    );

    CREATE UNIQUE NONCLUSTERED INDEX UX_VMS_BranchContacts_ActiveEmp
        ON dbo.VMS_BranchContacts (Branch_ID, RoleCode, EmployeeCode)
        WHERE IsActive = 1 AND EmployeeCode IS NOT NULL;

    CREATE UNIQUE NONCLUSTERED INDEX UX_VMS_BranchContacts_ActiveEmail
        ON dbo.VMS_BranchContacts (Branch_ID, RoleCode, Email)
        WHERE IsActive = 1 AND Email IS NOT NULL;

    CREATE NONCLUSTERED INDEX IX_VMS_BranchContacts_Branch_Active
        ON dbo.VMS_BranchContacts (Branch_ID, IsActive, RoleCode);

    /* ---- Post-check: confirm the created shape before committing ---- */
    IF NOT (
        (SELECT COUNT(*) FROM sys.columns
          WHERE object_id = OBJECT_ID(N'dbo.VMS_BranchContacts')) = 10
        AND EXISTS (SELECT 1 FROM sys.indexes
                     WHERE object_id = OBJECT_ID(N'dbo.VMS_BranchContacts')
                       AND name = N'PK_VMS_BranchContacts'
                       AND type_desc = N'CLUSTERED' AND is_primary_key = 1)
        AND EXISTS (SELECT 1 FROM sys.indexes
                     WHERE object_id = OBJECT_ID(N'dbo.VMS_BranchContacts')
                       AND name = N'UX_VMS_BranchContacts_ActiveEmp'
                       AND is_unique = 1 AND has_filter = 1)
        AND EXISTS (SELECT 1 FROM sys.indexes
                     WHERE object_id = OBJECT_ID(N'dbo.VMS_BranchContacts')
                       AND name = N'UX_VMS_BranchContacts_ActiveEmail'
                       AND is_unique = 1 AND has_filter = 1)
        AND EXISTS (SELECT 1 FROM sys.indexes
                     WHERE object_id = OBJECT_ID(N'dbo.VMS_BranchContacts')
                       AND name = N'IX_VMS_BranchContacts_Branch_Active')
        AND EXISTS (SELECT 1 FROM sys.check_constraints
                     WHERE parent_object_id = OBJECT_ID(N'dbo.VMS_BranchContacts')
                       AND name = N'CK_VMS_BranchContacts_RoleCode')
        AND EXISTS (SELECT 1 FROM sys.check_constraints
                     WHERE parent_object_id = OBJECT_ID(N'dbo.VMS_BranchContacts')
                       AND name = N'CK_VMS_BranchContacts_IdentityByRole')
    )
    BEGIN
        ROLLBACK TRAN;
        THROW 59603, N'ABORT: created dbo.VMS_BranchContacts did not pass post-check. Transaction rolled back.', 1;
    END;

    COMMIT TRAN;
    PRINT N'COMMITTED | dbo.VMS_BranchContacts created in ' + @Db
        + N' (10 columns, PK, 2 check constraints, 2 defaults, 2 filtered unique indexes, 1 lookup index). No rows inserted.';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRAN;
    THROW;
END CATCH;
