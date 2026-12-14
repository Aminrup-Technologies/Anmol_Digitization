using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.Entity.Infrastructure;
using System.Data.SqlClient;
using AnmolDristi.ITSM.DAL;

namespace AnmolDristi.ITSM.SlaMonitorIntegrationTests
{
    /// <summary>
    /// Disposable LocalDB database for this test run only. The schema comes
    /// from the ItsmDbContext model; the two unique indexes are the verbatim
    /// statements from AnmolDristi/Database/itsm_r7_AddSlaTatMonitoring_from_AddSupportGroups.sql.
    /// </summary>
    internal static class LocalDb
    {
        public const string RequiredDataSource = @"(localdb)\MSSQLLocalDB";
        public const string RequiredCatalog = "AnmolDristi_ItsmSlaMonitorIT";
        public const int CompanyId = 10;
        public const string AgentCode = "ITAGT1";
        public const string RequesterCode = "ITREQ1";
        public const string ApproverCode = "ITAPR1";

        // Foreign keys kept enforced (child table -> parent table); every other
        // model FK is NOCHECK so lookup rows the scenarios never read need not
        // be seeded.
        private const string EnforcedForeignKeyPairs =
            "(N'TicketSlaMonitorEvent', N'TicketSlaClock'), (N'TicketSlaClock', N'Tickets'), "
            + "(N'TicketAuditLog', N'Tickets'), (N'TicketComments', N'Tickets')";

        public static string ConnectionString
        {
            get { return ConfigurationManager.ConnectionStrings["DbConn"].ConnectionString; }
        }

        public static string GuardFailure()
        {
            var setting = ConfigurationManager.ConnectionStrings["DbConn"];
            if (setting == null)
            {
                return "DbConn is not configured for the test process.";
            }

            var builder = new SqlConnectionStringBuilder(setting.ConnectionString);
            if (!string.Equals(builder.DataSource, RequiredDataSource, StringComparison.OrdinalIgnoreCase)
                || !string.Equals(builder.InitialCatalog, RequiredCatalog, StringComparison.Ordinal))
            {
                return "DbConn is not the disposable LocalDB test database; refusing to run.";
            }

            return null;
        }

        public static string ProbeLocalDb()
        {
            try
            {
                using (var connection = new SqlConnection(MasterConnectionString()))
                {
                    connection.Open();
                    return null;
                }
            }
            catch (SqlException ex)
            {
                return "LocalDB is not reachable (SQL error " + ex.Number + ").";
            }
        }

        public static void DropDatabase()
        {
            SqlConnection.ClearAllPools();
            using (var connection = new SqlConnection(MasterConnectionString()))
            {
                connection.Open();
                using (var cmd = connection.CreateCommand())
                {
                    cmd.CommandText =
                        "IF DB_ID(N'" + RequiredCatalog + "') IS NOT NULL BEGIN "
                        + "ALTER DATABASE [" + RequiredCatalog + "] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; "
                        + "DROP DATABASE [" + RequiredCatalog + "]; END";
                    cmd.ExecuteNonQuery();
                }
            }
        }

        /// <summary>
        /// Model DDL (not the repo's explicit migrations, which require the
        /// pre-existing legacy dbo tables), then the repo's verbatim unique
        /// indexes and monitor-event foreign key.
        /// </summary>
        public static List<string> CreateSchema()
        {
            using (var connection = new SqlConnection(MasterConnectionString()))
            {
                connection.Open();
                using (var cmd = connection.CreateCommand())
                {
                    cmd.CommandText = "CREATE DATABASE [" + RequiredCatalog + "]";
                    cmd.ExecuteNonQuery();
                }
            }

            Exec("CREATE SCHEMA itsm");
            string script;
            using (var context = new ItsmDbContext())
            {
                script = ((IObjectContextAdapter)context).ObjectContext.CreateDatabaseScript();
            }

            Exec(script);

            Exec(
                "DECLARE @sql nvarchar(max) = N''; "
                + "SELECT @sql = @sql + N'ALTER TABLE [itsm].[TicketSlaMonitorEvent] DROP CONSTRAINT ' + QUOTENAME(name) + N'; ' "
                + "FROM sys.foreign_keys WHERE parent_object_id = OBJECT_ID(N'itsm.TicketSlaMonitorEvent'); "
                + "EXEC (@sql);");
            Exec("CREATE UNIQUE INDEX [UX_TicketSlaClock_Ticket_Metric] ON [itsm].[TicketSlaClock]([TicketId], [MetricCode])");
            Exec("CREATE INDEX [IX_ClockId] ON [itsm].[TicketSlaMonitorEvent]([ClockId])");
            Exec("CREATE UNIQUE INDEX [UX_TicketSlaMonitorEvent_Clock_Type] ON [itsm].[TicketSlaMonitorEvent]([ClockId], [EventType])");
            Exec("CREATE INDEX [IX_TicketSlaMonitorEvent_Company] ON [itsm].[TicketSlaMonitorEvent]([CompanyId])");
            Exec("ALTER TABLE [itsm].[TicketSlaMonitorEvent] ADD CONSTRAINT [FK_itsm.TicketSlaMonitorEvent_itsm.TicketSlaClock_ClockId] "
                + "FOREIGN KEY ([ClockId]) REFERENCES [itsm].[TicketSlaClock] ([Id])");

            var pairs =
                "FROM sys.foreign_keys fk "
                + "JOIN sys.tables t ON fk.parent_object_id = t.object_id "
                + "JOIN sys.tables r ON fk.referenced_object_id = r.object_id "
                + "LEFT JOIN (VALUES " + EnforcedForeignKeyPairs + ") k(child, parent) ON k.child = t.name AND k.parent = r.name ";
            Exec(
                "DECLARE @sql nvarchar(max) = N''; "
                + "SELECT @sql = @sql + N'ALTER TABLE ' + QUOTENAME(SCHEMA_NAME(t.schema_id)) + N'.' + QUOTENAME(t.name) "
                + "+ N' NOCHECK CONSTRAINT ' + QUOTENAME(fk.name) + N'; ' "
                + pairs + "WHERE k.child IS NULL; "
                + "EXEC (@sql);");

            var enforced = new List<string>();
            using (var connection = Open())
            using (var cmd = connection.CreateCommand())
            {
                cmd.CommandText =
                    "SELECT t.name + N'->' + r.name + N' [' + fk.name + N']' " + pairs
                    + "WHERE k.child IS NOT NULL AND fk.is_disabled = 0 AND fk.is_not_trusted = 0 ORDER BY t.name";
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        enforced.Add(reader.GetString(0));
                    }
                }
            }

            return enforced;
        }

        public static void SeedLookups()
        {
            Exec(
                "SET IDENTITY_INSERT dbo.MST_Branch ON; "
                + "INSERT dbo.MST_Branch (Id, Branch_ID, Branch_Description) VALUES (1, 1, 'IT Branch'); "
                + "SET IDENTITY_INSERT dbo.MST_Branch OFF; "
                + "INSERT dbo.MST_UserMaster (EmployeeCode, EmployeeName, Email, PlantId, BranchId, CompanyId, EmployeeStatus) VALUES "
                + "('" + AgentCode + "', 'IT Agent', NULL, 1, 1, " + CompanyId + ", 'Active'), "
                + "('" + ApproverCode + "', 'IT Approver', NULL, 1, 1, " + CompanyId + ", 'Active'), "
                + "('" + RequesterCode + "', 'IT Requester', 'requester@example.invalid', 1, 1, " + CompanyId + ", 'Active'); "
                + "SET IDENTITY_INSERT itsm.MST_TicketStatus ON; "
                + "INSERT itsm.MST_TicketStatus (Id, Name, IsTerminal, IsActive) VALUES "
                + "(1, 'In Progress', 0, 1), (2, 'Pending Approval', 0, 1), (3, 'Rejected', 1, 1); "
                + "SET IDENTITY_INSERT itsm.MST_TicketStatus OFF; "
                + "SET IDENTITY_INSERT itsm.MST_RequestType ON; "
                + "INSERT itsm.MST_RequestType (Id, Code, Name, Prefix, RequiresManagerApproval, RequiresItHeadApproval, IsVisibleOnCreate, IsActive) "
                + "VALUES (1, 'INC', 'Incident', 'IN', 0, 0, 1, 1); "
                + "SET IDENTITY_INSERT itsm.MST_RequestType OFF; "
                + "SET IDENTITY_INSERT itsm.MST_Priority ON; "
                + "INSERT itsm.MST_Priority (Id, Code, Name, SlaResolutionHours, IsActive) VALUES (1, 'P3', 'Medium', 24, 1); "
                + "SET IDENTITY_INSERT itsm.MST_Priority OFF; "
                + "SET IDENTITY_INSERT itsm.MST_Category ON; "
                + "INSERT itsm.MST_Category (Id, Name, SortOrder, IsActive) VALUES (1, 'Hardware', 1, 1); "
                + "SET IDENTITY_INSERT itsm.MST_Category OFF;");
        }

        public static void ResetData()
        {
            Exec(
                "DELETE FROM itsm.TicketSlaMonitorEvent; DELETE FROM itsm.TicketComments; "
                + "DELETE FROM itsm.TicketApprovals; DELETE FROM dbo.NotificationQueue; "
                + "DELETE FROM itsm.TicketAuditLog; DELETE FROM itsm.TicketSlaClock; DELETE FROM itsm.Tickets;");
        }

        /// <summary>
        /// Disposable stand-in for the legacy dbo.NotificationQueue the ITSM
        /// notification insert targets; only the columns that insert writes.
        /// </summary>
        public static void CreateNotificationQueue()
        {
            Exec(
                "CREATE TABLE dbo.NotificationQueue (Id int IDENTITY(1,1) PRIMARY KEY, FormSubmissionId int NOT NULL, "
                + "EscalationLevel int NOT NULL, RecipientEmail nvarchar(256) NOT NULL, RecipientName nvarchar(256) NULL, "
                + "Subject nvarchar(500) NOT NULL, Body nvarchar(max) NOT NULL, NotificationType nvarchar(20) NOT NULL, "
                + "Status nvarchar(20) NOT NULL, SourceModule nvarchar(20) NULL)");
        }

        public static int SeedPendingApprovalTicket(string ticketNumber)
        {
            var ticketId = SeedTicket(ticketNumber);
            Exec("UPDATE itsm.Tickets SET StatusId = 2 WHERE Id = " + ticketId + "; "
                + "INSERT itsm.TicketApprovals (TicketId, ApprovalLevel, ApproverCode, ApprovalStatus, CreatedOn) "
                + "VALUES (" + ticketId + ", 'Manager', '" + ApproverCode + "', 'Pending', GETDATE());");
            return ticketId;
        }

        public static void AddNotificationFault()
        {
            Exec("ALTER TABLE dbo.NotificationQueue ADD CONSTRAINT CK_IT_RejectNotification CHECK (SourceModule <> 'ITSM')");
        }

        public static void RemoveNotificationFault()
        {
            Exec("IF OBJECT_ID(N'dbo.CK_IT_RejectNotification', N'C') IS NOT NULL "
                + "ALTER TABLE dbo.NotificationQueue DROP CONSTRAINT CK_IT_RejectNotification");
        }

        public static int SeedTicket(string ticketNumber)
        {
            return Scalar(
                "INSERT itsm.Tickets (TicketNumber, RequestTypeId, Title, RequesterCode, AssigneeCode, BranchId, CompanyId, "
                + "CategoryId, SubCategoryId, ImpactId, UrgencyId, PriorityId, StatusId, CreatedOn, CreatedByCode) "
                + "VALUES (@n, 1, 'Printer offline', '" + RequesterCode + "', '" + AgentCode + "', 1, " + CompanyId + ", "
                + "1, 1, 1, 1, 1, 1, DATEADD(hour, -6, GETDATE()), '" + RequesterCode + "'); "
                + "SELECT CAST(SCOPE_IDENTITY() AS int);",
                new SqlParameter("@n", ticketNumber));
        }

        public static int SeedClock(int ticketId, string metricCode, DateTime? warningDue, DateTime targetDue)
        {
            return Scalar(
                "INSERT itsm.TicketSlaClock (TicketId, CompanyId, MetricCode, PolicyId, SnapshotId, CalendarVersionId, "
                + "ClockStart, TargetDue, WarningDue, AccumulatedPauseMinutes, BreachState) "
                + "VALUES (@t, " + CompanyId + ", @m, 1, 1, 1, DATEADD(hour, -6, GETDATE()), @due, @warn, 0, 'Ok'); "
                + "SELECT CAST(SCOPE_IDENTITY() AS int);",
                new SqlParameter("@t", ticketId),
                new SqlParameter("@m", metricCode),
                new SqlParameter("@due", targetDue),
                new SqlParameter("@warn", (object)warningDue ?? DBNull.Value));
        }

        public static int InsertEventFromOtherSession(int clockId, int ticketId, string metricCode, string eventType)
        {
            return Scalar(
                "INSERT itsm.TicketSlaMonitorEvent (TicketId, CompanyId, ClockId, MetricCode, EventType, DetectedOn) "
                + "VALUES (@t, " + CompanyId + ", @c, @m, @e, GETDATE()); SELECT CAST(SCOPE_IDENTITY() AS int);",
                new SqlParameter("@t", ticketId),
                new SqlParameter("@c", clockId),
                new SqlParameter("@m", metricCode),
                new SqlParameter("@e", eventType));
        }

        public static void AddEventTypeFault(string rejectedEventType)
        {
            Exec("ALTER TABLE itsm.TicketSlaMonitorEvent ADD CONSTRAINT CK_IT_RejectEventType CHECK (EventType <> '"
                + rejectedEventType + "')");
        }

        public static void RemoveEventTypeFault()
        {
            Exec("IF OBJECT_ID(N'itsm.CK_IT_RejectEventType', N'C') IS NOT NULL "
                + "ALTER TABLE itsm.TicketSlaMonitorEvent DROP CONSTRAINT CK_IT_RejectEventType");
        }

        public static SqlConnection Open()
        {
            var connection = new SqlConnection(ConnectionString);
            connection.Open();
            return connection;
        }

        public static int Exec(string sql, params SqlParameter[] parameters)
        {
            using (var connection = Open())
            using (var cmd = connection.CreateCommand())
            {
                cmd.CommandText = sql;
                cmd.Parameters.AddRange(parameters);
                return cmd.ExecuteNonQuery();
            }
        }

        public static int Scalar(string sql, params SqlParameter[] parameters)
        {
            using (var connection = Open())
            using (var cmd = connection.CreateCommand())
            {
                cmd.CommandText = sql;
                cmd.Parameters.AddRange(parameters);
                var value = cmd.ExecuteScalar();
                return value == null || value == DBNull.Value ? 0 : Convert.ToInt32(value);
            }
        }

        public static string Text(string sql, params SqlParameter[] parameters)
        {
            using (var connection = Open())
            using (var cmd = connection.CreateCommand())
            {
                cmd.CommandText = sql;
                cmd.Parameters.AddRange(parameters);
                var value = cmd.ExecuteScalar();
                return value == null || value == DBNull.Value ? null : Convert.ToString(value);
            }
        }

        private static string MasterConnectionString()
        {
            var builder = new SqlConnectionStringBuilder(ConnectionString);
            builder.InitialCatalog = "master";
            return builder.ConnectionString;
        }
    }
}
