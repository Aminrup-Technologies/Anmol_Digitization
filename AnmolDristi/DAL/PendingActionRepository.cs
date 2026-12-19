using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;

namespace AnmolDristi.DAL
{
    public static class PendingActionTypes
    {
        public const string ForcePasswordChange = "FORCE_PWD_CHANGE";
        public const string DpdpReconsent = "DPDP_RECONSENT";

        public static string Describe(string type)
        {
            switch (type)
            {
                case ForcePasswordChange: return "Password change required";
                case DpdpReconsent: return "DPDP consent required";
                default: return type;
            }
        }
    }

    public enum PendingActionRequestResult
    {
        Created,
        AlreadyPending,
        NotDeployed
    }

    /// <summary>
    /// Administrator-requested actions the user must complete before using the portal
    /// (dbo.USR_PendingAction). Every method tolerates the table not being deployed:
    /// reads report "nothing pending" and the lookup backs off for ten minutes, so the
    /// portal keeps working until the guarded SQL script has been applied.
    /// </summary>
    public static class PendingActionRepository
    {
        private const int SqlInvalidObjectName = 208;
        private const int SqlUniqueIndexViolation = 2601;
        private const int SqlUniqueConstraintViolation = 2627;
        private static DateTime _unavailableUntilUtc = DateTime.MinValue;

        /// <summary>Open action types for the user. Never throws; empty when unavailable.</summary>
        public static List<string> GetPendingTypes(int userId)
        {
            var result = new List<string>();
            if (userId <= 0 || DateTime.UtcNow < _unavailableUntilUtc) return result;

            try
            {
                using (var cn = new SqlConnection(UserAdminRepository.ConnectionString))
                using (var cmd = new SqlCommand(@"
                    SELECT ActionType
                    FROM dbo.USR_PendingAction WITH (NOLOCK)
                    WHERE UserId = @UserId AND CompletedOn IS NULL
                    ORDER BY ActionId;", cn))
                {
                    cmd.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;
                    cn.Open();
                    using (SqlDataReader rdr = cmd.ExecuteReader())
                    {
                        while (rdr.Read()) result.Add(rdr.GetString(0));
                    }
                }
            }
            catch (SqlException ex) when (ex.Number == SqlInvalidObjectName)
            {
                _unavailableUntilUtc = DateTime.UtcNow.AddMinutes(10);
            }
            catch
            {
                // A failed lookup must never block sign-in or a page; the next check retries.
            }

            return result;
        }

        public static bool HasPending(int userId)
        {
            return GetPendingTypes(userId).Count > 0;
        }

        public static PendingActionRequestResult Request(int userId, string employeeCode, string actionType, string reason, string requestedBy, string requestedByName)
        {
            try
            {
                using (var cn = new SqlConnection(UserAdminRepository.ConnectionString))
                using (var cmd = new SqlCommand(@"
                    IF EXISTS (SELECT 1 FROM dbo.USR_PendingAction WHERE UserId = @UserId AND ActionType = @Type AND CompletedOn IS NULL)
                        SELECT 0;
                    ELSE
                    BEGIN
                        INSERT INTO dbo.USR_PendingAction (UserId, EmployeeCode, ActionType, Reason, RequestedBy, RequestedByName)
                        VALUES (@UserId, @EmployeeCode, @Type, @Reason, @By, @ByName);
                        SELECT 1;
                    END", cn))
                {
                    cmd.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;
                    cmd.Parameters.Add("@EmployeeCode", SqlDbType.VarChar, 50).Value = employeeCode ?? string.Empty;
                    cmd.Parameters.Add("@Type", SqlDbType.VarChar, 20).Value = actionType;
                    cmd.Parameters.Add("@Reason", SqlDbType.NVarChar, 200).Value = Truncate(reason, 200) ?? (object)DBNull.Value;
                    cmd.Parameters.Add("@By", SqlDbType.VarChar, 50).Value = Truncate(requestedBy, 50) ?? string.Empty;
                    cmd.Parameters.Add("@ByName", SqlDbType.NVarChar, 100).Value = Truncate(requestedByName, 100) ?? (object)DBNull.Value;
                    cn.Open();
                    return Convert.ToInt32(cmd.ExecuteScalar()) == 1
                        ? PendingActionRequestResult.Created
                        : PendingActionRequestResult.AlreadyPending;
                }
            }
            catch (SqlException ex) when (ex.Number == SqlInvalidObjectName)
            {
                return PendingActionRequestResult.NotDeployed;
            }
            catch (SqlException ex) when (ex.Number == SqlUniqueIndexViolation || ex.Number == SqlUniqueConstraintViolation)
            {
                // Two administrators raced; the other request is the open one.
                return PendingActionRequestResult.AlreadyPending;
            }
        }

        /// <summary>Marks the user's open action of this type as done. Returns false when none was open.</summary>
        public static bool Complete(int userId, string actionType, string note)
        {
            try
            {
                using (var cn = new SqlConnection(UserAdminRepository.ConnectionString))
                using (var cmd = new SqlCommand(@"
                    UPDATE dbo.USR_PendingAction
                    SET CompletedOn = GETDATE(), CompletedNote = @Note
                    WHERE UserId = @UserId AND ActionType = @Type AND CompletedOn IS NULL;", cn))
                {
                    cmd.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;
                    cmd.Parameters.Add("@Type", SqlDbType.VarChar, 20).Value = actionType;
                    cmd.Parameters.Add("@Note", SqlDbType.NVarChar, 200).Value = Truncate(note, 200) ?? (object)DBNull.Value;
                    cn.Open();
                    return cmd.ExecuteNonQuery() > 0;
                }
            }
            catch (SqlException ex) when (ex.Number == SqlInvalidObjectName)
            {
                return false;
            }
        }

        /// <summary>
        /// Same as <see cref="Complete"/> for flows that only know the employee code
        /// (for example the forgot-password reset on the login page).
        /// </summary>
        public static bool CompleteByEmployeeCode(string employeeCode, string actionType, string note)
        {
            if (string.IsNullOrWhiteSpace(employeeCode)) return false;

            try
            {
                using (var cn = new SqlConnection(UserAdminRepository.ConnectionString))
                using (var cmd = new SqlCommand(@"
                    UPDATE dbo.USR_PendingAction
                    SET CompletedOn = GETDATE(), CompletedNote = @Note
                    WHERE EmployeeCode = @EmployeeCode AND ActionType = @Type AND CompletedOn IS NULL;", cn))
                {
                    cmd.Parameters.Add("@EmployeeCode", SqlDbType.VarChar, 50).Value = employeeCode.Trim();
                    cmd.Parameters.Add("@Type", SqlDbType.VarChar, 20).Value = actionType;
                    cmd.Parameters.Add("@Note", SqlDbType.NVarChar, 200).Value = Truncate(note, 200) ?? (object)DBNull.Value;
                    cn.Open();
                    return cmd.ExecuteNonQuery() > 0;
                }
            }
            catch
            {
                return false;
            }
        }

        /// <summary>Request history, newest first. Null when the table is not deployed.</summary>
        public static DataTable GetHistory(int userId, int top)
        {
            try
            {
                var dt = new DataTable();
                using (var cn = new SqlConnection(UserAdminRepository.ConnectionString))
                using (var cmd = new SqlCommand(@"
                    SELECT TOP (@Top) ActionId, ActionType, Reason, RequestedBy, RequestedByName, RequestedOn, CompletedOn, CompletedNote,
                           CASE WHEN CompletedOn IS NULL THEN 'Pending'
                                WHEN CompletedNote LIKE 'Cancelled%' THEN 'Cancelled'
                                ELSE 'Completed' END AS Outcome
                    FROM dbo.USR_PendingAction
                    WHERE UserId = @UserId
                    ORDER BY ActionId DESC;", cn))
                {
                    cmd.Parameters.Add("@Top", SqlDbType.Int).Value = top;
                    cmd.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;
                    using (var da = new SqlDataAdapter(cmd)) da.Fill(dt);
                }
                return dt;
            }
            catch (SqlException ex) when (ex.Number == SqlInvalidObjectName)
            {
                return null;
            }
        }

        private static string Truncate(string value, int max)
        {
            if (value == null) return null;
            return value.Length <= max ? value : value.Substring(0, max);
        }
    }
}
