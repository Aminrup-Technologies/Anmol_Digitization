// ========================================================================
// When: 2026-12-25
// What: "My CR Drafts" list: open a saved Change Request draft, or delete it.
// Why:  See CrDrafts.aspx. Every read and delete is scoped to the signed-in
//       owner inside CrDraftService, so a draft id from the URL or a
//       tampered postback cannot reach another person's draft.
// ========================================================================

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Web.UI.WebControls;
using AnmolDristi.ITSM.BLL;

namespace AnmolDristi.ITSM.UI
{
    public partial class CrDrafts : BasePage
    {
        private string _owner;

        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session["WORKMAN"] == null
                || Session["USERID"] == null
                || Session["BRANCH"] == null)
            {
                Response.Redirect("~/login.aspx?app=itsm");
                return;
            }

            _owner = Convert.ToString(Session["WORKMAN"]);
            var drafts = new CrDraftService();
            if (!drafts.IsInstalled())
            {
                ShowUnavailable("Change Request drafts are not available yet.");
                return;
            }

            var block = drafts.EligibilityBlock(_owner);
            if (block != null)
            {
                ShowUnavailable(block);
                return;
            }

            if (!IsPostBack)
            {
                ShowSavedNotice();
                BindDrafts(drafts);
            }
        }

        protected void rptDrafts_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            if (e.CommandName != "DeleteDraft")
            {
                return;
            }

            int draftId;
            if (!int.TryParse(Convert.ToString(e.CommandArgument), NumberStyles.None,
                    CultureInfo.InvariantCulture, out draftId))
            {
                return;
            }

            var drafts = new CrDraftService();
            try
            {
                var deleted = drafts.Delete(
                    _owner,
                    draftId,
                    Server.MapPath("~/UploadedFiles/ITSM"));
                ShowMessage(
                    deleted ? "Draft #" + draftId.ToString(CultureInfo.InvariantCulture) + " deleted."
                            : CrDraftRules.DraftNotFound,
                    deleted);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError(
                    "ITSM draft delete failed: " + ex.GetType().Name);
                ShowMessage("The draft could not be deleted. Please try again.", false);
            }

            BindDrafts(drafts);
        }

        private void BindDrafts(CrDraftService drafts)
        {
            var today = DateTime.Today;
            var rows = drafts.List(_owner, today);
            rptDrafts.DataSource = rows;
            rptDrafts.DataBind();
            pnlEmpty.Visible = rows.Count == 0;
            rptDrafts.Visible = rows.Count > 0;

            var overdue = rows.Count(r => r.IsOverdue);
            var dueToday = rows.Count(r => r.IsDueToday);
            litSummary.Text = Server.HtmlEncode(
                rows.Count.ToString(CultureInfo.InvariantCulture)
                + (rows.Count == 1 ? " draft" : " drafts")
                + (overdue > 0 ? ", " + overdue.ToString(CultureInfo.InvariantCulture) + " overdue" : string.Empty)
                + (dueToday > 0 ? ", " + dueToday.ToString(CultureInfo.InvariantCulture) + " due today" : string.Empty)
                + ".") + " ";
        }

        private void ShowSavedNotice()
        {
            int saved;
            if (int.TryParse(Request.QueryString["saved"], NumberStyles.None,
                    CultureInfo.InvariantCulture, out saved) && saved > 0)
            {
                ShowMessage(
                    "Draft #" + saved.ToString(CultureInfo.InvariantCulture)
                    + " saved. It has no ticket number and starts no approval until you submit it.",
                    true);
            }

            var failures = Session[CreateTicket.CrDraftNoticeKey] as List<AttachmentFailure>;
            Session.Remove(CreateTicket.CrDraftNoticeKey);
            if (failures != null && failures.Count > 0)
            {
                lblMessage.Text += (lblMessage.Text.Length > 0 ? " " : string.Empty)
                    + "Not saved: "
                    + Server.HtmlEncode(string.Join("; ", failures.Select(f => f.FileName + " (" + f.Reason + ")")));
                lblMessage.ForeColor = System.Drawing.Color.DarkOrange;
            }
        }

        private void ShowUnavailable(string message)
        {
            pnlList.Visible = false;
            ShowMessage(message, false);
        }

        private void ShowMessage(string message, bool success)
        {
            lblMessage.Text = Server.HtmlEncode(message);
            lblMessage.ForeColor = success ? System.Drawing.Color.Green : System.Drawing.Color.Red;
        }

        protected static string PlannedDateText(object value)
        {
            if (value == null || value == DBNull.Value)
            {
                return "&mdash;";
            }

            return ((DateTime)value).ToString("dd MMM yyyy", CultureInfo.InvariantCulture);
        }

        protected static string DueCssClass(bool overdue, bool dueToday)
        {
            return overdue ? "crd__due--overdue" : dueToday ? "crd__due--today" : string.Empty;
        }
    }
}
