using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;

namespace AnmolDristi.DAL
{
    /// <summary>A QA/QC plant (dbo.MST_PlantDetails).</summary>
    public sealed class QcPlant
    {
        public int PlantId;
        public string Name;
        public string SapCode;
        public bool Active;

        public string Label
        {
            get { return Name + " [" + SapCode + "]" + (Active ? string.Empty : " (inactive)"); }
        }
    }

    /// <summary>Explicit assignment saved on EditEmployee.aspx (dbo.USR_QcPlantScope / USR_QcPlantAccess).</summary>
    public sealed class QcPlantAssignment
    {
        public bool AllPlants;
        public List<int> PlantIds = new List<int>();
        public int? DefaultPlantId;
        public string UpdatedBy;
        public string UpdatedByName;
        public DateTime UpdatedOn;
    }

    /// <summary>The employee's HR plant and the QA/QC plants it reaches through MST_Plant.SAP_Code.</summary>
    public sealed class HrPlantBridge
    {
        public string HrPlantId;
        public string HrPlantName;
        public int? BranchId;
        public bool HrPlantInMaster;
        public List<int> SapCodes = new List<int>();
        public List<int> QcPlantIds = new List<int>();
    }

    public enum QcPlantScopeSource
    {
        Assigned,
        DankuniBranch,
        PanIndiaFallback,
        HrBridge,
        NotMapped
    }

    /// <summary>Which QA/QC plants an employee may pick, and which one to preselect.</summary>
    public sealed class QcPlantScope
    {
        public QcPlantScopeSource Source;
        public bool AllPlants;
        public List<int> PlantIds = new List<int>();
        public int? DefaultPlantId;

        public bool Allows(int plantId)
        {
            return AllPlants || PlantIds.Contains(plantId);
        }
    }

    /// <summary>
    /// QA/QC plant scope for plant auto-select pages, in this order:
    /// 1. an assignment saved on EditEmployee.aspx (or seeded from QC history);
    /// 2. employees of the Dankuni branches choose among the Dankuni QA/QC plants, none preselected;
    /// 3. TEMPORARY: HR plant <see cref="PanIndiaHrPlantId"/> may pick any plant (all users were put back
    ///    on 1089 while the HR plant data is rebuilt); delete this step and its constant once HR plant ids are real;
    /// 4. everyone else gets the plant of their HR plant (MST_Plant.SAP_Code -> MST_PlantDetails.sap_code);
    /// 5. otherwise not mapped.
    /// Reads tolerate the assignment tables not being deployed (steps 2-5 still apply).
    /// </summary>
    public static class QcPlantRepository
    {
        // TEMPORARY fallback: the pre-existing auto-select pages treat this HR plant as "PAN INDIA"; MST_Plant names it BALASORE.
        public const string PanIndiaHrPlantId = "1089";

        // MST_Branch.Branch_ID of "Dankuni Staff Plant" (2052) and "Dankuni workmen Plant" (1961).
        public static readonly int[] DankuniBranchIds = { 1961, 2052 };

        // MST_PlantDetails.plant_id of the Dankuni plants: Anmol, Cake, Cookies, Mukkund, Wafer, Cream Roll.
        public static readonly int[] DankuniQcPlantIds = { 102, 103, 104, 105, 111, 113 };

        // UpdatedBy written by I_Seed_QcPlantAssignments.sql; J_Rollback_QcPlantSeed.sql removes only rows still carrying it.
        public const string SeedMarker = "SEED-QC-HISTORY";

        private const int SqlInvalidObjectName = 208;
        private static DateTime _unavailableUntilUtc = DateTime.MinValue;

        public static List<QcPlant> GetPlants()
        {
            var list = new List<QcPlant>();
            using (var cn = new SqlConnection(UserAdminRepository.ConnectionString))
            using (var cmd = new SqlCommand(@"
                SELECT plant_id, plant_name, sap_code,
                       CAST(CASE WHEN ISNULL(view_status, 1) = 1 AND ISNULL(delete_status, 0) = 0 THEN 1 ELSE 0 END AS bit) AS IsActive
                FROM dbo.MST_PlantDetails
                ORDER BY plant_id;", cn))
            {
                cn.Open();
                using (SqlDataReader rdr = cmd.ExecuteReader())
                {
                    while (rdr.Read())
                    {
                        list.Add(new QcPlant
                        {
                            PlantId = rdr.GetInt32(0),
                            Name = rdr.IsDBNull(1) ? string.Empty : rdr.GetString(1),
                            SapCode = rdr.IsDBNull(2) ? string.Empty : rdr.GetString(2),
                            Active = rdr.GetBoolean(3)
                        });
                    }
                }
            }
            return list;
        }

        /// <summary>Saved assignment, or null when none. <paramref name="deployed"/> is false when the tables are missing.</summary>
        public static QcPlantAssignment GetAssignment(int userId, out bool deployed)
        {
            deployed = true;
            try
            {
                return ReadAssignment(userId);
            }
            catch (SqlException ex) when (ex.Number == SqlInvalidObjectName)
            {
                deployed = false;
                return null;
            }
        }

        public static HrPlantBridge GetHrBridge(string employeeCode)
        {
            if (string.IsNullOrWhiteSpace(employeeCode)) return null;

            var dt = new DataTable();
            using (var cn = new SqlConnection(UserAdminRepository.ConnectionString))
            using (var cmd = new SqlCommand(@"
                SELECT CAST(u.PlantId AS varchar(20)) AS HrPlantId, TRY_CONVERT(int, u.BranchId) AS BranchId,
                       p.Id AS MasterRowId, p.PlantID_Description, p.SAP_Code, d.plant_id
                FROM dbo.MST_UserMaster u
                LEFT JOIN dbo.MST_Plant p ON TRY_CONVERT(int, p.PlantID_ID) = u.PlantId
                LEFT JOIN dbo.MST_PlantDetails d ON TRY_CONVERT(int, d.sap_code) = p.SAP_Code
                WHERE u.EmployeeCode = @Code;", cn))
            {
                cmd.Parameters.Add("@Code", SqlDbType.VarChar, 50).Value = employeeCode.Trim();
                using (var da = new SqlDataAdapter(cmd)) da.Fill(dt);
            }

            if (dt.Rows.Count == 0) return null;

            var bridge = new HrPlantBridge { HrPlantId = Convert.ToString(dt.Rows[0]["HrPlantId"]) };
            if (dt.Rows[0]["BranchId"] != DBNull.Value) bridge.BranchId = Convert.ToInt32(dt.Rows[0]["BranchId"]);
            foreach (DataRow r in dt.Rows)
            {
                if (r["MasterRowId"] == DBNull.Value) continue;
                bridge.HrPlantInMaster = true;

                string name = Convert.ToString(r["PlantID_Description"]).Trim();
                if (string.IsNullOrEmpty(bridge.HrPlantName) && name.Length > 0) bridge.HrPlantName = name;

                if (r["SAP_Code"] != DBNull.Value)
                {
                    int sap = Convert.ToInt32(r["SAP_Code"]);
                    if (!bridge.SapCodes.Contains(sap)) bridge.SapCodes.Add(sap);
                }

                if (r["plant_id"] != DBNull.Value)
                {
                    int plantId = Convert.ToInt32(r["plant_id"]);
                    if (!bridge.QcPlantIds.Contains(plantId)) bridge.QcPlantIds.Add(plantId);
                }
            }
            return bridge;
        }

        /// <summary>
        /// Scope for the signed-in employee. Never throws. The fallback arguments are the
        /// sign-in session values (PLANTID, ERPPlantId) used when the HR lookup fails.
        /// </summary>
        public static QcPlantScope Resolve(int userId, string employeeCode, string fallbackHrPlantId, string fallbackErpPlantId)
        {
            QcPlantAssignment assignment = null;
            if (userId > 0 && DateTime.UtcNow >= _unavailableUntilUtc)
            {
                try
                {
                    assignment = ReadAssignment(userId);
                }
                catch (SqlException ex) when (ex.Number == SqlInvalidObjectName)
                {
                    _unavailableUntilUtc = DateTime.UtcNow.AddMinutes(10);
                }
                catch
                {
                    // Fall through to the legacy rule; a failed lookup must not block the page.
                }
            }

            if (assignment != null) return FromAssignment(assignment);

            try
            {
                HrPlantBridge bridge = GetHrBridge(employeeCode);
                if (bridge != null) return FromBranchOrHrPlant(bridge.BranchId, bridge.HrPlantId, bridge.QcPlantIds);
            }
            catch
            {
            }

            var fallback = new List<int>();
            int erp;
            if (int.TryParse(fallbackErpPlantId, out erp) && erp != 0) fallback.Add(erp);
            return FromBranchOrHrPlant(null, fallbackHrPlantId, fallback);
        }

        public static QcPlantScope FromAssignment(QcPlantAssignment a)
        {
            var scope = new QcPlantScope { Source = QcPlantScopeSource.Assigned, AllPlants = a.AllPlants };
            if (a.AllPlants)
            {
                scope.DefaultPlantId = a.DefaultPlantId;
                return scope;
            }

            scope.PlantIds.AddRange(a.PlantIds);
            if (a.DefaultPlantId.HasValue && scope.PlantIds.Contains(a.DefaultPlantId.Value))
                scope.DefaultPlantId = a.DefaultPlantId;
            else if (scope.PlantIds.Count == 1)
                scope.DefaultPlantId = scope.PlantIds[0];
            return scope;
        }

        /// <summary>The rule without a saved assignment: Dankuni branch, else the HR plant's bridged QA/QC plants.</summary>
        public static QcPlantScope FromBranchOrHrPlant(int? branchId, string hrPlantId, List<int> bridgedPlantIds)
        {
            if (branchId.HasValue && DankuniBranchIds.Contains(branchId.Value))
            {
                var dankuni = new QcPlantScope { Source = QcPlantScopeSource.DankuniBranch };
                dankuni.PlantIds.AddRange(DankuniQcPlantIds);
                return dankuni;
            }

            if (string.Equals((hrPlantId ?? string.Empty).Trim(), PanIndiaHrPlantId, StringComparison.Ordinal))
                return new QcPlantScope { Source = QcPlantScopeSource.PanIndiaFallback, AllPlants = true };

            if (bridgedPlantIds != null && bridgedPlantIds.Count > 0)
            {
                var scope = new QcPlantScope { Source = QcPlantScopeSource.HrBridge };
                scope.PlantIds.AddRange(bridgedPlantIds);
                if (scope.PlantIds.Count == 1) scope.DefaultPlantId = scope.PlantIds[0];
                return scope;
            }

            return new QcPlantScope { Source = QcPlantScopeSource.NotMapped };
        }

        /// <summary>Replaces the employee's assignment. Plant ids not in MST_PlantDetails are ignored. False when not deployed.</summary>
        public static bool Save(int userId, string employeeCode, bool allPlants, IEnumerable<int> plantIds, int? defaultPlantId, string by, string byName)
        {
            List<int> ids = allPlants ? new List<int>() : (plantIds ?? Enumerable.Empty<int>()).Distinct().ToList();

            try
            {
                using (var cn = new SqlConnection(UserAdminRepository.ConnectionString))
                {
                    cn.Open();
                    using (SqlTransaction tx = cn.BeginTransaction())
                    {
                        using (var cmd = new SqlCommand(@"
                            UPDATE dbo.USR_QcPlantScope
                            SET EmployeeCode = @Code, AllPlants = @All, DefaultPlantId = @Default,
                                UpdatedBy = @By, UpdatedByName = @ByName, UpdatedOn = GETDATE()
                            WHERE UserId = @UserId;

                            IF @@ROWCOUNT = 0
                                INSERT INTO dbo.USR_QcPlantScope (UserId, EmployeeCode, AllPlants, DefaultPlantId, UpdatedBy, UpdatedByName)
                                VALUES (@UserId, @Code, @All, @Default, @By, @ByName);

                            DELETE FROM dbo.USR_QcPlantAccess WHERE UserId = @UserId;", cn, tx))
                        {
                            cmd.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;
                            cmd.Parameters.Add("@Code", SqlDbType.VarChar, 50).Value = (employeeCode ?? string.Empty).Trim();
                            cmd.Parameters.Add("@All", SqlDbType.Bit).Value = allPlants;
                            cmd.Parameters.Add("@Default", SqlDbType.Int).Value = defaultPlantId.HasValue ? (object)defaultPlantId.Value : DBNull.Value;
                            cmd.Parameters.Add("@By", SqlDbType.VarChar, 50).Value = Truncate(by, 50) ?? string.Empty;
                            cmd.Parameters.Add("@ByName", SqlDbType.NVarChar, 100).Value = Truncate(byName, 100) ?? (object)DBNull.Value;
                            cmd.ExecuteNonQuery();
                        }

                        foreach (int plantId in ids)
                        {
                            using (var cmd = new SqlCommand(@"
                                INSERT INTO dbo.USR_QcPlantAccess (UserId, PlantId, AssignedBy)
                                SELECT @UserId, @PlantId, @By
                                WHERE EXISTS (SELECT 1 FROM dbo.MST_PlantDetails WHERE plant_id = @PlantId);", cn, tx))
                            {
                                cmd.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;
                                cmd.Parameters.Add("@PlantId", SqlDbType.Int).Value = plantId;
                                cmd.Parameters.Add("@By", SqlDbType.VarChar, 50).Value = Truncate(by, 50) ?? string.Empty;
                                cmd.ExecuteNonQuery();
                            }
                        }

                        tx.Commit();
                    }
                }
                return true;
            }
            catch (SqlException ex) when (ex.Number == SqlInvalidObjectName)
            {
                return false;
            }
        }

        /// <summary>Removes the assignment so the HR plant rule applies again. False when nothing was saved or not deployed.</summary>
        public static bool Clear(int userId)
        {
            try
            {
                using (var cn = new SqlConnection(UserAdminRepository.ConnectionString))
                using (var cmd = new SqlCommand("DELETE FROM dbo.USR_QcPlantScope WHERE UserId = @UserId;", cn))
                {
                    cmd.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;
                    cn.Open();
                    return cmd.ExecuteNonQuery() > 0;
                }
            }
            catch (SqlException ex) when (ex.Number == SqlInvalidObjectName)
            {
                return false;
            }
        }

        private static QcPlantAssignment ReadAssignment(int userId)
        {
            using (var cn = new SqlConnection(UserAdminRepository.ConnectionString))
            using (var cmd = new SqlCommand(@"
                SELECT AllPlants, DefaultPlantId, UpdatedBy, UpdatedByName, UpdatedOn
                FROM dbo.USR_QcPlantScope WHERE UserId = @UserId;

                SELECT PlantId FROM dbo.USR_QcPlantAccess WHERE UserId = @UserId ORDER BY PlantId;", cn))
            {
                cmd.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;
                cn.Open();
                using (SqlDataReader rdr = cmd.ExecuteReader())
                {
                    if (!rdr.Read()) return null;

                    var a = new QcPlantAssignment
                    {
                        AllPlants = rdr.GetBoolean(0),
                        DefaultPlantId = rdr.IsDBNull(1) ? (int?)null : rdr.GetInt32(1),
                        UpdatedBy = rdr.IsDBNull(2) ? string.Empty : rdr.GetString(2),
                        UpdatedByName = rdr.IsDBNull(3) ? string.Empty : rdr.GetString(3),
                        UpdatedOn = rdr.GetDateTime(4)
                    };

                    if (rdr.NextResult())
                    {
                        while (rdr.Read()) a.PlantIds.Add(rdr.GetInt32(0));
                    }
                    return a;
                }
            }
        }

        private static string Truncate(string value, int max)
        {
            if (value == null) return null;
            return value.Length <= max ? value : value.Substring(0, max);
        }
    }
}
