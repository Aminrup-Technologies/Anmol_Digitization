using System;
using System.Data;
using System.Data.SqlClient;
using System.Web.SessionState;

namespace AnmolDristi
{
    /// <summary>
    /// Chooses the auditor pool for a new sales-claim submission.
    /// East and South go to Audit. Every other region, including a missing region, goes to AuditOne.
    /// A Region_ID whose non-blank descriptions mix East or South with any other name is ambiguous
    /// and is refused. The match uses MST_UserMaster.RegionId against MST_Region.Region_ID.
    /// usp_SubmitSalesDailyActivities writes the auditor row only when the request is new, so claims
    /// already in the chain keep the auditor they were submitted with.
    /// </summary>
    public static class ClaimAuditorRouting
    {
        public const string EastSouthAuditorCode = "Audit";
        public const string OtherRegionAuditorCode = "AuditOne";
        public const string AmbiguousRegionUserMessage =
            "The region master mapping is ambiguous. Contact the authorized master-data administrator. The claim was not submitted.";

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
            int nonBlankCount;
            int eastSouthCount;
            ReadRegionClassification(connectionString, employeeCode, out employeeFound, out nonBlankCount, out eastSouthCount);
            if (!employeeFound)
                return null;
            return ResolveAuditorCode(nonBlankCount, eastSouthCount, employeeCode);
        }

        public static void ApplyToSession(HttpSessionState session, string connectionString, string employeeCode)
        {
            if (session == null)
                throw new ArgumentNullException("session");

            session["AUDITOR_CODE"] = string.Empty;
            session["AUDITOR_NAME"] = string.Empty;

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

        public sealed class AmbiguousRegionMappingException : InvalidOperationException
        {
            public AmbiguousRegionMappingException(string employeeCode)
                : base(AmbiguousRegionUserMessage)
            {
                EmployeeCode = employeeCode ?? string.Empty;
            }

            public string EmployeeCode { get; private set; }
        }

        private static string ResolveAuditorCode(int nonBlankCount, int eastSouthCount, string employeeCode)
        {
            if (nonBlankCount <= 0)
                return OtherRegionAuditorCode;
            if (eastSouthCount == nonBlankCount)
                return EastSouthAuditorCode;
            if (eastSouthCount == 0)
                return OtherRegionAuditorCode;
            throw new AmbiguousRegionMappingException(employeeCode);
        }

        private static void ReadRegionClassification(
            string connectionString,
            string employeeCode,
            out bool employeeFound,
            out int nonBlankCount,
            out int eastSouthCount)
        {
            employeeFound = false;
            nonBlankCount = 0;
            eastSouthCount = 0;
            if (string.IsNullOrWhiteSpace(connectionString))
                throw new ArgumentException("A database connection is required.", "connectionString");
            if (string.IsNullOrWhiteSpace(employeeCode))
                return;

            using (SqlConnection con = new SqlConnection(connectionString))
            using (SqlCommand cmd = new SqlCommand(@"
SELECT
    ISNULL(region.NonBlankCount, 0) AS NonBlankCount,
    ISNULL(region.EastSouthCount, 0) AS EastSouthCount
FROM dbo.MST_UserMaster u
OUTER APPLY
(
    SELECT
        SUM(CASE
                WHEN NULLIF(LTRIM(RTRIM(reg.Region_Description)), N'') IS NULL THEN 0
                ELSE 1
            END) AS NonBlankCount,
        SUM(CASE
                WHEN UPPER(LTRIM(RTRIM(reg.Region_Description))) IN (N'EAST', N'SOUTH') THEN 1
                ELSE 0
            END) AS EastSouthCount
    FROM dbo.MST_Region reg
    WHERE u.RegionId IS NOT NULL
      AND reg.Region_ID = CONVERT(varchar(50), u.RegionId)
) region
WHERE u.EmployeeCode = @EmployeeCode;", con))
            {
                cmd.Parameters.Add("@EmployeeCode", SqlDbType.NVarChar, 100).Value = employeeCode.Trim();
                con.Open();
                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    if (!reader.Read())
                        return;

                    employeeFound = true;
                    nonBlankCount = reader.IsDBNull(0) ? 0 : reader.GetInt32(0);
                    eastSouthCount = reader.IsDBNull(1) ? 0 : reader.GetInt32(1);
                }
            }
        }
    }
}
