using System;
using System.Configuration;
using System.Data.Entity.Infrastructure;
using System.Data.SqlClient;
using AnmolDristi.ITSM.DAL;

namespace AnmolDristi.ITSM.AuthorizationIntegrationTests
{
    /// <summary>
    /// Disposable LocalDB database for this test run only. Schema is the
    /// ItsmDbContext model DDL; every foreign key is NOCHECK so only the rows
    /// the authorization paths read need to be seeded.
    /// </summary>
    internal static class AuthDb
    {
        public const string RequiredDataSource = @"(localdb)\MSSQLLocalDB";
        public const string RequiredCatalog = "AnmolDristi_ItsmAuthorizationIT";

        public const int CompanyA = 10;
        public const int CompanyB = 20;

        public const int StatusNew = 1;
        public const int StatusPendingApproval = 2;
        public const int StatusInProgress = 3;

        /// <summary>Active group of company A.</summary>
        public const int GroupA = 1;

        /// <summary>Inactive group of company A.</summary>
        public const int GroupInactive = 2;

        /// <summary>Active group owned by company B.</summary>
        public const int GroupOfB = 3;

        public const string Member1 = "AG_M1";
        public const string Member2 = "AG_M2";
        public const string Member3 = "AG_M3";
        public const string InactiveMembership = "AG_OFF";
        public const string InactiveEmployee = "AG_INA";
        public const string NonMember = "AG_N";
        public const string MappedAgent = "AG_MAP";
        public const string InactiveGroupMember = "AG_G2";
        public const string ForeignGroupMember = "AG_G3";
        public const string OtherCompanyEmployee = "AG_X";
        public const string Requester = "REQ1";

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

            // Disposable stand-in for the legacy queue the ITSM notification insert targets.
            Exec(
                "CREATE TABLE dbo.NotificationQueue (Id int IDENTITY(1,1) PRIMARY KEY, FormSubmissionId int NOT NULL, "
                + "EscalationLevel int NOT NULL, RecipientEmail nvarchar(256) NOT NULL, RecipientName nvarchar(256) NULL, "
                + "Subject nvarchar(500) NOT NULL, Body nvarchar(max) NOT NULL, NotificationType nvarchar(20) NOT NULL, "
                + "Status nvarchar(20) NOT NULL, SourceModule nvarchar(20) NULL)");
        }

        public static void Seed()
        {
            Exec(
                "SET IDENTITY_INSERT dbo.MST_Branch ON; "
                + "INSERT dbo.MST_Branch (Id, Branch_ID, Branch_Description) VALUES (1, 1, 'IT Branch'); "
                + "SET IDENTITY_INSERT dbo.MST_Branch OFF; "
                + "INSERT dbo.MST_UserMaster (EmployeeCode, EmployeeName, Email, PlantId, BranchId, CompanyId, EmployeeStatus) VALUES "
                + User(Member1, CompanyA, "Active") + ", "
                + User(Member2, CompanyA, "Active") + ", "
                + User(Member3, CompanyA, "Active") + ", "
                + User(InactiveMembership, CompanyA, "Active") + ", "
                + User(InactiveEmployee, CompanyA, "Inactive") + ", "
                + User(NonMember, CompanyA, "Active") + ", "
                + User(MappedAgent, CompanyA, "Active") + ", "
                + User(InactiveGroupMember, CompanyA, "Active") + ", "
                + User(ForeignGroupMember, CompanyA, "Active") + ", "
                + User(OtherCompanyEmployee, CompanyB, "Active") + ", "
                + User(Requester, CompanyA, "Active") + "; "
                + "SET IDENTITY_INSERT itsm.MST_TicketStatus ON; "
                + "INSERT itsm.MST_TicketStatus (Id, Name, IsTerminal, IsActive) VALUES "
                + "(" + StatusNew + ", 'New', 0, 1), (" + StatusPendingApproval + ", 'Pending Approval', 0, 1), "
                + "(" + StatusInProgress + ", 'In Progress', 0, 1); "
                + "SET IDENTITY_INSERT itsm.MST_TicketStatus OFF; "
                + "SET IDENTITY_INSERT itsm.MST_SupportGroup ON; "
                + "INSERT itsm.MST_SupportGroup (Id, CompanyId, BranchId, Name, IsActive, IsCompanyDefault, CreatedOn) VALUES "
                + "(" + GroupA + ", " + CompanyA + ", NULL, 'Service Desk A', 1, 0, GETDATE()), "
                + "(" + GroupInactive + ", " + CompanyA + ", NULL, 'Retired Desk A', 0, 0, GETDATE()), "
                + "(" + GroupOfB + ", " + CompanyB + ", NULL, 'Service Desk B', 1, 0, GETDATE()); "
                + "SET IDENTITY_INSERT itsm.MST_SupportGroup OFF; "
                + "INSERT itsm.MST_SupportGroupMember (SupportGroupId, EmployeeCode, IsTeamLeader, IsActive, CreatedOn) VALUES "
                + Membership(GroupA, Member1, true, true) + ", "
                + Membership(GroupA, Member2, false, true) + ", "
                + Membership(GroupA, Member3, false, true) + ", "
                + Membership(GroupA, InactiveMembership, false, false) + ", "
                + Membership(GroupA, InactiveEmployee, false, true) + ", "
                + Membership(GroupA, OtherCompanyEmployee, false, true) + ", "
                + Membership(GroupInactive, InactiveGroupMember, true, true) + ", "
                + Membership(GroupOfB, ForeignGroupMember, true, true) + "; "
                + "INSERT itsm.MST_SupportMapping (CompanyId, BranchId, CategoryId, SubCategoryId, ItemId, SupportAgentCode, "
                + "IsBranchDefault, IsActive, CreatedOn) VALUES (" + CompanyA + ", NULL, 1, NULL, NULL, '" + MappedAgent + "', 0, 1, GETDATE());");
        }

        public static void ResetData()
        {
            Exec("DELETE FROM dbo.NotificationQueue; DELETE FROM itsm.TicketAuditLog; DELETE FROM itsm.Tickets;");
        }

        public static int SeedTicket(string ticketNumber, int statusId, int? supportGroupId, string assigneeCode)
        {
            return Scalar(
                "INSERT itsm.Tickets (TicketNumber, RequestTypeId, Title, RequesterCode, AssigneeCode, BranchId, CompanyId, "
                + "CategoryId, SubCategoryId, ImpactId, UrgencyId, PriorityId, StatusId, SupportGroupId, CreatedOn, CreatedByCode) "
                + "VALUES (@n, 1, 'Laptop will not boot', '" + Requester + "', @a, 1, " + CompanyA + ", "
                + "1, 1, 1, 1, 1, @s, @g, DATEADD(hour, -2, GETDATE()), '" + Requester + "'); "
                + "SELECT CAST(SCOPE_IDENTITY() AS int);",
                new SqlParameter("@n", ticketNumber),
                new SqlParameter("@a", (object)assigneeCode ?? DBNull.Value),
                new SqlParameter("@s", statusId),
                new SqlParameter("@g", (object)supportGroupId ?? DBNull.Value));
        }

        public static string EmailOf(string employeeCode)
        {
            return employeeCode.ToLowerInvariant() + "@example.invalid";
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

        public static byte[] RowVersion(int ticketId)
        {
            using (var connection = Open())
            using (var cmd = connection.CreateCommand())
            {
                cmd.CommandText = "SELECT RowVersion FROM itsm.Tickets WHERE Id = " + ticketId;
                return (byte[])cmd.ExecuteScalar();
            }
        }

        private static SqlConnection Open()
        {
            var connection = new SqlConnection(ConnectionString);
            connection.Open();
            return connection;
        }

        private static string User(string code, int companyId, string status)
        {
            return "('" + code + "', '" + code + " Name', '" + EmailOf(code) + "', 1, 1, " + companyId + ", '" + status + "')";
        }

        private static string Membership(int groupId, string code, bool isLeader, bool isActive)
        {
            return "(" + groupId + ", '" + code + "', " + (isLeader ? 1 : 0) + ", " + (isActive ? 1 : 0) + ", GETDATE())";
        }

        private static string MasterConnectionString()
        {
            var builder = new SqlConnectionStringBuilder(ConnectionString);
            builder.InitialCatalog = "master";
            return builder.ConnectionString;
        }
    }
}
