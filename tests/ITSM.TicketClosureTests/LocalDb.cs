using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.Entity.Infrastructure;
using System.Data.SqlClient;
using AnmolDristi.ITSM.DAL;

namespace AnmolDristi.ITSM.TicketClosureTests
{
    /// <summary>
    /// When: 2026-12-10
    /// What: Disposable LocalDB catalog for TicketClosureService tests only.
    /// Why:  Refuse any DbConn that is not this catalog so LIVE/UAT cannot be touched.
    /// </summary>
    internal static class LocalDb
    {
        public const string RequiredDataSource = @"(localdb)\MSSQLLocalDB";
        public const string RequiredCatalog = "AnmolDristi_ItsmTicketClosureIT";
        public const int CompanyId = 10;
        public const int OtherCompanyId = 20;
        public const string AgentCode = "CLAGT1";
        public const string RequesterCode = "CLREQ1";

        private const string EnforcedForeignKeyPairs =
            "(N'TicketAuditLog', N'Tickets'), (N'TicketComments', N'Tickets')";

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
        }

        public static void SeedLookups()
        {
            Exec(
                "SET IDENTITY_INSERT dbo.MST_Branch ON; "
                + "INSERT dbo.MST_Branch (Id, Branch_ID, Branch_Description) VALUES (1, 1, 'IT Branch'); "
                + "SET IDENTITY_INSERT dbo.MST_Branch OFF; "
                + "INSERT dbo.MST_UserMaster (EmployeeCode, EmployeeName, Email, PlantId, BranchId, CompanyId, EmployeeStatus) VALUES "
                + "('" + AgentCode + "', 'Closure Agent', NULL, 1, 1, " + CompanyId + ", 'Active'), "
                + "('" + RequesterCode + "', 'Closure Requester', 'clreq@example.invalid', 1, 1, " + CompanyId + ", 'Active'); "
                + "SET IDENTITY_INSERT itsm.MST_TicketStatus ON; "
                + "INSERT itsm.MST_TicketStatus (Id, Name, IsTerminal, IsActive) VALUES "
                + "(1, 'In Progress', 0, 1), (2, 'Resolved', 0, 1), (3, 'Closed', 1, 1); "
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
                "DELETE FROM itsm.TicketAuditLog; DELETE FROM itsm.TicketComments; "
                + "DELETE FROM itsm.TicketApprovals; DELETE FROM itsm.TicketSlaMonitorEvent; "
                + "DELETE FROM itsm.TicketSlaClock; DELETE FROM itsm.Tickets;");
        }

        public static int SeedResolvedTicket(
            string ticketNumber,
            DateTime resolvedOn,
            int companyId)
        {
            return Scalar(
                "INSERT itsm.Tickets (TicketNumber, RequestTypeId, Title, RequesterCode, AssigneeCode, BranchId, CompanyId, "
                + "CategoryId, SubCategoryId, ImpactId, UrgencyId, PriorityId, StatusId, CreatedOn, CreatedByCode, "
                + "ResolvedOn, ResolutionText) "
                + "VALUES (@n, 1, 'Auto-close fixture', '" + RequesterCode + "', '" + AgentCode + "', 1, @c, "
                + "1, 1, 1, 1, 1, 2, DATEADD(day, -5, @r), '" + RequesterCode + "', @r, N'Resolved for fixture'); "
                + "SELECT CAST(SCOPE_IDENTITY() AS int);",
                new SqlParameter("@n", ticketNumber),
                new SqlParameter("@c", companyId),
                new SqlParameter("@r", resolvedOn));
        }

        public static void SetStatus(int ticketId, int statusId)
        {
            Exec(
                "UPDATE itsm.Tickets SET StatusId = @s WHERE Id = @t",
                new SqlParameter("@s", statusId),
                new SqlParameter("@t", ticketId));
        }

        public static void SetClosedOn(int ticketId, DateTime closedOn)
        {
            Exec(
                "UPDATE itsm.Tickets SET StatusId = 3, ClosedOn = @c WHERE Id = @t",
                new SqlParameter("@c", closedOn),
                new SqlParameter("@t", ticketId));
        }

        public static TicketSnapshot ReadTicket(int ticketId)
        {
            using (var connection = Open())
            using (var cmd = connection.CreateCommand())
            {
                cmd.CommandText =
                    "SELECT StatusId, CompanyId, ClosedOn, ModifiedByCode FROM itsm.Tickets WHERE Id = @t";
                cmd.Parameters.Add(new SqlParameter("@t", ticketId));
                using (var reader = cmd.ExecuteReader())
                {
                    if (!reader.Read())
                    {
                        return null;
                    }

                    return new TicketSnapshot
                    {
                        StatusId = reader.GetInt32(0),
                        CompanyId = reader.IsDBNull(1) ? (int?)null : reader.GetInt32(1),
                        ClosedOn = reader.IsDBNull(2) ? (DateTime?)null : reader.GetDateTime(2),
                        ModifiedByCode = reader.IsDBNull(3) ? null : reader.GetString(3)
                    };
                }
            }
        }

        public static int CountAudits(int ticketId, string actionType)
        {
            return Scalar(
                "SELECT COUNT(1) FROM itsm.TicketAuditLog WHERE TicketId = @t AND ActionType = @a",
                new SqlParameter("@t", ticketId),
                new SqlParameter("@a", actionType));
        }

        public static void AddAutoCloseAuditFault()
        {
            Exec(
                "ALTER TABLE itsm.TicketAuditLog ADD CONSTRAINT CK_IT_RejectAutoClose "
                + "CHECK (ActionType <> N'AutoClose')");
        }

        public static void RemoveAutoCloseAuditFault()
        {
            Exec(
                "IF OBJECT_ID(N'itsm.CK_IT_RejectAutoClose', N'C') IS NOT NULL "
                + "ALTER TABLE itsm.TicketAuditLog DROP CONSTRAINT CK_IT_RejectAutoClose");
        }

        public static void DeactivateClosedStatus()
        {
            Exec("UPDATE itsm.MST_TicketStatus SET IsActive = 0 WHERE Name = N'Closed'");
        }

        public static void ActivateClosedStatus()
        {
            Exec("UPDATE itsm.MST_TicketStatus SET IsActive = 1 WHERE Name = N'Closed'");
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
                if (parameters != null)
                {
                    cmd.Parameters.AddRange(parameters);
                }

                return cmd.ExecuteNonQuery();
            }
        }

        public static int Scalar(string sql, params SqlParameter[] parameters)
        {
            using (var connection = Open())
            using (var cmd = connection.CreateCommand())
            {
                cmd.CommandText = sql;
                if (parameters != null)
                {
                    cmd.Parameters.AddRange(parameters);
                }

                return Convert.ToInt32(cmd.ExecuteScalar());
            }
        }

        private static string MasterConnectionString()
        {
            var builder = new SqlConnectionStringBuilder(ConnectionString);
            builder.InitialCatalog = "master";
            return builder.ConnectionString;
        }
    }

    internal sealed class TicketSnapshot
    {
        public int StatusId { get; set; }

        public int? CompanyId { get; set; }

        public DateTime? ClosedOn { get; set; }

        public string ModifiedByCode { get; set; }
    }
}
