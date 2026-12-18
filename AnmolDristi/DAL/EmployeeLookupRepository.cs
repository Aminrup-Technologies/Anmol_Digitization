using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using System.Text;

namespace AnmolDristi.DAL
{
    public class EmployeeLookupItem
    {
        public string EmployeeCode { get; set; }
        public string EmployeeName { get; set; }
        public string Email { get; set; }
        public string EmployeeStatus { get; set; }
        public string DepartmentName { get; set; }
        public int? BranchId { get; set; }
        public string BranchName { get; set; }

        public bool IsActive
        {
            get { return string.Equals(EmployeeStatus, "Active", StringComparison.OrdinalIgnoreCase); }
        }

        public bool HasValidEmail
        {
            get { return VmsBranchContactRepository.IsValidEmailAddress(Email); }
        }

        /// <summary>
        /// "Name (CODE) - Department, Branch" with [Inactive] / [No Email] flags appended.
        /// Plain text; callers must HTML-encode before rendering.
        /// </summary>
        public string DisplayText
        {
            get
            {
                var sb = new StringBuilder();
                sb.Append(string.IsNullOrWhiteSpace(EmployeeName) ? EmployeeCode : EmployeeName.Trim());
                sb.Append(" (").Append(EmployeeCode).Append(")");

                var context = new List<string>();
                if (!string.IsNullOrWhiteSpace(DepartmentName))
                    context.Add(DepartmentName.Trim());
                if (!string.IsNullOrWhiteSpace(BranchName))
                    context.Add(BranchName.Trim());
                if (context.Count > 0)
                    sb.Append(" - ").Append(string.Join(", ", context));

                if (!IsActive)
                    sb.Append(" [Inactive]");
                if (!HasValidEmail)
                    sb.Append(" [No Email]");

                return sb.ToString();
            }
        }
    }

    public class EmployeeLookupOptions
    {
        public const int DefaultMaxResults = 20;
        public const int MaxAllowedResults = 50;

        public bool ActiveOnly { get; set; } = true;
        public bool RequireEmail { get; set; }

        /// <summary>MST_Branch.Branch_ID scope; 0 or null searches all branches.</summary>
        public int? BranchId { get; set; }

        public int MaxResults { get; set; } = DefaultMaxResults;
    }

    /// <summary>
    /// Reusable employee search over dbo.MST_UserMaster by name or employee code.
    /// Backs ~/EmployeeLookup.ashx and ~/Controls/EmployeePicker.ascx.
    /// </summary>
    public class EmployeeLookupRepository
    {
        public const int MinSearchLength = 2;
        public const int MaxSearchLength = 50;
        private const int MaxCodesPerLookup = 200;

        private readonly string _connectionString;

        public EmployeeLookupRepository()
        {
            _connectionString = ConfigurationManager.ConnectionStrings["DbConn"].ConnectionString;
        }

        public List<EmployeeLookupItem> Search(string term, EmployeeLookupOptions options = null)
        {
            options = options ?? new EmployeeLookupOptions();
            var items = new List<EmployeeLookupItem>();

            string trimmed = (term ?? string.Empty).Trim();
            if (trimmed.Length < MinSearchLength)
                return items;
            if (trimmed.Length > MaxSearchLength)
                trimmed = trimmed.Substring(0, MaxSearchLength);

            int max = options.MaxResults <= 0
                ? EmployeeLookupOptions.DefaultMaxResults
                : Math.Min(options.MaxResults, EmployeeLookupOptions.MaxAllowedResults);
            int branchId = options.BranchId.HasValue && options.BranchId.Value > 0 ? options.BranchId.Value : 0;
            string escaped = EscapeLike(trimmed);

            const string sql = @"
                SELECT TOP (@Max)
                       u.EmployeeCode,
                       u.EmployeeName,
                       u.Email,
                       u.EmployeeStatus,
                       u.BranchId,
                       dept.Department_Description AS DepartmentName,
                       br.Branch_Description AS BranchName
                FROM dbo.MST_UserMaster u
                OUTER APPLY (
                    SELECT TOP 1 d.Department_Description
                    FROM dbo.MST_Department d
                    WHERE CAST(d.Department_ID AS VARCHAR(50)) = CAST(u.DepartmentId AS VARCHAR(50))
                ) dept
                OUTER APPLY (
                    SELECT TOP 1 b.Branch_Description
                    FROM dbo.MST_Branch b
                    WHERE b.Branch_ID = u.BranchId
                ) br
                WHERE (u.EmployeeCode LIKE @Contains ESCAPE '\' OR u.EmployeeName LIKE @Contains ESCAPE '\')
                  AND (@ActiveOnly = 0 OR u.EmployeeStatus = 'Active')
                  AND (@RequireEmail = 0 OR (u.Email IS NOT NULL AND u.Email LIKE '%_@_%._%'))
                  AND (@BranchId = 0 OR u.BranchId = @BranchId)
                ORDER BY
                    CASE
                        WHEN u.EmployeeCode = @Exact THEN 0
                        WHEN u.EmployeeCode LIKE @Prefix ESCAPE '\' THEN 1
                        WHEN u.EmployeeName LIKE @Prefix ESCAPE '\' THEN 2
                        ELSE 3
                    END,
                    u.EmployeeName,
                    u.EmployeeCode";

            using (SqlConnection con = new SqlConnection(_connectionString))
            using (SqlCommand cmd = new SqlCommand(sql, con))
            {
                cmd.Parameters.AddWithValue("@Max", max);
                cmd.Parameters.AddWithValue("@Contains", "%" + escaped + "%");
                cmd.Parameters.AddWithValue("@Prefix", escaped + "%");
                cmd.Parameters.AddWithValue("@Exact", trimmed);
                cmd.Parameters.AddWithValue("@ActiveOnly", options.ActiveOnly ? 1 : 0);
                cmd.Parameters.AddWithValue("@RequireEmail", options.RequireEmail ? 1 : 0);
                cmd.Parameters.AddWithValue("@BranchId", branchId);

                con.Open();
                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        EmployeeLookupItem item = Map(reader);
                        if (options.RequireEmail && !item.HasValidEmail)
                            continue;
                        items.Add(item);
                    }
                }
            }

            return items;
        }

        /// <summary>
        /// Resolves stored codes (any status) for pre-filling pickers and validating posted values.
        /// Result order follows <paramref name="codes"/>; unknown codes are omitted.
        /// </summary>
        public List<EmployeeLookupItem> GetByCodes(IEnumerable<string> codes)
        {
            var ordered = new List<string>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (codes != null)
            {
                foreach (string raw in codes)
                {
                    string code = (raw ?? string.Empty).Trim();
                    if (code.Length == 0 || code.Length > MaxSearchLength || !seen.Add(code))
                        continue;
                    ordered.Add(code);
                    if (ordered.Count >= MaxCodesPerLookup)
                        break;
                }
            }

            var result = new List<EmployeeLookupItem>();
            if (ordered.Count == 0)
                return result;

            var sql = new StringBuilder(@"
                SELECT u.EmployeeCode,
                       u.EmployeeName,
                       u.Email,
                       u.EmployeeStatus,
                       u.BranchId,
                       dept.Department_Description AS DepartmentName,
                       br.Branch_Description AS BranchName
                FROM dbo.MST_UserMaster u
                OUTER APPLY (
                    SELECT TOP 1 d.Department_Description
                    FROM dbo.MST_Department d
                    WHERE CAST(d.Department_ID AS VARCHAR(50)) = CAST(u.DepartmentId AS VARCHAR(50))
                ) dept
                OUTER APPLY (
                    SELECT TOP 1 b.Branch_Description
                    FROM dbo.MST_Branch b
                    WHERE b.Branch_ID = u.BranchId
                ) br
                WHERE u.EmployeeCode IN (");
            for (int i = 0; i < ordered.Count; i++)
            {
                if (i > 0)
                    sql.Append(",");
                sql.Append("@c").Append(i);
            }
            sql.Append(")");

            var byCode = new Dictionary<string, EmployeeLookupItem>(StringComparer.OrdinalIgnoreCase);
            using (SqlConnection con = new SqlConnection(_connectionString))
            using (SqlCommand cmd = new SqlCommand(sql.ToString(), con))
            {
                for (int i = 0; i < ordered.Count; i++)
                    cmd.Parameters.AddWithValue("@c" + i, ordered[i]);

                con.Open();
                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        EmployeeLookupItem item = Map(reader);
                        if (!byCode.ContainsKey(item.EmployeeCode))
                            byCode[item.EmployeeCode] = item;
                    }
                }
            }

            foreach (string code in ordered)
            {
                EmployeeLookupItem item;
                if (byCode.TryGetValue(code, out item))
                    result.Add(item);
            }

            return result;
        }

        /// <summary>
        /// Splits a stored code list on comma, semicolon, or line breaks; trims and de-duplicates case-insensitively.
        /// </summary>
        public static List<string> ParseCodeList(string value)
        {
            var codes = new List<string>();
            if (string.IsNullOrWhiteSpace(value))
                return codes;

            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string part in value.Split(new[] { ',', ';', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string code = part.Trim();
                if (code.Length > 0 && seen.Add(code))
                    codes.Add(code);
            }

            return codes;
        }

        private static EmployeeLookupItem Map(SqlDataReader reader)
        {
            return new EmployeeLookupItem
            {
                EmployeeCode = reader["EmployeeCode"]?.ToString()?.Trim() ?? string.Empty,
                EmployeeName = reader["EmployeeName"] == DBNull.Value ? string.Empty : reader["EmployeeName"].ToString().Trim(),
                Email = reader["Email"] == DBNull.Value ? string.Empty : reader["Email"].ToString().Trim(),
                EmployeeStatus = reader["EmployeeStatus"] == DBNull.Value ? string.Empty : reader["EmployeeStatus"].ToString().Trim(),
                BranchId = reader["BranchId"] == DBNull.Value ? (int?)null : Convert.ToInt32(reader["BranchId"]),
                DepartmentName = reader["DepartmentName"] == DBNull.Value ? string.Empty : reader["DepartmentName"].ToString().Trim(),
                BranchName = reader["BranchName"] == DBNull.Value ? string.Empty : reader["BranchName"].ToString().Trim()
            };
        }

        private static string EscapeLike(string value)
        {
            return value
                .Replace("\\", "\\\\")
                .Replace("%", "\\%")
                .Replace("_", "\\_")
                .Replace("[", "\\[");
        }
    }
}
