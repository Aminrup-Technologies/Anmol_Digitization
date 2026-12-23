// ========================================================================
// When: 2026-08-21
// What: Session gate WORKMAN+USERID+BRANCH. Queues stay DTO-bound and
//       are limited to the actor's MST_UserMaster.CompanyId, including Open.
// Why: Ticket.CompanyId is the tenant. The employee code is the only
//      identity passed in. Session CompanyID is not the authorization source.
// When: 2026-08-25
// What: Centralized server-side authorization for every queue operation.
//       BindQueue() is the single chokepoint — it validates the active
//       tab against RBAC permissions before calling any service method.
//       UI visibility (ApplyTabVisibility) is cosmetic only.
// Why:  Hidden tabs must not be invocable via crafted postback.
//       The security boundary is the authorization check inside BindQueue,
//       not the HTML/server-control visibility.
// When: 2026-12-01
// What: AUTH-1 — Approvals tab when ITSM.Approval.View OR company-scoped
//       pending ApproverCode rows (ApprovalQueueVisibilityRules). Queue
//       contents stay GetApprovalQueue (own pending only).
// Why: Mapped L1 could approve by id but could not discover the tab.
// When: 2026-12-08 (Decision B)
// What: My Queue tab is always available; BindQueue still calls only
//       GetAgentQueue (assigned-to-me). All Open still requires
//       ITSM.Queue.View. Default tab stays MyTickets when the actor lacks
//       Queue.View so requesters are not redirected into an empty agent view.
// Why: Assignees must discover their own tickets without general queue access.
// When: 2026-12-08 (Gate 1 review / M-3)
// What: My Queue actor identity is Session["WORKMAN"] only. BindQueue never
//       reads an actor code from query string, form fields, or filter
//       AssigneeCode. The BLL trusts the Session-derived actorCode and cannot
//       independently authenticate without System.Web.
// ========================================================================

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Web.UI.WebControls;
using AnmolDristi.ITSM.BLL;

namespace AnmolDristi.ITSM.UI
{
    public partial class TicketList : BasePage
    {
        private const string VS_ACTIVE_TAB = "_activeTab";
        private const string VS_SORT = "_queueSort";
        private const string VS_SORT_DESC = "_queueSortDesc";

        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session["WORKMAN"] == null
                || Session["USERID"] == null
                || Session["BRANCH"] == null)
            {
                Response.Redirect("~/login.aspx?app=itsm", true);
                return;
            }

            if (!IsPostBack)
            {
                ApplyTabVisibility();
                string defaultTab = GetDefaultTab();
                SetActiveTab(defaultTab);
                BindFilterLookups();
                BindQueue();
            }
            else
            {
                ApplyTabVisibility();
                SetActiveTab(GetActiveTab());
            }
        }

        /// <summary>
        /// Sets server-side visibility on agent/approval tabs based on
        /// RBAC permissions. UI visibility is NOT the security boundary —
        /// each service method enforces its own predicate independently.
        /// Decision B: My Queue is always visible (GetAgentQueue = own
        /// assignments only). ITSM.Queue.View still gates All Open.
        /// AUTH-1: Pending Approvals when ITSM.Approval.View OR the actor
        /// has company-scoped pending ApproverCode rows. Role alone does not.
        /// My Tickets is visible to all authenticated employees.
        /// </summary>
        private void ApplyTabVisibility()
        {
            bool hasQueueView = HasPermission("ITSM.Queue.View");
            bool canAccessApprovals = CanAccessApprovalsTab();

            // Decision B: assigned-to-me discovery without general Queue.View.
            tabMyQueue.Visible = true;
            tabAllOpen.Visible = hasQueueView;
            // R6 group unclaimed queue — service filters by membership.
            // Digitization mapped-agent unassigned queue is also shown here.
            tabUnassigned.Visible = true;
            tabMyTickets.Visible = true; // all authenticated employees
            tabClosed.Visible = true;
            tabApprovals.Visible = canAccessApprovals;
        }

        /// <summary>
        /// Returns the default tab based on what is actually visible.
        /// Agents with Queue.View land on My Queue; others keep My Tickets
        /// (Decision B does not force requesters into the assignment tab).
        /// </summary>
        private string GetDefaultTab()
        {
            if (HasPermission("ITSM.Queue.View") && tabMyQueue.Visible) return "MyQueue";
            if (tabMyTickets.Visible) return "MyTickets";
            if (tabMyQueue.Visible) return "MyQueue";
            if (tabAllOpen.Visible) return "AllOpen";
            if (tabApprovals.Visible) return "Approvals";
            return "MyTickets";
        }

        protected void lnkMyQueue_Click(object sender, EventArgs e)
        {
            SetActiveTab("MyQueue");
            BindQueue();
        }

        protected void lnkUnassigned_Click(object sender, EventArgs e)
        {
            SetActiveTab("Unassigned");
            BindQueue();
        }

        protected void lnkAllOpen_Click(object sender, EventArgs e)
        {
            SetActiveTab("AllOpen");
            BindQueue();
        }

        protected void lnkMyTickets_Click(object sender, EventArgs e)
        {
            SetActiveTab("MyTickets");
            BindQueue();
        }

        protected void lnkClosed_Click(object sender, EventArgs e)
        {
            SetActiveTab("Closed");
            BindQueue();
        }

        protected void lnkApprovals_Click(object sender, EventArgs e)
        {
            SetActiveTab("Approvals");
            BindQueue();
        }

        protected void Filter_Changed(object sender, EventArgs e)
        {
            BindQueue();
        }

        protected void btnSearch_Click(object sender, EventArgs e)
        {
            BindQueue();
        }

        protected void btnClearFilter_Click(object sender, EventArgs e)
        {
            ddlFilterStatus.SelectedIndex = 0;
            ddlFilterRequestType.SelectedIndex = 0;
            ddlFilterPriority.SelectedIndex = 0;
            ddlFilterBranch.SelectedIndex = 0;
            txtSearch.Text = string.Empty;
            BindQueue();
        }

        protected void gvTickets_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            gvTickets.PageIndex = e.NewPageIndex;
            BindQueue();
        }

        protected void gvTickets_Sorting(object sender, GridViewSortEventArgs e)
        {
            if (!TicketListSort.IsKnown(e.SortExpression))
            {
                return;
            }

            var sameColumn = string.Equals(CurrentSortExpression(), e.SortExpression, StringComparison.Ordinal);
            var descending = sameColumn
                ? !CurrentSortDescending()
                : TicketListSort.FirstClickDescending(e.SortExpression);
            ViewState[VS_SORT] = e.SortExpression;
            ViewState[VS_SORT_DESC] = descending;
            gvTickets.PageIndex = 0;
            BindQueue();
        }

        protected void gvTickets_RowCreated(object sender, GridViewRowEventArgs e)
        {
            if (e.Row.RowType != DataControlRowType.Header
                && e.Row.RowType != DataControlRowType.DataRow)
            {
                return;
            }

            var expression = CurrentSortExpression();
            if (!TicketListSort.IsKnown(expression))
            {
                return;
            }

            for (var i = 0; i < gvTickets.Columns.Count && i < e.Row.Cells.Count; i++)
            {
                if (!string.Equals(gvTickets.Columns[i].SortExpression, expression, StringComparison.Ordinal))
                {
                    continue;
                }

                var css = e.Row.Cells[i].CssClass ?? string.Empty;
                if (css.IndexOf("col-sorted", StringComparison.Ordinal) < 0)
                {
                    e.Row.Cells[i].CssClass = (css + " col-sorted").Trim();
                }

                if (e.Row.RowType != DataControlRowType.Header || e.Row.Cells[i].Controls.Count == 0)
                {
                    break;
                }

                var link = e.Row.Cells[i].Controls[0] as LinkButton;
                if (link != null
                    && link.Text.IndexOf("&#9650;", StringComparison.Ordinal) < 0
                    && link.Text.IndexOf("&#9660;", StringComparison.Ordinal) < 0)
                {
                    link.Text += CurrentSortDescending() ? " &#9660;" : " &#9650;";
                }

                break;
            }
        }

        protected string FormatSlaCell(object dueObj, object stateObj)
        {
            var state = stateObj == null ? null : Convert.ToString(stateObj);
            if (string.IsNullOrEmpty(state) || state == "Unbound")
            {
                return "—";
            }

            if (dueObj == null || dueObj == DBNull.Value)
            {
                return System.Web.HttpUtility.HtmlEncode(state);
            }

            var due = Convert.ToDateTime(dueObj);
            return System.Web.HttpUtility.HtmlEncode(
                state + " · " + due.ToString("dd-MMM HH:mm"));
        }

        protected void gvTickets_RowDataBound(object sender, GridViewRowEventArgs e)
        {
            if (e.Row.RowType != DataControlRowType.DataRow)
            {
                return;
            }

            var item = e.Row.DataItem as TicketListItemDto;
            if (item == null)
            {
                return;
            }

            var lblPriority = e.Row.FindControl("lblPriorityBadge") as Label;
            if (lblPriority != null)
            {
                var priorityName = (item.PriorityName ?? string.Empty).Trim().ToUpper();
                if (priorityName.Contains("P1") || priorityName.Contains("CRITICAL"))
                {
                    lblPriority.CssClass = "badge-priority badge-p1";
                }
                else if (priorityName.Contains("P2") || priorityName.Contains("HIGH"))
                {
                    lblPriority.CssClass = "badge-priority badge-p2";
                }
                else if (priorityName.Contains("P3") || priorityName.Contains("MEDIUM"))
                {
                    lblPriority.CssClass = "badge-priority badge-p3";
                }
                else
                {
                    lblPriority.CssClass = "badge-priority badge-p4";
                }
            }

            var lblStatus = e.Row.FindControl("lblStatusBadge") as Label;
            if (lblStatus != null)
            {
                lblStatus.CssClass = StatusCss(item.StatusName);
            }
        }

        private static string StatusCss(string statusName)
        {
            switch (statusName)
            {
                case "New":
                    return "badge-status badge-queue";
                case "In Progress":
                    return "badge-status badge-progress";
                case "Resolved":
                    return "badge-status badge-resolved";
                case "Closed":
                    return "badge-status badge-closed";
                case "Pending Approval":
                    return "badge-status badge-pending";
                case "On Hold":
                    return "badge-status badge-hold";
                case "Cancelled":
                case "Rejected":
                    return "badge-status badge-cancelled";
                default:
                    return "badge-status";
            }
        }

        private void SetActiveTab(string tab)
        {
            ViewState[VS_ACTIVE_TAB] = tab;
            // The selected mark sits on the list item. The link must not carry
            // "active": the shell treats that class as a menu state and the
            // label washes out after the postback.
            MarkTab(tabMyQueue, lnkMyQueue, "MyQueue", tab);
            MarkTab(tabUnassigned, lnkUnassigned, "Unassigned", tab);
            MarkTab(tabAllOpen, lnkAllOpen, "AllOpen", tab);
            MarkTab(tabMyTickets, lnkMyTickets, "MyTickets", tab);
            MarkTab(tabClosed, lnkClosed, "Closed", tab);
            MarkTab(tabApprovals, lnkApprovals, "Approvals", tab);
            if (queueGridSection != null)
            {
                queueGridSection.Attributes["class"] = "queue-section queue-section-grid section-" + tab;
            }
        }

        private static void MarkTab(
            System.Web.UI.HtmlControls.HtmlGenericControl item,
            System.Web.UI.WebControls.LinkButton link,
            string name,
            string active)
        {
            if (item != null)
            {
                item.Attributes["class"] = name == active
                    ? "queue-tab-" + name + " is-on"
                    : "queue-tab-" + name;
            }

            if (link != null)
            {
                link.CssClass = "queue-tab-link";
            }
        }

        private string GetActiveTab()
        {
            return ViewState[VS_ACTIVE_TAB] as string ?? "MyQueue";
        }

        /// <summary>
        /// Returns whether the current user is authorized to operate on
        /// the given tab. This is the SERVER-SIDE SECURITY BOUNDARY.
        /// UI visibility is cosmetic only; this method is the authority.
        /// </summary>
        private bool IsTabAuthorized(string tab)
        {
            switch (tab)
            {
                case "MyQueue":
                    // Decision B: always authorized; GetAgentQueue scopes to
                    // the actor's own AssigneeCode (no general queue widen).
                    return true;
                case "AllOpen":
                    return HasPermission("ITSM.Queue.View");
                case "Approvals":
                    return CanAccessApprovalsTab();
                case "Unassigned":
                case "MyTickets":
                case "Closed":
                    return true; // membership / requester / involvement predicates are in BLL
                default:
                    return false;
            }
        }

        /// <summary>
        /// AUTH-1: Approval.View (admin) or pending mapped ApproverCode in
        /// the actor company. Does not grant Agent/Queue view or approve-all.
        /// No broad catch — failures surface like other BLL calls on this page.
        /// </summary>
        private bool CanAccessApprovalsTab()
        {
            bool hasApprovalView = HasPermission("ITSM.Approval.View");
            if (hasApprovalView)
            {
                return true;
            }

            var workman = Session["WORKMAN"] as string;
            if (string.IsNullOrWhiteSpace(workman))
            {
                return false;
            }

            return ApprovalQueueVisibilityRules.CanAccessApprovalsTab(
                hasApprovalViewPermission: false,
                hasPendingMappedApprovals: new TicketListService().HasPendingApprovals(workman));
        }

        private TicketListFilter BuildFilter()
        {
            var filter = new TicketListFilter();

            int statusId;
            if (!string.IsNullOrWhiteSpace(ddlFilterStatus.SelectedValue)
                && int.TryParse(ddlFilterStatus.SelectedValue, out statusId))
            {
                filter.StatusId = statusId;
            }

            int requestTypeId;
            if (!string.IsNullOrWhiteSpace(ddlFilterRequestType.SelectedValue)
                && int.TryParse(ddlFilterRequestType.SelectedValue, out requestTypeId))
            {
                filter.RequestTypeId = requestTypeId;
            }

            int priorityId;
            if (!string.IsNullOrWhiteSpace(ddlFilterPriority.SelectedValue)
                && int.TryParse(ddlFilterPriority.SelectedValue, out priorityId))
            {
                filter.PriorityId = priorityId;
            }

            int branchId;
            if (!string.IsNullOrWhiteSpace(ddlFilterBranch.SelectedValue)
                && int.TryParse(ddlFilterBranch.SelectedValue, out branchId))
            {
                filter.BranchId = branchId;
            }

            if (!string.IsNullOrWhiteSpace(txtSearch.Text))
            {
                filter.SearchText = txtSearch.Text.Trim();
            }

            return filter;
        }

        /// <summary>
        /// Single chokepoint for all queue operations. Authorizes the
        /// active tab BEFORE calling any service method. If unauthorized,
        /// falls back to an authorized tab — no service call is made.
        /// Every postback handler (click, filter, search, pagination)
        /// routes through this method.
        /// </summary>
        private void BindQueue()
        {
            ClearMessage();

            var tab = GetActiveTab();

            // ── Server-side authorization gate ──────────────────────
            // This is the security boundary. UI visibility is cosmetic.
            // A crafted postback cannot invoke an unauthorized service
            // call because this check executes before any BLL method.
            if (!IsTabAuthorized(tab))
            {
                string fallback = GetDefaultTab();
                SetActiveTab(fallback);
                tab = fallback;
                ShowMessage(
                    "You do not have access to that queue. Showing authorized view.",
                    false);
            }

            try
            {
                // Established auth boundary for ITSM pages: Session WORKMAN.
                // Do not substitute query-string / form employee codes here.
                var workman = Session["WORKMAN"].ToString();
                var filter = BuildFilter();
                var service = new TicketListService();
                List<TicketListItemDto> rows;

                switch (tab)
                {
                    case "MyQueue":
                        // M-3: actor = Session WORKMAN only; BuildFilter never
                        // sets AssigneeCode. BLL still rejects a mismatched
                        // AssigneeCode if a future caller invents one.
                        rows = service.GetAgentQueue(workman, filter);
                        break;
                    case "Unassigned":
                        rows = MergeUnassignedQueues(
                            service.GetMappedUnassignedQueue(workman, filter),
                            service.GetGroupUnassignedQueue(workman, filter));
                        break;
                    case "AllOpen":
                        rows = service.GetOpenQueue(workman, filter);
                        break;
                    case "MyTickets":
                        rows = service.GetMyTickets(workman, filter);
                        break;
                    case "Closed":
                        rows = service.GetInvolvedClosedTickets(workman, filter);
                        break;
                    case "Approvals":
                        rows = service.GetApprovalQueue(workman, filter);
                        break;
                    default:
                        rows = service.GetMyTickets(workman, filter);
                        break;
                }

                gvTickets.DataSource = TicketListSort.Apply(
                    rows,
                    CurrentSortExpression(),
                    CurrentSortDescending());
                gvTickets.DataBind();

                var shown = rows == null ? 0 : rows.Count;
                lblTicketCount.Text = shown + " ticket(s)";
                var counts = service.CountVisibleTabs(
                    workman,
                    BuildFilter(),
                    tabAllOpen.Visible,
                    tabApprovals.Visible,
                    tab != "Unassigned");
                ApplyShownCount(counts, tab, shown);
                litMyQueueCount.Text = counts.MyQueue.ToString();
                litUnassignedCount.Text = counts.Unassigned.ToString();
                litAllOpenCount.Text = counts.AllOpen.ToString();
                litMyTicketsCount.Text = counts.MyTickets.ToString();
                litClosedCount.Text = counts.Closed.ToString();
                litApprovalsCount.Text = counts.Approvals.ToString();
            }
            catch (Exception)
            {
                ShowMessage("The ticket queue could not be loaded.", false);
            }
        }

        private static void ApplyShownCount(TicketListTabCounts counts, string tab, int shown)
        {
            if (counts == null)
            {
                return;
            }

            switch (tab)
            {
                case "MyQueue":
                    counts.MyQueue = shown;
                    break;
                case "Unassigned":
                    counts.Unassigned = shown;
                    break;
                case "AllOpen":
                    counts.AllOpen = shown;
                    break;
                case "Closed":
                    counts.Closed = shown;
                    break;
                case "Approvals":
                    counts.Approvals = shown;
                    break;
                default:
                    counts.MyTickets = shown;
                    break;
            }
        }

        /// <summary>
        /// Union Digitization mapped-agent queue with R6 group-membership
        /// queue, deduped by ticket Id, keeping R4 sort order.
        /// </summary>
        private static List<TicketListItemDto> MergeUnassignedQueues(
            List<TicketListItemDto> mapped,
            List<TicketListItemDto> group)
        {
            var rows = new List<TicketListItemDto>();
            var seen = new HashSet<int>();

            foreach (var source in new[] { mapped, group })
            {
                if (source == null)
                {
                    continue;
                }

                foreach (var row in source)
                {
                    if (row == null || !seen.Add(row.Id))
                    {
                        continue;
                    }

                    rows.Add(row);
                }
            }

            return rows
                .OrderBy(t => t.PrioritySortOrder)
                .ThenByDescending(t => t.CreatedOn)
                .ThenByDescending(t => t.Id)
                .ToList();
        }

        private void BindFilterLookups()
        {
            var service = new TicketListService();
            BindDropDown(ddlFilterStatus, service.GetActiveStatuses(), "Name", "Id", "All Statuses");
            BindDropDown(ddlFilterRequestType, service.GetActiveRequestTypes(), "Name", "Id", "All Request Types");
            BindDropDown(ddlFilterPriority, service.GetActivePriorities(), "Name", "Id", "All Priorities");
            BindDropDown(ddlFilterBranch, service.GetBranches(), "Name", "Id", "All Branches");
        }

        private static void BindDropDown(
            DropDownList dropdown,
            object dataSource,
            string textField,
            string valueField,
            string placeholder)
        {
            dropdown.Items.Clear();
            dropdown.AppendDataBoundItems = true;
            dropdown.Items.Add(new ListItem(placeholder, string.Empty));
            dropdown.DataSource = dataSource;
            dropdown.DataTextField = textField;
            dropdown.DataValueField = valueField;
            dropdown.DataBind();
        }

        private void ClearMessage()
        {
            lblMessage.Text = string.Empty;
        }

        private void ShowMessage(string message, bool success)
        {
            lblMessage.Text = System.Web.HttpUtility.HtmlEncode(message);
            lblMessage.ForeColor = success ? Color.Green : Color.Red;
        }

        private string CurrentSortExpression()
        {
            return ViewState[VS_SORT] as string;
        }

        private bool CurrentSortDescending()
        {
            return ViewState[VS_SORT_DESC] is bool && (bool)ViewState[VS_SORT_DESC];
        }
    }
}
