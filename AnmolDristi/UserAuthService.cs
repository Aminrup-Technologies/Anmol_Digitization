using System;
using System.Data;
using System.Data.SqlClient;
using System.Web;
using System.Configuration;

namespace AnmolDristi
{
    public class UserAuthService
    {
        private readonly DB_Utility_OH4Y dbcl;

        public UserAuthService(DB_Utility_OH4Y db)
        {
            if (db == null)
                throw new ArgumentNullException("db");

            dbcl = db;
        }

        //private readonly DB_Utility_OH4Y dbcl;
        // Authenticate (normal path) - uses new hash

        public DataRow Authenticate(string employeeCode, string password)
        {
            if (string.IsNullOrWhiteSpace(employeeCode) || string.IsNullOrEmpty(password))
                return null;

            string query = "SELECT TOP 1 Id, EmployeeCode, EmployeeName, EmployeeStatus, PasswordHash, PasswordSalt, PasswordIterations, RegionId, BranchId, PlantId, Module, DepartmentId, SubDepartmentId, GradeId, Designation_ID FROM MST_UserMaster WHERE EmployeeCode=@EmployeeCode";
            SqlParameter[] pram = { new SqlParameter("@EmployeeCode", employeeCode) };
            DataTable dt = dbcl.SPreturn_dt(query, pram);
            if (dt.Rows.Count == 0) return null;

            var row = dt.Rows[0];

            // If there's no PasswordHash (legacy) return null so caller can do migration logic
            var storedHash = row["PasswordHash"] == DBNull.Value ? null : row["PasswordHash"].ToString();
            var storedSalt = row["PasswordSalt"] == DBNull.Value ? null : row["PasswordSalt"].ToString();
            var iterations = row["PasswordIterations"] == DBNull.Value ? PasswordHasher.DefaultIterations : Convert.ToInt32(row["PasswordIterations"]);

            if (string.IsNullOrEmpty(storedHash) || string.IsNullOrEmpty(storedSalt))
                return null; // treat as not verifiable, caller may handle migration

            bool ok = PasswordHasher.Verify(password, storedHash, storedSalt, iterations);
            return ok ? row : null;
        }

        // Authenticate and migrate if user has plaintext password stored in legacy 'Password' column
        public DataRow AuthenticateAndMigrateIfNeeded(string employeeCode, string password)
        {
            if (string.IsNullOrWhiteSpace(employeeCode) || string.IsNullOrEmpty(password))
                return null;

            string query = "SELECT TOP 1 * FROM MST_UserMaster WHERE EmployeeCode=@EmployeeCode";
            SqlParameter[] pram = { new SqlParameter("@EmployeeCode", employeeCode) };
            DataTable dt = dbcl.SPreturn_dt(query, pram);
            if (dt == null || dt.Rows.Count == 0) return null;

            var row = dt.Rows[0];

            var storedHash = row["PasswordHash"] == DBNull.Value ? null : row["PasswordHash"].ToString();
            var storedSalt = row["PasswordSalt"] == DBNull.Value ? null : row["PasswordSalt"].ToString();

            if (!string.IsNullOrEmpty(storedHash) && !string.IsNullOrEmpty(storedSalt))
            {
                int iterations = row["PasswordIterations"] == DBNull.Value ? PasswordHasher.DefaultIterations : Convert.ToInt32(row["PasswordIterations"]);
                bool ok = PasswordHasher.Verify(password, storedHash, storedSalt, iterations);
                return ok ? row : null;
            }
            else
            {
                var legacy = row["Password"] == DBNull.Value ? null : row["Password"].ToString();
                if (!string.IsNullOrEmpty(legacy) && legacy == password)
                {
                    // Migrate to hash+salt
                    var tup = PasswordHasher.CreateHash(password, PasswordHasher.DefaultIterations);
                    string newHash = tup.Item1;
                    string newSalt = tup.Item2;
                    int iterations = tup.Item3;

                    string upq = "UPDATE MST_UserMaster SET PasswordHash=@PasswordHash, PasswordSalt=@PasswordSalt, PasswordIterations=@Iterations, Password=NULL WHERE Id=@Id";
                    SqlParameter[] upParams = {
                    new SqlParameter("@PasswordHash", newHash),
                    new SqlParameter("@PasswordSalt", newSalt),
                    new SqlParameter("@Iterations", iterations),
                    new SqlParameter("@Id", row["Id"])
                };

                    dbcl.ExecuteNonQuery(upq, upParams);

                    // update in-memory row values so caller can use them
                    row["PasswordHash"] = newHash;
                    row["PasswordSalt"] = newSalt;
                    row["PasswordIterations"] = iterations;
                    return row;
                }
                else
                {
                    return null;
                }
            }
        }

        /// <summary>
        /// First visit only: no hash and no legacy password, and the typed
        /// password is the employee code. Does not store that code as the password.
        /// </summary>
        public DataRow FindFirstLogin(string employeeCode, string password)
        {
            if (string.IsNullOrWhiteSpace(employeeCode) || string.IsNullOrEmpty(password))
                return null;

            string query = "SELECT TOP 1 * FROM MST_UserMaster WHERE EmployeeCode=@EmployeeCode";
            SqlParameter[] pram = { new SqlParameter("@EmployeeCode", employeeCode.Trim()) };
            DataTable dt = dbcl.SPreturn_dt(query, pram);
            if (dt == null || dt.Rows.Count == 0) return null;

            var row = dt.Rows[0];
            var code = row["EmployeeCode"] == DBNull.Value ? string.Empty : row["EmployeeCode"].ToString().Trim();
            if (code.Length == 0
                || !string.Equals(code, employeeCode.Trim(), StringComparison.OrdinalIgnoreCase)
                || !string.Equals(code, password.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            var storedHash = row["PasswordHash"] == DBNull.Value ? null : row["PasswordHash"].ToString();
            var storedSalt = row["PasswordSalt"] == DBNull.Value ? null : row["PasswordSalt"].ToString();
            if (!string.IsNullOrEmpty(storedHash) && !string.IsNullOrEmpty(storedSalt))
                return null;

            var legacy = row.Table.Columns.Contains("Password") && row["Password"] != DBNull.Value
                ? row["Password"].ToString()
                : null;
            if (!string.IsNullOrWhiteSpace(legacy))
                return null;

            return row;
        }

        /// <summary>
        /// Active Company IT member, never signed in, and no password hash.
        /// The employee code is the only accepted secret. A leftover legacy
        /// password is cleared and does not open the portal.
        /// </summary>
        public DataRow TakeItTeamFirstVisit(string employeeCode, string password, out bool awaitingFirstVisit)
        {
            awaitingFirstVisit = false;
            if (string.IsNullOrWhiteSpace(employeeCode) || string.IsNullOrEmpty(password))
                return null;

            string query = @"
SELECT TOP 1 U.*
FROM dbo.MST_UserMaster U
INNER JOIN itsm.MST_CompanyItTeamMember M
    ON M.EmployeeCode = U.EmployeeCode
   AND M.IsActive = 1
WHERE U.EmployeeCode = @EmployeeCode
  AND U.EmployeeStatus = 'Active'
  AND U.LastLoginDate IS NULL
  AND (U.PasswordHash IS NULL OR LTRIM(RTRIM(U.PasswordHash)) = '')";
            SqlParameter[] pram = { new SqlParameter("@EmployeeCode", employeeCode.Trim()) };
            DataTable dt = dbcl.SPreturn_dt(query, pram);
            if (dt == null || dt.Rows.Count == 0)
                return null;

            awaitingFirstVisit = true;
            var row = dt.Rows[0];
            var code = row["EmployeeCode"] == DBNull.Value ? string.Empty : row["EmployeeCode"].ToString().Trim();
            if (code.Length == 0
                || !string.Equals(code, employeeCode.Trim(), StringComparison.OrdinalIgnoreCase)
                || !string.Equals(code, password.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            string clear = @"
UPDATE dbo.MST_UserMaster
SET Password = NULL
WHERE Id = @Id
  AND LastLoginDate IS NULL
  AND (PasswordHash IS NULL OR LTRIM(RTRIM(PasswordHash)) = '')";
            SqlParameter[] clearParams = { new SqlParameter("@Id", row["Id"]) };
            dbcl.ExecuteNonQuery(clear, clearParams);
            if (row.Table.Columns.Contains("Password"))
                row["Password"] = DBNull.Value;
            return row;
        }

        // Register new user (sets hash+salt)
        public int RegisterUser(string employeeCode, string fullName, string plainPassword)
        {
            if (string.IsNullOrWhiteSpace(employeeCode)) throw new ArgumentNullException(nameof(employeeCode));
            if (string.IsNullOrEmpty(plainPassword)) throw new ArgumentNullException(nameof(plainPassword));

            var tup = PasswordHasher.CreateHash(plainPassword, PasswordHasher.DefaultIterations);
            string hash = tup.Item1;
            string salt = tup.Item2;
            int iterations = tup.Item3;

            string insert = @"INSERT INTO MST_UserMaster (EmployeeCode, EmployeeName, PasswordHash, PasswordSalt, PasswordIterations, EmployeeStatus)
                          VALUES (@EmployeeCode, @EmployeeName, @PasswordHash, @PasswordSalt, @Iterations, @Status);
                          SELECT SCOPE_IDENTITY();";

            SqlParameter[] pram = {
            new SqlParameter("@EmployeeCode", employeeCode),
            new SqlParameter("@EmployeeName", (object)fullName ?? DBNull.Value),
            new SqlParameter("@PasswordHash", hash),
            new SqlParameter("@PasswordSalt", salt),
            new SqlParameter("@Iterations", iterations),
            new SqlParameter("@Status", "Active")
        };

            object result = dbcl.ExecuteScalar(insert, pram);
            return Convert.ToInt32(result);
        }

        // Change password (requires current password verification)
        public bool ChangePassword(int userId, string currentPassword, string newPassword)
        {
            string q = "SELECT PasswordHash, PasswordSalt, PasswordIterations, Password AS LegacyPassword FROM MST_UserMaster WHERE Id=@Id";
            SqlParameter[] p = { new SqlParameter("@Id", userId) };
            DataTable dt = dbcl.SPreturn_dt(q, p);
            if (dt == null || dt.Rows.Count == 0) return false;

            var row = dt.Rows[0];
            var storedHash = row["PasswordHash"] == DBNull.Value ? null : row["PasswordHash"].ToString();
            var storedSalt = row["PasswordSalt"] == DBNull.Value ? null : row["PasswordSalt"].ToString();

            bool verified = false;
            if (!string.IsNullOrEmpty(storedHash) && !string.IsNullOrEmpty(storedSalt))
            {
                int iterations = row["PasswordIterations"] == DBNull.Value ? PasswordHasher.DefaultIterations : Convert.ToInt32(row["PasswordIterations"]);
                verified = PasswordHasher.Verify(currentPassword, storedHash, storedSalt, iterations);
            }
            else
            {
                var legacy = row["LegacyPassword"] == DBNull.Value ? null : row["LegacyPassword"].ToString();
                verified = (legacy != null && legacy == currentPassword);
            }

            if (!verified) return false;

            var tup = PasswordHasher.CreateHash(newPassword, PasswordHasher.DefaultIterations);
            string newHash = tup.Item1;
            string newSalt = tup.Item2;
            int newIterations = tup.Item3;

            string up = "UPDATE MST_UserMaster SET PasswordHash=@Hash, PasswordSalt=@Salt, PasswordIterations=@Iterations, Password=NULL WHERE Id=@Id";
            SqlParameter[] upParams = {
            new SqlParameter("@Hash", newHash),
            new SqlParameter("@Salt", newSalt),
            new SqlParameter("@Iterations", newIterations),
            new SqlParameter("@Id", userId)
        };
            dbcl.ExecuteNonQuery(up, upParams);
            return true;
        }
    }
}