using System;
using System.Configuration;
using System.Data.Entity.Infrastructure;
using System.Data.SqlClient;
using AnmolDristi.ITSM.DAL;

namespace AnmolDristi.ITSM.ApprovalSeedingIntegrationTests
{
    /// <summary>
    /// Disposable LocalDB catalog for TicketService.CreateTicket approval-seeding
    /// tests only. Refuses any DbConn that is not this catalog.
    /// </summary>
    internal static class ApprovalDb
    {
        public const string RequiredDataSource = @"(localdb)\MSSQLLocalDB";
        public const string RequiredCatalog = "AnmolDristi_ItsmApprovalSeedingIT";

        public const int Company = 10;

        public const int StatusNew = 1;
        public const int StatusPendingApproval = 2;
        public const int StatusInProgress = 3;

        public const int RequestTypeIr = 1;
        public const int RequestTypeSr = 2;
        public const int RequestTypeCr = 3;

        public const int OtherCompany = 20;

        public const string Requester = "AS_REQ";
        public const string RequesterNoManager = "AS_REQN";
        public const string ManagerDistinct = "AS_MGR";
        public const string ItHead = "AS_ITH";
        public const string MappedAgent = "AS_AGT";
        public const string UnassignedEmployee = "AS_NONE";
        public const string OtherCompanyEmployee = "AS_XCO";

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
                + "Status nvarchar(20) NOT NULL, ErrorMessage nvarchar(1000) NULL, "
                + "CreatedOn datetime NOT NULL CONSTRAINT DF_NotificationQueue_CreatedOn DEFAULT (getdate()), "
                + "SentOn datetime NULL, SourceModule nvarchar(20) NULL)");

            // Same disposable RBAC stand-in as AuthorizationIntegrationTests:
            // EF model does not map Role/UserRole; dispatch Gate 1 queries them.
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
                + User(Requester, ManagerDistinct, Company) + ", "
                + User(RequesterNoManager, null, Company) + ", "
                + User(ManagerDistinct, null, Company) + ", "
                + User(ItHead, null, Company) + ", "
                + User(MappedAgent, null, Company) + ", "
                + User(UnassignedEmployee, null, Company) + ", "
                + User(OtherCompanyEmployee, null, OtherCompany) + "; "
                + "SET IDENTITY_INSERT itsm.MST_TicketStatus ON; "
                + "INSERT itsm.MST_TicketStatus (Id, Name, IsTerminal, IsActive) VALUES "
                + "(" + StatusNew + ", 'New', 0, 1), (" + StatusPendingApproval + ", 'Pending Approval', 0, 1), "
                + "(" + StatusInProgress + ", 'In Progress', 0, 1); "
                + "SET IDENTITY_INSERT itsm.MST_TicketStatus OFF; "
                + "SET IDENTITY_INSERT itsm.MST_RequestType ON; "
                + "INSERT itsm.MST_RequestType (Id, Code, Name, Prefix, RequiresManagerApproval, RequiresItHeadApproval, IsVisibleOnCreate, IsActive) VALUES "
                + "(" + RequestTypeIr + ", 'IR', 'Incident Request', 'IR', 0, 0, 1, 1), "
                + "(" + RequestTypeSr + ", 'SR', 'Service Request', 'SR', 0, 0, 1, 1), "
                + "(" + RequestTypeCr + ", 'CR', 'Change Request', 'CR', 0, 0, 0, 1); "
                + "SET IDENTITY_INSERT itsm.MST_RequestType OFF; "
                + "SET IDENTITY_INSERT itsm.MST_Priority ON; "
                + "INSERT itsm.MST_Priority (Id, Code, Name, SlaResolutionHours, IsActive) VALUES (1, 'P4', 'Low', 72, 1); "
                + "SET IDENTITY_INSERT itsm.MST_Priority OFF; "
                + "SET IDENTITY_INSERT itsm.MST_Category ON; "
                + "INSERT itsm.MST_Category (Id, Name, SortOrder, IsActive) VALUES (1, 'Hardware', 1, 1); "
                + "SET IDENTITY_INSERT itsm.MST_Category OFF; "
                + "SET IDENTITY_INSERT itsm.MST_SubCategory ON; "
                + "INSERT itsm.MST_SubCategory (Id, CategoryId, Name, SortOrder, IsActive) VALUES (1, 1, 'Laptop', 1, 1); "
                + "SET IDENTITY_INSERT itsm.MST_SubCategory OFF; "
                + "SET IDENTITY_INSERT itsm.MST_Impact ON; "
                + "INSERT itsm.MST_Impact (Id, Code, Name, SortOrder, IsActive) VALUES (1, 'I3', 'Medium', 1, 1); "
                + "SET IDENTITY_INSERT itsm.MST_Impact OFF; "
                + "SET IDENTITY_INSERT itsm.MST_Urgency ON; "
                + "INSERT itsm.MST_Urgency (Id, Code, Name, SortOrder, IsActive) VALUES (1, 'U3', 'Medium', 1, 1); "
                + "SET IDENTITY_INSERT itsm.MST_Urgency OFF; "
                + "SET IDENTITY_INSERT itsm.MST_PriorityMatrix ON; "
                + "INSERT itsm.MST_PriorityMatrix (Id, ImpactId, UrgencyId, PriorityId) VALUES (1, 1, 1, 1); "
                + "SET IDENTITY_INSERT itsm.MST_PriorityMatrix OFF; "
                + "INSERT itsm.MST_ApprovalConfiguration (ItHeadApproverCode, IsActive, CreatedOn) VALUES ('" + ItHead + "', 1, GETDATE()); "
                + "INSERT itsm.MST_SupportMapping (CompanyId, BranchId, CategoryId, SubCategoryId, ItemId, SupportAgentCode, "
                + "IsBranchDefault, IsActive, CreatedOn) VALUES (" + Company + ", NULL, 1, NULL, NULL, '" + MappedAgent + "', 0, 1, GETDATE()); "
                + "INSERT dbo.Role (RoleId, RoleKey) VALUES (1, N'ITSM_Agent'); "
                + "INSERT dbo.UserRole (UserId, RoleId) "
                + "SELECT u.Id, 1 FROM dbo.MST_UserMaster u WHERE u.EmployeeCode = '" + MappedAgent + "';");
        }

        public static void ResetData()
        {
            Exec(
                "DELETE FROM dbo.NotificationQueue; DELETE FROM itsm.MST_CompanyItTeamMember; "
                + "DELETE FROM itsm.MST_RequestTypeTaxonomyAvailability; "
                + "DELETE FROM itsm.TicketApprovals; "
                + "DELETE FROM itsm.TicketAuditLog; DELETE FROM itsm.TicketSlaClock; DELETE FROM itsm.Tickets;");
        }

        public static void SetEmployeeStatus(string employeeCode, string status)
        {
            Exec(
                "UPDATE dbo.MST_UserMaster SET EmployeeStatus = @s WHERE EmployeeCode = @e",
                new SqlParameter("@s", status),
                new SqlParameter("@e", employeeCode));
        }

        public static void SetRequesterReportingManager(string requesterCode, string reportingManagerCode)
        {
            Exec(
                "UPDATE dbo.MST_UserMaster SET ReportingManagerCode = @m WHERE EmployeeCode = @r",
                new SqlParameter("@m", (object)reportingManagerCode ?? DBNull.Value),
                new SqlParameter("@r", requesterCode));
        }

        public static void AddCompanyItTeamMember(int companyId, string employeeCode, bool isActive)
        {
            Exec(
                "INSERT itsm.MST_CompanyItTeamMember (CompanyId, EmployeeCode, IsActive, CreatedOn, CreatedByCode) "
                + "VALUES (@c, @e, @a, GETDATE(), @by)",
                new SqlParameter("@c", companyId),
                new SqlParameter("@e", employeeCode),
                new SqlParameter("@a", isActive),
                new SqlParameter("@by", "TEST"));
        }

        public static void SetRequestTypeFlags(int requestTypeId, bool requiresManager, bool requiresItHead)
        {
            Exec(
                "UPDATE itsm.MST_RequestType SET RequiresManagerApproval = @m, RequiresItHeadApproval = @h WHERE Id = @id",
                new SqlParameter("@m", requiresManager),
                new SqlParameter("@h", requiresItHead),
                new SqlParameter("@id", requestTypeId));
        }

        public static void AddUnmappedCategory()
        {
            Exec(
                "SET IDENTITY_INSERT itsm.MST_Category ON; "
                + "IF NOT EXISTS (SELECT 1 FROM itsm.MST_Category WHERE Id = 2) "
                + "INSERT itsm.MST_Category (Id, Name, SortOrder, IsActive) VALUES (2, N'Unmapped', 2, 1); "
                + "SET IDENTITY_INSERT itsm.MST_Category OFF; "
                + "SET IDENTITY_INSERT itsm.MST_SubCategory ON; "
                + "IF NOT EXISTS (SELECT 1 FROM itsm.MST_SubCategory WHERE Id = 2) "
                + "INSERT itsm.MST_SubCategory (Id, CategoryId, Name, SortOrder, IsActive) VALUES (2, 2, N'Other', 2, 1); "
                + "SET IDENTITY_INSERT itsm.MST_SubCategory OFF;");
        }

        public static void AddParentAvailability(int requestTypeId, int categoryId)
        {
            Exec(
                "INSERT itsm.MST_RequestTypeTaxonomyAvailability (RequestTypeId, CategoryId, IsActive, CreatedOn) "
                + "VALUES (@rt, @cat, 1, GETDATE())",
                new SqlParameter("@rt", requestTypeId),
                new SqlParameter("@cat", categoryId));
        }

        public static void SetRequestTypeVisibleOnCreate(int requestTypeId, bool visible)
        {
            Exec(
                "UPDATE itsm.MST_RequestType SET IsVisibleOnCreate = @v WHERE Id = @id",
                new SqlParameter("@v", visible),
                new SqlParameter("@id", requestTypeId));
        }

        public static void SetItHeadActive(bool isActive)
        {
            Exec(
                "UPDATE itsm.MST_ApprovalConfiguration SET IsActive = @a WHERE ItHeadApproverCode = '" + ItHead + "'",
                new SqlParameter("@a", isActive));
        }

        public static int CountTickets()
        {
            return Scalar("SELECT COUNT(*) FROM itsm.Tickets");
        }

        public static int CountApprovals()
        {
            return Scalar("SELECT COUNT(*) FROM itsm.TicketApprovals");
        }

        public static int CountAudits()
        {
            return Scalar("SELECT COUNT(*) FROM itsm.TicketAuditLog");
        }

        public static int CountApprovalsForTicket(int ticketId, string level, string approverCode)
        {
            return Scalar(
                "SELECT COUNT(*) FROM itsm.TicketApprovals WHERE TicketId = @t AND ApprovalLevel = @l AND ApproverCode = @a AND ApprovalStatus = 'Pending'",
                new SqlParameter("@t", ticketId),
                new SqlParameter("@l", level),
                new SqlParameter("@a", approverCode));
        }

        public static int CountApprovalsForTicket(int ticketId)
        {
            return Scalar(
                "SELECT COUNT(*) FROM itsm.TicketApprovals WHERE TicketId = @t",
                new SqlParameter("@t", ticketId));
        }

        public static string ApprovalStatus(int ticketId, string level)
        {
            return Text(
                "SELECT ApprovalStatus FROM itsm.TicketApprovals WHERE TicketId = @t AND ApprovalLevel = @l",
                new SqlParameter("@t", ticketId),
                new SqlParameter("@l", level));
        }

        public static int TicketStatusId(int ticketId)
        {
            return Scalar(
                "SELECT StatusId FROM itsm.Tickets WHERE Id = @t",
                new SqlParameter("@t", ticketId));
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

        public static string Text(string sql, params SqlParameter[] parameters)
        {
            using (var connection = Open())
            using (var cmd = connection.CreateCommand())
            {
                cmd.CommandText = sql;
                if (parameters != null)
                {
                    cmd.Parameters.AddRange(parameters);
                }

                var value = cmd.ExecuteScalar();
                return value == null || value == DBNull.Value ? null : Convert.ToString(value);
            }
        }

        public static void Exec(string sql, params SqlParameter[] parameters)
        {
            using (var connection = Open())
            using (var cmd = connection.CreateCommand())
            {
                cmd.CommandText = sql;
                if (parameters != null)
                {
                    cmd.Parameters.AddRange(parameters);
                }

                cmd.ExecuteNonQuery();
            }
        }

        private static string User(string code, string reportingManagerCode, int companyId)
        {
            var managerSql = reportingManagerCode == null
                ? "NULL"
                : "'" + reportingManagerCode + "'";
            return "('" + code + "', '" + code + " Name', '" + code.ToLowerInvariant()
                + "@example.invalid', 1, 1, " + companyId + ", 'Active', " + managerSql + ")";
        }

        private static string MasterConnectionString()
        {
            var builder = new SqlConnectionStringBuilder(ConnectionString);
            builder.InitialCatalog = "master";
            return builder.ConnectionString;
        }

        private static SqlConnection Open()
        {
            var connection = new SqlConnection(ConnectionString);
            connection.Open();
            return connection;
        }
    }
}
