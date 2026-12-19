using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.UI;
using System.Web.UI.WebControls;
using AnmolDristi.DAL;

namespace AnmolDristi
{
    /// <summary>
    /// Plant auto-select shared by the QA/QC pages. Fills the Plant dropdown from MST_PlantDetails,
    /// keeps only the plants the signed-in employee may use (<see cref="QcPlantRepository.Resolve"/>),
    /// preselects the default one and locks the dropdown when there is no choice.
    /// </summary>
    public static class QcPlantBinder
    {
        /// <param name="onPlantSelected">Called with the plant value when one is preselected (bind its lines, load approvers, ...).</param>
        public static void Bind(Page page, DropDownList ddlPlant, DropDownList ddlPlantLine, ITextControl plantValueLabel, Action<string> onPlantSelected)
        {
            // 1. Bind the DropDownList with all available ERP plants
            string query = "SELECT plant_id, CONCAT(plant_name, '[', sap_code, ']') AS plant_name FROM MST_PlantDetails";
            bool recordsBound;

            DatabaseHelper.BindDropDownList(query, ddlPlant, "plant_name", "plant_id", out recordsBound);

            // If binding fails, set default and exit early
            if (!recordsBound)
            {
                DatabaseHelper.BindWithDefaultNoRecords(ddlPlant);
                DatabaseHelper.BindWithDefaultNoRecords(ddlPlantLine);
                plantValueLabel.Text = "Error";
                ddlPlant.Enabled = false; // Disable on error
                return;
            }

            // 2. Resolve the employee's QA/QC plants: saved assignment (EditEmployee.aspx), else the Dankuni
            //    branches, else the temporary PAN INDIA HR plant, else the HR plant's SAP code.
            System.Web.SessionState.HttpSessionState session = page.Session;
            int userId = 0;
            if (session["CurrentUserId"] == null || !int.TryParse(session["CurrentUserId"].ToString(), out userId))
            {
                if (session["USERID"] == null || !int.TryParse(session["USERID"].ToString(), out userId)) userId = 0;
            }

            QcPlantScope scope = QcPlantRepository.Resolve(
                userId,
                session["WORKMAN"] != null ? session["WORKMAN"].ToString() : string.Empty,
                session["PLANTID"] != null ? session["PLANTID"].ToString() : "",
                session["ERPPlantId"] != null ? session["ERPPlantId"].ToString() : "0");

            if (scope.Source == QcPlantScopeSource.NotMapped)
            {
                plantValueLabel.Text = "N/A";
                DatabaseHelper.BindWithDefaultNoRecords(ddlPlantLine);
                ddlPlant.Enabled = false; // Lock on error
                return;
            }

            // 3. Keep only the permitted plants; event validation then rejects any other posted value.
            if (!scope.AllPlants)
            {
                for (int i = ddlPlant.Items.Count - 1; i >= 0; i--)
                {
                    int plantId;
                    string value = ddlPlant.Items[i].Value;
                    if (value != "0" && (!int.TryParse(value, out plantId) || !scope.Allows(plantId)))
                        ddlPlant.Items.RemoveAt(i);
                }
            }

            List<ListItem> permitted = ddlPlant.Items.Cast<ListItem>().Where(li => li.Value != "0").ToList();
            if (permitted.Count == 0)
            {
                plantValueLabel.Text = "Not Found";
                DatabaseHelper.BindWithDefaultNoRecords(ddlPlantLine);
                ddlPlant.Enabled = false; // Lock on missing mapping
                return;
            }

            ddlPlant.ClearSelection();
            ListItem preselect = scope.DefaultPlantId.HasValue
                ? ddlPlant.Items.FindByValue(scope.DefaultPlantId.Value.ToString())
                : null;
            if (preselect == null && !scope.AllPlants && permitted.Count == 1)
                preselect = permitted[0];

            if (preselect != null)
            {
                preselect.Selected = true;
                plantValueLabel.Text = preselect.Value;
                onPlantSelected(preselect.Value);
            }
            else
            {
                ListItem defaultItem = ddlPlant.Items.FindByValue("0");
                if (defaultItem != null) defaultItem.Selected = true;
                plantValueLabel.Text = scope.Source == QcPlantScopeSource.DankuniBranch ? "Dankuni plants"
                    : scope.Source == QcPlantScopeSource.PanIndiaFallback ? "PAN INDIA"
                    : scope.AllPlants ? "All plants"
                    : permitted.Count + " plants";
                DatabaseHelper.BindWithDefaultNoRecords(ddlPlantLine);
            }

            // 4. A single permitted plant is fixed; "all plants" and multi-plant employees (Dankuni branches, "Also works at") may switch.
            ddlPlant.Enabled = scope.AllPlants || permitted.Count > 1;
        }
    }
}
