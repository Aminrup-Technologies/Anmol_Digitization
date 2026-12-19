using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Text;
using System.Web;
using System.Web.UI.WebControls;

namespace AnmolDristi
{
    public partial class add_plants : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                if (Session["USERID"] == null || Session["USERNAME"] == null || Session["WORKMAN"] == null)
                {
                    Response.Redirect("login.aspx");
                }
                else
                {
                    TB_PlantID_Description.Focus();
                    BindGridView();
                }
            }
        }

        protected void btn_submit_Click(object sender, EventArgs e)
        {
            string connectionString = ConfigurationManager.ConnectionStrings["DbConn"].ConnectionString;
            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                connection.Open();

                // Begin transaction
                SqlTransaction transaction = connection.BeginTransaction();

                try
                {
                    // Check if the record exists based on PlantID_ID
                    string checkIfExistsQuery = "SELECT COUNT(*) FROM MST_Plant WHERE PlantID_ID = @PlantIDID";
                    SqlCommand checkIfExistsCommand = new SqlCommand(checkIfExistsQuery, connection, transaction);
                    checkIfExistsCommand.Parameters.AddWithValue("@PlantIDID", TB_PlantID_ID.Text.Trim());

                    int existingCount = (int)checkIfExistsCommand.ExecuteScalar();

                    if (existingCount > 0)
                    {
                        // Record already exists, handle accordingly (e.g., show error message)
                        lbl_msg.Text = "Branch with the same ID already exists!";
                        lbl_msg.ForeColor = System.Drawing.Color.Red;
                        return; // Exit method
                    }

                    // Insert into MST_Branch table
                    string insertQuery = "INSERT INTO MST_Plant (PlantID_Description, PlantID_ID) VALUES (@PlantIDDescription, @PlantIDID)";
                    SqlCommand insertCommand = new SqlCommand(insertQuery, connection, transaction);
                    insertCommand.Parameters.AddWithValue("@PlantIDDescription", TB_PlantID_Description.Text.Trim());
                    insertCommand.Parameters.AddWithValue("@PlantIDID", TB_PlantID_ID.Text.Trim());

                    insertCommand.ExecuteNonQuery();

                    // Commit transaction
                    transaction.Commit();

                    // Clear form or show success message
                    TB_PlantID_Description.Text = "";
                    TB_PlantID_ID.Text = "";
                    lbl_msg.Text = "Branch added successfully!";
                    lbl_msg.ForeColor = System.Drawing.Color.Green;
                }
                catch (Exception ex)
                {
                    var recipients = EmailRecipientManager.GetRecipients("ErrorNotifications");
                    EmailNotifier.Notify("Application Error", $"<p>Error: {ex.Message}</p><p>Stack Trace: {ex.StackTrace}</p>", recipients);

                    // Handle exceptions
                    transaction.Rollback();
                    lbl_msg.Text = "Error: " + ex.Message;
                    lbl_msg.ForeColor = System.Drawing.Color.Red;
                }
            }
        }


        protected void BindGridView()
        {
            string connectionString = ConfigurationManager.ConnectionStrings["DbConn"].ConnectionString;
            string query = @"
                SELECT p.Id, p.PlantID_Description, p.PlantID_ID, p.SAP_Code,
                       STUFF((SELECT N', ' + ISNULL(d.plant_name, N'') + N' [' + ISNULL(d.sap_code, '') + N']'
                                     + CASE WHEN ISNULL(d.view_status, 1) = 1 AND ISNULL(d.delete_status, 0) = 0 THEN N'' ELSE N' (inactive)' END
                              FROM MST_PlantDetails d
                              WHERE p.SAP_Code IS NOT NULL AND TRY_CONVERT(int, d.sap_code) = p.SAP_Code
                              ORDER BY d.plant_id
                              FOR XML PATH(''), TYPE).value('.', 'nvarchar(max)'), 1, 2, N'') AS QcPlants,
                       (SELECT COUNT(*) FROM MST_UserMaster u
                         WHERE u.PlantId = TRY_CONVERT(int, p.PlantID_ID) AND u.EmployeeStatus = 'Active') AS ActiveEmployees,
                       (SELECT COUNT(*) FROM MST_Plant p2
                         WHERE LTRIM(RTRIM(p2.PlantID_ID)) = LTRIM(RTRIM(p.PlantID_ID))) AS SameIdRows
                FROM MST_Plant p
                ORDER BY p.Id";

            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                SqlCommand command = new SqlCommand(query, connection);
                SqlDataAdapter adapter = new SqlDataAdapter(command);
                DataTable dataTable = new DataTable();

                adapter.Fill(dataTable);

                GridViewPlants.DataSource = dataTable;
                GridViewPlants.DataBind();
                BindPlantHealth(dataTable);
            }
        }

        private void BindPlantHealth(DataTable plants)
        {
            var noSap = new List<string>();
            var noQcPlant = new SortedSet<int>();
            var duplicates = new SortedDictionary<string, int>(StringComparer.Ordinal);

            foreach (DataRow r in plants.Rows)
            {
                string plantId = Convert.ToString(r["PlantID_ID"]).Trim();
                int employees = Convert.ToInt32(r["ActiveEmployees"]);
                int sameIdRows = Convert.ToInt32(r["SameIdRows"]);

                if (r["SAP_Code"] == DBNull.Value)
                {
                    if (employees > 0 && plantId != AnmolDristi.DAL.QcPlantRepository.PanIndiaHrPlantId) noSap.Add(plantId + " (" + employees + ")");
                }
                else if (string.IsNullOrEmpty(Convert.ToString(r["QcPlants"])))
                {
                    noQcPlant.Add(Convert.ToInt32(r["SAP_Code"]));
                }

                if (sameIdRows > 1) duplicates[plantId] = sameIdRows;
            }

            if (noSap.Count == 0 && noQcPlant.Count == 0 && duplicates.Count == 0)
            {
                lit_PlantHealth.Text = "<div class='alert alert-success py-2 small'>Every HR plant with active employees has a SAP code linked to a QA/QC plant.</div>";
                return;
            }

            var html = new StringBuilder("<div class='alert alert-warning py-2 small'><strong>Plant links to review</strong><ul class='mb-0'>");
            if (noSap.Count > 0)
                html.Append("<li>HR plants with active employees but no SAP code (employees): ")
                    .Append(HttpUtility.HtmlEncode(string.Join(", ", noSap))).Append("</li>");
            if (noQcPlant.Count > 0)
                html.Append("<li>SAP codes with no QA/QC plant in MST_PlantDetails: ")
                    .Append(HttpUtility.HtmlEncode(string.Join(", ", noQcPlant))).Append("</li>");
            if (duplicates.Count > 0)
                html.Append("<li>Plant IDs on more than one row (the SAP code link is ambiguous): ")
                    .Append(HttpUtility.HtmlEncode(string.Join(", ", duplicates.Select(d => d.Key + " x" + d.Value)))).Append("</li>");
            html.Append("</ul></div>");
            lit_PlantHealth.Text = html.ToString();
        }

        protected void GridViewPlants_RowEditing(object sender, GridViewEditEventArgs e)
        {
            GridViewPlants.EditIndex = e.NewEditIndex;
            BindGridView();
        }

        protected void GridViewPlants_RowCancelingEdit(object sender, GridViewCancelEditEventArgs e)
        {
            GridViewPlants.EditIndex = -1;
            BindGridView();
        }

        protected void GridViewPlants_RowUpdating(object sender, GridViewUpdateEventArgs e)
        {
            GridViewRow row = GridViewPlants.Rows[e.RowIndex];
            int id = Convert.ToInt32(GridViewPlants.DataKeys[e.RowIndex].Values["Id"]);

            TextBox tbBranchDescription = row.FindControl("TextBox1") as TextBox;
            TextBox tbPlantIDID = row.FindControl("TextBox2") as TextBox;
            TextBox tbSapCode = row.FindControl("TB_SapCode") as TextBox;

            string branchDescription = tbBranchDescription.Text.Trim();
            string branchID = tbPlantIDID.Text.Trim();
            string sapText = tbSapCode.Text.Trim();

            int parsedSap = 0;
            if (sapText.Length > 0 && (!int.TryParse(sapText, out parsedSap) || parsedSap <= 0))
            {
                e.Cancel = true;
                lbl_msg.Text = "SAP Code must be a positive number, or blank for none.";
                lbl_msg.ForeColor = System.Drawing.Color.Red;
                return;
            }
            int? sapCode = sapText.Length > 0 ? parsedSap : (int?)null;

            UpdateBranch(id, branchDescription, branchID, sapCode);

            GridViewPlants.EditIndex = -1;
            BindGridView();
        }

        protected void UpdateBranch(int id, string branchDescription, string branchID, int? sapCode)
        {
            string connectionString = ConfigurationManager.ConnectionStrings["DbConn"].ConnectionString;

            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                string query = "UPDATE MST_Plant SET PlantID_Description = @PlantIDDescription, PlantID_ID = @PlantIDID, SAP_Code = @SapCode WHERE Id = @Id";
                SqlCommand command = new SqlCommand(query, connection);
                command.Parameters.AddWithValue("@PlantIDDescription", branchDescription);
                command.Parameters.AddWithValue("@PlantIDID", branchID);
                command.Parameters.Add("@SapCode", SqlDbType.Int).Value = sapCode.HasValue ? (object)sapCode.Value : DBNull.Value;
                command.Parameters.AddWithValue("@Id", id);

                connection.Open();
                command.ExecuteNonQuery();
            }
        }

        protected void GridViewPlants_RowDeleting(object sender, GridViewDeleteEventArgs e)
        {
            int id = Convert.ToInt32(GridViewPlants.DataKeys[e.RowIndex].Values["Id"]);
            DeleteBranch(id);
            BindGridView();
        }

        protected void DeleteBranch(int id)
        {
            string connectionString = ConfigurationManager.ConnectionStrings["DbConn"].ConnectionString;

            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                string query = "DELETE FROM MST_Plant WHERE Id = @Id";
                SqlCommand command = new SqlCommand(query, connection);
                command.Parameters.AddWithValue("@Id", id);

                connection.Open();
                command.ExecuteNonQuery();
            }
        }

        protected void GridViewPlants_RowDataBound(object sender, GridViewRowEventArgs e)
        {
            if (e.Row.RowType != DataControlRowType.DataRow) return;
            DataRowView data = e.Row.DataItem as DataRowView;
            Literal link = e.Row.FindControl("lit_QcLink") as Literal;
            if (data == null || link == null) return;

            string qcPlants = Convert.ToString(data["QcPlants"]);
            string text;
            if (Convert.ToInt32(data["SameIdRows"]) > 1)
                text = "<span class='badge badge-danger'>Plant ID on " + data["SameIdRows"] + " rows</span> ";
            else
                text = string.Empty;

            if (data["SAP_Code"] == DBNull.Value && Convert.ToString(data["PlantID_ID"]).Trim() == AnmolDristi.DAL.QcPlantRepository.PanIndiaHrPlantId)
                text += "<span class='badge badge-info'>Temporary PAN INDIA rule (any QA/QC plant)</span>";
            else if (data["SAP_Code"] == DBNull.Value)
                text += Convert.ToInt32(data["ActiveEmployees"]) > 0
                    ? "<span class='text-warning'>No SAP code</span>"
                    : "<span class='text-muted'>No SAP code</span>";
            else if (string.IsNullOrEmpty(qcPlants))
                text += "<span class='text-warning'>No QA/QC plant has SAP " + HttpUtility.HtmlEncode(Convert.ToString(data["SAP_Code"])) + "</span>";
            else
                text += HttpUtility.HtmlEncode(qcPlants);

            link.Text = text;
        }

        protected void GridViewPlants_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            GridViewPlants.PageIndex = e.NewPageIndex;
            BindGridView();
        }

        protected void btn_cancel_Click(object sender, EventArgs e)
        {
            Response.Redirect("datamastering_home.aspx");
        }
    }
}