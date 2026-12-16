-- ========================================================================
-- When: 2026-12-16
-- What: itsm.TicketNotificationSetting for company and request-type mail
--       on/off switches. Unique company + request type + event key.
-- Why:  Owner-confirmed notification matrix. Do not run unless the named
--       environment is authorized. Default behaviour with no rows is On.
-- ========================================================================

SET NOCOUNT ON;

IF OBJECT_ID(N'itsm.TicketNotificationSetting', N'U') IS NULL
BEGIN
    CREATE TABLE itsm.TicketNotificationSetting
    (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_TicketNotificationSetting PRIMARY KEY,
        CompanyId int NOT NULL,
        RequestTypeId int NULL,
        EventKey varchar(50) NOT NULL,
        IsEnabled bit NOT NULL CONSTRAINT DF_TicketNotificationSetting_IsEnabled DEFAULT (1),
        ModifiedOn datetime NOT NULL,
        ModifiedByCode varchar(50) NULL
    );

    CREATE UNIQUE INDEX UX_TicketNotificationSetting_Company_Type_Event
        ON itsm.TicketNotificationSetting (CompanyId, EventKey, RequestTypeId);

    PRINT N'Created itsm.TicketNotificationSetting.';
END
ELSE
BEGIN
    PRINT N'itsm.TicketNotificationSetting already exists.';
END
GO
