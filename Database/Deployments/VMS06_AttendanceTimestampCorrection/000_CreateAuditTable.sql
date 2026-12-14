/*
    VMS-06 000_CreateAuditTable.sql
    Creates dbo.VMS_AttendanceTimestampCorrectionAudit, its indexes, checks, and mutation trigger.
    Does not add a same-calendar-day check.
    Set @ConfirmDatabase to DB_NAME() before running.
*/

SET NOCOUNT ON;
SET XACT_ABORT ON;

IF OBJECT_ID(N'tempdb..#Vms06Gate') IS NOT NULL
    DROP TABLE #Vms06Gate;

DECLARE @ConfirmDatabase sysname = NULL;

IF @ConfirmDatabase IS NULL OR @ConfirmDatabase <> DB_NAME()
    THROW 57720, N'ABORT: set @ConfirmDatabase to DB_NAME() before running.', 1;
IF DB_NAME() NOT IN (N'AnmolDristiDev', N'AnmolDristi')
    THROW 57721, N'ABORT: database is not AnmolDristiDev or AnmolDristi.', 1;
IF @@TRANCOUNT <> 0
    THROW 57722, N'ABORT: this script must start with no open transaction.', 1;

CREATE TABLE #Vms06Gate (Ok bit NOT NULL);
INSERT INTO #Vms06Gate (Ok) VALUES (1);
GO

IF OBJECT_ID(N'tempdb..#Vms06Gate') IS NULL
    THROW 57720, N'ABORT: database confirmation did not pass.', 1;


IF OBJECT_ID(N'dbo.VMS_AttendanceTimestampCorrectionAudit', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.VMS_AttendanceTimestampCorrectionAudit
    (
          CorrectionAuditID bigint IDENTITY(1,1) NOT NULL
        , CorrectionRequestId uniqueidentifier NOT NULL
        , LogID int NOT NULL
        , DayLogID int NULL
        , HistoryID int NULL
        , CorrectionPath varchar(20) NOT NULL
        , FieldName varchar(10) NOT NULL
        , CorrectionDate date NOT NULL
        , WasOpenCycle bit NOT NULL
        , OldValue datetime NOT NULL
        , NewValue datetime NOT NULL
        , HistoryUpdated bit NOT NULL
        , HistoryOldValue datetime NULL
        , HistoryNewValue datetime NULL
        , DayLogUpdated bit NOT NULL
        , DayLogOldValue datetime NULL
        , DayLogNewValue datetime NULL
        , ParentUpdated bit NOT NULL
        , ParentOldValue datetime NULL
        , ParentNewValue datetime NULL
        , ActorUserId int NOT NULL
        , ActorEmployeeCode varchar(50) NOT NULL
        , ActorDisplayName nvarchar(200) NULL
        , PermissionKey varchar(100) NOT NULL
        , IsImpersonated bit NOT NULL
        , Reason nvarchar(500) NOT NULL
        , ClientIp varchar(64) NULL
        , AppSessionId nvarchar(100) NULL
        , CorrectedAtUTC datetime2(3) NOT NULL
            CONSTRAINT DF_VMS_ATCA_CorrectedAtUTC DEFAULT (SYSUTCDATETIME())
        , CorrectedAtServer datetime NOT NULL
            CONSTRAINT DF_VMS_ATCA_CorrectedAtServer DEFAULT (GETDATE())
        , SqlLogin sysname NOT NULL
            CONSTRAINT DF_VMS_ATCA_SqlLogin DEFAULT (ORIGINAL_LOGIN())
        , HostName nvarchar(128) NOT NULL
            CONSTRAINT DF_VMS_ATCA_HostName DEFAULT (HOST_NAME())
        , CONSTRAINT PK_VMS_ATCA PRIMARY KEY CLUSTERED (CorrectionAuditID)
        , CONSTRAINT UQ_VMS_ATCA_RequestId UNIQUE (CorrectionRequestId)
        , CONSTRAINT CK_VMS_ATCA_Path CHECK (CorrectionPath IN ('DayLogHistory', 'DayLogSnapshot', 'LegacyParent'))
        , CONSTRAINT CK_VMS_ATCA_Field CHECK (FieldName IN ('CheckIn', 'CheckOut'))
        , CONSTRAINT CK_VMS_ATCA_Change CHECK (OldValue <> NewValue)
        , CONSTRAINT CK_VMS_ATCA_OpenCycle CHECK (WasOpenCycle = 0 OR FieldName = 'CheckIn')
        , CONSTRAINT CK_VMS_ATCA_NotImpersonated CHECK (IsImpersonated = 0)
        , CONSTRAINT CK_VMS_ATCA_Permission CHECK (PermissionKey = 'VMS.AttendanceTimestamp.Correct')
        , CONSTRAINT CK_VMS_ATCA_Reason CHECK (LEN(LTRIM(RTRIM(Reason))) > 0)
        , CONSTRAINT CK_VMS_ATCA_HistFlag CHECK (
                (HistoryUpdated = 1 AND HistoryOldValue = OldValue AND HistoryNewValue = NewValue)
             OR (HistoryUpdated = 0 AND HistoryOldValue IS NULL AND HistoryNewValue IS NULL))
        , CONSTRAINT CK_VMS_ATCA_DayFlag CHECK (
                (DayLogUpdated = 1 AND DayLogOldValue = OldValue AND DayLogNewValue = NewValue)
             OR (DayLogUpdated = 0 AND DayLogOldValue IS NULL AND DayLogNewValue IS NULL))
        , CONSTRAINT CK_VMS_ATCA_ParentFlag CHECK (
                (ParentUpdated = 1 AND ParentOldValue = OldValue AND ParentNewValue = NewValue)
             OR (ParentUpdated = 0 AND ParentOldValue IS NULL AND ParentNewValue IS NULL))
        , CONSTRAINT CK_VMS_ATCA_PathShape CHECK (
                (CorrectionPath = 'DayLogHistory' AND DayLogID IS NOT NULL AND HistoryID IS NOT NULL AND HistoryUpdated = 1)
             OR (CorrectionPath = 'DayLogSnapshot' AND DayLogID IS NOT NULL AND HistoryID IS NULL AND HistoryUpdated = 0 AND DayLogUpdated = 1)
             OR (CorrectionPath = 'LegacyParent' AND DayLogID IS NULL AND HistoryID IS NULL AND HistoryUpdated = 0 AND DayLogUpdated = 0 AND ParentUpdated = 1))
    );
END
GO

IF OBJECT_ID(N'tempdb..#Vms06Gate') IS NULL
    THROW 57720, N'ABORT: database confirmation did not pass.', 1;
IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.VMS_AttendanceTimestampCorrectionAudit')
      AND name = N'IX_VMS_ATCA_LogID'
)
    CREATE NONCLUSTERED INDEX IX_VMS_ATCA_LogID
        ON dbo.VMS_AttendanceTimestampCorrectionAudit (LogID, CorrectedAtUTC);
GO

IF OBJECT_ID(N'tempdb..#Vms06Gate') IS NULL
    THROW 57720, N'ABORT: database confirmation did not pass.', 1;
IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.VMS_AttendanceTimestampCorrectionAudit')
      AND name = N'IX_VMS_ATCA_Target'
)
    CREATE NONCLUSTERED INDEX IX_VMS_ATCA_Target
        ON dbo.VMS_AttendanceTimestampCorrectionAudit (DayLogID, HistoryID);
GO

IF OBJECT_ID(N'tempdb..#Vms06Gate') IS NULL
    THROW 57720, N'ABORT: database confirmation did not pass.', 1;
IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.VMS_AttendanceTimestampCorrectionAudit')
      AND name = N'IX_VMS_ATCA_Actor'
)
    CREATE NONCLUSTERED INDEX IX_VMS_ATCA_Actor
        ON dbo.VMS_AttendanceTimestampCorrectionAudit (ActorUserId, CorrectedAtUTC);
GO

IF OBJECT_ID(N'tempdb..#Vms06Gate') IS NULL
    THROW 57720, N'ABORT: database confirmation did not pass.', 1;
IF OBJECT_ID(N'dbo.TR_VMS_ATCA_PreventMutation', N'TR') IS NOT NULL
    DROP TRIGGER dbo.TR_VMS_ATCA_PreventMutation;
GO

CREATE TRIGGER dbo.TR_VMS_ATCA_PreventMutation
ON dbo.VMS_AttendanceTimestampCorrectionAudit
AFTER UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    THROW 57750, N'VMS_AttendanceTimestampCorrectionAudit rejects UPDATE and DELETE.', 1;
END
GO
