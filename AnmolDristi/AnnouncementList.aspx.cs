using System;
using System.Web;
using System.Web.UI.WebControls;
using AnmolDristi.DAL;

namespace AnmolDristi
{
    public partial class AnnouncementList : BasePage
    {
        private readonly AnnouncementRepository _repository = new AnnouncementRepository();

        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session["USERID"] == null || Session["WORKMAN"] == null)
            {
                Response.Redirect("login.aspx");
                return;
            }

            // Redirect with endResponse so Close cannot run on a denied postback.
            if (!HasPermission(AnnouncementRepository.ManagePermission))
            {
                Response.Redirect("~/AccessDenied.aspx?perm=" + HttpUtility.UrlEncode(AnnouncementRepository.ManagePermission));
                return;
            }

            if (!IsPostBack)
            {
                int publishedId;
                if (int.TryParse(Request.QueryString["published"], out publishedId) && publishedId > 0)
                    ShowMessage("Item #" + publishedId + " was published. Online recipients will see it within about a minute; others on their next page.");

                BindGrid();
            }
        }

        private void BindGrid()
        {
            gvAnnouncements.DataSource = _repository.GetAnnouncements();
            gvAnnouncements.DataBind();
        }

        protected int Percent(object part, object total)
        {
            int t = Convert.ToInt32(total);
            return t <= 0 ? 0 : (int)Math.Round(Convert.ToInt32(part) * 100.0 / t);
        }

        protected void gvAnnouncements_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            gvAnnouncements.PageIndex = e.NewPageIndex;
            BindGrid();
        }

        protected void gvAnnouncements_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName != "CloseItem") return;

            int id;
            if (!int.TryParse(Convert.ToString(e.CommandArgument), out id)) return;

            ShowMessage(_repository.Close(id, CurrentEmployeeCode)
                ? "Item #" + id + " was closed."
                : "Item #" + id + " was already closed.");
            BindGrid();
        }

        private void ShowMessage(string message)
        {
            litMessage.Text = message;
            pnlMessage.Visible = true;
        }
    }
}
