using System;
using System.Data;
using System.Data.SqlClient;
using System.Web.SessionState;

namespace AnmolDristi
{
    /// <summary>
    /// Chooses the auditor pool for a new sales-claim submission.
    /// East and South go to Audit. Every other region, including a missing region, goes to AuditOne.
    /// The region match uses MST_UserMaster.RegionId against MST_Region.Region_ID, then Region_Description.
    /// usp_SubmitSalesDailyActivities writes the auditor row only when the request is new, so claims
    /// already in the chain keep the auditor they were submitted with.
    /// </summary>
    public static class ClaimAuditorRouting
    {
        public const string EastSouthAuditorCode = "Audit";
        public const string OtherRegionAuditorCode = "AuditOne";

        public static string ResolveAuditorCode(string regionDescription)
        {
            if (IsEastOrSouth(regionDescription))
                return EastSouthAuditorCode;
            return OtherRegionAuditorCode;
        }

        public static bool IsEastOrSouth(string regionDescription)
        {
            if (string.IsNullOrWhiteSpace(regionDescription))
                return false;

            string region = regionDescription.Trim();
            return region.Equals("East", StringComparison.OrdinalIgnoreCase)
                || region.Equals("South", StringComparison.OrdinalIgnoreCase);
        }

        public static string ResolveAuditorCodeForEmployee(string connectionString, string employeeCode)
        {
            bool employeeFound;
            string regionDescription = ReadRegionDescription(connectionString, employeeCode, out employeeFound);
            if (!employeeFound)
                return null;
            return ResolveAuditorCode(regionDescription);
        }

        public static void ApplyToSession(HttpSessionState session, string connectionString, string employeeCode)
        {
            if (session == null)
                throw new ArgumentNullException("session");

            string auditorCode = ResolveAuditorCodeForEmployee(connectionString, employeeCode);
            if (string.IsNullOrWhiteSpace(auditorCode))
                throw new InvalidOperationException("Approval auditor could not be resolved for this employee.");

            session["AUDITOR_CODE"] = auditorCode;
            string auditorName = LookupEmployeeName(connectionString, auditorCode);
            session["AUDITOR_NAME"] = string.IsNullOrWhiteSpace(auditorName) ? string.Empty : auditorName.Trim();
        }

        public static string LookupEmployeeName(string connectionString, string employeeCode)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
                throw new ArgumentException("A database connection is required.", "connectionString");
            if (string.IsNullOrWhiteSpace(employeeCode))
                return string.Empty;

            using (SqlConnection con = new SqlConnection(connectionString))
            using (SqlCommand cmd = new SqlCommand(
                "SELECT TOP 1 EmployeeName FROM dbo.MST_UserMaster WHERE EmployeeCode = @EmployeeCode ORDER BY Id",
                con))
            {
                cmd.Parameters.Add("@EmployeeCode", SqlDbType.NVarChar, 100).Value = employeeCode.Trim();
                con.Open();
                object result = cmd.ExecuteScalar();
                if (result == null || result == DBNull.Value)
                    return string.Empty;
                return result.ToString();
            }
        }

        private static string ReadRegionDescription(string connectionString, string employeeCode, out bool employeeFound)
        {
            employeeFound = false;
            if (string.IsNullOrWhiteSpace(connectionString))
                throw new ArgumentException("A database connection is required.", "connectionString");
            if (string.IsNullOrWhiteSpace(employeeCode))
                return null;

            using (SqlConnection con = new SqlConnection(connectionString))
            using (SqlCommand cmd = new SqlCommand(@"
SELECT TOP (1)
    region.RegionDescription
FROM dbo.MST_UserMaster u
OUTER APPLY
(
    SELECT MAX(reg.Region_Description) AS RegionDescription
    FROM dbo.MST_Region reg
    WHERE u.RegionId IS NOT NULL
      AND reg.Region_ID = CONVERT(varchar(50), u.RegionId)
) region
WHERE u.EmployeeCode = @EmployeeCode
ORDER BY u.Id;", con))
            {
                cmd.Parameters.Add("@EmployeeCode", SqlDbType.NVarChar, 100).Value = employeeCode.Trim();
                con.Open();
                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    if (!reader.Read())
                        return null;

                    employeeFound = true;
                    if (reader.IsDBNull(0))
                        return null;
                    return reader.GetString(0);
                }
            }
        }
    }
}
