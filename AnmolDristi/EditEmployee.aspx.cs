using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using AnmolDristi.DAL;

namespace AnmolDristi
{
    public partial class EditEmployee : BasePage
    {
        private const string ViewStateOrgSnapshot = "ORG_DB_SNAPSHOT";
        private const string ViewStateOrgUnresolved = "ORG_UNRESOLVED";
        private const string ViewStateManager2Code = "MGR2_CODE";

        // Same gates that unlock the Manage Users link on datamastering_home.aspx (see viewusers.aspx.cs).
        private const string ManageUsersControlId = "btn_ManageUser";

        private const int SessionRowsShown = 15;
        private const int AuditRowsShown = 100;

        private DataRow _target;
        private int _targetUserId;
        private string _targetCode;

        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session["USERID"] == null || Session["USERNAME"] == null || Session["WORKMAN"] == null)
            {
                Response.Redirect("~/login.aspx");
                return;
            }

            // Redirect with endResponse so no button handler runs on a denied postback.
            if (!CanManageUsers())
            {
                Response.Redirect("~/AccessDenied.aspx?perm=" + HttpUtility.UrlEncode(ManageUsersControlId));
                return;
            }

            if (!LoadTarget())
            {
                pnlNotFound.Visible = true;
                pnlEditor.Visible = false;
                return;
            }

            if (!IsPostBack)
            {
                BindAllDropdowns();
                LoadEmployeeDetails(_target);
                BindHeader();
                BindRoles();
                BindPermissions();
                BindSessions();
                BindActions();
                BindOrg();
                BindAudit();
            }
        }

        private bool CanManageUsers()
        {
            int userId;
            return HasPermission("UI.AdminControl.View")
                && HasPermission("UI.DataMST.View")
                && TryGetCurrentUserId(out userId)
                && UserAdminRepository.HasUiControlAccess(userId, ManageUsersControlId);
        }

        private bool LoadTarget()
        {
            _target = UserAdminRepository.GetUserByCode(Request.QueryString["EmployeeCode"]);
            if (_target == null) return false;

            _targetUserId = Convert.ToInt32(_target["Id"]);
            _targetCode = Convert.ToString(_target["EmployeeCode"]);
            return true;
        }

        private void ReloadTarget()
        {
            DataRow fresh = UserAdminRepository.GetUserByCode(_targetCode);
            if (fresh != null) _target = fresh;
        }

        // =========================================================
        // --- ACTOR / RULES ---
        // =========================================================

        private bool IsImpersonating
        {
            get { return SwitchUserHelper.IsCurrentlyImpersonating(Session); }
        }

        private bool IsSelf
        {
            get
            {
                int me;
                return TryGetCurrentUserId(out me) && me == _targetUserId;
            }
        }

        private string ActorCode
        {
            get { return CurrentEmployeeCode; }
        }

        private string ActorName
        {
            get
            {
                string name = CurrentEmployeeName;
                if (IsImpersonating)
                {
                    string original = Session["Original_WORKMAN"] != null ? Session["Original_WORKMAN"].ToString() : "unknown";
                    name += " (impersonated by " + original + ")";
                }
                return name;
            }
        }

        private string ActorLabel
        {
            get { return ActorCode + " - " + ActorName; }
        }

        private bool CanEditRoles(out string reason)
        {
            reason = null;
            if (!HasPermission(UserAdminRepository.RolesManagePermission))
                reason = "You can view roles but not change them (requires permission " + UserAdminRepository.RolesManagePermission + ").";
            else if (IsImpersonating)
                reason = "Role changes are disabled while impersonating another user.";
            else if (IsSelf)
                reason = "You cannot change your own roles. Ask another administrator.";
            return reason == null;
        }

        private bool? _canChangeSuperAdmin;

        private bool CanChangeSuperAdmin
        {
            get
            {
                if (!_canChangeSuperAdmin.HasValue)
                {
                    int me;
                    _canChangeSuperAdmin = TryGetCurrentUserId(out me)
                        && UserAdminRepository.UserHasRoleKey(me, UserAdminRepository.SuperAdminRoleKey);
                }
                return _canChangeSuperAdmin.Value;
            }
        }

        // Used by GV_Roles markup.
        protected bool CanToggleRole(bool isSuperAdminRole)
        {
            string reason;
            if (!CanEditRoles(out reason)) return false;
            return !isSuperAdminRole || CanChangeSuperAdmin;
        }

        // =========================================================
        // --- HEADER ---
        // =========================================================

        private void BindHeader()
        {
            lit_HeaderName.Text = Convert.ToString(_target["EmployeeName"]);
            lit_HeaderCode.Text = _targetCode;

            string status = Convert.ToString(_target["EmployeeStatus"]);
            string statusCss = string.Equals(status, "Active", StringComparison.OrdinalIgnoreCase) ? "badge-success"
                : string.Equals(status, "Blocked", StringComparison.OrdinalIgnoreCase) ? "badge-danger"
                : "badge-secondary";
            lit_StatusBadge.Text = string.Format("<span class='badge {0}'>{1}</span>", statusCss,
                HttpUtility.HtmlEncode(string.IsNullOrWhiteSpace(status) ? "No status" : status));

            bool online = _target["IsOnline"] != DBNull.Value && Convert.ToBoolean(_target["IsOnline"]);
            lit_OnlineBadge.Text = online
                ? "<span class='badge badge-success'><i class='fa fa-circle'></i> Online</span>"
                : "<span class='badge badge-light'>Offline</span>";

            lit_HeaderDesignation.Text = Fallback(Convert.ToString(_target["DesignationName"]), "No designation");

            string mgrCode = Convert.ToString(_target["ReportingManagerCode"]);
            string mgrName = Convert.ToString(_target["ReportingManager"]);
            lit_HeaderManager.Text = string.IsNullOrWhiteSpace(mgrCode) ? "-" : FormatPerson(mgrName, mgrCode);

            string mgr2 = FormatPerson(Convert.ToString(_target["ReportingManagersManagerName"]), Convert.ToString(_target["ReportingManagersManagerCode"]));
            lit_HeaderManager2.Text = mgr2.Length == 0 ? "-" : mgr2;

            lit_LastLogin.Text = FormatDate(_target["LastLoginDate"]);
            lit_LastSeen.Text = FormatDate(_target["LastSeen"]);

            bool consent = _target["DPDPConsentGiven"] != DBNull.Value && Convert.ToBoolean(_target["DPDPConsentGiven"]);
            lit_Dpdp.Text = (consent ? "Given " + FormatDate(_target["DPDPConsentDate"]) : "Not given")
                + (PendingTypes().Contains(PendingActionTypes.DpdpReconsent) ? " - re-consent requested" : string.Empty);
        }

        private static string FormatDate(object value)
        {
            if (value == null || value == DBNull.Value) return "-";
            return Convert.ToDateTime(value).ToString("dd-MMM-yyyy HH:mm");
        }

        private static string Fallback(string value, string fallback)
        {
            return string.IsNullOrWhiteSpace(value) ? fallback : value;
        }

        // =========================================================
        // --- PROFILE ---
        // =========================================================

        private void BindAllDropdowns()
        {
            bool recordsBound;
            DatabaseHelper.BindDropDownList("SELECT Company_Description, Company_ID FROM MST_Company", DDL_Company, "Company_Description", "Company_ID", out recordsBound);
            DatabaseHelper.BindDropDownList("SELECT Region_Description, Region_ID FROM MST_Region", DDL_Region, "Region_Description", "Region_ID", out recordsBound);
            DatabaseHelper.BindDropDownList("SELECT Division_Description, Division_ID FROM MST_Division", DDL_Division, "Division_Description", "Division_ID", out recordsBound);
            DatabaseHelper.BindDropDownList("SELECT Department_Description, Department_ID FROM MST_Department", DDL_Department, "Department_Description", "Department_ID", out recordsBound);
            DatabaseHelper.BindDropDownList("SELECT SubDepartment_Description, SubDepartment_ID FROM MST_SubDepartment", DDL_SubDepartment, "SubDepartment_Description", "SubDepartment_ID", out recordsBound);
            DatabaseHelper.BindDropDownList("SELECT Category_Description, Category_ID FROM MST_Category", DDL_Category, "Category_Description", "Category_ID", out recordsBound);
            DatabaseHelper.BindDropDownList("SELECT PlantID_Description, PlantID_ID FROM MST_Plant", DDL_Plant, "PlantID_Description", "PlantID_ID", out recordsBound);
            DatabaseHelper.BindDropDownList("SELECT Grade_Description, Grade_ID FROM MST_Grade", DDL_Grade, "Grade_Description", "Grade_ID", out recordsBound);
            DatabaseHelper.BindDropDownList("SELECT Branch_Description, Branch_ID FROM MST_Branch", DDL_Branch, "Branch_Description", "Branch_ID", out recordsBound);

            DDL_Designation.Items.Clear();
            DDL_Designation.Items.Add(new ListItem("Select", "0"));
            foreach (DataRow r in UserAdminRepository.GetDesignations().Rows)
                DDL_Designation.Items.Add(new ListItem(Convert.ToString(r["Designation_Description"]), Convert.ToString(r["Id"])));

            DDL_Status.Items.Clear();
            foreach (string status in UserAdminRepository.EmployeeStatuses)
                DDL_Status.Items.Add(new ListItem(status, status));
        }

        private OrgBinding[] GetOrgBindings()
        {
            return new[]
            {
                new OrgBinding("RegionId", DDL_Region),
                new OrgBinding("DivisionId", DDL_Division),
                new OrgBinding("DepartmentId", DDL_Department),
                new OrgBinding("SubDepartmentId", DDL_SubDepartment),
                new OrgBinding("CategoryId", DDL_Category),
                new OrgBinding("PlantId", DDL_Plant),
                new OrgBinding("GradeId", DDL_Grade),
                new OrgBinding("BranchId", DDL_Branch)
            };
        }

        private void LoadEmployeeDetails(DataRow row)
        {
            TB_EmpCode.Text = Convert.ToString(row["EmployeeCode"]);
            TB_EmpName.Text = Convert.ToString(row["EmployeeName"]);
            TB_DOJ.Text = row["DOJ"] != DBNull.Value ? Convert.ToDateTime(row["DOJ"]).ToString("yyyy-MM-dd") : "";
            TB_Email.Text = Convert.ToString(row["Email"]);
            TB_Mobile.Text = Convert.ToString(row["Mobile"]);

            string gender = Convert.ToString(row["Gender"]);
            RBL_Gender.ClearSelection();
            if (RBL_Gender.Items.FindByText(gender) != null)
                RBL_Gender.Items.FindByText(gender).Selected = true;

            string status = Convert.ToString(row["EmployeeStatus"]).Trim();
            if (status.Length > 0 && DDL_Status.Items.FindByValue(status) == null)
                DDL_Status.Items.Add(new ListItem(status, status));
            SetDropdownValue(DDL_Status, status);

            string designationId = row["Designation_ID"] == DBNull.Value ? "0" : Convert.ToString(row["Designation_ID"]);
            if (designationId != "0" && DDL_Designation.Items.FindByValue(designationId) == null)
                DDL_Designation.Items.Insert(1, new ListItem("Unknown designation (" + designationId + ")", designationId));
            SetDropdownValue(DDL_Designation, designationId);

            TB_ManagerCode.Text = Convert.ToString(row["ReportingManagerCode"]).Trim();
            string mgrName = Convert.ToString(row["ReportingManager"]);
            lit_ManagerLookup.Text = TB_ManagerCode.Text.Length == 0
                ? "<span class='text-muted'>No reporting manager.</span>"
                : "<span class='text-muted'>" + HttpUtility.HtmlEncode(mgrName) + "</span>";

            string mgr2Code = Convert.ToString(row["ReportingManagersManagerCode"]).Trim();
            ViewState[ViewStateManager2Code] = mgr2Code;
            TB_Manager2.Text = FormatPerson(Convert.ToString(row["ReportingManagersManagerName"]), mgr2Code);

            Dictionary<string, string> snapshot = new Dictionary<string, string>();
            Dictionary<string, bool> unresolved = new Dictionary<string, bool>();

            SetDropdownValue(DDL_Company, Convert.ToString(row["CompanyId"]));

            foreach (OrgBinding binding in GetOrgBindings())
            {
                string persisted = ReadOrgDbValue(row, binding.Column);
                snapshot[binding.Column] = persisted;
                ApplyOrganizationalDropdown(binding.List, persisted, unresolved, binding.Column);
            }

            StoreOrgState(snapshot, unresolved);
            CaptureOriginalValues();
        }

        private static string ReadOrgDbValue(DataRow row, string column)
        {
            object raw = row[column];
            if (raw == null || raw == DBNull.Value)
                return string.Empty;
            return OrganizationalValueResolver.Normalize(Convert.ToString(raw));
        }

        private void ApplyOrganizationalDropdown(DropDownList ddl, string persisted, Dictionary<string, bool> unresolved, string column)
        {
            string value = OrganizationalValueResolver.Normalize(persisted);
            bool existsInDropdown = value.Length > 0 && ddl.Items.FindByValue(value) != null;
            bool isUnresolved = OrganizationalValueResolver.IsUnresolvedNonZero(value, existsInDropdown);

            if (existsInDropdown)
            {
                ddl.ClearSelection();
                ddl.Items.FindByValue(value).Selected = true;
            }
            else if (isUnresolved)
            {
                ListItem synthetic = new ListItem(OrganizationalValueResolver.UnresolvedItemText(value), value);
                int insertAt = ddl.Items.Count > 0 ? 1 : 0;
                ddl.Items.Insert(insertAt, synthetic);
                ddl.ClearSelection();
                ddl.Items.FindByValue(value).Selected = true;
                AppendUnresolvedCss(ddl);
            }

            unresolved[column] = isUnresolved;
        }

        private static void AppendUnresolvedCss(DropDownList ddl)
        {
            string css = ddl.CssClass ?? string.Empty;
            if (css.IndexOf(OrganizationalValueResolver.UnresolvedCssClass, StringComparison.Ordinal) < 0)
                ddl.CssClass = (css + " " + OrganizationalValueResolver.UnresolvedCssClass).Trim();
        }

        private void SetDropdownValue(DropDownList ddl, string value)
        {
            if (!string.IsNullOrEmpty(value) && ddl.Items.FindByValue(value) != null)
            {
                ddl.ClearSelection();
                ddl.Items.FindByValue(value).Selected = true;
            }
        }

        protected void Btn_LookupManager_Click(object sender, EventArgs e)
        {
            hfActiveTab.Value = "tab_profile";
            string code = TB_ManagerCode.Text.Trim();
            string error;
            ReportingManagerInfo manager = ValidateManager(code, out error);

            if (error != null)
            {
                lit_ManagerLookup.Text = "<span class='text-danger'>" + HttpUtility.HtmlEncode(error) + "</span>";
            }
            else if (manager == null)
            {
                lit_ManagerLookup.Text = "<span class='text-muted'>No reporting manager will be set.</span>";
                TB_Manager2.Text = string.Empty;
            }
            else
            {
                lit_ManagerLookup.Text = "<span class='text-success'>" + HttpUtility.HtmlEncode(DescribeManager(manager)) + "</span>";
                TB_Manager2.Text = FormatPerson(manager.ManagerName, manager.ManagerCode);
            }
        }

        private static string FormatPerson(string name, string code)
        {
            name = (name ?? string.Empty).Trim();
            code = (code ?? string.Empty).Trim();
            if (code.Length == 0) return name;
            return name.Length == 0 ? code : name + " (" + code + ")";
        }

        private static string DescribeManager(ReportingManagerInfo m)
        {
            string text = m.EmployeeName + " (" + m.EmployeeCode + ")";
            if (!string.Equals(m.EmployeeStatus, "Active", StringComparison.OrdinalIgnoreCase))
                text += " - status: " + Fallback(m.EmployeeStatus, "none");
            return text;
        }

        /// <returns>The manager record, or null when <paramref name="code"/> is blank (no manager).</returns>
        private ReportingManagerInfo ValidateManager(string code, out string error)
        {
            error = null;
            if (string.IsNullOrEmpty(code)) return null;

            if (string.Equals(code, _targetCode, StringComparison.OrdinalIgnoreCase))
            {
                error = "An employee cannot report to themselves.";
                return null;
            }

            ReportingManagerInfo manager = UserAdminRepository.GetReportingManager(code);
            if (manager == null)
            {
                error = "No employee found with code " + code + ".";
                return null;
            }

            if (UserAdminRepository.WouldCreateReportingCycle(_targetCode, manager.EmployeeCode))
            {
                error = manager.EmployeeCode + " already reports (directly or indirectly) to this employee; that would create a loop.";
                return null;
            }

            return manager;
        }

        protected void BtnSubmit_Click(object sender, EventArgs e)
        {
            hfActiveTab.Value = "tab_profile";
            if (!Page.IsValid) return;

            string newStatus = DDL_Status.SelectedValue;
            string oldStatus = Convert.ToString(_target["EmployeeStatus"]).Trim();
            bool statusChanged = !string.Equals(newStatus, oldStatus, StringComparison.Ordinal);
            if (statusChanged && IsSelf)
            {
                ShowNotification("Not allowed", "You cannot change your own status.", "error");
                return;
            }

            string managerCode = TB_ManagerCode.Text.Trim();
            string oldManagerCode = Convert.ToString(_target["ReportingManagerCode"]).Trim();
            bool hierarchyChanged = !string.Equals(managerCode, oldManagerCode, StringComparison.OrdinalIgnoreCase);
            ReportingManagerInfo manager = null;
            if (hierarchyChanged)
            {
                string error;
                manager = ValidateManager(managerCode, out error);
                if (error != null)
                {
                    lit_ManagerLookup.Text = "<span class='text-danger'>" + HttpUtility.HtmlEncode(error) + "</span>";
                    ShowNotification("Reporting manager", error, "error");
                    return;
                }
            }

            Dictionary<string, string> resolvedOrg = ResolveAllOrganizationalValues();
            string oldManager2Code = Convert.ToString(ViewState[ViewStateManager2Code] ?? string.Empty);
            string newManager2Code = hierarchyChanged
                ? (manager != null && manager.ManagerCode != null ? manager.ManagerCode : string.Empty)
                : oldManager2Code;
            string changes = GetAllFieldChanges(resolvedOrg, oldManager2Code, newManager2Code);
            if (string.IsNullOrEmpty(changes))
            {
                ShowNotification("No Changes", "No data was modified.", "info");
                return;
            }

            string query = @"UPDATE MST_UserMaster SET 
                                EmployeeName = @EmployeeName, CompanyId = @CompanyId, RegionId = @RegionId, 
                                DivisionId = @DivisionId, DepartmentId = @DepartmentId, SubDepartmentId = @SubDepartmentId, 
                                CategoryId = @CategoryId, PlantId = @PlantId, GradeId = @GradeId, BranchId = @BranchId, 
                                DOJ = @DOJ, Email = @Email, Mobile = @Mobile, Gender = @Gender,
                                Designation_ID = @DesignationId, EmployeeStatus = @EmployeeStatus,
                                ReportingManager = CASE WHEN @HierarchyChanged = 1 THEN @ReportingManager ELSE ReportingManager END,
                                ReportingManagerCode = CASE WHEN @HierarchyChanged = 1 THEN @ReportingManagerCode ELSE ReportingManagerCode END,
                                ReportingManagersManagerName = CASE WHEN @HierarchyChanged = 1 THEN @ReportingManagersManagerName ELSE ReportingManagersManagerName END,
                                ReportingManagersManagerCode = CASE WHEN @HierarchyChanged = 1 THEN @ReportingManagersManagerCode ELSE ReportingManagersManagerCode END
                             WHERE EmployeeCode = @EmployeeCode";

            string connectionString = ConfigurationManager.ConnectionStrings["DbConn"].ConnectionString;

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@EmployeeCode", _targetCode);
                        cmd.Parameters.AddWithValue("@EmployeeName", TB_EmpName.Text.Trim());
                        cmd.Parameters.AddWithValue("@CompanyId", DDL_Company.SelectedValue);
                        cmd.Parameters.AddWithValue("@RegionId", resolvedOrg["RegionId"]);
                        cmd.Parameters.AddWithValue("@DivisionId", resolvedOrg["DivisionId"]);
                        cmd.Parameters.AddWithValue("@DepartmentId", resolvedOrg["DepartmentId"]);
                        cmd.Parameters.AddWithValue("@SubDepartmentId", resolvedOrg["SubDepartmentId"]);
                        cmd.Parameters.AddWithValue("@CategoryId", resolvedOrg["CategoryId"]);
                        cmd.Parameters.AddWithValue("@PlantId", resolvedOrg["PlantId"]);
                        cmd.Parameters.AddWithValue("@GradeId", resolvedOrg["GradeId"]);
                        cmd.Parameters.AddWithValue("@BranchId", resolvedOrg["BranchId"]);
                        cmd.Parameters.AddWithValue("@DOJ", TB_DOJ.Text);
                        cmd.Parameters.AddWithValue("@Email", TB_Email.Text.Trim());
                        cmd.Parameters.AddWithValue("@Mobile", TB_Mobile.Text.Trim());
                        cmd.Parameters.AddWithValue("@Gender", RBL_Gender.SelectedItem != null ? RBL_Gender.SelectedItem.Text : "");

                        int designationId;
                        cmd.Parameters.Add("@DesignationId", SqlDbType.Int).Value =
                            int.TryParse(DDL_Designation.SelectedValue, out designationId) && designationId > 0 ? (object)designationId : DBNull.Value;
                        cmd.Parameters.Add("@EmployeeStatus", SqlDbType.VarChar, 50).Value = newStatus;

                        cmd.Parameters.Add("@HierarchyChanged", SqlDbType.Bit).Value = hierarchyChanged;
                        cmd.Parameters.Add("@ReportingManager", SqlDbType.VarChar, 100).Value =
                            manager != null ? (object)Truncate(manager.EmployeeName, 100) : DBNull.Value;
                        cmd.Parameters.Add("@ReportingManagerCode", SqlDbType.VarChar, 50).Value =
                            manager != null ? (object)manager.EmployeeCode : DBNull.Value;
                        cmd.Parameters.Add("@ReportingManagersManagerName", SqlDbType.VarChar, 100).Value =
                            manager != null && manager.ManagerCode != null ? (object)Truncate(manager.ManagerName ?? string.Empty, 100) : DBNull.Value;
                        cmd.Parameters.Add("@ReportingManagersManagerCode", SqlDbType.VarChar, 50).Value =
                            manager != null && manager.ManagerCode != null ? (object)manager.ManagerCode : DBNull.Value;

                        conn.Open();
                        cmd.ExecuteNonQuery();
                    }
                }

                RefreshOrgStateAfterSave(resolvedOrg);
                LogAudit("PROFILE_UPDATE", "CHANGES DETECTED:" + Environment.NewLine + changes);

                string extra = string.Empty;
                if (statusChanged && !string.Equals(newStatus, "Active", StringComparison.OrdinalIgnoreCase))
                {
                    int ended = UserAdminRepository.EndSessions(_targetUserId, null);
                    UserAdminRepository.RequestSignal(_targetUserId, _targetCode, UserSessionSignalTypes.ForceLogout,
                        "Status changed to " + newStatus + "; " + ended + " session(s) ended", ActorCode, ActorName);
                    LogAudit("FORCE_LOGOUT", "Status changed to " + newStatus + "; " + ended + " active session(s) ended.");
                    if (ended > 0) extra = " " + ended + " active session(s) were ended.";
                }

                ViewState[ViewStateManager2Code] = newManager2Code;
                CaptureOriginalValues();
                ReloadTarget();
                if (hierarchyChanged)
                {
                    TB_Manager2.Text = manager == null ? string.Empty : FormatPerson(manager.ManagerName, manager.ManagerCode);
                    lit_ManagerLookup.Text = manager == null
                        ? "<span class='text-muted'>No reporting manager.</span>"
                        : "<span class='text-muted'>" + HttpUtility.HtmlEncode(manager.EmployeeName) + "</span>";
                }
                BindHeader();
                BindSessions();
                BindOrg();
                BindAudit();
                ShowNotification("Data Success", "Employee details updated and logged successfully!" + extra, "success");
            }
            catch (Exception ex)
            {
                ShowNotification("Error", "Failed to update: " + ex.Message, "error");
            }
        }

        protected void BtnReset_Click(object sender, EventArgs e)
        {
            Response.Redirect("EditEmployee.aspx?EmployeeCode=" + HttpUtility.UrlEncode(_targetCode), false);
        }

        private Dictionary<string, string> ResolveAllOrganizationalValues()
        {
            Dictionary<string, string> snapshot = GetOrgSnapshot();
            Dictionary<string, bool> unresolved = GetOrgUnresolved();
            Dictionary<string, string> resolved = new Dictionary<string, string>();

            foreach (OrgBinding binding in GetOrgBindings())
            {
                resolved[binding.Column] = ResolveOrganizationalValue(binding, snapshot, unresolved);
            }

            return resolved;
        }

        private static string ResolveOrganizationalValue(
            OrgBinding binding,
            Dictionary<string, string> snapshot,
            Dictionary<string, bool> unresolved)
        {
            string original = snapshot.ContainsKey(binding.Column) ? snapshot[binding.Column] : string.Empty;
            bool wasUnresolved = unresolved.ContainsKey(binding.Column) && unresolved[binding.Column];
            string selected = binding.List.SelectedValue ?? string.Empty;
            bool selectedIsKnown = binding.List.Items.FindByValue(selected) != null;
            return OrganizationalValueResolver.Resolve(original, wasUnresolved, selected, selectedIsKnown);
        }

        private void RefreshOrgStateAfterSave(Dictionary<string, string> resolvedOrg)
        {
            Dictionary<string, bool> unresolved = new Dictionary<string, bool>();
            foreach (OrgBinding binding in GetOrgBindings())
            {
                string written = resolvedOrg.ContainsKey(binding.Column) ? resolvedOrg[binding.Column] : string.Empty;
                ListItem selectedItem = binding.List.SelectedItem;
                bool stillSynthetic = selectedItem != null
                    && string.Equals(OrganizationalValueResolver.Normalize(selectedItem.Value), written, StringComparison.Ordinal)
                    && (selectedItem.Text ?? string.Empty).StartsWith(OrganizationalValueResolver.UnresolvedItemTextPrefix, StringComparison.Ordinal);
                unresolved[binding.Column] = stillSynthetic;
            }
            StoreOrgState(new Dictionary<string, string>(resolvedOrg), unresolved);
        }

        private void StoreOrgState(Dictionary<string, string> snapshot, Dictionary<string, bool> unresolved)
        {
            ViewState[ViewStateOrgSnapshot] = snapshot;
            ViewState[ViewStateOrgUnresolved] = unresolved;
        }

        private Dictionary<string, string> GetOrgSnapshot()
        {
            return ViewState[ViewStateOrgSnapshot] as Dictionary<string, string> ?? new Dictionary<string, string>();
        }

        private Dictionary<string, bool> GetOrgUnresolved()
        {
            return ViewState[ViewStateOrgUnresolved] as Dictionary<string, bool> ?? new Dictionary<string, bool>();
        }

        // =========================================================
        // --- ROLES ---
        // =========================================================

        private void BindRoles()
        {
            string reason;
            bool canEdit = CanEditRoles(out reason);
            Btn_SaveRoles.Visible = canEdit;

            var notes = new List<string>();
            if (!canEdit) notes.Add(reason);
            else if (!CanChangeSuperAdmin) notes.Add("Only a SuperAdmin can grant or revoke the SuperAdmin role.");

            lit_RolesNotice.Text = notes.Count == 0
                ? string.Empty
                : "<div class='alert alert-info py-2'>" + HttpUtility.HtmlEncode(string.Join(" ", notes)) + "</div>";

            GV_Roles.DataSource = UserAdminRepository.GetRoles(_targetUserId);
            GV_Roles.DataBind();
        }

        protected void Btn_SaveRoles_Click(object sender, EventArgs e)
        {
            hfActiveTab.Value = "tab_roles";

            string reason;
            if (!CanEditRoles(out reason))
            {
                ShowNotification("Not allowed", reason, "error");
                BindRoles();
                return;
            }

            var desired = new List<int>();
            foreach (GridViewRow row in GV_Roles.Rows)
            {
                if (row.RowType != DataControlRowType.DataRow) continue;
                DataKey key = GV_Roles.DataKeys[row.RowIndex];
                var cb = (CheckBox)row.FindControl("CB_Role");
                bool assigned = cb != null && cb.Enabled ? cb.Checked : Convert.ToBoolean(key["IsAssigned"]);
                if (assigned) desired.Add(Convert.ToInt32(key["RoleId"]));
            }

            try
            {
                UserRoleChangeResult result = UserAdminRepository.SaveRoles(_targetUserId, desired, Truncate(ActorLabel, 200), CanChangeSuperAdmin);

                if (!result.HasChanges)
                {
                    string msg = result.Skipped.Count > 0
                        ? "No changes applied. Only a SuperAdmin can change: " + string.Join(", ", result.Skipped) + "."
                        : "No role changes to apply.";
                    ShowNotification("Roles", msg, "info");
                }
                else
                {
                    string summary = DescribeRoleChanges(result);
                    LogAudit("ROLE_CHANGE", summary);

                    bool signalled = UserAdminRepository.RequestSignal(_targetUserId, _targetCode,
                        UserSessionSignalTypes.RefreshPermissions, Truncate("Roles changed: " + summary, 200), ActorCode, ActorName);

                    string msg = summary + (signalled
                        ? " The user's open session will reload permissions within about a minute."
                        : " Remote refresh is not deployed yet; the user must sign out and back in.");
                    if (result.Skipped.Count > 0)
                        msg += " Skipped (SuperAdmin only): " + string.Join(", ", result.Skipped) + ".";
                    ShowNotification("Roles updated", msg, "success");
                }
            }
            catch (Exception ex)
            {
                ShowNotification("Error", "Failed to update roles: " + ex.Message, "error");
            }

            BindRoles();
            BindPermissions();
            BindAudit();
        }

        private static string DescribeRoleChanges(UserRoleChangeResult result)
        {
            var parts = new List<string>();
            if (result.Granted.Count > 0) parts.Add("Granted: " + string.Join(", ", result.Granted) + ".");
            if (result.Revoked.Count > 0) parts.Add("Revoked: " + string.Join(", ", result.Revoked) + ".");
            return string.Join(" ", parts);
        }

        // =========================================================
        // --- PERMISSIONS ---
        // =========================================================

        private void BindPermissions()
        {
            List<UserEffectivePermission> perms = UserAdminRepository.GetEffectivePermissions(_targetUserId);
            DataTable controls = UserAdminRepository.GetUnlockedUiControls(_targetUserId);

            GV_Permissions.DataSource = perms;
            GV_Permissions.DataBind();
            GV_UiControls.DataSource = controls;
            GV_UiControls.DataBind();

            int roleCount = UserAdminRepository.GetRoles(_targetUserId).Count(r => r.IsAssigned);
            lit_PermSummary.Text = string.Format("{0} role(s), {1} permission(s), {2} UI control(s) unlocked.",
                roleCount, perms.Count, controls.Rows.Count);
        }

        // =========================================================
        // --- SESSIONS ---
        // =========================================================

        private void BindSessions()
        {
            string note = "Force logout takes effect on the user's next page request (within about a minute of activity). "
                        + "\"Refresh permissions now\" makes the user's open session reload its roles and permissions within about a minute.";
            if (IsSelf) note += " Force logout is disabled for your own account.";
            lit_SessionsNotice.Text = "<div class='alert alert-light border py-2 small'>" + HttpUtility.HtmlEncode(note) + "</div>";

            Btn_ForceLogoutAll.Enabled = !IsSelf;
            GV_Sessions.DataSource = UserAdminRepository.GetSessions(_targetUserId, SessionRowsShown);
            GV_Sessions.DataBind();
        }

        protected void Btn_RefreshPerms_Click(object sender, EventArgs e)
        {
            hfActiveTab.Value = "tab_sessions";
            try
            {
                bool signalled = UserAdminRepository.RequestSignal(_targetUserId, _targetCode,
                    UserSessionSignalTypes.RefreshPermissions, "Manual refresh", ActorCode, ActorName);

                if (signalled)
                {
                    LogAudit("PERM_REFRESH", "Remote permission refresh requested.");
                    ShowNotification("Refresh requested", "The user's open session will reload permissions within about a minute.", "success");
                }
                else
                {
                    ShowNotification("Not available", "Remote refresh is not deployed yet (dbo.USR_SessionSignal missing). The user must sign out and back in.", "error");
                }
            }
            catch (Exception ex)
            {
                ShowNotification("Error", "Failed to request refresh: " + ex.Message, "error");
            }
            BindAudit();
        }

        protected void Btn_ForceLogoutAll_Click(object sender, EventArgs e)
        {
            hfActiveTab.Value = "tab_sessions";
            ForceLogout(null);
        }

        protected void GV_Sessions_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName != "EndSession") return;
            hfActiveTab.Value = "tab_sessions";

            int sessionId;
            if (int.TryParse(Convert.ToString(e.CommandArgument), out sessionId))
                ForceLogout(sessionId);
        }

        private void ForceLogout(int? sessionId)
        {
            if (IsSelf)
            {
                ShowNotification("Not allowed", "Use Logout to end your own session.", "error");
                return;
            }

            try
            {
                int ended = UserAdminRepository.EndSessions(_targetUserId, sessionId);
                if (ended == 0)
                {
                    ShowNotification("Sessions", "No active session to end.", "info");
                }
                else
                {
                    string reason = sessionId.HasValue
                        ? "Session " + sessionId.Value + " ended by administrator"
                        : ended + " session(s) ended by administrator";
                    UserAdminRepository.RequestSignal(_targetUserId, _targetCode, UserSessionSignalTypes.ForceLogout, reason, ActorCode, ActorName);
                    LogAudit("FORCE_LOGOUT", reason + ".");
                    ShowNotification("Logged out", reason + ". The user will be sent to the login page on their next request.", "success");
                }
            }
            catch (Exception ex)
            {
                ShowNotification("Error", "Failed to end session: " + ex.Message, "error");
            }

            ReloadTarget();
            BindHeader();
            BindSessions();
            BindAudit();
        }

        // =========================================================
        // --- AUDIT ---
        // =========================================================

        private void BindAudit()
        {
            GV_RoleAudit.DataSource = UserAdminRepository.GetRoleAudit(_targetUserId, AuditRowsShown);
            GV_RoleAudit.DataBind();

            DataTable signals = UserAdminRepository.GetSignals(_targetUserId, AuditRowsShown);
            lit_SignalsNotice.Text = signals == null
                ? "<div class='text-muted small'>Session action history is not available until dbo.USR_SessionSignal is deployed.</div>"
                : string.Empty;
            GV_Signals.DataSource = signals;
            GV_Signals.DataBind();

            DataTable actions = PendingActionRepository.GetHistory(_targetUserId, AuditRowsShown);
            lit_ActionHistoryNotice.Text = actions == null
                ? "<div class='text-muted small'>Required-action history is not available until dbo.USR_PendingAction is deployed.</div>"
                : string.Empty;
            GV_Actions.DataSource = actions;
            GV_Actions.DataBind();

            LoadAuditLogs();
        }

        protected string DescribeActionType(object actionType)
        {
            return PendingActionTypes.Describe(Convert.ToString(actionType));
        }

        // =========================================================
        // --- REQUIRED ACTIONS (password change, DPDP consent) ---
        // =========================================================

        private List<string> _pendingTypes;

        private List<string> PendingTypes()
        {
            if (_pendingTypes == null)
                _pendingTypes = PendingActionRepository.GetPendingTypes(_targetUserId);
            return _pendingTypes;
        }

        private void BindActions()
        {
            _pendingTypes = null;
            DataTable history = PendingActionRepository.GetHistory(_targetUserId, AuditRowsShown);
            bool deployed = history != null;
            bool allowed = deployed && !IsImpersonating && !IsSelf;

            var notes = new List<string>();
            if (!deployed) notes.Add("Not available until dbo.USR_PendingAction is deployed (B_Apply_UserPendingActions.sql).");
            else if (IsImpersonating) notes.Add("Disabled while impersonating another user.");
            else if (IsSelf) notes.Add("You cannot require these actions of your own account; use Change Password from your profile menu.");
            lit_ActionsNotice.Text = notes.Count == 0
                ? string.Empty
                : "<div class='alert alert-light border py-2 small'>" + HttpUtility.HtmlEncode(string.Join(" ", notes)) + "</div>";

            bool pwdPending = PendingTypes().Contains(PendingActionTypes.ForcePasswordChange);
            bool consentPending = PendingTypes().Contains(PendingActionTypes.DpdpReconsent);

            lit_PwdState.Text = DescribeActionState(history, PendingActionTypes.ForcePasswordChange, "Not required.");

            bool consentOnFile = _target["DPDPConsentGiven"] != DBNull.Value && Convert.ToBoolean(_target["DPDPConsentGiven"]);
            string onFile = "<div class='text-muted'>On file: "
                + HttpUtility.HtmlEncode(consentOnFile ? "given " + FormatDate(_target["DPDPConsentDate"]) : "not given") + "</div>";
            lit_ConsentState.Text = DescribeActionState(history, PendingActionTypes.DpdpReconsent, "Not requested.") + onFile;

            Btn_ForcePwd.Visible = allowed && !pwdPending;
            Btn_CancelPwd.Visible = allowed && pwdPending;
            Btn_Reconsent.Visible = allowed && !consentPending;
            Btn_CancelConsent.Visible = allowed && consentPending;
        }

        private static string DescribeActionState(DataTable history, string actionType, string none)
        {
            if (history == null) return HttpUtility.HtmlEncode(none);

            foreach (DataRow r in history.Rows)
            {
                if (!string.Equals(Convert.ToString(r["ActionType"]), actionType, StringComparison.Ordinal)) continue;

                string outcome = Convert.ToString(r["Outcome"]);
                if (outcome == "Pending")
                {
                    return "<span class='badge badge-warning'>Pending</span> since " + HttpUtility.HtmlEncode(FormatDate(r["RequestedOn"]))
                        + " (requested by " + HttpUtility.HtmlEncode(Convert.ToString(r["RequestedByName"])) + ")";
                }

                return HttpUtility.HtmlEncode(none) + " <span class='text-muted'>Last request "
                    + HttpUtility.HtmlEncode(outcome.ToLowerInvariant()) + " " + HttpUtility.HtmlEncode(FormatDate(r["CompletedOn"])) + ".</span>";
            }

            return HttpUtility.HtmlEncode(none);
        }

        protected void Btn_ForcePwd_Click(object sender, EventArgs e)
        {
            RequestAction(PendingActionTypes.ForcePasswordChange, "Password change required by administrator",
                "Password change requested. The user is taken to a change-password page on their next page load or sign-in.");
        }

        protected void Btn_Reconsent_Click(object sender, EventArgs e)
        {
            RequestAction(PendingActionTypes.DpdpReconsent, "DPDP re-consent requested by administrator",
                "DPDP consent requested. The user is taken to a consent page on their next page load or sign-in.");
        }

        protected void Btn_CancelPwd_Click(object sender, EventArgs e)
        {
            CancelAction(PendingActionTypes.ForcePasswordChange);
        }

        protected void Btn_CancelConsent_Click(object sender, EventArgs e)
        {
            CancelAction(PendingActionTypes.DpdpReconsent);
        }

        private bool CanRequestActions(out string reason)
        {
            reason = null;
            if (IsImpersonating) reason = "Disabled while impersonating another user.";
            else if (IsSelf) reason = "You cannot require these actions of your own account.";
            return reason == null;
        }

        private void RequestAction(string actionType, string reason, string successMessage)
        {
            hfActiveTab.Value = "tab_sessions";

            string blocked;
            if (!CanRequestActions(out blocked))
            {
                ShowNotification("Not allowed", blocked, "error");
                return;
            }

            try
            {
                switch (PendingActionRepository.Request(_targetUserId, _targetCode, actionType, reason, ActorCode, ActorName))
                {
                    case PendingActionRequestResult.Created:
                        LogAudit(actionType, reason + ".");
                        ShowNotification("Requested", successMessage, "success");
                        break;
                    case PendingActionRequestResult.AlreadyPending:
                        ShowNotification("Already pending", "This request is already open for the user.", "info");
                        break;
                    default:
                        ShowNotification("Not available", "dbo.USR_PendingAction is not deployed yet, so nothing was requested.", "error");
                        break;
                }
            }
            catch (Exception ex)
            {
                ShowNotification("Error", "Failed to create the request: " + ex.Message, "error");
            }

            BindActions();
            BindHeader();
            BindAudit();
        }

        private void CancelAction(string actionType)
        {
            hfActiveTab.Value = "tab_sessions";

            string blocked;
            if (!CanRequestActions(out blocked))
            {
                ShowNotification("Not allowed", blocked, "error");
                return;
            }

            try
            {
                if (PendingActionRepository.Complete(_targetUserId, actionType, Truncate("Cancelled by " + ActorLabel, 200)))
                {
                    LogAudit(actionType + "_CANCELLED", PendingActionTypes.Describe(actionType) + " request cancelled.");
                    ShowNotification("Cancelled", "The request was cancelled.", "success");
                }
                else
                {
                    ShowNotification("Nothing to cancel", "There is no open request of that kind.", "info");
                }
            }
            catch (Exception ex)
            {
                ShowNotification("Error", "Failed to cancel the request: " + ex.Message, "error");
            }

            BindActions();
            BindHeader();
            BindAudit();
        }

        // =========================================================
        // --- ORGANOGRAM ---
        // =========================================================

        private const int OrgMaxChainLevels = 12;
        private const int OrgMaxDepth = 6;
        private const int OrgMaxRows = 600;

        private sealed class OrgNode
        {
            public string Code;
            public string Name;
            public string Status;
            public string Designation;
            public string ManagerCode;
            public List<OrgNode> Children = new List<OrgNode>();
        }

        private static bool IsActiveStatus(string status)
        {
            return string.Equals((status ?? string.Empty).Trim(), "Active", StringComparison.OrdinalIgnoreCase);
        }

        private void BindOrg()
        {
            var notices = new List<string>();

            // ---- upward chain ----
            DataTable chain = UserAdminRepository.GetManagerChain(_targetCode, OrgMaxChainLevels);
            var chainRows = chain.Rows.Cast<DataRow>().ToList();

            if (chainRows.Count > 0)
            {
                DataRow top = chainRows[chainRows.Count - 1];
                string topMgr = Convert.ToString(top["ManagerCode"]).Trim();
                if (topMgr.Length > 0)
                {
                    bool seenAlready = chainRows.Any(r => string.Equals(Convert.ToString(r["EmployeeCode"]), topMgr, StringComparison.OrdinalIgnoreCase));
                    if (seenAlready)
                        notices.Add("The reporting line loops back to " + topMgr + ". Fix the manager on one of these employees.");
                    else if (chainRows.Count - 1 >= OrgMaxChainLevels)
                        notices.Add("The chain above is cut at " + OrgMaxChainLevels + " levels.");
                    else
                        notices.Add(Convert.ToString(top["EmployeeName"]) + " (" + Convert.ToString(top["EmployeeCode"]) + ") reports to code " + topMgr + ", which does not exist in the employee master.");
                }

                string storedL2 = Convert.ToString(_target["ReportingManagersManagerCode"]).Trim();
                string actualL2 = chainRows.Count > 2 ? Convert.ToString(chainRows[2]["EmployeeCode"]).Trim() : string.Empty;
                if (!string.Equals(storedL2, actualL2, StringComparison.OrdinalIgnoreCase))
                    notices.Add("The stored skip-level manager (" + (storedL2.Length == 0 ? "none" : storedL2) + ") differs from the actual hierarchy ("
                        + (actualL2.Length == 0 ? "none" : actualL2) + "). It is corrected by the next HRMS sync or when the reporting manager is changed here.");
            }

            var chainHtml = new System.Text.StringBuilder("<ol class=\"org-chain\">");
            for (int i = chainRows.Count - 1; i >= 0; i--)
            {
                DataRow r = chainRows[i];
                int lvl = Convert.ToInt32(r["Lvl"]);
                string label = lvl == 0 ? "This employee" : lvl == 1 ? "Reporting manager" : lvl == 2 ? "Manager's manager" : lvl + " levels above";
                chainHtml.Append("<li").Append(lvl == 0 ? " class=\"org-current\"" : string.Empty).Append(">");
                chainHtml.Append(OrgPersonHtml(Convert.ToString(r["EmployeeCode"]), Convert.ToString(r["EmployeeName"]),
                    Convert.ToString(r["EmployeeStatus"]), Convert.ToString(r["Designation"]), lvl != 0));
                chainHtml.Append("<div class=\"org-sub\">").Append(HttpUtility.HtmlEncode(label)).Append("</div></li>");
            }
            chainHtml.Append("</ol>");
            lit_OrgChain.Text = chainHtml.ToString();

            // ---- downward tree ----
            DataTable reportees = UserAdminRepository.GetReportees(_targetCode, OrgMaxDepth, OrgMaxRows);
            var byCode = new Dictionary<string, OrgNode>(StringComparer.OrdinalIgnoreCase);
            foreach (DataRow r in reportees.Rows)
            {
                var node = new OrgNode
                {
                    Code = Convert.ToString(r["EmployeeCode"]).Trim(),
                    Name = Convert.ToString(r["EmployeeName"]),
                    Status = Convert.ToString(r["EmployeeStatus"]),
                    Designation = Convert.ToString(r["Designation"]),
                    ManagerCode = Convert.ToString(r["ManagerCode"]).Trim()
                };
                byCode[node.Code] = node;
            }

            var roots = new List<OrgNode>();
            foreach (OrgNode node in byCode.Values)
            {
                OrgNode parent;
                if (string.Equals(node.ManagerCode, _targetCode, StringComparison.OrdinalIgnoreCase))
                    roots.Add(node);
                else if (byCode.TryGetValue(node.ManagerCode, out parent))
                    parent.Children.Add(node);
            }

            int total = byCode.Count;
            int active = byCode.Values.Count(n => IsActiveStatus(n.Status));
            lit_OrgSummary.Text = total == 0
                ? "- none"
                : "- " + roots.Count + " direct, " + total + " in total (" + active + " active), shown to " + OrgMaxDepth + " levels"
                    + (total >= OrgMaxRows ? "; list cut at " + OrgMaxRows + " people" : string.Empty);

            if (roots.Count == 0)
            {
                lit_OrgTree.Text = "<span class='text-muted'>Nobody reports to this employee.</span>";
            }
            else
            {
                var tree = new System.Text.StringBuilder();
                RenderOrgChildren(tree, roots);
                lit_OrgTree.Text = tree.ToString();
            }

            lit_OrgNotice.Text = notices.Count == 0
                ? string.Empty
                : "<div class='alert alert-warning py-2 small'>" + string.Join("<br/>", notices.Select(HttpUtility.HtmlEncode)) + "</div>";
        }

        private static void RenderOrgChildren(System.Text.StringBuilder sb, List<OrgNode> nodes)
        {
            sb.Append("<ul class=\"org-tree\">");
            foreach (OrgNode node in nodes.OrderBy(n => n.Name, StringComparer.OrdinalIgnoreCase))
            {
                string css = IsActiveStatus(node.Status) ? string.Empty : " class=\"org-inactive\"";
                string person = OrgPersonHtml(node.Code, node.Name, node.Status, node.Designation, true);

                if (node.Children.Count == 0)
                {
                    sb.Append("<li").Append(css).Append("><span style=\"padding-left:14px\">").Append(person).Append("</span></li>");
                }
                else
                {
                    sb.Append("<li").Append(css).Append("><details><summary>").Append(person)
                      .Append(" <span class=\"badge badge-light\">").Append(node.Children.Count).Append("</span></summary>");
                    RenderOrgChildren(sb, node.Children);
                    sb.Append("</details></li>");
                }
            }
            sb.Append("</ul>");
        }

        /// <summary>Encoded "Name (code) - designation [status]"; links to that person's EditEmployee page when asked.</summary>
        private static string OrgPersonHtml(string code, string name, string status, string designation, bool link)
        {
            string label = HttpUtility.HtmlEncode((name ?? string.Empty).Trim()) + " <span class=\"org-sub\">(" + HttpUtility.HtmlEncode((code ?? string.Empty).Trim()) + ")</span>";
            if (link)
                label = "<a href=\"EditEmployee.aspx?EmployeeCode=" + HttpUtility.UrlEncode((code ?? string.Empty).Trim()) + "\">" + label + "</a>";

            if (!string.IsNullOrWhiteSpace(designation))
                label += " <span class=\"org-sub\">- " + HttpUtility.HtmlEncode(designation.Trim()) + "</span>";

            if (!IsActiveStatus(status))
                label += " <span class=\"badge badge-secondary\">" + HttpUtility.HtmlEncode(string.IsNullOrWhiteSpace(status) ? "No status" : status.Trim()) + "</span>";

            return label;
        }

        private void CaptureOriginalValues()
        {
            Dictionary<string, string> original = new Dictionary<string, string>();
            Dictionary<string, string> snapshot = GetOrgSnapshot();

            original["EmployeeName"] = TB_EmpName.Text;
            original["CompanyId"] = DDL_Company.SelectedValue;
            original["RegionId"] = OrgOriginalForCapture(snapshot, "RegionId", DDL_Region);
            original["DivisionId"] = OrgOriginalForCapture(snapshot, "DivisionId", DDL_Division);
            original["DepartmentId"] = OrgOriginalForCapture(snapshot, "DepartmentId", DDL_Department);
            original["SubDepartmentId"] = OrgOriginalForCapture(snapshot, "SubDepartmentId", DDL_SubDepartment);
            original["CategoryId"] = OrgOriginalForCapture(snapshot, "CategoryId", DDL_Category);
            original["PlantId"] = OrgOriginalForCapture(snapshot, "PlantId", DDL_Plant);
            original["GradeId"] = OrgOriginalForCapture(snapshot, "GradeId", DDL_Grade);
            original["BranchId"] = OrgOriginalForCapture(snapshot, "BranchId", DDL_Branch);
            original["DOJ"] = TB_DOJ.Text;
            original["Email"] = TB_Email.Text;
            original["Mobile"] = TB_Mobile.Text;
            original["Gender"] = RBL_Gender.SelectedItem != null ? RBL_Gender.SelectedItem.Text : "";
            original["EmployeeStatus"] = DDL_Status.SelectedValue;
            original["Designation_ID"] = DDL_Designation.SelectedValue;
            original["ReportingManagerCode"] = TB_ManagerCode.Text;

            ViewState["ORIGINAL_DATA"] = original;
        }

        private static string OrgOriginalForCapture(Dictionary<string, string> snapshot, string column, DropDownList ddl)
        {
            if (snapshot != null && snapshot.ContainsKey(column))
                return snapshot[column] ?? string.Empty;
            return ddl.SelectedValue ?? string.Empty;
        }

        private string GetAllFieldChanges(Dictionary<string, string> resolvedOrg, string oldManager2Code, string newManager2Code)
        {
            if (ViewState["ORIGINAL_DATA"] == null) return "";

            Dictionary<string, string> original = (Dictionary<string, string>)ViewState["ORIGINAL_DATA"];
            List<string> changes = new List<string>();

            CompareValue(changes, original, "EmployeeName", TB_EmpName.Text);
            CompareValue(changes, original, "CompanyId", DDL_Company.SelectedValue);
            CompareValue(changes, original, "RegionId", resolvedOrg["RegionId"]);
            CompareValue(changes, original, "DivisionId", resolvedOrg["DivisionId"]);
            CompareValue(changes, original, "DepartmentId", resolvedOrg["DepartmentId"]);
            CompareValue(changes, original, "SubDepartmentId", resolvedOrg["SubDepartmentId"]);
            CompareValue(changes, original, "CategoryId", resolvedOrg["CategoryId"]);
            CompareValue(changes, original, "PlantId", resolvedOrg["PlantId"]);
            CompareValue(changes, original, "GradeId", resolvedOrg["GradeId"]);
            CompareValue(changes, original, "BranchId", resolvedOrg["BranchId"]);
            CompareValue(changes, original, "DOJ", TB_DOJ.Text);
            CompareValue(changes, original, "Email", TB_Email.Text);
            CompareValue(changes, original, "Mobile", TB_Mobile.Text);
            CompareValue(changes, original, "Gender", RBL_Gender.SelectedItem != null ? RBL_Gender.SelectedItem.Text : "");
            CompareValue(changes, original, "EmployeeStatus", DDL_Status.SelectedValue);
            CompareValue(changes, original, "Designation_ID", DDL_Designation.SelectedValue);
            CompareValue(changes, original, "ReportingManagerCode", TB_ManagerCode.Text);
            if (!string.Equals((oldManager2Code ?? string.Empty).Trim(), (newManager2Code ?? string.Empty).Trim(), StringComparison.Ordinal))
                changes.Add(string.Format("ReportingManagersManagerCode: '{0}' -> '{1}'", (oldManager2Code ?? string.Empty).Trim(), (newManager2Code ?? string.Empty).Trim()));

            return string.Join(Environment.NewLine, changes);
        }

        private void CompareValue(List<string> changes, Dictionary<string, string> original, string key, string currentValue)
        {
            string oldValue = original.ContainsKey(key) ? (original[key] ?? "").Trim() : "";
            string newValue = (currentValue ?? "").Trim();

            if (oldValue != newValue)
            {
                changes.Add(string.Format("{0}: '{1}' -> '{2}'", key, oldValue, newValue));
            }
        }

        private string AuditLogPath()
        {
            string safeCode = Regex.Replace(_targetCode ?? string.Empty, @"[^A-Za-z0-9_\-]", "_");
            return Path.Combine(Server.MapPath("~/Logs/UserEdits/"), "UserLog_" + safeCode + ".txt");
        }

        private void LogAudit(string type, string details)
        {
            try
            {
                string path = AuditLogPath();
                string dir = Path.GetDirectoryName(path);
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);

                string line = string.Format("{0:yyyy-MM-dd HH:mm:ss} | {1} | {2} | By: {3}{4}", DateTime.Now, type, details, ActorLabel, Environment.NewLine);
                File.AppendAllText(path, line);
            }
            catch { /* Silently fail if file is locked */ }
        }

        private void LoadAuditLogs()
        {
            try
            {
                string logPath = AuditLogPath();

                if (File.Exists(logPath))
                {
                    string fileContent = File.ReadAllText(logPath);
                    string pattern = @"(?=\d{4}-\d{2}-\d{2} \d{2}:\d{2}:\d{2} \|)";
                    string[] entries = Regex.Split(fileContent, pattern);
                    var reversedEntries = entries
                        .Where(e => !string.IsNullOrWhiteSpace(e))
                        .Reverse()
                        .Select(e => HttpUtility.HtmlEncode(e.TrimEnd()).Replace("\r\n", "<br/>").Replace("\n", "<br/>"));
                    string divider = "<hr style='margin: 10px 0; border-top: 1px dashed #ccc;' />";
                    lit_AuditLogs.Text = string.Join(divider, reversedEntries);
                }
                else
                {
                    lit_AuditLogs.Text = "<span class='text-muted'>No audit logs found for this employee yet. System is tracking changes from now on.</span>";
                }
            }
            catch (Exception ex)
            {
                lit_AuditLogs.Text = "<span class='text-danger'>Unable to load audit logs: " + HttpUtility.HtmlEncode(ex.Message) + "</span>";
            }
        }

        private void ShowNotification(string title, string text, string type)
        {
            string script = string.Format(
                "new PNotify({{ title: '{0}', text: '{1}', type: '{2}', styling: 'bootstrap3' }});",
                HttpUtility.JavaScriptStringEncode(title ?? string.Empty),
                HttpUtility.JavaScriptStringEncode(text ?? string.Empty),
                HttpUtility.JavaScriptStringEncode(type ?? "info"));
            ClientScript.RegisterStartupScript(GetType(), "ShowNotification", script, true);
        }

        private static string Truncate(string value, int max)
        {
            if (value == null) return null;
            return value.Length <= max ? value : value.Substring(0, max);
        }

        private sealed class OrgBinding
        {
            public readonly string Column;
            public readonly DropDownList List;

            public OrgBinding(string column, DropDownList list)
            {
                Column = column;
                List = list;
            }
        }
    }
}
