using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.Entity.Infrastructure;
using System.Data.SqlClient;
using AnmolDristi.ITSM.DAL;

namespace AnmolDristi.ITSM.NotificationTests
{
    /// <summary>
    /// Disposable LocalDB database for this test run only. Schema is the
    /// ItsmDbContext model DDL; every foreign key is NOCHECK so only the rows
    /// the notification paths read need to be seeded. dbo.NotificationQueue is
    /// a stand-in with only the columns the ITSM insert writes. Gate 1
    /// eligibility also needs the non-EF RBAC surface (MST_UserMaster.Id,
    /// dbo.Role, dbo.UserRole) — same LocalDB pattern as AuthDb.CreateSchema.
    /// </summary>
    internal static class NotificationDb
    {
        public const string RequiredDataSource = @"(localdb)\MSSQLLocalDB";
        public const string RequiredCatalog = "AnmolDristi_ItsmNotificationIT";

        public const int Company = 10;

        public const int StatusNew = 1;
        public const int StatusPendingApproval = 2;
        public const int StatusInProgress = 3;
        public const int StatusOnHold = 4;
        public const int StatusResolved = 5;
        public const int StatusClosed = 6;
        public const int StatusCancelled = 7;
        public const int StatusRejected = 8;

        public const int RequestTypeIncident = 1;
        public const int RequestTypeServiceRequest = 2;

        public const string Requester = "NT_REQ";
        public const string Manager = "NT_MGR";
        public const string ItHead = "NT_ITH";
        public const string MappedAgent = "NT_AGT";
        public const string OtherAgent = "NT_AG2";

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

        public static void CreateSchema()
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
                + "SELECT @sql = @sql + N'ALTER TABLE ' + QUOTENAME(SCHEMA_NAME(t.schema_id)) + N'.' + QUOTENAME(t.name) "
                + "+ N' NOCHECK CONSTRAINT ' + QUOTENAME(fk.name) + N'; ' "
                + "FROM sys.foreign_keys fk JOIN sys.tables t ON fk.parent_object_id = t.object_id; "
                + "EXEC (@sql);");

            Exec(
                "CREATE TABLE dbo.NotificationQueue (Id int IDENTITY(1,1) PRIMARY KEY, FormSubmissionId int NOT NULL, "
                + "EscalationLevel int NOT NULL, RecipientEmail nvarchar(256) NOT NULL, RecipientName nvarchar(256) NULL, "
                + "Subject nvarchar(500) NOT NULL, Body nvarchar(max) NOT NULL, NotificationType nvarchar(20) NOT NULL, "
                + "Status nvarchar(20) NOT NULL, SourceModule nvarchar(20) NULL)");

            // Mirror AuthDb.CreateSchema (Decision A / Gate 1): EF model does not
            // map Role/UserRole or MST_UserMaster.Id. ItsmAgentRoleLookup joins
            // those objects for ITSM_Agent eligibility on create/assign paths.
            Exec(
                "IF COL_LENGTH('dbo.MST_UserMaster', 'Id') IS NULL "
                + "ALTER TABLE dbo.MST_UserMaster ADD Id int IDENTITY(1,1) NOT NULL; "
                + "CREATE TABLE dbo.Role (RoleId int NOT NULL PRIMARY KEY, RoleKey nvarchar(100) NOT NULL); "
                + "CREATE TABLE dbo.UserRole (UserId int NOT NULL, RoleId int NOT NULL);");
        }

        public static void Seed()
        {
            Exec(
                "SET IDENTITY_INSERT dbo.MST_Branch ON; "
                + "INSERT dbo.MST_Branch (Id, Branch_ID, Branch_Description) VALUES (1, 1, 'IT Branch'); "
                + "SET IDENTITY_INSERT dbo.MST_Branch OFF; "
                + "INSERT dbo.MST_UserMaster (EmployeeCode, EmployeeName, Email, PlantId, BranchId, CompanyId, EmployeeStatus, ReportingManagerCode) VALUES "
                + User(Requester, Manager) + ", "
                + User(Manager, null) + ", "
                + User(ItHead, null) + ", "
                + User(MappedAgent, null) + ", "
                + User(OtherAgent, null) + "; "
                + "SET IDENTITY_INSERT itsm.MST_TicketStatus ON; "
                + "INSERT itsm.MST_TicketStatus (Id, Name, IsTerminal, IsActive) VALUES "
                + "(" + StatusNew + ", 'New', 0, 1), (" + StatusPendingApproval + ", 'Pending Approval', 0, 1), "
                + "(" + StatusInProgress + ", 'In Progress', 0, 1), (" + StatusOnHold + ", 'On Hold', 0, 1), "
                + "(" + StatusResolved + ", 'Resolved', 0, 1), (" + StatusClosed + ", 'Closed', 1, 1), "
                + "(" + StatusCancelled + ", 'Cancelled', 1, 1), (" + StatusRejected + ", 'Rejected', 1, 1); "
                + "SET IDENTITY_INSERT itsm.MST_TicketStatus OFF; "
                + "SET IDENTITY_INSERT itsm.MST_RequestType ON; "
                + "INSERT itsm.MST_RequestType (Id, Code, Name, Prefix, RequiresManagerApproval, RequiresItHeadApproval, IsActive) VALUES "
                + "(" + RequestTypeIncident + ", 'INC', 'Incident', 'IN', 0, 0, 1), "
                + "(" + RequestTypeServiceRequest + ", 'SR', 'Service Request', 'SR', 1, 1, 1); "
                + "SET IDENTITY_INSERT itsm.MST_RequestType OFF; "
                + "SET IDENTITY_INSERT itsm.MST_Priority ON; "
                + "INSERT itsm.MST_Priority (Id, Code, Name, SlaResolutionHours, IsActive) VALUES (1, 'P4', 'Low', 72, 1); "
                + "SET IDENTITY_INSERT itsm.MST_Priority OFF; "
                + "SET IDENTITY_INSERT itsm.MST_Category ON; "
                + "INSERT itsm.MST_Category (Id, Name, SortOrder, IsActive) VALUES (1, 'Hardware', 1, 1); "
                + "SET IDENTITY_INSERT itsm.MST_Category OFF; "
                + "INSERT itsm.MST_ApprovalConfiguration (ItHeadApproverCode, IsActive, CreatedOn) VALUES ('" + ItHead + "', 1, GETDATE()); "
                + "INSERT itsm.MST_SupportMapping (CompanyId, BranchId, CategoryId, SubCategoryId, ItemId, SupportAgentCode, "
                + "IsBranchDefault, IsActive, CreatedOn) VALUES (" + Company + ", NULL, 1, NULL, NULL, '" + MappedAgent + "', 0, 1, GETDATE()); "
                // Gate 1: mapped/other agents must hold RoleKey ITSM_Agent so
                // ItsmAgentRoleLookup / ProjectIndividuals remain fail-closed
                // for non-agents without bypassing production eligibility.
                + "INSERT dbo.Role (RoleId, RoleKey) VALUES (1, N'ITSM_Agent'), (2, N'ITSMAdmin'); "
                + "INSERT dbo.UserRole (UserId, RoleId) "
                + "SELECT u.Id, 1 FROM dbo.MST_UserMaster u WHERE u.EmployeeCode IN ('"
                + MappedAgent + "', '" + OtherAgent + "');");
        }

        public static void ResetData()
        {
            Exec(
                "DELETE FROM dbo.NotificationQueue; DELETE FROM itsm.TicketApprovals; "
                + "DELETE FROM itsm.TicketAuditLog; DELETE FROM itsm.TicketSlaClock; DELETE FROM itsm.Tickets;");
        }

        public static string EmailOf(string employeeCode)
        {
            return employeeCode.ToLowerInvariant() + "@example.invalid";
        }

        /// <summary>Inserts a group-less ticket of the disposable company and returns its id.</summary>
        public static int SeedTicket(string ticketNumber, int statusId, string assigneeCode, DateTime? resolvedOn)
        {
            return Scalar(
                "INSERT itsm.Tickets (TicketNumber, RequestTypeId, Title, RequesterCode, AssigneeCode, BranchId, CompanyId, "
                + "CategoryId, SubCategoryId, ImpactId, UrgencyId, PriorityId, StatusId, SupportGroupId, ResolvedOn, CreatedOn, CreatedByCode) "
                + "VALUES (@n, 1, 'Laptop will not boot', '" + Requester + "', @a, 1, " + Company + ", "
                + "1, 1, 1, 1, 1, @s, NULL, @r, DATEADD(hour, -2, GETDATE()), '" + Requester + "'); "
                + "SELECT CAST(SCOPE_IDENTITY() AS int);",
                new SqlParameter("@n", ticketNumber),
                new SqlParameter("@a", (object)assigneeCode ?? DBNull.Value),
                new SqlParameter("@s", statusId),
                new SqlParameter("@r", (object)resolvedOn ?? DBNull.Value));
        }

        public static void SeedPendingApproval(int ticketId, string level, string approverCode)
        {
            Exec(
                "INSERT itsm.TicketApprovals (TicketId, ApprovalLevel, ApproverCode, ApprovalStatus, CreatedOn) "
                + "VALUES (" + ticketId + ", '" + level + "', '" + approverCode + "', 'Pending', GETDATE());");
        }

        public static byte[] RowVersion(int ticketId)
        {
            using (var connection = Open())
            using (var cmd = connection.CreateCommand())
            {
                cmd.CommandText = "SELECT RowVersion FROM itsm.Tickets WHERE Id = " + ticketId;
                return (byte[])cmd.ExecuteScalar();
            }
        }

        public sealed class QueueRow
        {
            public int TicketId;
            public string Recipient;
            public string Subject;
            public string Body;
        }

        public static List<QueueRow> Queue()
        {
            var rows = new List<QueueRow>();
            using (var connection = Open())
            using (var cmd = connection.CreateCommand())
            {
                cmd.CommandText =
                    "SELECT FormSubmissionId, RecipientEmail, Subject, Body FROM dbo.NotificationQueue "
                    + "WHERE SourceModule = 'ITSM' AND Status = 'Pending' ORDER BY Id";
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        rows.Add(new QueueRow
                        {
                            TicketId = reader.GetInt32(0),
                            Recipient = reader.GetString(1),
                            Subject = reader.GetString(2),
                            Body = reader.GetString(3)
                        });
                    }
                }
            }

            return rows;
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

        private static SqlConnection Open()
        {
            var connection = new SqlConnection(ConnectionString);
            connection.Open();
            return connection;
        }

        private static string User(string code, string reportingManager)
        {
            return "('" + code + "', '" + code + " Name', '" + EmailOf(code) + "', 1, 1, " + Company + ", 'Active', "
                + (reportingManager == null ? "NULL" : "'" + reportingManager + "'") + ")";
        }

        private static string MasterConnectionString()
        {
            var builder = new SqlConnectionStringBuilder(ConnectionString);
            builder.InitialCatalog = "master";
            return builder.ConnectionString;
        }
    }
}
