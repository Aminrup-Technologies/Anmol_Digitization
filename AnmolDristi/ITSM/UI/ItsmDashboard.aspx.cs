// ========================================================================
// When: 2026-12-29
// What: Session gate WORKMAN+USERID+BRANCH. Actor is Session WORKMAN only.
//       Scope, period, and selected agent are re-checked in TicketDashboardService.
// Why: Query-string actor or scope must not widen access. Company ops tiles
//      render only when the BLL reports Queue.View.
// ========================================================================

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Web;
using System.Web.UI.WebControls;
using AnmolDristi.ITSM.BLL;

namespace AnmolDristi.ITSM.UI
{
    public partial class ItsmDashboard : BasePage
    {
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
                BindDashboard(true);
            }
        }

        protected void btnApply_Click(object sender, EventArgs e)
        {
            hfSelectedAgent.Value = string.Empty;
            hfShowAllAttention.Value = string.Empty;
            ViewState.Remove("AppliedFilters");
            BindDashboard(false);
        }

        protected void btnReset_Click(object sender, EventArgs e)
        {
            hfSelectedAgent.Value = string.Empty;
            hfShowAllAttention.Value = string.Empty;
            hfSnapshotRequest.Value = string.Empty;
            ViewState.Remove("AppliedFilters");
            ViewState.Remove("SnapshotMetric");
            ViewState.Remove("SnapshotPage");
            foreach (var list in FilterLists())
            {
                list.Items.Clear();
            }

            BindDashboard(true);
        }

        protected void lnkSelectSnapshot_Click(object sender, EventArgs e)
        {
            hfActiveTab.Value = DashboardTabRules.Overview;
            var requested = DashboardSnapshotRules.Resolve(
                hfSnapshotRequest.Value,
                DashboardAccessRules.CanViewCompanyOps(HasPermission(DashboardAccessRules.PermissionQueueView)));
            hfSnapshotRequest.Value = string.Empty;
            ViewState["SnapshotMetric"] = requested == (string)ViewState["SnapshotMetric"] ? null : requested;
            ViewState["SnapshotPage"] = 0;
            BindDashboard(false, true);
        }

        protected void lnkClearSnapshot_Click(object sender, EventArgs e)
        {
            ViewState["SnapshotMetric"] = null;
            ViewState["SnapshotPage"] = 0;
            BindDashboard(false, true);
        }

        protected void lnkSnapshotPage_Command(object sender, CommandEventArgs e)
        {
            var page = ViewState["SnapshotPage"] as int? ?? 0;
            var step = string.Equals(Convert.ToString(e.CommandArgument), "next", StringComparison.Ordinal) ? 1 : -1;
            ViewState["SnapshotPage"] = Math.Max(0, page + step);
            BindDashboard(false, true);
        }

        protected void lnkToggleAttention_Click(object sender, EventArgs e)
        {
            hfShowAllAttention.Value = string.Equals(hfShowAllAttention.Value, "1", StringComparison.Ordinal)
                ? string.Empty
                : "1";
            BindDashboard(false);
        }

        protected void gvScorecards_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (!string.Equals(e.CommandName, "SelectAgent", StringComparison.Ordinal))
            {
                return;
            }

            hfSelectedAgent.Value = Convert.ToString(e.CommandArgument);
            hfActiveTab.Value = DashboardTabRules.Agents;
            BindDashboard(false);
        }

        private DashboardQuery BuildQuery(string actor, bool hasDashboardView, bool hasQueueView, bool firstLoad)
        {
            DateTime from;
            DateTime to;
            DateTime? fromValue = TryParseDate(txtPeriodFrom.Text, out from) ? from : (DateTime?)null;
            DateTime? toValue = TryParseDate(txtPeriodTo.Text, out to) ? to : (DateTime?)null;

            return new DashboardQuery
            {
                ActorCode = actor,
                RequestedScope = ddlScope.SelectedValue,
                PeriodFrom = firstLoad ? (DateTime?)null : fromValue,
                PeriodTo = firstLoad ? (DateTime?)null : toValue,
                RequestTypeIds = SelectedIds(ddlRequestType),
                PriorityIds = SelectedIds(ddlPriority),
                BranchIds = SelectedIds(ddlBranch),
                CategoryIds = SelectedIds(ddlCategory),
                SupportGroupIds = SelectedIds(ddlSupportGroup),
                HasDashboardView = hasDashboardView,
                HasQueueView = hasQueueView,
                HasTicketView = HasPermission("ITSM.Ticket.View"),
                SelectedAgentCode = hfSelectedAgent.Value,
                SelectedSnapshotMetric = (string)ViewState["SnapshotMetric"],
                SnapshotPageIndex = ViewState["SnapshotPage"] as int? ?? 0
            };
        }

        protected void lnkExport_Click(object sender, EventArgs e)
        {
            var actor = Convert.ToString(Session["WORKMAN"]);
            var service = new TicketDashboardService();
            var hasDashboardView = HasPermission(DashboardAccessRules.PermissionDashboardView);
            var hasQueueView = HasPermission(DashboardAccessRules.PermissionQueueView);
            if (!service.CanOpenPage(actor, hasDashboardView, hasQueueView))
            {
                BindDashboard(false);
                return;
            }

            if (!(ViewState["AppliedFilters"] is string[]))
            {
                ShowMessage("Apply the filters before exporting.", false);
                return;
            }

            RestoreAppliedFilters();
            var query = BuildQuery(actor, hasDashboardView, hasQueueView, false);
            query.SelectedAgentCode = (string)ViewState["AppliedAgent"];
            query.ForExport = true;

            var generatedAt = DateTime.Now;
            byte[] bytes = null;
            var denied = false;
            try
            {
                var page = service.LoadDashboard(query);
                var sheets = DashboardExportRules.Build(page, query, generatedAt);
                denied = sheets.Count == 0;
                if (!denied)
                {
                    bytes = DashboardExportWorkbook.Write(sheets);
                }
            }
            catch (Exception)
            {
                ShowMessage("The ITSM dashboard could not be exported.", false);
                return;
            }

            if (denied)
            {
                BindDashboard(false);
                return;
            }

            Response.Clear();
            AcknowledgeDownloadToken();
            Response.ContentType = DashboardExportRules.ContentType;
            Response.Cache.SetCacheability(HttpCacheability.Private);
            Response.AddHeader("X-Content-Type-Options", "nosniff");
            Response.AddHeader("Content-Disposition",
                "attachment; filename=\"" + DashboardExportRules.FileName(generatedAt) + "\"");
            Response.BinaryWrite(bytes);
            Response.Flush();
            Response.SuppressContent = true;
            Context.ApplicationInstance.CompleteRequest();
        }

        // Same handshake as TicketDetail: ItsmProcessingOverlay waits for this cookie.
        private void AcknowledgeDownloadToken()
        {
            var token = Request.Form["__itsmDownloadToken"];
            if (string.IsNullOrEmpty(token) || token.Length > 40
                || !token.All(c => (c >= '0' && c <= '9') || (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z')))
            {
                return;
            }

            Response.Cookies.Add(new HttpCookie("itsmDownload", token)
            {
                HttpOnly = false,
                Secure = Request.IsSecureConnection,
                Path = "/"
            });
        }

        private ListControl[] FilterLists()
        {
            return new ListControl[] { ddlScope, ddlRequestType, ddlPriority, ddlBranch, ddlCategory, ddlSupportGroup };
        }

        private ListBox[] MultiFilterLists()
        {
            return new[] { ddlRequestType, ddlPriority, ddlBranch, ddlCategory, ddlSupportGroup };
        }

        // Card, paging, and drill postbacks keep the filters behind the figures on screen.
        private void RestoreAppliedFilters()
        {
            var applied = ViewState["AppliedFilters"] as string[];
            if (applied == null || applied.Length != 8)
            {
                return;
            }

            txtPeriodFrom.Text = applied[0];
            txtPeriodTo.Text = applied[1];
            if (ddlScope.Items.FindByValue(applied[2]) != null)
            {
                ddlScope.SelectedValue = applied[2];
            }

            var lists = MultiFilterLists();
            for (var i = 0; i < lists.Length; i++)
            {
                SelectIds(lists[i], ParseIds(applied[i + 3]));
            }
        }

        private void BindDashboard(bool firstLoad, bool focusGrid = false)
        {
            RestoreAppliedFilters();
            var actor = Convert.ToString(Session["WORKMAN"]);
            var service = new TicketDashboardService();
            var hasDashboardView = HasPermission(DashboardAccessRules.PermissionDashboardView);
            var hasQueueView = HasPermission(DashboardAccessRules.PermissionQueueView);

            if (!service.CanOpenPage(actor, hasDashboardView, hasQueueView))
            {
                ShowMessage("You do not have access to the ITSM dashboard.", false);
                SetCompanyOpsVisible(false);
                SetScopedOpsVisible(false, false, DashboardAccessRules.ScopeSelf);
                pnlAgentTickets.Visible = false;
                gvScorecards.DataSource = null;
                gvScorecards.DataBind();
                gvReviewQueue.DataSource = null;
                gvReviewQueue.DataBind();
                gvReviewReasons.DataSource = null;
                gvReviewReasons.DataBind();
                litReviewCount.Text = "0";
                litAttentionShown.Text = "0";
                lnkToggleAttention.Visible = false;
                BindSnapshotDrill(null);
                BindTabs(false);
                return;
            }

            var query = BuildQuery(actor, hasDashboardView, hasQueueView, firstLoad);

            DashboardPageDto page;
            try
            {
                page = service.LoadDashboard(query);
            }
            catch (Exception)
            {
                ShowMessage("The ITSM dashboard could not be loaded.", false);
                if (firstLoad)
                {
                    BindTabs(false);
                }

                return;
            }

            if (page.AccessDenied)
            {
                ShowMessage(page.DeniedMessage ?? "You do not have access to the ITSM dashboard.", false);
                SetCompanyOpsVisible(false);
                SetScopedOpsVisible(false, false, DashboardAccessRules.ScopeSelf);
                litAttentionShown.Text = "0";
                lnkToggleAttention.Visible = false;
                BindSnapshotDrill(null);
                BindTabs(false);
                return;
            }

            txtPeriodFrom.Text = page.PeriodFrom.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            txtPeriodTo.Text = page.PeriodTo.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            BindScopeList(page);
            if (firstLoad || ddlRequestType.Items.Count == 0)
            {
                BindLookups(page);
            }
            else
            {
                var branchIds = SelectedIds(ddlBranch);
                BindLookup(ddlBranch, page.Branches);
                SelectIds(ddlBranch, branchIds);
            }

            SelectIds(ddlBranch, query.BranchIds);

            if (page.RequestedScopeRefused)
            {
                ShowMessage("That scope is not available. Showing Self.", false);
            }
            else if (page.RequestedBranchRefused)
            {
                ShowMessage(
                    query.BranchIds != null && query.BranchIds.Count > 0
                        ? "A selected branch is not an active enrolled branch for your company and was ignored."
                        : "That branch is not an active enrolled branch for your company. Showing all branches.",
                    false);
            }
            else if (page.EmptyOrgScope)
            {
                ShowMessage(page.EmptyOrgScopeMessage, false);
            }
            else
            {
                lblMessage.Text = string.Empty;
            }

            SetCompanyOpsVisible(page.ShowCompanyOps);
            if (page.ShowCompanyOps)
            {
                BindOps(page);
            }
            else
            {
                hfVolumeByDay.Value = string.Empty;
                hfVolumeByType.Value = string.Empty;
                hfVolumeByPriority.Value = string.Empty;
                hfVolumeByCategory.Value = string.Empty;
                hfVolumeByGroup.Value = string.Empty;
                hfVolumeByBranch.Value = string.Empty;
            }

            SetScopedOpsVisible(page.ShowScopedOps, page.ShowCompanyOps, page.EffectiveScope);
            if (page.ShowScopedOps)
            {
                BindScopedOps(page);
            }
            else
            {
                hfScopedVolumeByCategory.Value = string.Empty;
            }

            ViewState["AppliedFilters"] = new[] { txtPeriodFrom.Text, txtPeriodTo.Text, ddlScope.SelectedValue }
                .Concat(MultiFilterLists().Select(JoinSelectedIds))
                .ToArray();

            var reviewQueue = page.ReviewQueue ?? new List<DashboardReviewTicketDto>();
            BindAttentionQueue(reviewQueue);
            BindSnapshotDrill(page.ShowCompanyOps ? page.SnapshotDrill : null);
            BindTabs(true);
            if (focusGrid)
            {
                ClientScript.RegisterStartupScript(GetType(), "dashFocusGrid", "window.dashFocusGrid = true;", true);
            }

            litScopeHeader.Text = HttpUtility.HtmlEncode(page.ScopeHeader ?? string.Empty);
            BindScopeTotals(page.ScopeTotals);
            gvScorecards.DataSource = page.Scorecards;
            gvScorecards.DataBind();

            var hasAgent = !string.IsNullOrWhiteSpace(page.SelectedAgentCode);
            ViewState["AppliedAgent"] = hasAgent ? page.SelectedAgentCode : null;
            pnlAgentTickets.Visible = hasAgent;
            if (hasAgent)
            {
                litSelectedAgent.Text = HttpUtility.HtmlEncode(
                    (page.SelectedAgentName ?? page.SelectedAgentCode) + " (" + page.SelectedAgentCode + ")");
                var agentTickets = page.SelectedAgentTickets ?? new List<DashboardAgentTicketDto>();
                litAgentTicketCount.Text = agentTickets.Count.ToString(CultureInfo.InvariantCulture);
                gvAgentTicketStatus.DataSource = BuildStatusCounts(agentTickets);
                gvAgentTicketStatus.DataBind();
                gvAgentTickets.DataSource = agentTickets;
                gvAgentTickets.DataBind();
            }
        }

        private const int AttentionPreviewRows = 15;

        private void BindAttentionQueue(List<DashboardReviewTicketDto> reviewQueue)
        {
            reviewQueue = reviewQueue ?? new List<DashboardReviewTicketDto>();
            var showAll = string.Equals(hfShowAllAttention.Value, "1", StringComparison.Ordinal);
            var shown = showAll || reviewQueue.Count <= AttentionPreviewRows
                ? reviewQueue
                : reviewQueue.Take(AttentionPreviewRows).ToList();

            litReviewCount.Text = reviewQueue.Count.ToString(CultureInfo.InvariantCulture);
            litAttentionShown.Text = shown.Count.ToString(CultureInfo.InvariantCulture);
            // Headers must be set before binding; the grid copies them at bind time.
            gvReviewReasons.Columns[0].HeaderText = "Reason";
            gvReviewReasons.Columns[1].HeaderText = "Tickets";
            gvReviewReasons.DataSource = BuildReasonCounts(reviewQueue);
            gvReviewReasons.DataBind();
            gvReviewQueue.DataSource = shown;
            gvReviewQueue.DataBind();

            var canToggle = reviewQueue.Count > AttentionPreviewRows;
            lnkToggleAttention.Visible = canToggle;
            if (canToggle)
            {
                lnkToggleAttention.Text = showAll
                    ? "Show first " + AttentionPreviewRows.ToString(CultureInfo.InvariantCulture) + " tickets"
                    : "Show all " + reviewQueue.Count.ToString(CultureInfo.InvariantCulture) + " tickets";
            }
        }

        private void BindSnapshotDrill(DashboardSnapshotDrillDto drill)
        {
            var active = drill != null;
            ViewState["SnapshotMetric"] = active ? drill.Metric : null;
            ViewState["SnapshotPage"] = active ? drill.PageIndex : 0;
            hfSnapshotSelected.Value = active ? drill.Metric : string.Empty;
            phAttentionDefault.Visible = !active;
            phSnapshotDrill.Visible = active;
            lnkClearSnapshot.Visible = active;
            gvReviewReasons.Visible = !active || drill.TotalCount > 0;
            gvReviewReasons.Columns[0].HeaderText = active ? drill.BreakdownHeader : "Reason";
            gvReviewReasons.Columns[1].HeaderText = active && drill.TotalCount != drill.DistinctTicketCount ? "Timers" : "Tickets";
            litAttentionHeading.Text = "Needs attention";
            if (!active)
            {
                gvSnapshotDrill.DataSource = null;
                gvSnapshotDrill.DataBind();
                return;
            }

            litAttentionHeading.Text = HttpUtility.HtmlEncode(
                DashboardSnapshotRules.Heading(drill.Metric, drill.TotalCount, drill.DistinctTicketCount));
            gvReviewReasons.DataSource = drill.Breakdown;
            gvReviewReasons.DataBind();

            var isSla = drill.Metric == DashboardSnapshotRules.ResolutionSla;
            var columns = DashboardSnapshotRules.Columns(drill.Metric);
            foreach (DataControlField column in gvSnapshotDrill.Columns)
            {
                var bound = column as BoundField;
                if (bound == null)
                {
                    continue;
                }

                bound.Visible = columns.Contains(bound.DataField);
                if (bound.DataField == "SlaState")
                {
                    bound.HeaderText = isSla ? "SLA outcome" : "SLA";
                }
            }

            gvSnapshotDrill.EmptyDataText = "No tickets match " + drill.Label + " for the current filters.";
            gvSnapshotDrill.DataSource = drill.Rows;
            gvSnapshotDrill.DataBind();

            var first = drill.PageIndex * DashboardSnapshotRules.PageSize + 1;
            var last = first + drill.Rows.Count - 1;
            litSnapshotRange.Text = drill.TotalCount == 0
                ? string.Empty
                : string.Format(CultureInfo.InvariantCulture, "Showing {0}-{1} of {2}. Page {3} of {4}.",
                    first, last, drill.TotalCount, drill.PageIndex + 1, drill.PageCount);
            lnkSnapshotPrev.Visible = drill.PageIndex > 0;
            lnkSnapshotNext.Visible = drill.PageIndex < drill.PageCount - 1;
        }

        private void BindTabs(bool loaded)
        {
            var tabs = DashboardTabRules.AvailableTabs(
                loaded,
                pnlOpsMore.Visible || pnlScopedMore.Visible,
                pnlOpsTrend.Visible || pnlOpsBreakdown.Visible || pnlScopedBreakdown.Visible);
            var active = DashboardTabRules.ResolveTab(hfActiveTab.Value, tabs);
            hfActiveTab.Value = active ?? string.Empty;
            var html = new StringBuilder();
            foreach (var tab in tabs)
            {
                var selected = tab == active;
                html.AppendFormat(CultureInfo.InvariantCulture,
                    "<button type=\"button\" role=\"tab\" class=\"dash-tab\" id=\"dash-tab-{0}\" data-tab=\"{0}\" aria-controls=\"dash-panel-{0}\" aria-selected=\"{1}\" tabindex=\"{2}\">{3}</button>",
                    tab, selected ? "true" : "false", selected ? "0" : "-1",
                    HttpUtility.HtmlEncode(DashboardTabRules.Label(tab, pnlOps.Visible)));
            }

            litTabs.Text = html.ToString();
            lnkExport.Visible = loaded;
            phPrint.Visible = loaded;
        }

        private void SetCompanyOpsVisible(bool visible)
        {
            pnlOps.Visible = visible;
            pnlOpsMore.Visible = visible;
            pnlOpsTrend.Visible = visible;
            pnlOpsBreakdown.Visible = visible;
        }

        private void SetScopedOpsVisible(bool visible, bool companyVisible, string effectiveScope)
        {
            var showScopedSnapshot = DashboardExportRules.IncludeScopedSnapshot(visible, companyVisible, effectiveScope);
            pnlScopedOps.Visible = showScopedSnapshot;
            pnlScopedMore.Visible = showScopedSnapshot;
            pnlScopedBreakdown.Visible = visible;
        }

        private void BindScopeList(DashboardPageDto page)
        {
            var selected = page.EffectiveScope ?? DashboardAccessRules.ScopeSelf;
            ddlScope.Items.Clear();
            foreach (var scope in page.AllowedScopes)
            {
                ddlScope.Items.Add(new ListItem(scope, scope));
            }

            if (ddlScope.Items.FindByValue(selected) != null)
            {
                ddlScope.SelectedValue = selected;
            }
        }

        private void BindLookups(DashboardPageDto page)
        {
            BindLookup(ddlRequestType, page.RequestTypes);
            BindLookup(ddlPriority, page.Priorities);
            BindLookup(ddlBranch, page.Branches);
            BindLookup(ddlCategory, page.Categories);
            BindLookup(ddlSupportGroup, page.SupportGroups);
        }

        private static void BindLookup(ListBox list, System.Collections.Generic.List<LookupItemDto> items)
        {
            var selected = SelectedIds(list);
            list.Items.Clear();
            if (items != null)
            {
                foreach (var item in items)
                {
                    if (item == null || !DashboardMetricRules.HasNamedLookupLabel(item.Name))
                    {
                        continue;
                    }

                    list.Items.Add(new ListItem(item.Name.Trim(), item.Id.ToString(CultureInfo.InvariantCulture)));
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

                var id = ParseOptionalId(item.Value);
                if (id.HasValue)
                {
                    ids.Add(id.Value);
                }
            }

            return DashboardMetricRules.NormalizeFilterIds(ids);
        }

        private static void SelectIds(ListBox list, IEnumerable<int> ids)
        {
            var wanted = new HashSet<int>(DashboardMetricRules.NormalizeFilterIds(ids));
            foreach (ListItem item in list.Items)
            {
                var id = ParseOptionalId(item.Value);
                item.Selected = id.HasValue && wanted.Contains(id.Value);
            }
        }

        private static List<int> ParseIds(string text)
        {
            var ids = new List<int>();
            if (string.IsNullOrWhiteSpace(text))
            {
                return ids;
            }

            foreach (var part in text.Split(','))
            {
                var id = ParseOptionalId(part);
                if (id.HasValue)
                {
                    ids.Add(id.Value);
                }
            }

            return DashboardMetricRules.NormalizeFilterIds(ids);
        }

        private static string JoinSelectedIds(ListBox list)
        {
            return string.Join(",", SelectedIds(list).Select(id => id.ToString(CultureInfo.InvariantCulture)));
        }

        private void BindOps(DashboardPageDto page)
        {
            var tiles = page.OpsTiles ?? new DashboardOpsTilesDto();
            litOpen.Text = tiles.OpenCount.ToString(CultureInfo.InvariantCulture);
            litUnassigned.Text = tiles.UnassignedCount.ToString(CultureInfo.InvariantCulture);
            litPendingApproval.Text = tiles.PendingApprovalCount.ToString(CultureInfo.InvariantCulture);
            litInProgress.Text = tiles.InProgressCount.ToString(CultureInfo.InvariantCulture);
            litOnHold.Text = tiles.OnHoldCount.ToString(CultureInfo.InvariantCulture);
            litResolved.Text = tiles.ResolvedAwaitingCloseCount.ToString(CultureInfo.InvariantCulture);
            litCreated.Text = tiles.CreatedInPeriod.ToString(CultureInfo.InvariantCulture);
            litResolvedPeriod.Text = tiles.ResolvedInPeriod.ToString(CultureInfo.InvariantCulture);
            litClosedPeriod.Text = tiles.ClosedInPeriod.ToString(CultureInfo.InvariantCulture);
            litSlaWarning.Text = tiles.SlaWarningCount.ToString(CultureInfo.InvariantCulture);
            litSlaBreached.Text = tiles.SlaBreachedCount.ToString(CultureInfo.InvariantCulture);
            litOpsSla.Text = FormatPercent(tiles.ResolutionSlaCompliancePercent);
            gvOpsTiles.DataSource = BuildOpsTileRows(tiles, true);
            gvOpsTiles.DataBind();

            var aging = page.Aging ?? new DashboardAgingDto();
            litAge01.Text = aging.Bucket0To1.ToString(CultureInfo.InvariantCulture);
            litAge13.Text = aging.Bucket1To3.ToString(CultureInfo.InvariantCulture);
            litAge37.Text = aging.Bucket3To7.ToString(CultureInfo.InvariantCulture);
            litAge7.Text = aging.Bucket7Plus.ToString(CultureInfo.InvariantCulture);
            gvAging.DataSource = BuildAgingRows(aging);
            gvAging.DataBind();

            var approvals = page.Approvals ?? new DashboardApprovalWaitDto();
            litApprovalPending.Text = approvals.PendingCount.ToString(CultureInfo.InvariantCulture);
            litApprovalAge.Text = approvals.AveragePendingAgeHours.HasValue
                ? approvals.AveragePendingAgeHours.Value.ToString("0.0", CultureInfo.InvariantCulture)
                : DashboardMetricRules.DisplayUnavailable;
            litApprovalApproved.Text = approvals.ApprovedInPeriod.ToString(CultureInfo.InvariantCulture);
            litApprovalRejected.Text = approvals.RejectedInPeriod.ToString(CultureInfo.InvariantCulture);
            gvApprovalsSummary.DataSource = BuildApprovalRows(approvals);
            gvApprovalsSummary.DataBind();

            hfVolumeByDay.Value = BuildDayJson(page);
            hfVolumeByType.Value = BuildNamedJson(page.VolumeByRequestType);
            hfVolumeByPriority.Value = BuildNamedJson(page.VolumeByPriority);
            hfVolumeByCategory.Value = BuildNamedJson(page.VolumeByCategory);
            hfVolumeByGroup.Value = BuildNamedJson(page.VolumeBySupportGroup);
            hfVolumeByBranch.Value = BuildNamedJson(page.VolumeByBranch);

            gvVolumeByDay.DataSource = WithDayTotal(page.VolumeByDay);
            gvVolumeByDay.DataBind();
            gvVolumeByType.DataSource = WithNamedTotal(page.VolumeByRequestType);
            gvVolumeByType.DataBind();
            gvVolumeByPriority.DataSource = WithNamedTotal(page.VolumeByPriority);
            gvVolumeByPriority.DataBind();
            gvVolumeByCategory.DataSource = WithNamedTotal(page.VolumeByCategory);
            gvVolumeByCategory.DataBind();
            gvVolumeByGroup.DataSource = WithNamedTotal(page.VolumeBySupportGroup);
            gvVolumeByGroup.DataBind();
            gvVolumeByBranch.DataSource = WithNamedTotal(page.VolumeByBranch);
            gvVolumeByBranch.DataBind();
            gvVolumeBySubCategory.DataSource = WithNamedTotal(page.VolumeBySubCategory);
            gvVolumeBySubCategory.DataBind();
            gvVolumeByStatus.DataSource = WithNamedTotal(page.VolumeByStatus);
            gvVolumeByStatus.DataBind();
            gvVolumeByImpact.DataSource = WithNamedTotal(page.VolumeByImpact);
            gvVolumeByImpact.DataBind();
            gvVolumeByServiceBranch.DataSource = WithNamedTotal(page.VolumeByServiceBranch);
            gvVolumeByServiceBranch.DataBind();
            gvApprovalsByLevel.DataSource = page.ApprovalsByLevel;
            gvApprovalsByLevel.DataBind();
        }

        private void BindScopedOps(DashboardPageDto page)
        {
            litScopedHeader.Text = HttpUtility.HtmlEncode(page.ScopeHeader ?? string.Empty);
            var tiles = page.ScopedOpsTiles ?? new DashboardOpsTilesDto();
            litScopedOpen.Text = tiles.OpenCount.ToString(CultureInfo.InvariantCulture);
            litScopedPending.Text = tiles.PendingApprovalCount.ToString(CultureInfo.InvariantCulture);
            litScopedInProgress.Text = tiles.InProgressCount.ToString(CultureInfo.InvariantCulture);
            litScopedOnHold.Text = tiles.OnHoldCount.ToString(CultureInfo.InvariantCulture);
            litScopedResolved.Text = tiles.ResolvedAwaitingCloseCount.ToString(CultureInfo.InvariantCulture);
            litScopedCreated.Text = tiles.CreatedInPeriod.ToString(CultureInfo.InvariantCulture);
            litScopedResolvedPeriod.Text = tiles.ResolvedInPeriod.ToString(CultureInfo.InvariantCulture);
            litScopedClosedPeriod.Text = tiles.ClosedInPeriod.ToString(CultureInfo.InvariantCulture);
            litScopedSlaWarning.Text = tiles.SlaWarningCount.ToString(CultureInfo.InvariantCulture);
            litScopedSlaBreached.Text = tiles.SlaBreachedCount.ToString(CultureInfo.InvariantCulture);
            litScopedSla.Text = FormatPercent(tiles.ResolutionSlaCompliancePercent);
            gvScopedOpsTiles.DataSource = BuildOpsTileRows(tiles, false);
            gvScopedOpsTiles.DataBind();

            var aging = page.ScopedAging ?? new DashboardAgingDto();
            litScopedAge01.Text = aging.Bucket0To1.ToString(CultureInfo.InvariantCulture);
            litScopedAge13.Text = aging.Bucket1To3.ToString(CultureInfo.InvariantCulture);
            litScopedAge37.Text = aging.Bucket3To7.ToString(CultureInfo.InvariantCulture);
            litScopedAge7.Text = aging.Bucket7Plus.ToString(CultureInfo.InvariantCulture);
            gvScopedAging.DataSource = BuildAgingRows(aging);
            gvScopedAging.DataBind();

            hfScopedVolumeByCategory.Value = BuildNamedJson(page.ScopedVolumeByCategory);
            gvScopedVolumeByCategory.DataSource = WithNamedTotal(page.ScopedVolumeByCategory);
            gvScopedVolumeByCategory.DataBind();
            gvScopedVolumeByGroup.DataSource = WithNamedTotal(page.ScopedVolumeBySupportGroup);
            gvScopedVolumeByGroup.DataBind();
            gvScopedVolumeByBranch.DataSource = WithNamedTotal(page.ScopedVolumeByBranch);
            gvScopedVolumeByBranch.DataBind();
        }

        private void BindScopeTotals(DashboardScopeTotalsDto totals)
        {
            totals = totals ?? new DashboardScopeTotalsDto();
            litScopeOpen.Text = totals.AssignedOpen.ToString(CultureInfo.InvariantCulture);
            litScopeResolved.Text = totals.Resolved.ToString(CultureInfo.InvariantCulture);
            litScopeClosed.Text = totals.Closed.ToString(CultureInfo.InvariantCulture);
            litScopeReopen.Text = totals.ReopenCount.ToString(CultureInfo.InvariantCulture);
            litScopeSla.Text = FormatPercent(totals.ResolutionSlaCompliancePercent);
            litScopeResTat.Text = FormatHours(totals.AverageResolutionTatHours);
            litScopeClsTat.Text = FormatHours(totals.AverageClosureTatHours);
            litScopeCsat.Text = totals.CsatResponseCount > 0 && totals.AverageCsat.HasValue
                ? totals.AverageCsat.Value.ToString("0.00", CultureInfo.InvariantCulture)
                : "No responses";
            litScopeSlaWarning.Text = totals.SlaWarningCount.ToString(CultureInfo.InvariantCulture);
            litScopeSlaBreached.Text = totals.SlaBreachedCount.ToString(CultureInfo.InvariantCulture);
            litScopeAging7.Text = totals.Aging7PlusCount.ToString(CultureInfo.InvariantCulture);
            gvScopeTotals.DataSource = BuildScopeTotalRows(totals);
            gvScopeTotals.DataBind();
        }

        private static List<DashboardMetricValueDto> BuildOpsTileRows(DashboardOpsTilesDto tiles, bool includeUnassigned)
        {
            tiles = tiles ?? new DashboardOpsTilesDto();
            var rows = new List<DashboardMetricValueDto>
            {
                Metric("Open (active work)", tiles.OpenCount),
                Metric("Tickets in Pending Approval", tiles.PendingApprovalCount),
                Metric("In progress", tiles.InProgressCount),
                Metric("On hold", tiles.OnHoldCount),
                Metric("Resolved awaiting close", tiles.ResolvedAwaitingCloseCount),
                Metric("Created in period", tiles.CreatedInPeriod),
                Metric("Resolved in period", tiles.ResolvedInPeriod),
                Metric("Closed in period", tiles.ClosedInPeriod),
                Metric("SLA warning", tiles.SlaWarningCount),
                Metric("SLA breached", tiles.SlaBreachedCount),
                new DashboardMetricValueDto { Name = "Resolution SLA %", Value = FormatPercent(tiles.ResolutionSlaCompliancePercent) }
            };
            if (includeUnassigned)
            {
                rows.Insert(1, Metric("Unassigned (company, no assignee)", tiles.UnassignedCount));
            }

            return rows;
        }

        private static List<DashboardMetricValueDto> BuildAgingRows(DashboardAgingDto aging)
        {
            aging = aging ?? new DashboardAgingDto();
            var total = aging.Bucket0To1 + aging.Bucket1To3 + aging.Bucket3To7 + aging.Bucket7Plus;
            return new List<DashboardMetricValueDto>
            {
                Metric("0-1 day", aging.Bucket0To1),
                Metric("1-3 days", aging.Bucket1To3),
                Metric("3-7 days", aging.Bucket3To7),
                Metric("7+ days", aging.Bucket7Plus),
                Metric("Total", total)
            };
        }

        private static List<DashboardMetricValueDto> BuildApprovalRows(DashboardApprovalWaitDto approvals)
        {
            approvals = approvals ?? new DashboardApprovalWaitDto();
            return new List<DashboardMetricValueDto>
            {
                Metric("Pending approval rows", approvals.PendingCount),
                new DashboardMetricValueDto
                {
                    Name = "Average pending age (hours)",
                    Value = approvals.AveragePendingAgeHours.HasValue
                        ? approvals.AveragePendingAgeHours.Value.ToString("0.0", CultureInfo.InvariantCulture)
                        : DashboardMetricRules.DisplayUnavailable
                },
                Metric("Approved in period", approvals.ApprovedInPeriod),
                Metric("Rejected in period", approvals.RejectedInPeriod)
            };
        }

        private static List<DashboardMetricValueDto> BuildScopeTotalRows(DashboardScopeTotalsDto totals)
        {
            totals = totals ?? new DashboardScopeTotalsDto();
            return new List<DashboardMetricValueDto>
            {
                Metric("Assigned open (active work)", totals.AssignedOpen),
                Metric("Resolved", totals.Resolved),
                Metric("Closed", totals.Closed),
                Metric("Reopens", totals.ReopenCount),
                new DashboardMetricValueDto { Name = "Resolution SLA", Value = FormatPercent(totals.ResolutionSlaCompliancePercent) },
                new DashboardMetricValueDto { Name = "Avg Resolution TAT (h)", Value = FormatHours(totals.AverageResolutionTatHours) },
                new DashboardMetricValueDto { Name = "Avg Closure TAT (h)", Value = FormatHours(totals.AverageClosureTatHours) },
                new DashboardMetricValueDto
                {
                    Name = "CSAT",
                    Value = totals.CsatResponseCount > 0 && totals.AverageCsat.HasValue
                        ? totals.AverageCsat.Value.ToString("0.00", CultureInfo.InvariantCulture)
                        : "No responses"
                },
                Metric("SLA warning", totals.SlaWarningCount),
                Metric("SLA breached", totals.SlaBreachedCount),
                Metric("Aging 7+ days", totals.Aging7PlusCount)
            };
        }

        private static List<DashboardDayCountDto> WithDayTotal(List<DashboardDayCountDto> rows)
        {
            var list = (rows ?? new List<DashboardDayCountDto>())
                .Select(r => new DashboardDayCountDto
                {
                    Day = r.Day,
                    Created = r.Created,
                    Resolved = r.Resolved,
                    Closed = r.Closed
                })
                .ToList();
            list.Add(new DashboardDayCountDto
            {
                Day = "Total",
                Created = list.Sum(r => r.Created),
                Resolved = list.Sum(r => r.Resolved),
                Closed = list.Sum(r => r.Closed)
            });
            return list;
        }

        private static List<DashboardNamedCountDto> WithNamedTotal(List<DashboardNamedCountDto> rows)
        {
            var list = (rows ?? new List<DashboardNamedCountDto>())
                .Select(r => new DashboardNamedCountDto
                {
                    Name = r.Name,
                    Count = r.Count,
                    Percent = r.Percent
                })
                .ToList();
            var total = list.Sum(r => r.Count);
            list.Add(new DashboardNamedCountDto
            {
                Name = "Total",
                Count = total,
                Percent = DashboardMetricRules.SharePercent(total, total)
            });
            return list;
        }

        private static List<DashboardNamedCountDto> BuildReasonCounts(List<DashboardReviewTicketDto> queue)
        {
            var counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (var ticket in queue ?? new List<DashboardReviewTicketDto>())
            {
                var reasons = (ticket.Reasons ?? string.Empty)
                    .Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(r => r.Trim())
                    .Where(r => r.Length > 0)
                    .Distinct(StringComparer.OrdinalIgnoreCase);
                foreach (var reason in reasons)
                {
                    int current;
                    counts.TryGetValue(reason, out current);
                    counts[reason] = current + 1;
                }
            }

            var totalTickets = queue == null ? 0 : queue.Count;
            var rows = counts
                .Select(pair => new DashboardNamedCountDto
                {
                    Name = pair.Key,
                    Count = pair.Value,
                    Percent = DashboardMetricRules.SharePercent(pair.Value, totalTickets)
                })
                .OrderByDescending(r => r.Count)
                .ThenBy(r => r.Name)
                .ToList();
            if (rows.Count == 0)
            {
                rows.Add(new DashboardNamedCountDto { Name = "None", Count = 0, Percent = null });
            }

            return rows;
        }

        private static List<DashboardNamedCountDto> BuildStatusCounts(List<DashboardAgentTicketDto> tickets)
        {
            tickets = tickets ?? new List<DashboardAgentTicketDto>();
            var rows = tickets
                .GroupBy(t => DashboardMetricRules.NamedOrFallback(t.StatusName, "Unknown"))
                .Select(g => new DashboardNamedCountDto { Name = g.Key, Count = g.Count() })
                .OrderByDescending(r => r.Count)
                .ThenBy(r => r.Name)
                .ToList();
            var total = rows.Sum(r => r.Count);
            foreach (var row in rows)
            {
                row.Percent = DashboardMetricRules.SharePercent(row.Count, total);
            }

            return WithNamedTotal(rows);
        }

        private static DashboardMetricValueDto Metric(string name, int value)
        {
            return new DashboardMetricValueDto
            {
                Name = name,
                Value = value.ToString(CultureInfo.InvariantCulture)
            };
        }

        private static string BuildDayJson(DashboardPageDto page)
        {
            var rows = page.VolumeByDay ?? new System.Collections.Generic.List<DashboardDayCountDto>();
            var sb = new StringBuilder();
            sb.Append("{\"labels\":[");
            sb.Append(string.Join(",", rows.Select(r => Quote(r.Day))));
            sb.Append("],\"created\":[");
            sb.Append(string.Join(",", rows.Select(r => r.Created.ToString(CultureInfo.InvariantCulture))));
            sb.Append("],\"resolved\":[");
            sb.Append(string.Join(",", rows.Select(r => r.Resolved.ToString(CultureInfo.InvariantCulture))));
            sb.Append("],\"closed\":[");
            sb.Append(string.Join(",", rows.Select(r => r.Closed.ToString(CultureInfo.InvariantCulture))));
            sb.Append("]}");
            return sb.ToString();
        }

        private static string BuildNamedJson(System.Collections.Generic.List<DashboardNamedCountDto> rows)
        {
            rows = rows ?? new System.Collections.Generic.List<DashboardNamedCountDto>();
            var sb = new StringBuilder();
            sb.Append("{\"labels\":[");
            sb.Append(string.Join(",", rows.Select(r => Quote(r.Name))));
            sb.Append("],\"counts\":[");
            sb.Append(string.Join(",", rows.Select(r => r.Count.ToString(CultureInfo.InvariantCulture))));
            sb.Append("]}");
            return sb.ToString();
        }

        private static string Quote(string value)
        {
            if (value == null)
            {
                value = string.Empty;
            }

            return "\"" + value.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
        }

        private static string FormatPercent(double? value)
        {
            return value.HasValue ? value.Value.ToString("0.0", CultureInfo.InvariantCulture) + "%" : DashboardMetricRules.DisplayUnavailable;
        }

        private static string FormatHours(double? value)
        {
            return value.HasValue ? value.Value.ToString("0.00", CultureInfo.InvariantCulture) : DashboardMetricRules.DisplayUnavailable;
        }

        private static bool TryParseDate(string text, out DateTime value)
        {
            return DateTime.TryParseExact(
                text,
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out value);
        }

        private static int? ParseOptionalId(string text)
        {
            int id;
            if (int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out id) && id > 0)
            {
                return id;
            }

            return null;
        }

        private void ShowMessage(string message, bool success)
        {
            lblMessage.Text = HttpUtility.HtmlEncode(message ?? string.Empty);
            lblMessage.ForeColor = success ? Color.Green : Color.Red;
        }
    }
}
