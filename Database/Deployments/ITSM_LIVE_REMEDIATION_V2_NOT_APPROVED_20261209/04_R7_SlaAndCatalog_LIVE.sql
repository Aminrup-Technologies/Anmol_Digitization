/* =============================================================================
   STATUS: NOT APPROVED FOR EXECUTION
   Package: ITSM_LIVE_REMEDIATION_V2_NOT_APPROVED_20261209
   04_R7_SlaAndCatalog_LIVE.sql

   Corrections vs V1:
   - SortOrder ALTER / UPDATE / index / CREATE TABLE separated by GO batches
   - Every CREATE TABLE / index / FK guarded for one-time + safe re-check
   - Metric seed idempotent
   - Does NOT write __MigrationHistory (owned by 06_MigrationHistory_LIVE.sql)
   - Explicit target + @ConfirmApply guards
   ============================================================================= */
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

DECLARE @ExpectedServer sysname = N'MUMANMOAPP01\SQLEXPRESS';
DECLARE @ExpectedDatabase sysname = N'AnmolDristi';
DECLARE @ConfirmApply bit = 0; -- set to 1 only when authorized

IF @@SERVERNAME <> @ExpectedServer OR DB_NAME() <> @ExpectedDatabase
BEGIN RAISERROR(N'R7 REFUSE: wrong server/database', 16, 1); RETURN; END;
IF @ConfirmApply <> 1
BEGIN RAISERROR(N'R7 REFUSE: set @ConfirmApply = 1 after authorization', 16, 1); RETURN; END;
GO

/* ---------- Catalog SortOrder catch-up (separate batches; Msg 207 safe) ---------- */
IF COL_LENGTH(N'itsm.MST_Category', N'SortOrder') IS NULL
BEGIN
    ALTER TABLE itsm.MST_Category
        ADD SortOrder INT NOT NULL
            CONSTRAINT DF_R7_MST_Category_SortOrder DEFAULT (0);
END
GO

IF COL_LENGTH(N'itsm.MST_Category', N'SortOrder') IS NOT NULL
   AND OBJECT_ID(N'itsm.DF_R7_MST_Category_SortOrder', N'D') IS NOT NULL
BEGIN
    ;WITH ordered AS (
        SELECT Id, ROW_NUMBER() OVER (ORDER BY Name, Id) AS DisplayOrder
        FROM itsm.MST_Category
    )
    UPDATE c
        SET SortOrder = ordered.DisplayOrder
    FROM itsm.MST_Category AS c
    INNER JOIN ordered ON ordered.Id = c.Id
    WHERE c.SortOrder = 0;
END
GO

IF COL_LENGTH(N'itsm.MST_SubCategory', N'SortOrder') IS NULL
BEGIN
    ALTER TABLE itsm.MST_SubCategory
        ADD SortOrder INT NOT NULL
            CONSTRAINT DF_R7_MST_SubCategory_SortOrder DEFAULT (0);
END
GO

IF COL_LENGTH(N'itsm.MST_SubCategory', N'SortOrder') IS NOT NULL
   AND OBJECT_ID(N'itsm.DF_R7_MST_SubCategory_SortOrder', N'D') IS NOT NULL
BEGIN
    ;WITH ordered AS (
        SELECT Id,
               ROW_NUMBER() OVER (PARTITION BY CategoryId ORDER BY Name, Id) AS DisplayOrder
        FROM itsm.MST_SubCategory
    )
    UPDATE s
        SET SortOrder = ordered.DisplayOrder
    FROM itsm.MST_SubCategory AS s
    INNER JOIN ordered ON ordered.Id = s.Id
    WHERE s.SortOrder = 0;
END
GO

IF COL_LENGTH(N'itsm.MST_Item', N'SortOrder') IS NULL
BEGIN
    ALTER TABLE itsm.MST_Item
        ADD SortOrder INT NOT NULL
            CONSTRAINT DF_R7_MST_Item_SortOrder DEFAULT (0);
END
GO

IF COL_LENGTH(N'itsm.MST_Item', N'SortOrder') IS NOT NULL
   AND OBJECT_ID(N'itsm.DF_R7_MST_Item_SortOrder', N'D') IS NOT NULL
BEGIN
    ;WITH ordered AS (
        SELECT Id,
               ROW_NUMBER() OVER (PARTITION BY SubCategoryId ORDER BY Name, Id) AS DisplayOrder
        FROM itsm.MST_Item
    )
    UPDATE i
        SET SortOrder = ordered.DisplayOrder
    FROM itsm.MST_Item AS i
    INNER JOIN ordered ON ordered.Id = i.Id
    WHERE i.SortOrder = 0;
END
GO

IF schema_id(N'itsm') IS NULL
    EXEC(N'CREATE SCHEMA [itsm]');
GO
IF OBJECT_ID(N'itsm.MST_SlaCalendar', N'U') IS NULL
BEGIN
    CREATE TABLE [itsm].[MST_SlaCalendar] (
        [Id] [int] NOT NULL IDENTITY,
        [CompanyId] [int] NOT NULL,
        [Name] [nvarchar](100) NOT NULL,
        [TimeZoneId] [nvarchar](100) NOT NULL,
        [IsActive] [bit] NOT NULL,
        [CreatedOn] [datetime] NOT NULL,
        [ModifiedOn] [datetime],
        [CreatedByCode] [nvarchar](50),
        [ModifiedByCode] [nvarchar](50),
        CONSTRAINT [PK_itsm.MST_SlaCalendar] PRIMARY KEY ([Id])
    )
    CREATE INDEX [IX_MST_SlaCalendar_Company] ON [itsm].[MST_SlaCalendar]([CompanyId])
END
GO

IF OBJECT_ID(N'itsm.MST_SlaCalendarVersion', N'U') IS NULL
BEGIN
    CREATE TABLE [itsm].[MST_SlaCalendarVersion] (
        [Id] [int] NOT NULL IDENTITY,
        [CalendarId] [int] NOT NULL,
        [VersionNumber] [int] NOT NULL,
        [EffectiveFrom] [datetime] NOT NULL,
        [EffectiveTo] [datetime],
        [CreatedOn] [datetime] NOT NULL,
        [CreatedByCode] [nvarchar](50),
        CONSTRAINT [PK_itsm.MST_SlaCalendarVersion] PRIMARY KEY ([Id])
    )
    CREATE INDEX [IX_CalendarId] ON [itsm].[MST_SlaCalendarVersion]([CalendarId])
    CREATE UNIQUE INDEX [UX_MST_SlaCalendarVersion_Cal_Ver] ON [itsm].[MST_SlaCalendarVersion]([CalendarId], [VersionNumber])
END
GO

IF OBJECT_ID(N'itsm.MST_SlaBusinessHours', N'U') IS NULL
BEGIN
    CREATE TABLE [itsm].[MST_SlaBusinessHours] (
        [Id] [int] NOT NULL IDENTITY,
        [CalendarVersionId] [int] NOT NULL,
        [DayOfWeek] [tinyint] NOT NULL,
        [OpenTime] [time](7) NOT NULL,
        [CloseTime] [time](7) NOT NULL,
        CONSTRAINT [PK_itsm.MST_SlaBusinessHours] PRIMARY KEY ([Id])
    )
    CREATE INDEX [IX_CalendarVersionId] ON [itsm].[MST_SlaBusinessHours]([CalendarVersionId])
    CREATE UNIQUE INDEX [UX_MST_SlaBusinessHours_Ver_Day_Window] ON [itsm].[MST_SlaBusinessHours]([CalendarVersionId], [DayOfWeek], [OpenTime], [CloseTime])

    ALTER TABLE itsm.MST_SlaBusinessHours
    ADD CONSTRAINT CK_MST_SlaBusinessHours_OpenBeforeClose
    CHECK (OpenTime < CloseTime);
END
GO

IF OBJECT_ID(N'itsm.MST_SlaBusinessHours', N'U') IS NOT NULL
   AND OBJECT_ID(N'itsm.CK_MST_SlaBusinessHours_OpenBeforeClose', N'C') IS NULL
BEGIN
    ALTER TABLE itsm.MST_SlaBusinessHours
    ADD CONSTRAINT CK_MST_SlaBusinessHours_OpenBeforeClose
    CHECK (OpenTime < CloseTime);
END
GO

IF OBJECT_ID(N'itsm.MST_SlaCalendarHoliday', N'U') IS NULL
BEGIN
    CREATE TABLE [itsm].[MST_SlaCalendarHoliday] (
        [Id] [int] NOT NULL IDENTITY,
        [CalendarVersionId] [int] NOT NULL,
        [HolidayDate] [date] NOT NULL,
        [Name] [nvarchar](100),
        CONSTRAINT [PK_itsm.MST_SlaCalendarHoliday] PRIMARY KEY ([Id])
    )
    CREATE INDEX [IX_CalendarVersionId] ON [itsm].[MST_SlaCalendarHoliday]([CalendarVersionId])
    CREATE UNIQUE INDEX [UX_MST_SlaCalendarHoliday_Ver_Date] ON [itsm].[MST_SlaCalendarHoliday]([CalendarVersionId], [HolidayDate])
END
GO

IF OBJECT_ID(N'itsm.MST_SlaMetricDefinition', N'U') IS NULL
BEGIN
    CREATE TABLE [itsm].[MST_SlaMetricDefinition] (
        [Id] [int] NOT NULL IDENTITY,
        [CompanyId] [int],
        [Code] [nvarchar](40) NOT NULL,
        [Name] [nvarchar](100) NOT NULL,
        [IsActive] [bit] NOT NULL,
        CONSTRAINT [PK_itsm.MST_SlaMetricDefinition] PRIMARY KEY ([Id])
    )
    CREATE UNIQUE INDEX [UX_MST_SlaMetricDefinition_Co_Code] ON [itsm].[MST_SlaMetricDefinition]([CompanyId], [Code])
END
GO

IF OBJECT_ID(N'itsm.MST_SlaPolicy', N'U') IS NULL
BEGIN
    CREATE TABLE [itsm].[MST_SlaPolicy] (
        [Id] [int] NOT NULL IDENTITY,
        [CompanyId] [int] NOT NULL,
        [Name] [nvarchar](100) NOT NULL,
        [CalendarId] [int] NOT NULL,
        [IsActive] [bit] NOT NULL,
        [EffectiveFrom] [datetime] NOT NULL,
        [EffectiveTo] [datetime],
        [WarningPercent] [int] NOT NULL,
        [CreatedOn] [datetime] NOT NULL,
        [ModifiedOn] [datetime],
        [CreatedByCode] [nvarchar](50),
        [ModifiedByCode] [nvarchar](50),
        CONSTRAINT [PK_itsm.MST_SlaPolicy] PRIMARY KEY ([Id])
    )
    CREATE INDEX [IX_CalendarId] ON [itsm].[MST_SlaPolicy]([CalendarId])
    CREATE INDEX [IX_MST_SlaPolicy_Company] ON [itsm].[MST_SlaPolicy]([CompanyId])
END
GO

IF OBJECT_ID(N'itsm.MST_SlaPolicyTarget', N'U') IS NULL
BEGIN
    CREATE TABLE [itsm].[MST_SlaPolicyTarget] (
        [Id] [int] NOT NULL IDENTITY,
        [PolicyId] [int] NOT NULL,
        [MetricCode] [nvarchar](40) NOT NULL,
        [TargetHours] [int] NOT NULL,
        CONSTRAINT [PK_itsm.MST_SlaPolicyTarget] PRIMARY KEY ([Id])
    )
    CREATE INDEX [IX_PolicyId] ON [itsm].[MST_SlaPolicyTarget]([PolicyId])
    CREATE UNIQUE INDEX [UX_MST_SlaPolicyTarget_Pol_Metric] ON [itsm].[MST_SlaPolicyTarget]([PolicyId], [MetricCode])
END
GO

IF OBJECT_ID(N'itsm.MST_SlaPolicyPauseStatus', N'U') IS NULL
BEGIN
    CREATE TABLE [itsm].[MST_SlaPolicyPauseStatus] (
        [Id] [int] NOT NULL IDENTITY,
        [PolicyId] [int] NOT NULL,
        [StatusName] [nvarchar](50) NOT NULL,
        CONSTRAINT [PK_itsm.MST_SlaPolicyPauseStatus] PRIMARY KEY ([Id])
    )
    CREATE INDEX [IX_PolicyId] ON [itsm].[MST_SlaPolicyPauseStatus]([PolicyId])
    CREATE UNIQUE INDEX [UX_MST_SlaPolicyPauseStatus_Pol_Status] ON [itsm].[MST_SlaPolicyPauseStatus]([PolicyId], [StatusName])
END
GO

IF OBJECT_ID(N'itsm.MST_SlaApplicability', N'U') IS NULL
BEGIN
    CREATE TABLE [itsm].[MST_SlaApplicability] (
        [Id] [int] NOT NULL IDENTITY,
        [PolicyId] [int] NOT NULL,
        [CompanyId] [int] NOT NULL,
        [BranchId] [int],
        [RequestTypeId] [int],
        [PriorityId] [int],
        [CategoryId] [int],
        [SubCategoryId] [int],
        [ItemId] [int],
        [SupportGroupId] [int],
        [IsActive] [bit] NOT NULL,
        CONSTRAINT [PK_itsm.MST_SlaApplicability] PRIMARY KEY ([Id])
    )
    CREATE INDEX [IX_PolicyId] ON [itsm].[MST_SlaApplicability]([PolicyId])
    CREATE INDEX [IX_MST_SlaApplicability_Company] ON [itsm].[MST_SlaApplicability]([CompanyId])
END
GO

IF OBJECT_ID(N'itsm.MST_SlaPolicySnapshot', N'U') IS NULL
BEGIN
    CREATE TABLE [itsm].[MST_SlaPolicySnapshot] (
        [Id] [int] NOT NULL IDENTITY,
        [PolicyId] [int] NOT NULL,
        [CompanyId] [int] NOT NULL,
        [CalendarVersionId] [int] NOT NULL,
        [CapturedOn] [datetime] NOT NULL,
        [PayloadJson] [nvarchar](max) NOT NULL,
        CONSTRAINT [PK_itsm.MST_SlaPolicySnapshot] PRIMARY KEY ([Id])
    )
    CREATE INDEX [IX_PolicyId] ON [itsm].[MST_SlaPolicySnapshot]([PolicyId])
    CREATE INDEX [IX_CalendarVersionId] ON [itsm].[MST_SlaPolicySnapshot]([CalendarVersionId])
    CREATE INDEX [IX_MST_SlaPolicySnapshot_Company] ON [itsm].[MST_SlaPolicySnapshot]([CompanyId])
END
GO

IF OBJECT_ID(N'itsm.TicketSlaClock', N'U') IS NULL
BEGIN
    CREATE TABLE [itsm].[TicketSlaClock] (
        [Id] [int] NOT NULL IDENTITY,
        [TicketId] [int] NOT NULL,
        [CompanyId] [int] NOT NULL,
        [MetricCode] [nvarchar](40) NOT NULL,
        [PolicyId] [int] NOT NULL,
        [SnapshotId] [int] NOT NULL,
        [CalendarVersionId] [int] NOT NULL,
        [ClockStart] [datetime] NOT NULL,
        [TargetDue] [datetime] NOT NULL,
        [WarningDue] [datetime],
        [PausedAt] [datetime],
        [AccumulatedPauseMinutes] [int] NOT NULL,
        [StoppedAt] [datetime],
        [StopReason] [nvarchar](40),
        [BreachState] [nvarchar](20) NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_itsm.TicketSlaClock] PRIMARY KEY ([Id])
    )
    CREATE INDEX [IX_TicketId] ON [itsm].[TicketSlaClock]([TicketId])
    CREATE INDEX [IX_SnapshotId] ON [itsm].[TicketSlaClock]([SnapshotId])
    CREATE UNIQUE INDEX [UX_TicketSlaClock_Ticket_Metric] ON [itsm].[TicketSlaClock]([TicketId], [MetricCode])
    CREATE INDEX [IX_TicketSlaClock_Company] ON [itsm].[TicketSlaClock]([CompanyId])
    CREATE INDEX [IX_TicketSlaClock_MonitorPoll] ON [itsm].[TicketSlaClock]([CompanyId], [BreachState], [TargetDue])
END
GO

IF OBJECT_ID(N'itsm.TicketSlaMonitorEvent', N'U') IS NULL
BEGIN
    CREATE TABLE [itsm].[TicketSlaMonitorEvent] (
        [Id] [int] NOT NULL IDENTITY,
        [TicketId] [int] NOT NULL,
        [CompanyId] [int] NOT NULL,
        [ClockId] [int] NOT NULL,
        [MetricCode] [nvarchar](40) NOT NULL,
        [EventType] [nvarchar](20) NOT NULL,
        [DetectedOn] [datetime] NOT NULL,
        CONSTRAINT [PK_itsm.TicketSlaMonitorEvent] PRIMARY KEY ([Id])
    )
    CREATE INDEX [IX_ClockId] ON [itsm].[TicketSlaMonitorEvent]([ClockId])
    CREATE UNIQUE INDEX [UX_TicketSlaMonitorEvent_Clock_Type] ON [itsm].[TicketSlaMonitorEvent]([ClockId], [EventType])
    CREATE INDEX [IX_TicketSlaMonitorEvent_Company] ON [itsm].[TicketSlaMonitorEvent]([CompanyId])
END
GO

IF NOT EXISTS (SELECT 1 FROM itsm.MST_SlaMetricDefinition WHERE CompanyId IS NULL AND Code = N'Response')
    INSERT INTO itsm.MST_SlaMetricDefinition (CompanyId, Code, Name, IsActive)
    VALUES (NULL, N'Response', N'Response', 1);

IF NOT EXISTS (SELECT 1 FROM itsm.MST_SlaMetricDefinition WHERE CompanyId IS NULL AND Code = N'Resolution')
    INSERT INTO itsm.MST_SlaMetricDefinition (CompanyId, Code, Name, IsActive)
    VALUES (NULL, N'Resolution', N'Resolution', 1);
GO

IF OBJECT_ID(N'itsm.FK_itsm.MST_SlaCalendarVersion_itsm.MST_SlaCalendar_CalendarId', N'F') IS NULL
  AND OBJECT_ID(N'itsm.MST_SlaCalendarVersion', N'U') IS NOT NULL
    ALTER TABLE [itsm].[MST_SlaCalendarVersion] ADD CONSTRAINT [FK_itsm.MST_SlaCalendarVersion_itsm.MST_SlaCalendar_CalendarId] FOREIGN KEY ([CalendarId]) REFERENCES [itsm].[MST_SlaCalendar] ([Id]);
IF OBJECT_ID(N'itsm.FK_itsm.MST_SlaBusinessHours_itsm.MST_SlaCalendarVersion_CalendarVersionId', N'F') IS NULL
  AND OBJECT_ID(N'itsm.MST_SlaBusinessHours', N'U') IS NOT NULL
    ALTER TABLE [itsm].[MST_SlaBusinessHours] ADD CONSTRAINT [FK_itsm.MST_SlaBusinessHours_itsm.MST_SlaCalendarVersion_CalendarVersionId] FOREIGN KEY ([CalendarVersionId]) REFERENCES [itsm].[MST_SlaCalendarVersion] ([Id]);
IF OBJECT_ID(N'itsm.FK_itsm.MST_SlaCalendarHoliday_itsm.MST_SlaCalendarVersion_CalendarVersionId', N'F') IS NULL
  AND OBJECT_ID(N'itsm.MST_SlaCalendarHoliday', N'U') IS NOT NULL
    ALTER TABLE [itsm].[MST_SlaCalendarHoliday] ADD CONSTRAINT [FK_itsm.MST_SlaCalendarHoliday_itsm.MST_SlaCalendarVersion_CalendarVersionId] FOREIGN KEY ([CalendarVersionId]) REFERENCES [itsm].[MST_SlaCalendarVersion] ([Id]);
IF OBJECT_ID(N'itsm.FK_itsm.MST_SlaPolicy_itsm.MST_SlaCalendar_CalendarId', N'F') IS NULL
  AND OBJECT_ID(N'itsm.MST_SlaPolicy', N'U') IS NOT NULL
    ALTER TABLE [itsm].[MST_SlaPolicy] ADD CONSTRAINT [FK_itsm.MST_SlaPolicy_itsm.MST_SlaCalendar_CalendarId] FOREIGN KEY ([CalendarId]) REFERENCES [itsm].[MST_SlaCalendar] ([Id]);
IF OBJECT_ID(N'itsm.FK_itsm.MST_SlaPolicyTarget_itsm.MST_SlaPolicy_PolicyId', N'F') IS NULL
  AND OBJECT_ID(N'itsm.MST_SlaPolicyTarget', N'U') IS NOT NULL
    ALTER TABLE [itsm].[MST_SlaPolicyTarget] ADD CONSTRAINT [FK_itsm.MST_SlaPolicyTarget_itsm.MST_SlaPolicy_PolicyId] FOREIGN KEY ([PolicyId]) REFERENCES [itsm].[MST_SlaPolicy] ([Id]);
IF OBJECT_ID(N'itsm.FK_itsm.MST_SlaPolicyPauseStatus_itsm.MST_SlaPolicy_PolicyId', N'F') IS NULL
  AND OBJECT_ID(N'itsm.MST_SlaPolicyPauseStatus', N'U') IS NOT NULL
    ALTER TABLE [itsm].[MST_SlaPolicyPauseStatus] ADD CONSTRAINT [FK_itsm.MST_SlaPolicyPauseStatus_itsm.MST_SlaPolicy_PolicyId] FOREIGN KEY ([PolicyId]) REFERENCES [itsm].[MST_SlaPolicy] ([Id]);
IF OBJECT_ID(N'itsm.FK_itsm.MST_SlaApplicability_itsm.MST_SlaPolicy_PolicyId', N'F') IS NULL
  AND OBJECT_ID(N'itsm.MST_SlaApplicability', N'U') IS NOT NULL
    ALTER TABLE [itsm].[MST_SlaApplicability] ADD CONSTRAINT [FK_itsm.MST_SlaApplicability_itsm.MST_SlaPolicy_PolicyId] FOREIGN KEY ([PolicyId]) REFERENCES [itsm].[MST_SlaPolicy] ([Id]);
IF OBJECT_ID(N'itsm.FK_itsm.MST_SlaPolicySnapshot_itsm.MST_SlaPolicy_PolicyId', N'F') IS NULL
  AND OBJECT_ID(N'itsm.MST_SlaPolicySnapshot', N'U') IS NOT NULL
    ALTER TABLE [itsm].[MST_SlaPolicySnapshot] ADD CONSTRAINT [FK_itsm.MST_SlaPolicySnapshot_itsm.MST_SlaPolicy_PolicyId] FOREIGN KEY ([PolicyId]) REFERENCES [itsm].[MST_SlaPolicy] ([Id]);
IF OBJECT_ID(N'itsm.FK_itsm.MST_SlaPolicySnapshot_itsm.MST_SlaCalendarVersion_CalendarVersionId', N'F') IS NULL
  AND OBJECT_ID(N'itsm.MST_SlaPolicySnapshot', N'U') IS NOT NULL
    ALTER TABLE [itsm].[MST_SlaPolicySnapshot] ADD CONSTRAINT [FK_itsm.MST_SlaPolicySnapshot_itsm.MST_SlaCalendarVersion_CalendarVersionId] FOREIGN KEY ([CalendarVersionId]) REFERENCES [itsm].[MST_SlaCalendarVersion] ([Id]);
IF OBJECT_ID(N'itsm.FK_itsm.TicketSlaClock_itsm.Tickets_TicketId', N'F') IS NULL
  AND OBJECT_ID(N'itsm.TicketSlaClock', N'U') IS NOT NULL
    ALTER TABLE [itsm].[TicketSlaClock] ADD CONSTRAINT [FK_itsm.TicketSlaClock_itsm.Tickets_TicketId] FOREIGN KEY ([TicketId]) REFERENCES [itsm].[Tickets] ([Id]);
IF OBJECT_ID(N'itsm.FK_itsm.TicketSlaClock_itsm.MST_SlaPolicySnapshot_SnapshotId', N'F') IS NULL
  AND OBJECT_ID(N'itsm.TicketSlaClock', N'U') IS NOT NULL
    ALTER TABLE [itsm].[TicketSlaClock] ADD CONSTRAINT [FK_itsm.TicketSlaClock_itsm.MST_SlaPolicySnapshot_SnapshotId] FOREIGN KEY ([SnapshotId]) REFERENCES [itsm].[MST_SlaPolicySnapshot] ([Id]);
IF OBJECT_ID(N'itsm.FK_itsm.TicketSlaMonitorEvent_itsm.TicketSlaClock_ClockId', N'F') IS NULL
  AND OBJECT_ID(N'itsm.TicketSlaMonitorEvent', N'U') IS NOT NULL
    ALTER TABLE [itsm].[TicketSlaMonitorEvent] ADD CONSTRAINT [FK_itsm.TicketSlaMonitorEvent_itsm.TicketSlaClock_ClockId] FOREIGN KEY ([ClockId]) REFERENCES [itsm].[TicketSlaClock] ([Id]);
GO

DECLARE @Missing int = 0;
IF OBJECT_ID(N'itsm.MST_SlaCalendar', N'U') IS NULL SET @Missing += 1;
IF OBJECT_ID(N'itsm.MST_SlaCalendarVersion', N'U') IS NULL SET @Missing += 1;
IF OBJECT_ID(N'itsm.MST_SlaBusinessHours', N'U') IS NULL SET @Missing += 1;
IF OBJECT_ID(N'itsm.MST_SlaCalendarHoliday', N'U') IS NULL SET @Missing += 1;
IF OBJECT_ID(N'itsm.MST_SlaMetricDefinition', N'U') IS NULL SET @Missing += 1;
IF OBJECT_ID(N'itsm.MST_SlaPolicy', N'U') IS NULL SET @Missing += 1;
IF OBJECT_ID(N'itsm.MST_SlaPolicyTarget', N'U') IS NULL SET @Missing += 1;
IF OBJECT_ID(N'itsm.MST_SlaPolicyPauseStatus', N'U') IS NULL SET @Missing += 1;
IF OBJECT_ID(N'itsm.MST_SlaApplicability', N'U') IS NULL SET @Missing += 1;
IF OBJECT_ID(N'itsm.MST_SlaPolicySnapshot', N'U') IS NULL SET @Missing += 1;
IF OBJECT_ID(N'itsm.TicketSlaClock', N'U') IS NULL SET @Missing += 1;
IF OBJECT_ID(N'itsm.TicketSlaMonitorEvent', N'U') IS NULL SET @Missing += 1;
IF COL_LENGTH(N'itsm.MST_Category', N'SortOrder') IS NULL SET @Missing += 1;
IF COL_LENGTH(N'itsm.MST_SubCategory', N'SortOrder') IS NULL SET @Missing += 1;
IF COL_LENGTH(N'itsm.MST_Item', N'SortOrder') IS NULL SET @Missing += 1;
IF (SELECT COUNT(*) FROM itsm.MST_SlaMetricDefinition WHERE CompanyId IS NULL AND Code IN (N'Response', N'Resolution')) <> 2
    SET @Missing += 1;

SELECT N'R7 post-check' AS Step, @Missing AS MissingCount;
IF @Missing > 0
    RAISERROR(N'R7 FAIL: %d required objects/columns/seeds missing', 16, 1, @Missing);
ELSE
    PRINT N'R7 post-check PASS (history deferred to 06).';
GO

