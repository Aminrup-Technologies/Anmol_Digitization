using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using System.Net.Mail;

namespace AnmolDristi.DAL
{
    public static class VmsBranchContactRole
    {
        public const string FactoryManager = "FACTORY_MANAGER";
        public const string HrHead = "HR_HEAD";
        public const string Security = "SECURITY";
        public const string Receptionist = "RECEPTIONIST";

        public static readonly string[] AllRoles =
        {
            FactoryManager,
            HrHead,
            Security,
            Receptionist
        };

        public static bool IsEmployeeRole(string roleCode)
        {
            return string.Equals(roleCode, FactoryManager, StringComparison.OrdinalIgnoreCase)
                || string.Equals(roleCode, HrHead, StringComparison.OrdinalIgnoreCase)
                || string.Equals(roleCode, Receptionist, StringComparison.OrdinalIgnoreCase);
        }

        public static bool IsEmailRole(string roleCode)
        {
            return string.Equals(roleCode, Security, StringComparison.OrdinalIgnoreCase);
        }

        public static string NormalizeRole(string roleCode)
        {
            if (string.IsNullOrWhiteSpace(roleCode))
                return null;

            foreach (string candidate in AllRoles)
            {
                if (string.Equals(candidate, roleCode.Trim(), StringComparison.OrdinalIgnoreCase))
                    return candidate;
            }

            return null;
        }

        public static string GetDisplayName(string roleCode)
        {
            switch ((roleCode ?? string.Empty).Trim().ToUpperInvariant())
            {
                case FactoryManager:
                    return "Factory Manager";
                case HrHead:
                    return "HR Head";
                case Security:
                    return "Security";
                case Receptionist:
                    return "Receptionist";
                default:
                    return roleCode ?? string.Empty;
            }
        }
    }

    public class VmsBranchContactItem
    {
        public int ContactId { get; set; }
        public int BranchId { get; set; }
        public string RoleCode { get; set; }
        public string EmployeeCode { get; set; }
        public string EmployeeName { get; set; }
        public string DepartmentName { get; set; }
        public string Email { get; set; }
        public string EmployeeStatus { get; set; }
        public DateTime CreatedOn { get; set; }

        public bool IsDeliverable
        {
            get
            {
                if (VmsBranchContactRole.IsEmailRole(RoleCode))
                    return VmsBranchContactRepository.IsValidEmailAddress(Email);

                return string.Equals(EmployeeStatus, "Active", StringComparison.OrdinalIgnoreCase)
                    && VmsBranchContactRepository.IsValidEmailAddress(Email);
            }
        }
    }

    public class VmsBranchContactMutationResult
    {
        public bool Succeeded { get; set; }
        public string Message { get; set; }
    }

    /// <summary>
    /// Persistence access for dbo.VMS_BranchContacts (per-branch Factory Manager, HR Head,
    /// Security email, and Receptionist contacts).
    /// </summary>
    public class VmsBranchContactRepository
    {
        private const int MaxEmployeeCodeLength = 50;
        private const int MaxEmailLength = 200;
        private const int MaxActorLength = 50;

        private readonly string _connectionString;

        public VmsBranchContactRepository()
        {
            _connectionString = ConfigurationManager.ConnectionStrings["DbConn"].ConnectionString;
        }

        public bool IsTableDeployed(SqlConnection existingConnection = null)
        {
            bool ownsConnection = existingConnection == null;
            SqlConnection con = existingConnection ?? new SqlConnection(_connectionString);

            try
            {
                if (ownsConnection)
                    con.Open();

                using (SqlCommand cmd = new SqlCommand(
                    "SELECT CASE WHEN OBJECT_ID(N'dbo.VMS_BranchContacts', N'U') IS NOT NULL THEN 1 ELSE 0 END", con))
                {
                    object val = cmd.ExecuteScalar();
                    return val != null && val != DBNull.Value && Convert.ToInt32(val) == 1;
                }
            }
            finally
            {
                if (ownsConnection)
                    con.Dispose();
            }
        }

        public List<VmsBranchContactItem> GetActiveContactsForBranch(int branchId)
        {
            var items = new List<VmsBranchContactItem>();
            if (branchId <= 0)
                return items;

            using (SqlConnection con = new SqlConnection(_connectionString))
            {
                con.Open();
                if (!IsTableDeployed(con))
                    return items;

                const string sql = @"
                    SELECT c.ContactID,
                           c.Branch_ID,
                           c.RoleCode,
                           c.EmployeeCode,
                           u.EmployeeName,
                           ISNULL(d.Department_Description, '') AS DepartmentName,
                           CASE WHEN c.RoleCode = 'SECURITY' THEN c.Email ELSE u.Email END AS ResolvedEmail,
                           u.EmployeeStatus,
                           c.CreatedOn
                    FROM dbo.VMS_BranchContacts c
                    LEFT JOIN dbo.MST_UserMaster u ON c.EmployeeCode = u.EmployeeCode
                    LEFT JOIN dbo.MST_Department d ON CAST(u.DepartmentId AS VARCHAR(50)) = CAST(d.Department_ID AS VARCHAR(50))
                    WHERE c.Branch_ID = @BranchId
                      AND c.IsActive = 1
                    ORDER BY c.RoleCode, ISNULL(u.EmployeeName, c.Email), c.ContactID";

                using (SqlCommand cmd = new SqlCommand(sql, con))
                {
                    cmd.Parameters.AddWithValue("@BranchId", branchId);
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            items.Add(new VmsBranchContactItem
                            {
                                ContactId = Convert.ToInt32(reader["ContactID"]),
                                BranchId = Convert.ToInt32(reader["Branch_ID"]),
                                RoleCode = reader["RoleCode"]?.ToString() ?? string.Empty,
                                EmployeeCode = reader["EmployeeCode"] == DBNull.Value ? null : reader["EmployeeCode"].ToString(),
                                EmployeeName = reader["EmployeeName"] == DBNull.Value ? null : reader["EmployeeName"].ToString(),
                                DepartmentName = reader["DepartmentName"] == DBNull.Value ? string.Empty : reader["DepartmentName"].ToString(),
                                Email = reader["ResolvedEmail"] == DBNull.Value ? null : reader["ResolvedEmail"].ToString(),
                                EmployeeStatus = reader["EmployeeStatus"] == DBNull.Value ? null : reader["EmployeeStatus"].ToString(),
                                CreatedOn = Convert.ToDateTime(reader["CreatedOn"])
                            });
                        }
                    }
                }
            }

            return items;
        }

        /// <summary>
        /// Returns deduplicated valid active SECURITY email addresses for the branch.
        /// Used by VMS_Registration section 14b (VMS_REG_CC) as replacement for VMS_OfficeSettings.EscalationEmailList.
        /// Safe no-op (empty list) if dbo.VMS_BranchContacts has not been deployed yet.
        /// </summary>
        public List<string> GetActiveSecurityEmails(int branchId, SqlConnection existingConnection = null)
        {
            var emails = new List<string>();
            if (branchId <= 0)
                return emails;

            bool ownsConnection = existingConnection == null;
            SqlConnection con = existingConnection ?? new SqlConnection(_connectionString);

            try
            {
                if (ownsConnection)
                    con.Open();

                if (!IsTableDeployed(con))
                    return emails;

                var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                const string sql = @"
                    SELECT Email
                    FROM dbo.VMS_BranchContacts
                    WHERE Branch_ID = @BranchId
                      AND RoleCode = 'SECURITY'
                      AND IsActive = 1
                      AND Email IS NOT NULL
                    ORDER BY ContactID";

                using (SqlCommand cmd = new SqlCommand(sql, con))
                {
                    cmd.Parameters.AddWithValue("@BranchId", branchId);
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            string raw = reader["Email"] == DBNull.Value ? null : reader["Email"].ToString();
                            if (!IsValidEmailAddress(raw))
                                continue;

                            string trimmed = raw.Trim();
                            if (seen.Add(trimmed))
                                emails.Add(trimmed);
                        }
                    }
                }
            }
            finally
            {
                if (ownsConnection)
                    con.Dispose();
            }

            return emails;
        }

        public VmsBranchContactMutationResult AddEmployeeContact(
            int branchId,
            string roleCode,
            string employeeCodeInput,
            string actor)
        {
            string normalizedRole = VmsBranchContactRole.NormalizeRole(roleCode);
            if (normalizedRole == null || !VmsBranchContactRole.IsEmployeeRole(normalizedRole))
            {
                return new VmsBranchContactMutationResult
                {
                    Succeeded = false,
                    Message = "Invalid employee role specified."
                };
            }

            if (branchId <= 0)
            {
                return new VmsBranchContactMutationResult
                {
                    Succeeded = false,
                    Message = "Invalid branch selected."
                };
            }

            string empCode = (employeeCodeInput ?? string.Empty).Trim();
            if (empCode.Length == 0 || empCode.Length > MaxEmployeeCodeLength)
            {
                return new VmsBranchContactMutationResult
                {
                    Succeeded = false,
                    Message = "Enter a valid Employee Code (up to 50 characters)."
                };
            }

            using (SqlConnection con = new SqlConnection(_connectionString))
            {
                con.Open();

                if (!IsTableDeployed(con))
                {
                    return new VmsBranchContactMutationResult
                    {
                        Succeeded = false,
                        Message = "Database table dbo.VMS_BranchContacts is not deployed in this environment yet."
                    };
                }

                if (!BranchExists(con, branchId))
                {
                    return new VmsBranchContactMutationResult
                    {
                        Succeeded = false,
                        Message = "Selected branch does not exist in MST_Branch."
                    };
                }

                string canonicalCode = null;
                string empName = null;
                string empEmail = null;
                string empStatus = null;

                using (SqlCommand userCmd = new SqlCommand(@"
                    SELECT EmployeeCode, EmployeeName, Email, EmployeeStatus
                    FROM dbo.MST_UserMaster
                    WHERE EmployeeCode = @EmployeeCode", con))
                {
                    userCmd.Parameters.AddWithValue("@EmployeeCode", empCode);
                    using (SqlDataReader reader = userCmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            canonicalCode = reader["EmployeeCode"]?.ToString()?.Trim();
                            empName = reader["EmployeeName"]?.ToString()?.Trim();
                            empEmail = reader["Email"] == DBNull.Value ? null : reader["Email"].ToString().Trim();
                            empStatus = reader["EmployeeStatus"] == DBNull.Value ? null : reader["EmployeeStatus"].ToString().Trim();
                        }
                    }
                }

                if (string.IsNullOrEmpty(canonicalCode))
                {
                    return new VmsBranchContactMutationResult
                    {
                        Succeeded = false,
                        Message = $"Employee Code '{empCode}' was not found in MST_UserMaster."
                    };
                }

                if (!string.Equals(empStatus, "Active", StringComparison.OrdinalIgnoreCase))
                {
                    return new VmsBranchContactMutationResult
                    {
                        Succeeded = false,
                        Message = $"Employee '{empName}' ({canonicalCode}) is not Active (status: {empStatus ?? "Unknown"})."
                    };
                }

                if (!IsValidEmailAddress(empEmail))
                {
                    return new VmsBranchContactMutationResult
                    {
                        Succeeded = false,
                        Message = $"Employee '{empName}' ({canonicalCode}) does not have a valid email address in MST_UserMaster."
                    };
                }

                using (SqlCommand dupCmd = new SqlCommand(@"
                    SELECT COUNT(1)
                    FROM dbo.VMS_BranchContacts
                    WHERE Branch_ID = @BranchId
                      AND RoleCode = @RoleCode
                      AND EmployeeCode = @EmployeeCode
                      AND IsActive = 1", con))
                {
                    dupCmd.Parameters.AddWithValue("@BranchId", branchId);
                    dupCmd.Parameters.AddWithValue("@RoleCode", normalizedRole);
                    dupCmd.Parameters.AddWithValue("@EmployeeCode", canonicalCode);
                    if (Convert.ToInt32(dupCmd.ExecuteScalar()) > 0)
                    {
                        return new VmsBranchContactMutationResult
                        {
                            Succeeded = false,
                            Message = $"{empName} ({canonicalCode}) is already tagged as {VmsBranchContactRole.GetDisplayName(normalizedRole)} for this branch."
                        };
                    }
                }

                using (SqlCommand insertCmd = new SqlCommand(@"
                    INSERT INTO dbo.VMS_BranchContacts
                        (Branch_ID, RoleCode, EmployeeCode, Email, IsActive, CreatedBy, CreatedOn)
                    VALUES
                        (@BranchId, @RoleCode, @EmployeeCode, NULL, 1, @Actor, GETDATE())", con))
                {
                    insertCmd.Parameters.AddWithValue("@BranchId", branchId);
                    insertCmd.Parameters.AddWithValue("@RoleCode", normalizedRole);
                    insertCmd.Parameters.AddWithValue("@EmployeeCode", canonicalCode);
                    insertCmd.Parameters.AddWithValue("@Actor", NormalizeActor(actor));
                    insertCmd.ExecuteNonQuery();
                }

                return new VmsBranchContactMutationResult
                {
                    Succeeded = true,
                    Message = $"Added {empName} ({canonicalCode}) as {VmsBranchContactRole.GetDisplayName(normalizedRole)}."
                };
            }
        }

        public VmsBranchContactMutationResult AddSecurityEmail(
            int branchId,
            string emailInput,
            string actor)
        {
            if (branchId <= 0)
            {
                return new VmsBranchContactMutationResult
                {
                    Succeeded = false,
                    Message = "Invalid branch selected."
                };
            }

            string email = (emailInput ?? string.Empty).Trim();
            if (!IsValidEmailAddress(email) || email.Length > MaxEmailLength)
            {
                return new VmsBranchContactMutationResult
                {
                    Succeeded = false,
                    Message = "Enter a valid Security email address (for example security.plant@company.com)."
                };
            }

            using (SqlConnection con = new SqlConnection(_connectionString))
            {
                con.Open();

                if (!IsTableDeployed(con))
                {
                    return new VmsBranchContactMutationResult
                    {
                        Succeeded = false,
                        Message = "Database table dbo.VMS_BranchContacts is not deployed in this environment yet."
                    };
                }

                if (!BranchExists(con, branchId))
                {
                    return new VmsBranchContactMutationResult
                    {
                        Succeeded = false,
                        Message = "Selected branch does not exist in MST_Branch."
                    };
                }

                using (SqlCommand dupCmd = new SqlCommand(@"
                    SELECT COUNT(1)
                    FROM dbo.VMS_BranchContacts
                    WHERE Branch_ID = @BranchId
                      AND RoleCode = 'SECURITY'
                      AND LOWER(Email) = LOWER(@Email)
                      AND IsActive = 1", con))
                {
                    dupCmd.Parameters.AddWithValue("@BranchId", branchId);
                    dupCmd.Parameters.AddWithValue("@Email", email);
                    if (Convert.ToInt32(dupCmd.ExecuteScalar()) > 0)
                    {
                        return new VmsBranchContactMutationResult
                        {
                            Succeeded = false,
                            Message = $"Security email '{email}' is already active for this branch."
                        };
                    }
                }

                using (SqlCommand insertCmd = new SqlCommand(@"
                    INSERT INTO dbo.VMS_BranchContacts
                        (Branch_ID, RoleCode, EmployeeCode, Email, IsActive, CreatedBy, CreatedOn)
                    VALUES
                        (@BranchId, 'SECURITY', NULL, @Email, 1, @Actor, GETDATE())", con))
                {
                    insertCmd.Parameters.AddWithValue("@BranchId", branchId);
                    insertCmd.Parameters.AddWithValue("@Email", email);
                    insertCmd.Parameters.AddWithValue("@Actor", NormalizeActor(actor));
                    insertCmd.ExecuteNonQuery();
                }

                return new VmsBranchContactMutationResult
                {
                    Succeeded = true,
                    Message = $"Added Security email '{email}'."
                };
            }
        }

        public VmsBranchContactMutationResult DeactivateContact(
            int contactId,
            int branchId,
            string actor)
        {
            if (contactId <= 0 || branchId <= 0)
            {
                return new VmsBranchContactMutationResult
                {
                    Succeeded = false,
                    Message = "Invalid contact or branch identifier."
                };
            }

            using (SqlConnection con = new SqlConnection(_connectionString))
            {
                con.Open();

                if (!IsTableDeployed(con))
                {
                    return new VmsBranchContactMutationResult
                    {
                        Succeeded = false,
                        Message = "Database table dbo.VMS_BranchContacts is not deployed in this environment yet."
                    };
                }

                int affected;
                using (SqlCommand cmd = new SqlCommand(@"
                    UPDATE dbo.VMS_BranchContacts
                    SET IsActive = 0,
                        UpdatedBy = @Actor,
                        UpdatedOn = GETDATE()
                    WHERE ContactID = @ContactId
                      AND Branch_ID = @BranchId
                      AND IsActive = 1", con))
                {
                    cmd.Parameters.AddWithValue("@ContactId", contactId);
                    cmd.Parameters.AddWithValue("@BranchId", branchId);
                    cmd.Parameters.AddWithValue("@Actor", NormalizeActor(actor));
                    affected = cmd.ExecuteNonQuery();
                }

                if (affected == 0)
                {
                    return new VmsBranchContactMutationResult
                    {
                        Succeeded = false,
                        Message = "Contact was already removed or does not belong to this branch."
                    };
                }

                return new VmsBranchContactMutationResult
                {
                    Succeeded = true,
                    Message = "Branch contact removed."
                };
            }
        }

        private static bool BranchExists(SqlConnection con, int branchId)
        {
            using (SqlCommand cmd = new SqlCommand(
                "SELECT COUNT(1) FROM dbo.MST_Branch WHERE Branch_ID = @BranchId", con))
            {
                cmd.Parameters.AddWithValue("@BranchId", branchId);
                return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
            }
        }

        private static string NormalizeActor(string actor)
        {
            string val = string.IsNullOrWhiteSpace(actor) ? "Admin" : actor.Trim();
            return val.Length > MaxActorLength ? val.Substring(0, MaxActorLength) : val;
        }

        public static bool IsValidEmailAddress(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
                return false;

            string trimmed = email.Trim();
            if (trimmed.Length < 5 || trimmed.Length > MaxEmailLength)
                return false;

            int at = trimmed.IndexOf('@');
            if (at <= 0 || at != trimmed.LastIndexOf('@') || at == trimmed.Length - 1)
                return false;

            string localPart = trimmed.Substring(0, at);
            string domain = trimmed.Substring(at + 1);
            if (domain.IndexOf('.') <= 0
                || trimmed.Contains("..")
                || localPart.StartsWith(".", StringComparison.Ordinal)
                || localPart.EndsWith(".", StringComparison.Ordinal)
                || domain.EndsWith(".", StringComparison.Ordinal))
                return false;

            try
            {
                MailAddress parsed = new MailAddress(trimmed);
                return string.Equals(parsed.Address, trimmed, StringComparison.OrdinalIgnoreCase);
            }
            catch
            {
                return false;
            }
        }
    }
}
