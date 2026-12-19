using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Linq;

namespace AnmolDristi.DAL
{
    public static class UserSessionSignalTypes
    {
        public const string RefreshPermissions = "REFRESH_PERMS";
        public const string ForceLogout = "FORCE_LOGOUT";
    }

    /// <summary>
    /// Reads the remote-refresh signal written by EditEmployee.aspx. BasePage calls this on
    /// its 60-second heartbeat, so it must be cheap and must never break page rendering:
    /// when dbo.USR_SessionSignal is not deployed the lookup backs off for ten minutes.
    /// </summary>
    public static class UserSessionSignals
    {
        private const int SqlInvalidObjectName = 208;
        private static DateTime _unavailableUntilUtc = DateTime.MinValue;

        /// <returns>Latest REFRESH_PERMS SignalId for the user, 0 when none, -1 when unavailable.</returns>
        public static long GetLatestRefreshSignalId(int userId)
        {
            if (userId <= 0 || DateTime.UtcNow < _unavailableUntilUtc)
                return -1;

            try
            {
                using (var cn = new SqlConnection(UserAdminRepository.ConnectionString))
                using (var cmd = new SqlCommand(@"
                    SELECT ISNULL(MAX(SignalId), 0)
                    FROM dbo.USR_SessionSignal WITH (NOLOCK)
                    WHERE UserId = @UserId AND SignalType = @Type;", cn))
                {
                    cmd.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;
                    cmd.Parameters.Add("@Type", SqlDbType.VarChar, 20).Value = UserSessionSignalTypes.RefreshPermissions;
                    cn.Open();
                    return Convert.ToInt64(cmd.ExecuteScalar());
                }
            }
            catch (SqlException ex) when (ex.Number == SqlInvalidObjectName)
            {
                _unavailableUntilUtc = DateTime.UtcNow.AddMinutes(10);
                return -1;
            }
        }
    }

    public class UserRoleAssignment
    {
        public int RoleId { get; set; }
        public string RoleKey { get; set; }
        public string RoleName { get; set; }
        public bool IsSystem { get; set; }
        public bool IsAssigned { get; set; }
        public string AssignedBy { get; set; }
        public DateTime? AssignedAtIST { get; set; }

        public bool IsSuperAdmin
        {
            get { return string.Equals(RoleKey, UserAdminRepository.SuperAdminRoleKey, StringComparison.OrdinalIgnoreCase); }
        }
    }

    public class UserEffectivePermission
    {
        public string PermissionKey { get; set; }
        public string PermissionName { get; set; }
        public string PermissionType { get; set; }
        public string PagePath { get; set; }
        public string GrantedBy { get; set; }
    }

    public class UserRoleChangeResult
    {
        public UserRoleChangeResult()
        {
            Granted = new List<string>();
            Revoked = new List<string>();
            Skipped = new List<string>();
        }

        public List<string> Granted { get; private set; }
        public List<string> Revoked { get; private set; }
        public List<string> Skipped { get; private set; }

        public bool HasChanges
        {
            get { return Granted.Count > 0 || Revoked.Count > 0; }
        }
    }

    public class ReportingManagerInfo
    {
        public string EmployeeCode { get; set; }
        public string EmployeeName { get; set; }
        public string EmployeeStatus { get; set; }
        public string ManagerCode { get; set; }
        public string ManagerName { get; set; }
    }

    /// <summary>
    /// Data access for single-user administration on EditEmployee.aspx: roles, effective
    /// permissions, portal sessions, remote refresh signals and the role audit trail.
    /// </summary>
    public static class UserAdminRepository
    {
        public const string RolesManagePermission = "Users.Roles.Manage";
        public const string SuperAdminRoleKey = "SuperAdmin";

        // Must stay above the 60-second client and server heartbeat interval (same as viewusers.aspx).
        public const int OnlineWindowMinutes = 3;

        public static readonly string[] EmployeeStatuses = { "Active", "Serving Notice Period", "Inactive", "Blocked" };

        internal static string ConnectionString
        {
            get { return ConfigurationManager.ConnectionStrings["DbConn"].ConnectionString; }
        }

        public static bool HasUiControlAccess(int userId, string controlId)
        {
            using (var cn = new SqlConnection(ConnectionString))
            using (var cmd = new SqlCommand(@"
                SELECT TOP 1 1
                FROM dbo.UserRole ur WITH (NOLOCK)
                INNER JOIN dbo.RolePermission rp WITH (NOLOCK) ON ur.RoleId = rp.RoleId
                INNER JOIN dbo.UiControlMap m WITH (NOLOCK) ON rp.PermissionId = m.PermissionId
                WHERE ur.UserId = @UserId AND LTRIM(RTRIM(m.ControlId)) = @ControlId;", cn))
            {
                cmd.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;
                cmd.Parameters.Add("@ControlId", SqlDbType.NVarChar, 200).Value = controlId ?? string.Empty;
                cn.Open();
                return cmd.ExecuteScalar() != null;
            }
        }

        /// <summary>Profile row without any password column.</summary>
        public static DataRow GetUserByCode(string employeeCode)
        {
            if (string.IsNullOrWhiteSpace(employeeCode)) return null;

            DataTable dt = Query(@"
                SELECT TOP 1
                    u.Id, u.EmployeeCode, u.EmployeeName, u.EmployeeStatus, u.Email, u.Mobile, u.Gender, u.DOJ,
                    u.CompanyId, u.RegionId, u.DivisionId, u.DepartmentId, u.SubDepartmentId, u.CategoryId,
                    u.PlantId, u.GradeId, u.BranchId, u.Designation_ID,
                    desg.Designation_Description AS DesignationName,
                    u.ReportingManager, u.ReportingManagerCode,
                    u.ReportingManagersManagerName, u.ReportingManagersManagerCode,
                    u.LastLoginDate, u.LastLogoutDate, u.DPDPConsentGiven, u.DPDPConsentDate,
                    s.LastSeen,
                    CAST(CASE WHEN o.IsOnline = 1 THEN 1 ELSE 0 END AS bit) AS IsOnline
                FROM dbo.MST_UserMaster u
                LEFT JOIN dbo.MST_Designation desg ON u.Designation_ID = desg.Id
                OUTER APPLY (
                    SELECT MAX(COALESCE(LastHeartbeat, LoginTime)) AS LastSeen
                    FROM dbo.ActiveUserSession WITH (NOLOCK)
                    WHERE UserId = u.Id
                ) s
                OUTER APPLY (
                    SELECT TOP 1 1 AS IsOnline
                    FROM dbo.ActiveUserSession WITH (NOLOCK)
                    WHERE UserId = u.Id AND IsActive = 1
                      AND COALESCE(LastHeartbeat, LoginTime) >= DATEADD(MINUTE, -@OnlineWindowMinutes, GETDATE())
                ) o
                WHERE u.EmployeeCode = @EmployeeCode;",
                P("@EmployeeCode", SqlDbType.VarChar, 50, employeeCode.Trim()),
                P("@OnlineWindowMinutes", SqlDbType.Int, 0, OnlineWindowMinutes));

            return dt.Rows.Count > 0 ? dt.Rows[0] : null;
        }

        public static DataTable GetDesignations()
        {
            return Query(@"
                SELECT Id, Designation_Description
                FROM dbo.MST_Designation
                WHERE NULLIF(LTRIM(RTRIM(Designation_Description)), '') IS NOT NULL
                ORDER BY Designation_Description;");
        }

        public static ReportingManagerInfo GetReportingManager(string employeeCode)
        {
            if (string.IsNullOrWhiteSpace(employeeCode)) return null;

            DataTable dt = Query(@"
                SELECT TOP 1 EmployeeCode, EmployeeName, EmployeeStatus, ReportingManagerCode, ReportingManager
                FROM dbo.MST_UserMaster
                WHERE EmployeeCode = @EmployeeCode;",
                P("@EmployeeCode", SqlDbType.VarChar, 50, employeeCode.Trim()));

            if (dt.Rows.Count == 0) return null;
            DataRow r = dt.Rows[0];
            return new ReportingManagerInfo
            {
                EmployeeCode = Convert.ToString(r["EmployeeCode"]),
                EmployeeName = Convert.ToString(r["EmployeeName"]),
                EmployeeStatus = Convert.ToString(r["EmployeeStatus"]),
                ManagerCode = NullIfBlank(Convert.ToString(r["ReportingManagerCode"])),
                ManagerName = NullIfBlank(Convert.ToString(r["ReportingManager"]))
            };
        }

        /// <summary>
        /// True when making <paramref name="managerCode"/> the manager of <paramref name="employeeCode"/>
        /// would create a reporting loop (same rule as usp_HSE_UpdateReportingHierarchy).
        /// </summary>
        public static bool WouldCreateReportingCycle(string employeeCode, string managerCode)
        {
            if (string.Equals(employeeCode, managerCode, StringComparison.OrdinalIgnoreCase))
                return true;

            DataTable dt = Query(@"
                ;WITH Walk AS (
                    SELECT u.EmployeeCode, NULLIF(LTRIM(RTRIM(u.ReportingManagerCode)), '') AS MgrCode, 0 AS Lvl
                    FROM dbo.MST_UserMaster u
                    WHERE u.EmployeeCode = @ManagerCode
                    UNION ALL
                    SELECT u.EmployeeCode, NULLIF(LTRIM(RTRIM(u.ReportingManagerCode)), ''), w.Lvl + 1
                    FROM Walk w
                    INNER JOIN dbo.MST_UserMaster u ON u.EmployeeCode = w.MgrCode
                    WHERE w.Lvl < 50 AND w.MgrCode IS NOT NULL AND w.EmployeeCode <> @EmployeeCode
                )
                SELECT TOP 1 1 FROM Walk WHERE EmployeeCode = @EmployeeCode
                OPTION (MAXRECURSION 60);",
                P("@EmployeeCode", SqlDbType.VarChar, 50, employeeCode),
                P("@ManagerCode", SqlDbType.VarChar, 50, managerCode));

            return dt.Rows.Count > 0;
        }

        /// <summary>
        /// The employee followed by each manager above them (Lvl 0 = the employee, 1 = manager, ...),
        /// stopping at the top of the hierarchy, a missing manager, or a reporting loop.
        /// </summary>
        public static DataTable GetManagerChain(string employeeCode, int maxLevels)
        {
            return Query(@"
                ;WITH Up AS (
                    SELECT u.EmployeeCode, u.EmployeeName, u.EmployeeStatus, u.Designation_ID,
                           NULLIF(LTRIM(RTRIM(u.ReportingManagerCode)), '') AS MgrCode,
                           0 AS Lvl,
                           CAST('|' + u.EmployeeCode + '|' AS varchar(2000)) AS Path
                    FROM dbo.MST_UserMaster u
                    WHERE u.EmployeeCode = @Code
                    UNION ALL
                    SELECT m.EmployeeCode, m.EmployeeName, m.EmployeeStatus, m.Designation_ID,
                           NULLIF(LTRIM(RTRIM(m.ReportingManagerCode)), ''),
                           Up.Lvl + 1,
                           CAST(Up.Path + m.EmployeeCode + '|' AS varchar(2000))
                    FROM Up
                    INNER JOIN dbo.MST_UserMaster m ON m.EmployeeCode = Up.MgrCode
                    WHERE Up.Lvl < @MaxLevels
                      AND Up.Path NOT LIKE '%|' + m.EmployeeCode + '|%'
                )
                SELECT Up.EmployeeCode, Up.EmployeeName, Up.EmployeeStatus, d.Designation_Description AS Designation,
                       Up.MgrCode AS ManagerCode, Up.Lvl
                FROM Up
                LEFT JOIN dbo.MST_Designation d ON d.Id = Up.Designation_ID
                ORDER BY Up.Lvl
                OPTION (MAXRECURSION 100);",
                P("@Code", SqlDbType.VarChar, 50, employeeCode),
                P("@MaxLevels", SqlDbType.Int, 0, maxLevels));
        }

        /// <summary>
        /// Everyone below the employee, breadth first, down to <paramref name="maxDepth"/> levels and at most
        /// <paramref name="maxRows"/> people (Lvl 1 = direct reports). A reporting loop is cut, not followed.
        /// </summary>
        public static DataTable GetReportees(string employeeCode, int maxDepth, int maxRows)
        {
            return Query(@"
                ;WITH Down AS (
                    SELECT u.EmployeeCode, u.EmployeeName, u.EmployeeStatus, u.Designation_ID,
                           NULLIF(LTRIM(RTRIM(u.ReportingManagerCode)), '') AS MgrCode,
                           1 AS Lvl,
                           CAST('|' + @Code + '|' + u.EmployeeCode + '|' AS varchar(2000)) AS Path
                    FROM dbo.MST_UserMaster u
                    WHERE LTRIM(RTRIM(u.ReportingManagerCode)) = @Code AND u.EmployeeCode <> @Code
                    UNION ALL
                    SELECT u.EmployeeCode, u.EmployeeName, u.EmployeeStatus, u.Designation_ID,
                           NULLIF(LTRIM(RTRIM(u.ReportingManagerCode)), ''),
                           Down.Lvl + 1,
                           CAST(Down.Path + u.EmployeeCode + '|' AS varchar(2000))
                    FROM Down
                    INNER JOIN dbo.MST_UserMaster u ON LTRIM(RTRIM(u.ReportingManagerCode)) = Down.EmployeeCode
                    WHERE Down.Lvl < @MaxDepth
                      AND Down.Path NOT LIKE '%|' + u.EmployeeCode + '|%'
                )
                SELECT TOP (@MaxRows) Down.EmployeeCode, Down.EmployeeName, Down.EmployeeStatus,
                       d.Designation_Description AS Designation, Down.MgrCode AS ManagerCode, Down.Lvl
                FROM Down
                LEFT JOIN dbo.MST_Designation d ON d.Id = Down.Designation_ID
                ORDER BY Down.Lvl, Down.EmployeeName
                OPTION (MAXRECURSION 100);",
                P("@Code", SqlDbType.VarChar, 50, employeeCode),
                P("@MaxDepth", SqlDbType.Int, 0, maxDepth),
                P("@MaxRows", SqlDbType.Int, 0, maxRows));
        }

        public static List<UserRoleAssignment> GetRoles(int userId)
        {
            DataTable dt = Query(@"
                SELECT r.RoleId, r.RoleKey, r.RoleName, r.IsSystem,
                       CAST(CASE WHEN ur.UserRoleId IS NULL THEN 0 ELSE 1 END AS bit) AS IsAssigned,
                       ur.AssignedBy, ur.AssignedAtIST
                FROM dbo.Role r
                LEFT JOIN dbo.UserRole ur ON ur.RoleId = r.RoleId AND ur.UserId = @UserId
                ORDER BY CASE WHEN ur.UserRoleId IS NULL THEN 1 ELSE 0 END, r.RoleName;",
                P("@UserId", SqlDbType.Int, 0, userId));

            return dt.AsEnumerable().Select(r => new UserRoleAssignment
            {
                RoleId = Convert.ToInt32(r["RoleId"]),
                RoleKey = Convert.ToString(r["RoleKey"]),
                RoleName = Convert.ToString(r["RoleName"]),
                IsSystem = r["IsSystem"] != DBNull.Value && Convert.ToBoolean(r["IsSystem"]),
                IsAssigned = Convert.ToBoolean(r["IsAssigned"]),
                AssignedBy = r["AssignedBy"] == DBNull.Value ? null : Convert.ToString(r["AssignedBy"]),
                AssignedAtIST = r["AssignedAtIST"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(r["AssignedAtIST"])
            }).ToList();
        }

        public static bool UserHasRoleKey(int userId, string roleKey)
        {
            DataTable dt = Query(@"
                SELECT TOP 1 1
                FROM dbo.UserRole ur
                INNER JOIN dbo.Role r ON r.RoleId = ur.RoleId
                WHERE ur.UserId = @UserId AND r.RoleKey = @RoleKey;",
                P("@UserId", SqlDbType.Int, 0, userId),
                P("@RoleKey", SqlDbType.NVarChar, 100, roleKey));
            return dt.Rows.Count > 0;
        }

        /// <summary>
        /// Brings the user's roles to <paramref name="desiredRoleIds"/> in one transaction, writing a
        /// UserRoleAudit row for every grant and revoke. When <paramref name="canChangeSuperAdmin"/>
        /// is false the SuperAdmin assignment is left exactly as it is in the database.
        /// </summary>
        public static UserRoleChangeResult SaveRoles(int userId, ICollection<int> desiredRoleIds, string changedBy, bool canChangeSuperAdmin)
        {
            var result = new UserRoleChangeResult();
            var desired = new HashSet<int>(desiredRoleIds ?? new int[0]);

            using (var cn = new SqlConnection(ConnectionString))
            {
                cn.Open();
                using (SqlTransaction tx = cn.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        var roles = new Dictionary<int, UserRoleAssignment>();
                        var current = new Dictionary<int, int>(); // RoleId -> UserRoleId

                        using (var cmd = new SqlCommand(@"
                            SELECT r.RoleId, r.RoleKey, r.RoleName, ur.UserRoleId
                            FROM dbo.Role r
                            LEFT JOIN dbo.UserRole ur WITH (UPDLOCK) ON ur.RoleId = r.RoleId AND ur.UserId = @UserId;", cn, tx))
                        {
                            cmd.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;
                            using (SqlDataReader rdr = cmd.ExecuteReader())
                            {
                                while (rdr.Read())
                                {
                                    int roleId = rdr.GetInt32(0);
                                    roles[roleId] = new UserRoleAssignment
                                    {
                                        RoleId = roleId,
                                        RoleKey = rdr.IsDBNull(1) ? string.Empty : rdr.GetString(1),
                                        RoleName = rdr.IsDBNull(2) ? string.Empty : rdr.GetString(2)
                                    };
                                    if (!rdr.IsDBNull(3))
                                        current[roleId] = rdr.GetInt32(3);
                                }
                            }
                        }

                        desired.RemoveWhere(id => !roles.ContainsKey(id));

                        foreach (UserRoleAssignment role in roles.Values.Where(r => r.IsSuperAdmin))
                        {
                            bool has = current.ContainsKey(role.RoleId);
                            if (!canChangeSuperAdmin && desired.Contains(role.RoleId) != has)
                            {
                                result.Skipped.Add(role.RoleName);
                                if (has) desired.Add(role.RoleId); else desired.Remove(role.RoleId);
                            }
                        }

                        foreach (int roleId in desired.Where(id => !current.ContainsKey(id)).ToList())
                        {
                            using (var cmd = new SqlCommand(@"
                                INSERT INTO dbo.UserRole (UserId, RoleId, AssignedBy) VALUES (@UserId, @RoleId, @By);
                                DECLARE @NewId int = SCOPE_IDENTITY();
                                INSERT INTO dbo.UserRoleAudit (UserRoleId, UserId, RoleId, ActionType, ChangedBy, Details)
                                VALUES (@NewId, @UserId, @RoleId, 'GRANT', @By, @Details);", cn, tx))
                            {
                                cmd.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;
                                cmd.Parameters.Add("@RoleId", SqlDbType.Int).Value = roleId;
                                cmd.Parameters.Add("@By", SqlDbType.NVarChar, 200).Value = changedBy;
                                cmd.Parameters.Add("@Details", SqlDbType.NVarChar, 2000).Value = "Role assigned via Edit Employee";
                                cmd.ExecuteNonQuery();
                            }
                            result.Granted.Add(roles[roleId].RoleName);
                        }

                        foreach (KeyValuePair<int, int> held in current.Where(c => !desired.Contains(c.Key)).ToList())
                        {
                            using (var cmd = new SqlCommand(@"
                                DELETE FROM dbo.UserRole WHERE UserRoleId = @UserRoleId AND UserId = @UserId;
                                INSERT INTO dbo.UserRoleAudit (UserRoleId, UserId, RoleId, ActionType, ChangedBy, Details)
                                VALUES (@UserRoleId, @UserId, @RoleId, 'REVOKE', @By, @Details);", cn, tx))
                            {
                                cmd.Parameters.Add("@UserRoleId", SqlDbType.Int).Value = held.Value;
                                cmd.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;
                                cmd.Parameters.Add("@RoleId", SqlDbType.Int).Value = held.Key;
                                cmd.Parameters.Add("@By", SqlDbType.NVarChar, 200).Value = changedBy;
                                cmd.Parameters.Add("@Details", SqlDbType.NVarChar, 2000).Value = "Role removed via Edit Employee";
                                cmd.ExecuteNonQuery();
                            }
                            result.Revoked.Add(roles[held.Key].RoleName);
                        }

                        tx.Commit();
                    }
                    catch
                    {
                        try { tx.Rollback(); } catch { }
                        throw;
                    }
                }
            }

            return result;
        }

        /// <summary>Every non-obsolete permission the user holds, with the role(s) that grant it.</summary>
        public static List<UserEffectivePermission> GetEffectivePermissions(int userId)
        {
            DataTable dt = Query(@"
                SELECT p.PermissionKey, p.PermissionName, p.PermissionType, p.PagePath, r.RoleName
                FROM dbo.UserRole ur
                INNER JOIN dbo.Role r ON r.RoleId = ur.RoleId
                INNER JOIN dbo.RolePermission rp ON rp.RoleId = ur.RoleId
                INNER JOIN dbo.Permission p ON p.PermissionId = rp.PermissionId
                WHERE ur.UserId = @UserId AND p.IsObsolete = 0;",
                P("@UserId", SqlDbType.Int, 0, userId));

            return dt.AsEnumerable()
                .GroupBy(r => Convert.ToString(r["PermissionKey"]), StringComparer.OrdinalIgnoreCase)
                .Select(g => new UserEffectivePermission
                {
                    PermissionKey = g.Key,
                    PermissionName = Convert.ToString(g.First()["PermissionName"]),
                    PermissionType = Convert.ToString(g.First()["PermissionType"]),
                    PagePath = Convert.ToString(g.First()["PagePath"]),
                    GrantedBy = string.Join(", ", g.Select(r => Convert.ToString(r["RoleName"]))
                                                   .Distinct(StringComparer.OrdinalIgnoreCase)
                                                   .OrderBy(n => n))
                })
                .OrderBy(p => p.PermissionType)
                .ThenBy(p => p.PermissionKey)
                .ToList();
        }

        /// <summary>UiControlMap buttons/tiles the user's permissions unlock.</summary>
        public static DataTable GetUnlockedUiControls(int userId)
        {
            return Query(@"
                SELECT DISTINCT m.PagePath, LTRIM(RTRIM(m.ControlId)) AS ControlId, p.PermissionKey
                FROM dbo.UserRole ur
                INNER JOIN dbo.RolePermission rp ON rp.RoleId = ur.RoleId
                INNER JOIN dbo.Permission p ON p.PermissionId = rp.PermissionId
                INNER JOIN dbo.UiControlMap m ON m.PermissionId = p.PermissionId
                WHERE ur.UserId = @UserId AND p.IsObsolete = 0
                ORDER BY m.PagePath, ControlId;",
                P("@UserId", SqlDbType.Int, 0, userId));
        }

        /// <summary>Active sessions first, then the most recent ended ones.</summary>
        public static DataTable GetSessions(int userId, int top)
        {
            return Query(@"
                SELECT TOP (@Top)
                    ActiveSessionId, LoginTime, LastHeartbeat, LogoutTime, ClientIP, HostName, BrowserInfo, IsActive,
                    CAST(CASE WHEN IsActive = 1
                               AND COALESCE(LastHeartbeat, LoginTime) >= DATEADD(MINUTE, -@OnlineWindowMinutes, GETDATE())
                              THEN 1 ELSE 0 END AS bit) AS IsOnline
                FROM dbo.ActiveUserSession WITH (NOLOCK)
                WHERE UserId = @UserId
                ORDER BY IsActive DESC, LoginTime DESC;",
                P("@Top", SqlDbType.Int, 0, top),
                P("@UserId", SqlDbType.Int, 0, userId),
                P("@OnlineWindowMinutes", SqlDbType.Int, 0, OnlineWindowMinutes));
        }

        /// <summary>
        /// Ends one active session (or all when <paramref name="activeSessionId"/> is null). The user's
        /// browser is sent to the login page on its next request, within about a minute.
        /// </summary>
        public static int EndSessions(int userId, int? activeSessionId)
        {
            using (var cn = new SqlConnection(ConnectionString))
            using (var cmd = new SqlCommand(@"
                DECLARE @Ended TABLE (ActiveSessionId int);

                UPDATE dbo.ActiveUserSession
                SET IsActive = 0, LogoutTime = GETDATE()
                OUTPUT inserted.ActiveSessionId INTO @Ended
                WHERE UserId = @UserId AND IsActive = 1
                  AND (@SessionId IS NULL OR ActiveSessionId = @SessionId);

                IF EXISTS (SELECT 1 FROM @Ended)
                    UPDATE dbo.MST_UserMaster SET LastLogoutDate = GETDATE() WHERE Id = @UserId;

                SELECT COUNT(1) FROM @Ended;", cn))
            {
                cmd.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;
                cmd.Parameters.Add("@SessionId", SqlDbType.Int).Value = (object)activeSessionId ?? DBNull.Value;
                cn.Open();
                return Convert.ToInt32(cmd.ExecuteScalar());
            }
        }

        /// <returns>False when dbo.USR_SessionSignal is not deployed yet.</returns>
        public static bool RequestSignal(int userId, string employeeCode, string signalType, string reason, string requestedBy, string requestedByName)
        {
            try
            {
                using (var cn = new SqlConnection(ConnectionString))
                using (var cmd = new SqlCommand(@"
                    INSERT INTO dbo.USR_SessionSignal (UserId, EmployeeCode, SignalType, Reason, RequestedBy, RequestedByName)
                    VALUES (@UserId, @EmployeeCode, @Type, @Reason, @By, @ByName);", cn))
                {
                    cmd.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;
                    cmd.Parameters.Add("@EmployeeCode", SqlDbType.VarChar, 50).Value = employeeCode ?? string.Empty;
                    cmd.Parameters.Add("@Type", SqlDbType.VarChar, 20).Value = signalType;
                    cmd.Parameters.Add("@Reason", SqlDbType.NVarChar, 200).Value = Truncate(reason, 200) ?? (object)DBNull.Value;
                    cmd.Parameters.Add("@By", SqlDbType.VarChar, 50).Value = Truncate(requestedBy, 50) ?? string.Empty;
                    cmd.Parameters.Add("@ByName", SqlDbType.NVarChar, 100).Value = Truncate(requestedByName, 100) ?? (object)DBNull.Value;
                    cn.Open();
                    cmd.ExecuteNonQuery();
                    return true;
                }
            }
            catch (SqlException ex) when (ex.Number == 208)
            {
                return false;
            }
        }

        public static DataTable GetRoleAudit(int userId, int top)
        {
            return Query(@"
                SELECT TOP (@Top) a.ChangedAtIST, a.ActionType, ISNULL(r.RoleName, CONCAT('RoleId ', a.RoleId)) AS RoleName,
                       a.ChangedBy, a.Details
                FROM dbo.UserRoleAudit a
                LEFT JOIN dbo.Role r ON r.RoleId = a.RoleId
                WHERE a.UserId = @UserId
                ORDER BY a.AuditId DESC;",
                P("@Top", SqlDbType.Int, 0, top),
                P("@UserId", SqlDbType.Int, 0, userId));
        }

        /// <returns>Null when dbo.USR_SessionSignal is not deployed yet.</returns>
        public static DataTable GetSignals(int userId, int top)
        {
            try
            {
                return Query(@"
                    SELECT TOP (@Top) RequestedOn, SignalType, Reason, RequestedBy, RequestedByName
                    FROM dbo.USR_SessionSignal
                    WHERE UserId = @UserId
                    ORDER BY SignalId DESC;",
                    P("@Top", SqlDbType.Int, 0, top),
                    P("@UserId", SqlDbType.Int, 0, userId));
            }
            catch (SqlException ex) when (ex.Number == 208)
            {
                return null;
            }
        }

        private static DataTable Query(string sql, params SqlParameter[] parameters)
        {
            var dt = new DataTable();
            using (var cn = new SqlConnection(ConnectionString))
            using (var cmd = new SqlCommand(sql, cn))
            {
                if (parameters != null) cmd.Parameters.AddRange(parameters);
                using (var da = new SqlDataAdapter(cmd))
                {
                    da.Fill(dt);
                }
            }
            return dt;
        }

        private static SqlParameter P(string name, SqlDbType type, int size, object value)
        {
            var p = size > 0 ? new SqlParameter(name, type, size) : new SqlParameter(name, type);
            p.Value = value ?? DBNull.Value;
            return p;
        }

        private static string NullIfBlank(string value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        private static string Truncate(string value, int max)
        {
            if (value == null) return null;
            return value.Length <= max ? value : value.Substring(0, max);
        }
    }
}
