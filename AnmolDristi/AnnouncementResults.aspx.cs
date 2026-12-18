using System;
using System.Data;
using System.IO;
using System.Linq;
using System.Text;
using System.Web;
using System.Web.UI.WebControls;
using AnmolDristi.DAL;
using ClosedXML.Excel;

namespace AnmolDristi
{
    public partial class AnnouncementResults : BasePage
    {
        private const int TextAnswersShown = 50;

        private readonly AnnouncementRepository _repository = new AnnouncementRepository();

        private int AnnouncementId
        {
            get
            {
                int id;
                return int.TryParse(Request.QueryString["id"], out id) ? id : 0;
            }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session["USERID"] == null || Session["WORKMAN"] == null)
            {
                Response.Redirect("login.aspx");
                return;
            }

            // Redirect with endResponse so Export cannot run on a denied postback.
            if (!HasPermission(AnnouncementRepository.ManagePermission))
            {
                Response.Redirect("~/AccessDenied.aspx?perm=" + HttpUtility.UrlEncode(AnnouncementRepository.ManagePermission));
                return;
            }

            if (!IsPostBack)
            {
                BindResults();
            }
        }

        private void BindResults()
        {
            var item = AnnouncementId > 0 ? _repository.GetAnnouncement(AnnouncementId) : null;
            if (item == null)
            {
                pnlNotFound.Visible = true;
                pnlResults.Visible = false;
                return;
            }

            bool isSurvey = item.ItemType == AnnouncementTypes.Survey;

            litTitle.Text = "#" + item.Id + " " + item.Title;
            litMeta.Text = string.Format("{0} · {1} · Published {2:dd-MMM-yyyy HH:mm} by {3} · {4}",
                isSurvey ? "Survey" : "Announcement",
                item.IsMandatory ? "Mandatory" : "Dismissible",
                item.CreatedOn,
                item.CreatedByName ?? item.CreatedBy,
                item.Status == "PUBLISHED" ? "Open" : "Closed " + (item.ClosedOn.HasValue ? item.ClosedOn.Value.ToString("dd-MMM-yyyy HH:mm") : string.Empty));
            litAudience.Text = item.TargetSummary ?? string.Empty;
            litBody.Text = item.Body ?? string.Empty;

            DataTable recipients = _repository.GetRecipients(item.Id);
            int seen = recipients.AsEnumerable().Count(r => r["FirstShownOn"] != DBNull.Value);
            int completed = recipients.AsEnumerable().Count(r => r["CompletedOn"] != DBNull.Value);

            litRecipients.Text = recipients.Rows.Count.ToString();
            litSeen.Text = seen.ToString();
            litCompleted.Text = completed + (recipients.Rows.Count > 0
                ? " <small>(" + Math.Round(completed * 100.0 / recipients.Rows.Count) + "%)</small>"
                : string.Empty);
            litCompletedLabel.Text = isSurvey ? "Responded" : "Acknowledged";
            litPending.Text = (recipients.Rows.Count - completed).ToString();

            gvRecipients.DataSource = recipients;
            gvRecipients.DataBind();

            pnlSurvey.Visible = isSurvey;
            if (isSurvey) litQuestions.Text = BuildQuestionResults(item, completed);
        }

        private string BuildQuestionResults(AnnouncementItem item, int respondents)
        {
            DataTable options = _repository.GetOptionTallies(item.Id);
            DataTable ratings = _repository.GetRatingTallies(item.Id);
            DataTable details = _repository.GetResponseDetails(item.Id);
            var html = new StringBuilder();

            for (int i = 0; i < item.Questions.Count; i++)
            {
                var q = item.Questions[i];
                html.Append("<div class='ann-qres'>");
                html.AppendFormat("<h5>{0}. {1} <span class='ann-small'>({2}{3})</span></h5>",
                    i + 1, Encode(q.Text), TypeLabel(q.Type), q.Required ? ", required" : string.Empty);

                if (AnnouncementQuestionTypes.HasOptions(q.Type))
                {
                    foreach (DataRow row in options.Select("QuestionId = " + q.Id, "SortOrder ASC"))
                    {
                        int votes = Convert.ToInt32(row["Votes"]);
                        AppendBar(html, Convert.ToString(row["OptionText"]), votes, respondents);
                    }
                    if (q.Type == AnnouncementQuestionTypes.Multi)
                        html.Append("<div class='ann-small'>Percentages are of all respondents; people could pick several options.</div>");
                }
                else if (q.Type == AnnouncementQuestionTypes.Rating)
                {
                    var rows = ratings.Select("QuestionId = " + q.Id);
                    int total = rows.Sum(r => Convert.ToInt32(r["Votes"]));
                    double sum = rows.Sum(r => Convert.ToInt32(r["RatingValue"]) * Convert.ToInt32(r["Votes"]));
                    html.AppendFormat("<div><strong>Average: {0}</strong> <span class='ann-small'>from {1} rating(s)</span></div>",
                        total > 0 ? (sum / total).ToString("0.0") + " / 5" : "n/a", total);

                    for (int value = 5; value >= 1; value--)
                    {
                        int votes = rows.Where(r => Convert.ToInt32(r["RatingValue"]) == value).Sum(r => Convert.ToInt32(r["Votes"]));
                        AppendBar(html, value + (value == 1 ? " (Poor)" : value == 5 ? " (Excellent)" : string.Empty), votes, total);
                    }
                }
                else
                {
                    var answers = details.Select("QuestionId = " + q.Id, "AnsweredOn DESC");
                    if (answers.Length == 0)
                        html.Append("<div class='ann-small'>No answers yet.</div>");

                    foreach (DataRow row in answers.Take(TextAnswersShown))
                    {
                        html.AppendFormat("<div class='ann-text-answer'>{0}<div class='ann-small'>{1} ({2})</div></div>",
                            Encode(Convert.ToString(row["Answer"])),
                            Encode(Convert.ToString(row["EmployeeName"])),
                            Encode(Convert.ToString(row["EmployeeCode"])));
                    }
                    if (answers.Length > TextAnswersShown)
                        html.AppendFormat("<div class='ann-small'>Showing the latest {0} of {1}. Export to Excel for all answers.</div>", TextAnswersShown, answers.Length);
                }

                html.Append("</div>");
            }

            return html.ToString();
        }

        private static void AppendBar(StringBuilder html, string label, int votes, int total)
        {
            int percent = total > 0 ? (int)Math.Round(votes * 100.0 / total) : 0;
            html.AppendFormat(
                "<div class='ann-bar-row'><div class='ann-bar-label'>{0}</div><div class='ann-bar'><div style='width:{1}%'></div></div><div class='ann-bar-count'>{2} ({1}%)</div></div>",
                Encode(label), percent, votes);
        }

        private static string TypeLabel(string type)
        {
            switch (type)
            {
                case AnnouncementQuestionTypes.Single: return "single choice";
                case AnnouncementQuestionTypes.Multi: return "multiple choice";
                case AnnouncementQuestionTypes.Rating: return "rating 1-5";
                default: return "free text";
            }
        }

        // User-typed text starting with these characters would be stored as an Excel formula.
        private static string SafeCellText(string value)
        {
            if (string.IsNullOrEmpty(value)) return string.Empty;
            return "=+-@".IndexOf(value[0]) >= 0 ? "'" + value : value;
        }

        private static void NeutralizeFormulas(DataTable table)
        {
            foreach (DataColumn column in table.Columns)
            {
                if (column.DataType != typeof(string)) continue;
                foreach (DataRow row in table.Rows)
                {
                    if (row[column] != DBNull.Value) row[column] = SafeCellText((string)row[column]);
                }
            }
        }

        private static string Encode(string value)
        {
            return HttpUtility.HtmlEncode(value ?? string.Empty);
        }

        protected string StatusCss(object status)
        {
            switch (Convert.ToString(status))
            {
                case "Completed": return "badge-success";
                case "Seen": return "badge-warning";
                default: return "badge-secondary";
            }
        }

        protected void gvRecipients_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            gvRecipients.PageIndex = e.NewPageIndex;
            BindResults();
        }

        protected void btnExport_Click(object sender, EventArgs e)
        {
            var item = AnnouncementId > 0 ? _repository.GetAnnouncement(AnnouncementId) : null;
            if (item == null) return;

            DataTable recipients = _repository.GetRecipients(item.Id);
            recipients.Columns.Remove("SnoozedUntil");
            NeutralizeFormulas(recipients);

            using (var wb = new XLWorkbook())
            {
                var summary = wb.Worksheets.Add("Summary");
                summary.Cell(1, 1).Value = "Title";
                summary.Cell(1, 2).Value = SafeCellText(item.Title);
                summary.Cell(2, 1).Value = "Type";
                summary.Cell(2, 2).Value = item.ItemType == AnnouncementTypes.Survey ? "Survey" : "Announcement";
                summary.Cell(3, 1).Value = "Mandatory";
                summary.Cell(3, 2).Value = item.IsMandatory ? "Yes" : "No";
                summary.Cell(4, 1).Value = "Status";
                summary.Cell(4, 2).Value = item.Status == "PUBLISHED" ? "Open" : "Closed";
                summary.Cell(5, 1).Value = "Published";
                summary.Cell(5, 2).Value = item.CreatedOn.ToString("dd-MMM-yyyy HH:mm") + " by " + (item.CreatedByName ?? item.CreatedBy);
                summary.Cell(6, 1).Value = "Audience";
                summary.Cell(6, 2).Value = SafeCellText(item.TargetSummary);
                summary.Cell(7, 1).Value = "Recipients";
                summary.Cell(7, 2).Value = recipients.Rows.Count;
                summary.Cell(8, 1).Value = "Completed";
                summary.Cell(8, 2).Value = recipients.AsEnumerable().Count(r => r["CompletedOn"] != DBNull.Value);
                summary.Cell(9, 1).Value = "Message";
                summary.Cell(9, 2).Value = SafeCellText(item.Body);
                summary.Column(1).Style.Font.Bold = true;
                summary.Columns().AdjustToContents();

                wb.Worksheets.Add(recipients, "Recipients").Columns().AdjustToContents();

                if (item.ItemType == AnnouncementTypes.Survey)
                {
                    DataTable answers = _repository.GetResponseDetails(item.Id);
                    answers.Columns.Remove("QuestionId");
                    NeutralizeFormulas(answers);
                    wb.Worksheets.Add(answers, "Answers").Columns().AdjustToContents();
                }

                string fileName = "Announcement_" + item.Id + "_" + DateTime.Now.ToString("ddMMMyyyy") + ".xlsx";

                Response.Clear();
                Response.Buffer = true;
                Response.Charset = "";
                Response.ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
                Response.AddHeader("content-disposition", "attachment;filename=" + fileName);

                using (var memoryStream = new MemoryStream())
                {
                    wb.SaveAs(memoryStream);
                    memoryStream.WriteTo(Response.OutputStream);
                    Response.Flush();
                    Response.End();
                }
            }
        }
    }
}
