using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Web;
using System.Web.UI.WebControls;
using AnmolDristi.DAL;
using Newtonsoft.Json;

namespace AnmolDristi
{
    public partial class AnnouncementCompose : BasePage
    {
        private const int PreviewRowLimit = 200;

        private readonly AnnouncementRepository _repository = new AnnouncementRepository();

        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session["USERID"] == null || Session["WORKMAN"] == null)
            {
                Response.Redirect("login.aspx");
                return;
            }

            // Redirect with endResponse so Preview / Publish cannot run on a denied postback.
            if (!HasPermission(AnnouncementRepository.ManagePermission))
            {
                Response.Redirect("~/AccessDenied.aspx?perm=" + HttpUtility.UrlEncode(AnnouncementRepository.ManagePermission));
                return;
            }

            if (!IsPostBack)
            {
                BindDimensionLists();
                chkOnlineOnly.Checked = true;
            }
        }

        private IEnumerable<KeyValuePair<AnnouncementTargetDimension, ListBox>> DimensionLists()
        {
            var lists = new Dictionary<string, ListBox>
            {
                { "COMPANY", lbCompany },
                { "REGION", lbRegion },
                { "BRANCH", lbBranch },
                { "PLANT", lbPlant },
                { "DIVISION", lbDivision },
                { "DEPARTMENT", lbDepartment },
                { "SUBDEPARTMENT", lbSubDepartment },
                { "CATEGORY", lbCategory },
                { "GRADE", lbGrade },
                { "DESIGNATION", lbDesignation }
            };

            foreach (var dimension in AnnouncementTargetDimension.All)
            {
                ListBox list;
                if (lists.TryGetValue(dimension.Code, out list))
                    yield return new KeyValuePair<AnnouncementTargetDimension, ListBox>(dimension, list);
            }
        }

        private void BindDimensionLists()
        {
            foreach (var pair in DimensionLists())
            {
                pair.Value.DataSource = _repository.GetDimensionOptions(pair.Key);
                pair.Value.DataTextField = "Text";
                pair.Value.DataValueField = "Value";
                pair.Value.DataBind();
            }
        }

        private AnnouncementTargetCriteria BuildCriteria()
        {
            var criteria = new AnnouncementTargetCriteria
            {
                ReportingManagerCode = txtManagerCode.Text.Trim(),
                IncludeIndirectReports = chkIndirect.Checked,
                OnlineOnly = chkOnlineOnly.Checked
            };

            foreach (var pair in DimensionLists())
            {
                var values = pair.Value.Items.Cast<ListItem>().Where(i => i.Selected).Select(i => i.Value).ToList();
                if (values.Count > 0) criteria.Selections[pair.Key.Code] = values;
            }

            return criteria;
        }

        private string BuildTargetSummary(AnnouncementTargetCriteria criteria)
        {
            var parts = new List<string>();

            foreach (var pair in DimensionLists())
            {
                var names = pair.Value.Items.Cast<ListItem>().Where(i => i.Selected).Select(i => i.Text).ToList();
                if (names.Count > 0) parts.Add(pair.Key.Label + ": " + string.Join(", ", names));
            }

            if (!string.IsNullOrEmpty(criteria.ReportingManagerCode))
            {
                parts.Add("Reports of " + criteria.ReportingManagerCode
                    + (criteria.IncludeIndirectReports ? " (all levels)" : " (direct only)"));
            }

            if (parts.Count == 0) parts.Add("All active users");
            if (criteria.OnlineOnly) parts.Add("Online users only");

            return string.Join("; ", parts);
        }

        protected void btnPreview_Click(object sender, EventArgs e)
        {
            HideError();
            var criteria = BuildCriteria();
            DataTable matches = _repository.PreviewRecipients(criteria);

            lblMatch.Text = HttpUtility.HtmlEncode(string.Format("{0} user(s) match: {1}.{2}",
                matches.Rows.Count,
                BuildTargetSummary(criteria),
                matches.Rows.Count > PreviewRowLimit ? " Showing the first " + PreviewRowLimit + "." : string.Empty));

            DataTable shown = matches.Clone();
            for (int i = 0; i < matches.Rows.Count && i < PreviewRowLimit; i++)
                shown.ImportRow(matches.Rows[i]);

            gvPreview.DataSource = shown;
            gvPreview.DataBind();
            gvPreview.Visible = shown.Rows.Count > 0;
        }

        protected void btnPublish_Click(object sender, EventArgs e)
        {
            HideError();

            AnnouncementDraft draft;
            string error = TryBuildDraft(out draft);
            if (error != null)
            {
                ShowError(error);
                return;
            }

            var criteria = BuildCriteria();
            int announcementId;
            try
            {
                announcementId = _repository.Publish(draft, criteria, BuildTargetSummary(criteria), CurrentEmployeeCode, CurrentEmployeeName);
            }
            catch (InvalidOperationException ex)
            {
                ShowError(ex.Message);
                return;
            }

            Response.Redirect("AnnouncementList.aspx?published=" + announcementId, false);
            Context.ApplicationInstance.CompleteRequest();
        }

        private string TryBuildDraft(out AnnouncementDraft draft)
        {
            draft = new AnnouncementDraft
            {
                Title = txtTitle.Text.Trim(),
                Body = txtBody.Text.Trim(),
                ItemType = rblType.SelectedValue == AnnouncementTypes.Survey ? AnnouncementTypes.Survey : AnnouncementTypes.Announcement,
                IsMandatory = chkMandatory.Checked
            };

            if (draft.Title.Length == 0) return "Enter a title.";
            if (draft.Title.Length > 200) return "The title can be at most 200 characters.";
            if (draft.Body.Length > 4000) return "The message can be at most 4000 characters.";

            if (draft.ItemType == AnnouncementTypes.Announcement)
            {
                if (draft.Body.Length == 0) return "Enter the announcement message.";
                return null;
            }

            List<AnnouncementQuestionDraft> questions;
            try
            {
                questions = JsonConvert.DeserializeObject<List<AnnouncementQuestionDraft>>(hfQuestions.Value ?? "[]")
                    ?? new List<AnnouncementQuestionDraft>();
            }
            catch (JsonException)
            {
                return "The survey questions could not be read. Please re-enter them.";
            }

            if (questions.Count == 0) return "Add at least one survey question.";
            if (questions.Count > AnnouncementRepository.MaxQuestions)
                return "A survey can have at most " + AnnouncementRepository.MaxQuestions + " questions.";

            for (int i = 0; i < questions.Count; i++)
            {
                var q = questions[i];
                string label = "Question " + (i + 1) + ": ";
                q.Text = (q.Text ?? string.Empty).Trim();
                q.Type = (q.Type ?? string.Empty).Trim().ToUpperInvariant();

                if (q.Text.Length == 0) return label + "enter the question text.";
                if (q.Text.Length > 500) return label + "the text can be at most 500 characters.";
                if (!AnnouncementQuestionTypes.IsValid(q.Type)) return label + "choose a valid answer type.";

                if (AnnouncementQuestionTypes.HasOptions(q.Type))
                {
                    q.Options = (q.Options ?? new List<string>())
                        .Select(o => (o ?? string.Empty).Trim())
                        .Where(o => o.Length > 0)
                        .Distinct(StringComparer.OrdinalIgnoreCase)
                        .ToList();

                    if (q.Options.Count < 2) return label + "add at least 2 options.";
                    if (q.Options.Count > AnnouncementRepository.MaxOptionsPerQuestion)
                        return label + "at most " + AnnouncementRepository.MaxOptionsPerQuestion + " options are allowed.";
                    if (q.Options.Any(o => o.Length > 200)) return label + "each option can be at most 200 characters.";
                }
                else
                {
                    q.Options = new List<string>();
                }
            }

            draft.Questions = questions;
            return null;
        }

        private void ShowError(string message)
        {
            litError.Text = message;
            pnlError.Visible = true;
        }

        private void HideError()
        {
            pnlError.Visible = false;
        }
    }
}
