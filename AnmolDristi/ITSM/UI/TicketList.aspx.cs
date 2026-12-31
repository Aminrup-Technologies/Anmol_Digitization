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
//       UI visibility is cosmetic only.
// Why:  Hidden tabs must not be invocable via crafted postback.
//       The security boundary is the authorization check inside BindQueue,
//       not the HTML/server-control visibility.
// When: 2026-12-01
// What: AUTH-1 — Approvals tab when ITSM.Approval.View OR company-scoped
//       pending ApproverCode rows (ApprovalQueueVisibilityRules). Queue
//       contents stay GetApprovalQueue (own pending only).
// Why: Mapped L1 could approve by id but could not discover the tab.
// When: 2026-12-08 (Decision B)
// What: My Queue is always available; BindQueue still calls only
//       GetAgentQueue (assigned-to-me). All Open still requires
//       ITSM.Queue.View. Default view stays MyTickets when the actor lacks
//       Queue.View so requesters are not redirected into an empty agent view.
// Why: Assignees must discover their own tickets without general queue access.
// When: 2026-12-08 (Gate 1 review / M-3)
// What: My Queue actor identity is Session["WORKMAN"] only. BindQueue never
//       reads an actor code from query string, form fields, or filter
//       AssigneeCode. The BLL trusts the Session-derived actorCode and cannot
//       independently authenticate without System.Web.
// When: 2026-12-31
// What: Request Type, Priority, and Branch are multi-select lists with
//       Select All and Clear All. Empty means All. Unenrolled branch ids
//       are dropped. BindQueue remains the authorization chokepoint.
// When: 2026-12-31
// What: Authorized views are tabs with per-view counts. Branch filter
//       lists only active enrolled company branches; a posted branch that
//       is not enrolled is ignored. BindQueue remains the authorization
//       chokepoint for view selection.
// When: 2026-12-23
// What: Lifecycle stage tabs with per-stage counts in TicketWorkflow order;
//       view choice moved to a counted selector. Stage selection
//       sets StatusId via TicketLifecycleStages; BindQueue remains the
//       single authorization chokepoint.
// When: 2026-12-23
// What: "72 Hours Closure (Manual)" runs TicketClosureService for the
//       actor's company. Shown and re-checked on ITSM.Closure.Manage.
// ========================================================================

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Web.UI.HtmlControls;
using System.Web.UI.WebControls;
using AnmolDristi.ITSM.BLL;

namespace AnmolDristi.ITSM.UI
{
    public partial class TicketList : BasePage
    {
        private bool? _showCrDraftsLink;
        private bool _branchFilterRefused;

        /// <summary>
        /// True for a Company IT Team member or the Global IT Head once the CR draft
        /// tables exist. Never lets a draft lookup problem break the queue.
        /// </summary>
        protected bool ShowCrDraftsLink
        {
            get
            {
                if (!_showCrDraftsLink.HasValue)
                {
                    try
                    {
                        var drafts = new AnmolDristi.ITSM.BLL.CrDraftService();
                        _showCrDraftsLink = drafts.IsInstalled()
                            && drafts.EligibilityBlock(Convert.ToString(Session["WORKMAN"])) == null;
                    }
                    catch (Exception)
                    {
                        _showCrDraftsLink = false;
                    }
                }

                return _showCrDraftsLink.Value;
            }
        }

        private const string VS_ACTIVE_TAB = "_activeTab";
        private const string VS_ACTIVE_STAGE = "_activeStage";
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

            btnRunClosure.Visible = HasPermission(TicketClosureService.ManualRunPermission);

            if (!IsPostBack)
            {
                bool canAllOpen = TicketListAccessRules.AllowAllOpenQueueTab(
                    HasPermission("ITSM.Queue.View"));
                string defaultView = GetDefaultTab(canAllOpen);
                SetActiveTab(defaultView);
                SetActiveStage(TicketLifecycleStages.AllStageKey);
                try
                {
                    BindFilterLookups();
                }
                catch (Exception)
                {
                    ShowMessage("The ticket queue could not be loaded.", false);
                    BindViewTabs(defaultView, new TicketListTabCounts(), canAllOpen, false);
                    return;
                }

                BindQueue();
            }
        }

        /// <summary>
        /// Returns the default view based on what is authorized.
        /// Agents with Queue.View land on My Queue; others keep My Tickets
        /// (Decision B does not force requesters into the assignment view).
        /// </summary>
        private static string GetDefaultTab(bool canAllOpen)
        {
            if (canAllOpen && TicketListAccessRules.AllowMyAssignedQueueTab())
            {
                return TicketLifecycleStages.ViewMyQueue;
            }

            return TicketLifecycleStages.ViewMyTickets;
        }

        protected void rptViews_ItemDataBound(object sender, RepeaterItemEventArgs e)
        {
            if (e.Item.ItemType != ListItemType.Item
                && e.Item.ItemType != ListItemType.AlternatingItem)
            {
                return;
            }

            var view = e.Item.DataItem as TicketQueueViewOption;
            if (view == null)
            {
                return;
            }

            var activeView = GetActiveTab();
            var isSelected = string.Equals(view.ViewKey, activeView, StringComparison.Ordinal);

            var liView = e.Item.FindControl("liView") as HtmlGenericControl;
            if (liView != null)
            {
                liView.Attributes["class"] = isSelected ? "view-item is-on" : "view-item";
            }

            var lnkView = e.Item.FindControl("lnkView") as LinkButton;
            if (lnkView != null)
            {
                lnkView.Text = view.Label;
                lnkView.CommandArgument = view.ViewKey;
                lnkView.CssClass = "view-tab-link";
                lnkView.Attributes["aria-selected"] = isSelected ? "true" : "false";
                lnkView.ToolTip = view.DisplayText;
            }

            var litViewCount = e.Item.FindControl("litViewCount") as Literal;
            if (litViewCount != null)
            {
                litViewCount.Text = view.Count.ToString();
            }
        }

        protected void rptViews_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            if (!string.Equals(e.CommandName, "SelectView", StringComparison.Ordinal))
            {
                return;
            }

            SetActiveTab(Convert.ToString(e.CommandArgument));
            gvTickets.PageIndex = 0;
            BindQueue();
        }

        protected void rptStages_ItemDataBound(object sender, RepeaterItemEventArgs e)
        {
            if (e.Item.ItemType != ListItemType.Item
                && e.Item.ItemType != ListItemType.AlternatingItem)
            {
                return;
            }

            var stage = e.Item.DataItem as TicketStageTabItem;
            if (stage == null)
            {
                return;
            }

            var phSep = e.Item.FindControl("phSep") as PlaceHolder;
            var liSep = e.Item.FindControl("liSep") as HtmlGenericControl;
            if (phSep != null)
            {
                phSep.Visible = stage.HasSeparator;
            }

            if (liSep != null && stage.HasSeparator)
            {
                liSep.Attributes["class"] = stage.SeparatorCssClass;
                liSep.InnerText = stage.SeparatorText;
            }

            var liStage = e.Item.FindControl("liStage") as HtmlGenericControl;
            if (liStage != null)
            {
                liStage.Attributes["class"] = stage.ItemCssClass;
            }

            var lnkStage = e.Item.FindControl("lnkStage") as LinkButton;
            if (lnkStage != null)
            {
                lnkStage.Text = stage.Label;
                lnkStage.CommandArgument = stage.StageKey;
                lnkStage.Enabled = stage.IsApplicable;
                lnkStage.ToolTip = stage.ToolTip;
                lnkStage.CssClass = "stage-tab-link";
                lnkStage.Attributes["aria-selected"] = stage.IsSelected ? "true" : "false";
            }

            var litStageCount = e.Item.FindControl("litStageCount") as Literal;
            if (litStageCount != null)
            {
                litStageCount.Text = stage.CountDisplay;
            }
        }

        protected void rptStages_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            if (!string.Equals(e.CommandName, "SelectStage", StringComparison.Ordinal))
            {
                return;
            }

            SetActiveStage(Convert.ToString(e.CommandArgument));
            gvTickets.PageIndex = 0;
            BindQueue();
        }

        protected void Filter_Changed(object sender, EventArgs e)
        {
            gvTickets.PageIndex = 0;
            BindQueue();
        }

        protected void btnSearch_Click(object sender, EventArgs e)
        {
            gvTickets.PageIndex = 0;
            BindQueue();
        }

        protected void btnClearFilter_Click(object sender, EventArgs e)
        {
            ddlFilterRequestType.ClearSelection();
            ddlFilterPriority.ClearSelection();
            ddlFilterBranch.ClearSelection();
            txtSearch.Text = string.Empty;
            SetActiveStage(TicketLifecycleStages.AllStageKey);
            gvTickets.PageIndex = 0;
            BindQueue();
        }

        protected void btnRunClosure_Click(object sender, EventArgs e)
        {
            ClearMessage();
            if (!HasPermission(TicketClosureService.ManualRunPermission))
            {
                ShowDialog("Not allowed", "Only the ITSM Admin can run the 72-hour closure.", "danger");
                BindQueue();
                return;
            }

            var actorCode = Convert.ToString(Session["WORKMAN"]).Trim();
            var companyId = ItsmTenantContext.ResolveCompanyId(actorCode);
            if (companyId <= 0)
            {
                ShowDialog("72 Hours Closure", "Your company could not be resolved, so no ticket was closed.", "danger");
                BindQueue();
                return;
            }

            TicketClosureBatchResult result;
            try
            {
                result = new TicketClosureService().CloseExpiredForCompany(
                    DateTime.Now,
                    actorCode,
                    companyId,
                    TicketClosureService.DefaultTake,
                    TicketClosureService.ManualRunMaxRounds);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError(
                    "ITSM manual 72-hour closure failed (" + ex.GetType().Name + ").");
                ShowDialog("72 Hours Closure", "The closure run failed. No further tickets were closed.", "danger");
                BindQueue();
                return;
            }

            ShowDialog("72 Hours Closure", ClosureSummary(result), result.Failed > 0 ? "warning" : "success");
            gvTickets.PageIndex = 0;
            BindQueue();
        }

        private static string ClosureSummary(TicketClosureBatchResult result)
        {
            if (result.Closed == 0 && result.Failed == 0 && result.Skipped == 0)
            {
                return "No Resolved ticket is past its 72-hour window. Nothing was closed.";
            }

            var lines = new List<string>
            {
                "Closed: " + result.Closed,
                "Skipped: " + result.Skipped,
                "Failed: " + result.Failed
            };

            var failedIds = result.Rows
                .Where(r => r.Outcome == AutoCloseRules.OutcomeFailed && r.TicketId > 0)
                .Select(r => "#" + r.TicketId + " " + r.Reason)
                .Take(10)
                .ToList();
            if (failedIds.Count > 0)
            {
                lines.Add("Failed tickets (id, reason): " + string.Join(", ", failedIds));
            }

            if (result.CapStoppedEarly)
            {
                lines.Add("More due tickets remain. Run the closure again.");
            }

            return string.Join("\n", lines);
        }

        private void ShowDialog(string title, string message, string tone)
        {
            var script = "if (window.ItsmDialog) { ItsmDialog.alert({ title: '"
                + System.Web.HttpUtility.JavaScriptStringEncode(title)
                + "', message: '"
                + System.Web.HttpUtility.JavaScriptStringEncode(message)
                + "', tone: '"
                + System.Web.HttpUtility.JavaScriptStringEncode(tone)
                + "' }); }";
            ClientScript.RegisterStartupScript(GetType(), "ItsmListDialog", script, true);
        }

        protected void btnRefreshList_Click(object sender, EventArgs e)
        {
            // Reload the list and the stage/view counts from the database.
            // View, stage, filters and grid page are all kept as they are.
            ClearMessage();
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

            if (e.Row.RowType == DataControlRowType.Header)
            {
                // Mark every sortable column so the header shows the sort icon.
                for (var i = 0; i < gvTickets.Columns.Count && i < e.Row.Cells.Count; i++)
                {
                    if (string.IsNullOrEmpty(gvTickets.Columns[i].SortExpression))
                    {
                        continue;
                    }

                    var headerCss = e.Row.Cells[i].CssClass ?? string.Empty;
                    e.Row.Cells[i].CssClass = (headerCss + " sortable").Trim();
                }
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

                if (e.Row.RowType == DataControlRowType.Header)
                {
                    // Direction is drawn by CSS (th.sort-asc / th.sort-desc), replacing the old text arrow.
                    e.Row.Cells[i].CssClass =
                        (e.Row.Cells[i].CssClass + (CurrentSortDescending() ? " sort-desc" : " sort-asc")).Trim();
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
        }

        private string GetActiveTab()
        {
            return ViewState[VS_ACTIVE_TAB] as string ?? TicketLifecycleStages.ViewMyQueue;
        }

        private void SetActiveStage(string stageKey)
        {
            ViewState[VS_ACTIVE_STAGE] = string.IsNullOrWhiteSpace(stageKey)
                ? TicketLifecycleStages.AllStageKey
                : stageKey;
        }

        private string GetActiveStage()
        {
            return ViewState[VS_ACTIVE_STAGE] as string ?? TicketLifecycleStages.AllStageKey;
        }

        /// <summary>
        /// Returns whether the current user is authorized to operate on
        /// the given view. This is the SERVER-SIDE SECURITY BOUNDARY.
        /// View tabs are cosmetic only; this method is the authority.
        /// </summary>
        private static bool IsTabAuthorized(string tab, bool canAllOpen, bool canApprovals)
        {
            switch (tab)
            {
                case TicketLifecycleStages.ViewMyQueue:
                    // Decision B: always authorized; GetAgentQueue scopes to
                    // the actor's own AssigneeCode (no general queue widen).
                    return TicketListAccessRules.AllowMyAssignedQueueTab();
                case TicketLifecycleStages.ViewAllOpen:
                    return canAllOpen;
                case TicketLifecycleStages.ViewApprovals:
                    return canApprovals;
                case TicketLifecycleStages.ViewUnassigned:
                case TicketLifecycleStages.ViewMyTickets:
                case TicketLifecycleStages.ViewClosed:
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

        private TicketListFilter BuildBaseFilter()
        {
            var filter = new TicketListFilter();

            filter.RequestTypeIds = SelectedIds(ddlFilterRequestType);
            filter.PriorityIds = SelectedIds(ddlFilterPriority);
            filter.BranchIds = EnrolledSelectedBranchIds();

            if (!string.IsNullOrWhiteSpace(txtSearch.Text))
            {
                filter.SearchText = txtSearch.Text.Trim();
            }

            return filter;
        }

        private static TicketListFilter CloneFilter(TicketListFilter source, int? statusId)
        {
            var copy = new TicketListFilter();
            if (source != null)
            {
                copy.RequestTypeId = source.RequestTypeId;
                copy.RequestTypeIds = source.RequestTypeIds;
                copy.PriorityId = source.PriorityId;
                copy.PriorityIds = source.PriorityIds;
                copy.BranchId = source.BranchId;
                copy.BranchIds = source.BranchIds;
                copy.SearchText = source.SearchText;
            }

            copy.StatusId = statusId;
            return copy;
        }

        /// <summary>
        /// Single chokepoint for all queue operations. Authorizes the
        /// active view BEFORE calling any service method. If unauthorized,
        /// falls back to an authorized view — no service call is made.
        /// Every postback handler (view, stage, filter, search, pagination,
        /// sorting) routes through this method.
        /// </summary>
        private void BindQueue()
        {
            ClearMessage();
            _branchFilterRefused = false;

            bool canAllOpen = TicketListAccessRules.AllowAllOpenQueueTab(
                HasPermission("ITSM.Queue.View"));
            bool canApprovals = false;

            try
            {
                BindBranchFilter();
                canApprovals = CanAccessApprovalsTab();
            }
            catch (Exception)
            {
                ShowMessage("The ticket queue could not be loaded.", false);
                if (rptViews.Items.Count == 0)
                {
                    BindViewTabs(GetActiveTab(), new TicketListTabCounts(), canAllOpen, false);
                }

                return;
            }

            var tab = GetActiveTab();

            // ── Server-side authorization gate ──────────────────────
            // This is the security boundary. View tabs are cosmetic.
            // A crafted postback cannot invoke an unauthorized service
            // call because this check executes before any BLL method.
            if (!IsTabAuthorized(tab, canAllOpen, canApprovals))
            {
                string fallback = GetDefaultTab(canAllOpen);
                SetActiveTab(fallback);
                tab = fallback;
                ShowMessage(
                    "You do not have access to that queue. Showing authorized view.",
                    false);
            }
            else if (_branchFilterRefused)
            {
                ShowMessage(
                    "A selected branch is not an active enrolled branch for your company and was ignored.",
                    false);
            }

            try
            {
                // Established auth boundary for ITSM pages: Session WORKMAN.
                // Do not substitute query-string / form employee codes here.
                var workman = Session["WORKMAN"].ToString();
                var baseFilter = BuildBaseFilter();
                var service = new TicketListService();
                var statusCatalog = service.GetActiveStatusCatalog();
                var selection = TicketLifecycleStages.ResolveSelection(
                    GetActiveStage(),
                    tab,
                    statusCatalog);
                SetActiveStage(selection.StageKey);

                List<TicketListItemDto> rows;
                TicketListTabCounts counts;
                Dictionary<int, int> stageCounts;

                switch (tab)
                {
                    case TicketLifecycleStages.ViewUnassigned:
                        var allUnassigned = MergeUnassignedQueues(
                            service.GetMappedUnassignedQueue(workman, CloneFilter(baseFilter, null)),
                            service.GetGroupUnassignedQueue(workman, CloneFilter(baseFilter, null)));
                        stageCounts = TicketLifecycleStages.TallyStatusIds(
                            allUnassigned.Select(r => r.StatusId));
                        rows = selection.StatusId.HasValue
                            ? allUnassigned.Where(r => r.StatusId == selection.StatusId.Value).ToList()
                            : allUnassigned;
                        counts = service.CountVisibleTabs(
                            workman,
                            CloneFilter(baseFilter, null),
                            canAllOpen,
                            canApprovals,
                            false);
                        counts.Unassigned = allUnassigned.Count;
                        break;

                    case TicketLifecycleStages.ViewApprovals:
                        var allApprovals = service.GetApprovalQueue(
                            workman,
                            CloneFilter(baseFilter, null));
                        stageCounts = TicketLifecycleStages.TallyStatusIds(
                            allApprovals.Select(r => r.StatusId));
                        rows = selection.StatusId.HasValue
                            ? allApprovals.Where(r => r.StatusId == selection.StatusId.Value).ToList()
                            : allApprovals;
                        counts = service.CountVisibleTabs(
                            workman,
                            CloneFilter(baseFilter, null),
                            canAllOpen,
                            false,
                            true);
                        counts.Approvals = allApprovals.Count;
                        break;

                    case TicketLifecycleStages.ViewMyQueue:
                        // M-3: actor = Session WORKMAN only; BuildBaseFilter
                        // never sets AssigneeCode. BLL still rejects a
                        // mismatched AssigneeCode if a future caller invents one.
                        rows = service.GetAgentQueue(
                            workman,
                            CloneFilter(baseFilter, selection.StatusId));
                        counts = service.CountVisibleTabs(
                            workman,
                            CloneFilter(baseFilter, null),
                            canAllOpen,
                            canApprovals,
                            true);
                        stageCounts = ResolveSqlStageCounts(
                            service, workman, tab, baseFilter, selection.StatusId, rows, counts);
                        break;

                    case TicketLifecycleStages.ViewAllOpen:
                        rows = service.GetOpenQueue(
                            workman,
                            CloneFilter(baseFilter, selection.StatusId));
                        counts = service.CountVisibleTabs(
                            workman,
                            CloneFilter(baseFilter, null),
                            canAllOpen,
                            canApprovals,
                            true);
                        stageCounts = ResolveSqlStageCounts(
                            service, workman, tab, baseFilter, selection.StatusId, rows, counts);
                        break;

                    case TicketLifecycleStages.ViewClosed:
                        rows = service.GetInvolvedClosedTickets(
                            workman,
                            CloneFilter(baseFilter, selection.StatusId));
                        counts = service.CountVisibleTabs(
                            workman,
                            CloneFilter(baseFilter, null),
                            canAllOpen,
                            canApprovals,
                            true);
                        stageCounts = ResolveSqlStageCounts(
                            service, workman, tab, baseFilter, selection.StatusId, rows, counts);
                        break;

                    case TicketLifecycleStages.ViewMyTickets:
                    default:
                        tab = TicketLifecycleStages.ViewMyTickets;
                        SetActiveTab(tab);
                        rows = service.GetMyTickets(
                            workman,
                            CloneFilter(baseFilter, selection.StatusId));
                        counts = service.CountVisibleTabs(
                            workman,
                            CloneFilter(baseFilter, null),
                            canAllOpen,
                            canApprovals,
                            true);
                        stageCounts = ResolveSqlStageCounts(
                            service, workman, tab, baseFilter, selection.StatusId, rows, counts);
                        break;
                }

                gvTickets.DataSource = TicketListSort.Apply(
                    rows,
                    CurrentSortExpression(),
                    CurrentSortDescending());
                gvTickets.DataBind();

                var shown = rows == null ? 0 : rows.Count;
                lblTicketCount.Text = shown + " ticket(s)";

                BindViewTabs(tab, counts, canAllOpen, canApprovals);

                var viewTotal = GetViewCount(counts, tab);
                rptStages.DataSource = TicketLifecycleStages.BuildStageTabs(
                    statusCatalog,
                    tab,
                    stageCounts,
                    viewTotal,
                    selection.StageKey);
                rptStages.DataBind();

                if (litQueueHeading != null)
                {
                    litQueueHeading.Text = System.Web.HttpUtility.HtmlEncode(
                        TicketLifecycleStages.ViewDisplayName(tab) + " \u00B7 " + selection.HeadingSuffix);
                }

                if (queueGridSection != null)
                {
                    queueGridSection.Attributes["class"] =
                        "queue-section queue-section-grid stage-border-" + selection.CssSlug;
                }
            }
            catch (Exception)
            {
                ShowMessage("The ticket queue could not be loaded.", false);
                if (rptViews.Items.Count == 0)
                {
                    BindViewTabs(tab, new TicketListTabCounts(), canAllOpen, canApprovals);
                }
            }
        }

        private static Dictionary<int, int> ResolveSqlStageCounts(
            TicketListService service,
            string workman,
            string viewKey,
            TicketListFilter baseFilter,
            int? selectedStatusId,
            List<TicketListItemDto> loadedRows,
            TicketListTabCounts counts)
        {
            if (!selectedStatusId.HasValue)
            {
                var allShown = loadedRows == null ? 0 : loadedRows.Count;
                ApplyShownCount(counts, viewKey, allShown);
                return TicketLifecycleStages.TallyStatusIds(
                    loadedRows == null
                        ? Enumerable.Empty<int>()
                        : loadedRows.Select(r => r.StatusId));
            }

            return service.GetViewStatusCounts(
                workman,
                viewKey,
                CloneFilter(baseFilter, null));
        }

        private void BindViewTabs(
            string activeView,
            TicketListTabCounts counts,
            bool canAllOpen,
            bool canApprovals)
        {
            var safeCounts = counts ?? new TicketListTabCounts();
            var options = TicketLifecycleStages.BuildAuthorizedViews(
                safeCounts.MyQueue,
                safeCounts.Unassigned,
                safeCounts.AllOpen,
                safeCounts.MyTickets,
                safeCounts.Closed,
                safeCounts.Approvals,
                canAllOpen,
                canApprovals);

            if (!string.IsNullOrWhiteSpace(activeView))
            {
                SetActiveTab(activeView);
            }

            rptViews.DataSource = options;
            rptViews.DataBind();
        }

        private static int GetViewCount(TicketListTabCounts counts, string tab)
        {
            if (counts == null)
            {
                return 0;
            }

            switch (tab)
            {
                case TicketLifecycleStages.ViewMyQueue:
                    return counts.MyQueue;
                case TicketLifecycleStages.ViewUnassigned:
                    return counts.Unassigned;
                case TicketLifecycleStages.ViewAllOpen:
                    return counts.AllOpen;
                case TicketLifecycleStages.ViewClosed:
                    return counts.Closed;
                case TicketLifecycleStages.ViewApprovals:
                    return counts.Approvals;
                default:
                    return counts.MyTickets;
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
                case TicketLifecycleStages.ViewMyQueue:
                    counts.MyQueue = shown;
                    break;
                case TicketLifecycleStages.ViewUnassigned:
                    counts.Unassigned = shown;
                    break;
                case TicketLifecycleStages.ViewAllOpen:
                    counts.AllOpen = shown;
                    break;
                case TicketLifecycleStages.ViewClosed:
                    counts.Closed = shown;
                    break;
                case TicketLifecycleStages.ViewApprovals:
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
            BindLookup(ddlFilterRequestType, service.GetActiveRequestTypes());
            BindLookup(ddlFilterPriority, service.GetActivePriorities());
            BindBranchFilter();
        }

        /// <summary>
        /// Branch options are active enrolled company branches only.
        /// Company is resolved from Session WORKMAN. Selected ids that are
        /// no longer enrolled are dropped and flagged for BindQueue.
        /// </summary>
        private void BindBranchFilter()
        {
            var selected = SelectedIds(ddlFilterBranch);
            var workman = Convert.ToString(Session["WORKMAN"]);
            var companyId = ItsmTenantContext.ResolveCompanyId(workman);
            var service = new TicketListService();
            BindLookup(ddlFilterBranch, service.GetBranches(companyId));
            SelectIds(ddlFilterBranch, selected);

            if (selected.Count > 0 && SelectedIds(ddlFilterBranch).Count != selected.Count)
            {
                _branchFilterRefused = true;
            }
        }

        private List<int> EnrolledSelectedBranchIds()
        {
            var selected = SelectedIds(ddlFilterBranch);
            var enrolled = new HashSet<int>();
            var workman = Convert.ToString(Session["WORKMAN"]);
            var companyId = ItsmTenantContext.ResolveCompanyId(workman);
            var branches = new TicketListService().GetBranches(companyId);
            for (var i = 0; i < branches.Count; i++)
            {
                enrolled.Add(branches[i].Id);
            }

            var kept = new List<int>();
            for (var i = 0; i < selected.Count; i++)
            {
                if (enrolled.Contains(selected[i]))
                {
                    kept.Add(selected[i]);
                }
                else
                {
                    _branchFilterRefused = true;
                }
            }

            return kept;
        }

        private static void BindLookup(ListBox list, List<LookupItemDto> items)
        {
            var selected = SelectedIds(list);
            list.Items.Clear();
            if (items != null)
            {
                for (var i = 0; i < items.Count; i++)
                {
                    var item = items[i];
                    if (item == null)
                    {
                        continue;
                    }

                    list.Items.Add(new ListItem(item.Name, item.Id.ToString()));
                }
            }

            SelectIds(list, selected);
        }

        private static List<int> SelectedIds(ListBox list)
        {
            var ids = new List<int>();
            if (list == null)
            {
                return ids;
            }

            foreach (ListItem item in list.Items)
            {
                if (item == null || !item.Selected)
                {
                    continue;
                }

                int id;
                if (int.TryParse(item.Value, out id) && id > 0 && !ids.Contains(id))
                {
                    ids.Add(id);
                }
            }

            return ids;
        }

        private static void SelectIds(ListBox list, List<int> ids)
        {
            var wanted = new HashSet<int>();
            if (ids != null)
            {
                for (var i = 0; i < ids.Count; i++)
                {
                    if (ids[i] > 0)
                    {
                        wanted.Add(ids[i]);
                    }
                }
            }

            foreach (ListItem item in list.Items)
            {
                int id;
                item.Selected = int.TryParse(item.Value, out id) && wanted.Contains(id);
            }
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
