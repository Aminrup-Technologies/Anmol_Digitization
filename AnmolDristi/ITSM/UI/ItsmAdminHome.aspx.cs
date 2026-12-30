// ========================================================================
// When: 2026-12-22
// What: ITSM Admin Home: one hub page that lists every ITSM admin screen in
//       the order ITSM is built (master data, agent mapping hierarchy,
//       SLA & TAT, routing, approvals, notifications, verify).
// Why:  Admins asked for a single entry point like datamastering_home.aspx.
//       Each tile links to the existing page (and panel), shows a read-only
//       status badge, and is greyed out when the admin lacks the Manage key
//       that page demands. No database change; tiles do not use UiControlMap.
// ========================================================================

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Web;
using AnmolDristi.ITSM.BLL;

namespace AnmolDristi.ITSM.UI
{
    public partial class ItsmAdminHome : BasePage
    {
        internal const string CategoryManage = "ITSM.CategoryConfig.Manage";
        internal const string ApprovalManage = "ITSM.ApprovalConfig.Manage";
        internal const string SlaManage = "ITSM.SlaConfig.Manage";
        internal const string NotificationManage = "ITSM.NotificationConfig.Manage";

        internal static readonly string[] AdminKeys = { CategoryManage, ApprovalManage, SlaManage, NotificationManage };

        internal const string HomeUrl = "~/ITSM/UI/ItsmAdminHome.aspx";
        internal const string FromQueryKey = "from";
        internal const string FromQueryValue = "itsmadmin";

        private const string ToneOk = "bg-green";
        private const string ToneWarn = "bg-orange";
        private const string ToneInfo = "bg-blue";

        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session["USERID"] == null || Session["BRANCH"] == null)
            {
                RedirectToLogin();
                return;
            }

            if (!AdminKeys.Any(HasPermission))
            {
                RequirePermission(CategoryManage);
                return;
            }

            if (!IsPostBack)
            {
                BindSections();
            }
        }

        private void BindSections()
        {
            var companyId = ItsmTenantContext.ResolveCompanyId(CurrentEmployeeCode);
            if (companyId <= 0)
            {
                ShowMessage("Your user has no CompanyId; company counts are shown as 0.", false);
            }

            ItsmAdminHomeStatus status;
            try
            {
                status = new ItsmAdminHomeService().Load(companyId);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("ITSM Admin Home status failed: " + ex);
                ShowMessage("Configuration status could not be loaded. The links below still work.", false);
                status = null;
            }

            rptSections.DataSource = BuildSections(status);
            rptSections.DataBind();
        }

        private List<AdminSection> BuildSections(ItsmAdminHomeStatus s)
        {
            var sections = new List<AdminSection>();

            var master = new AdminSection(1, "Master Data", "fa-database",
                "What a ticket can be raised for: the category tree and which request types offer which parent categories. "
                + "Then the branches your company serves and its IT team.");
            master.Add(Tile("Parent Categories", "fa-folder", "~/ITSM/UI/CategoryConfig.aspx#itsm-parent-categories",
                s == null ? null : Active(s.ActiveParentCategories, ToneWarn), CategoryManage));
            master.Add(Tile("Categories", "fa-folder-open", "~/ITSM/UI/CategoryConfig.aspx#itsm-categories",
                s == null ? null : Active(s.ActiveCategories, ToneWarn), CategoryManage));
            master.Add(Tile("Sub-Categories", "fa-tag", "~/ITSM/UI/CategoryConfig.aspx#itsm-sub-categories",
                s == null ? null : Active(s.ActiveSubCategories, ToneInfo), CategoryManage));
            master.Add(Tile("Request Type Parents", "fa-check-square-o", "~/ITSM/UI/CategoryConfig.aspx#itsm-request-type-parents",
                s == null ? null : Count(s.ActiveRequestTypeParentLinks, "links", ToneWarn,
                    "Active request type and parent category links"), CategoryManage));
            master.Add(Tile("Company Branches", "fa-building", "~/ITSM/UI/CompanyBranchConfig.aspx",
                s == null ? null : (s.EnrolledBranches > 0
                    ? Badge(Num(s.EnrolledBranches) + " enrolled", ToneOk, "Service branches offered on Create Ticket")
                    : Badge("None", ToneInfo, "No branch enrolled: routing is company-wide and Create Ticket asks no service branch")),
                CategoryManage));
            master.Add(Tile("Company IT Team", "fa-users", "~/ITSM/UI/CompanyItTeamConfig.aspx",
                s == null ? null : Count(s.ActiveItTeamMembers, "members", ToneInfo, "Active IT team members"), CategoryManage));
            sections.Add(master);

            var mapping = new AdminSection(2, "Agent Mapping Hierarchy", "fa-sitemap",
                "Who receives a new ticket. By default an eligible agent mapped to the category is tried first, "
                + "then a support group mapping, then the company default group. The routing order in section 4 can change the order.");
            mapping.Add(Tile("Support Agent Mapping", "fa-user", "~/ITSM/UI/CategoryConfig.aspx#itsm-agent-mapping",
                s == null ? null : Count(s.ActiveAgentMappings, "active", ToneInfo,
                    Num(s.ActiveBranchAgentMappings) + " of them for one service branch"), CategoryManage));
            mapping.Add(Tile("Support Groups", "fa-users", "~/ITSM/UI/SupportGroupConfig.aspx",
                s == null ? null : Count(s.ActiveGroups, "groups", ToneWarn,
                    Num(s.ActiveGroupMembers) + " active members across active groups"), ApprovalManage));
            mapping.Add(Tile("Company Default Group", "fa-flag", "~/ITSM/UI/SupportGroupConfig.aspx",
                s == null ? null : (string.IsNullOrEmpty(s.CompanyDefaultGroupName)
                    ? Badge("Not set", ToneWarn, "No active company default group: a ticket that matches no mapping has no destination")
                    : Badge("Set", ToneOk, "Default group: " + s.CompanyDefaultGroupName)),
                ApprovalManage));
            mapping.Add(Tile("Group Fallback Mapping", "fa-share-alt", "~/ITSM/UI/CategoryConfig.aspx#itsm-group-fallback",
                s == null ? null : Count(s.ActiveGroupMappings, "active", ToneInfo, "Active support group mappings"),
                CategoryManage, ApprovalManage));
            sections.Add(mapping);

            var sla = new AdminSection(3, "SLA & TAT Master", "fa-clock-o",
                "When work is due. New clocks use the ticket service branch when it has one, otherwise the home branch. "
                + "Each enrolled active branch can keep its own calendar, hours, holidays and TAT; company default is the fallback.");
            sla.Add(Tile("Service Calendars", "fa-calendar", "~/ITSM/UI/SlaConfig.aspx#itsm-sla-calendars",
                s == null ? null : SlaCalendarBadge(s), SlaManage));
            sla.Add(Tile("Working Hours", "fa-hourglass-half", "~/ITSM/UI/SlaConfig.aspx#itsm-sla-hours",
                s == null ? null : Count(s.BusinessHourRows, "rows", ToneWarn, "Working-hour rows across active calendars"), SlaManage));
            sla.Add(Tile("Holidays", "fa-calendar-times-o", "~/ITSM/UI/SlaConfig.aspx#itsm-sla-holidays",
                s == null ? null : Count(s.HolidayRows, "days", ToneInfo, "Holiday rows across active calendars"), SlaManage));
            sla.Add(Tile("SLA Policies", "fa-tachometer", "~/ITSM/UI/SlaConfig.aspx#itsm-sla-policies",
                s == null ? null : Active(s.ActiveSlaPolicies, ToneWarn), SlaManage));
            sla.Add(Tile("Applicability Rules", "fa-filter", "~/ITSM/UI/SlaConfig.aspx#itsm-sla-applicability",
                s == null ? null : Active(s.ActiveSlaApplicabilityRules, ToneWarn), SlaManage));
            sections.Add(sla);

            var routing = new AdminSection(4, "Routing", "fa-random",
                "In which order agent and group mappings are tried, and where the service branch is used. "
                + "Use the dry run to check a combination before tickets are raised.");
            routing.Add(Tile("Routing Order", "fa-sort-amount-asc", "~/ITSM/UI/RoutingPolicyConfig.aspx",
                s == null ? null : (s.SavedRoutingOrders > 0
                    ? Badge(Num(s.SavedRoutingOrders) + " saved", ToneOk, "Saved routing orders (All types and per request type)")
                    : Badge("Default", ToneInfo, "No saved order: the built-in default order is used")),
                ApprovalManage));
            routing.Add(Tile("Where Branch Routing Applies", "fa-th", "~/ITSM/UI/RoutingPolicyConfig.aspx#itsm-branch-applicability",
                s == null ? null : (s.ApplicabilitySettings > 0
                    ? Badge(Num(s.ApplicabilitySettings) + " set", ToneOk, "Saved request type and parent category settings")
                    : Badge("None", ToneInfo, "No setting saved")),
                ApprovalManage));
            routing.Add(Tile("Routing Dry Run", "fa-flask", "~/ITSM/UI/RoutingDryRun.aspx",
                Badge("Check", ToneInfo, "Read only: shows where a combination would be routed"), ApprovalManage));
            sections.Add(routing);

            var approvals = new AdminSection(5, "Approvals", "fa-check-circle",
                "Which request types need Reporting Manager or IT Head approval before work starts, and who the IT Head is.");
            approvals.Add(Tile("Request Type Approval Policy", "fa-list", "~/ITSM/UI/ApprovalConfig.aspx#itsm-approval-policy",
                s == null ? null : Badge("M " + Num(s.ManagerApprovalTypes) + " · IT " + Num(s.ItHeadApprovalTypes), ToneOk,
                    "Of " + Num(s.ActiveRequestTypes) + " active request types: " + Num(s.ManagerApprovalTypes)
                    + " need manager approval, " + Num(s.ItHeadApprovalTypes) + " need IT Head approval"),
                ApprovalManage));
            approvals.Add(Tile("IT Head Approver", "fa-user-secret", "~/ITSM/UI/ApprovalConfig.aspx#itsm-it-head",
                s == null ? null : (string.IsNullOrEmpty(s.ItHeadApproverCode)
                    ? Badge("Not set", s.ItHeadApprovalTypes > 0 ? ToneWarn : ToneInfo, "No active IT Head approver")
                    : Badge("Set", ToneOk, "IT Head: " + (string.IsNullOrEmpty(s.ItHeadApproverName)
                        ? s.ItHeadApproverCode
                        : s.ItHeadApproverName + " (" + s.ItHeadApproverCode + ")"))),
                ApprovalManage));
            approvals.Add(Tile("QA Owner (SKU Requests)", "fa-user-circle", "~/ITSM/UI/ApprovalConfig.aspx#itsm-qa-owner",
                null, ApprovalManage));
            approvals.Add(Tile("QA Owner Delegation", "fa-exchange", "~/ITSM/UI/ApprovalDelegation.aspx",
                null, ApprovalManage));
            sections.Add(approvals);

            var notifications = new AdminSection(6, "Notifications", "fa-envelope",
                "Which ticket events send email, for the whole company and per request type.");
            notifications.Add(Tile("Approval Mail Timing", "fa-random", "~/ITSM/UI/NotificationConfig.aspx#itsm-notify-approval-timing",
                s == null ? null : MailTimingBadge(s),
                NotificationManage));
            notifications.Add(Tile("Company Matrix", "fa-building", "~/ITSM/UI/NotificationConfig.aspx#itsm-notify-company",
                s == null ? null : Count(s.CompanyNotificationsEnabled, "on", ToneInfo, "Enabled company-level settings"),
                NotificationManage));
            notifications.Add(Tile("Request-Type Matrix", "fa-list", "~/ITSM/UI/NotificationConfig.aspx#itsm-notify-request-type",
                s == null ? null : Count(s.RequestTypeNotificationsEnabled, "on", ToneInfo, "Enabled request-type settings"),
                NotificationManage));
            sections.Add(notifications);

            var verify = new AdminSection(7, "Verify & Operate", "fa-play-circle",
                "Check the result end to end: dry-run a combination, raise a test ticket, and follow it in the queue.");
            verify.Add(Tile("Routing Dry Run", "fa-flask", "~/ITSM/UI/RoutingDryRun.aspx", null, ApprovalManage));
            verify.Add(Tile("Create Ticket", "fa-plus-circle", "~/ITSM/UI/CreateTicket.aspx", null));
            verify.Add(Tile("Ticket Queue", "fa-ticket", "~/ITSM/UI/TicketList.aspx", null));
            sections.Add(verify);

            return sections;
        }

        private AdminTile Tile(string title, string icon, string url, TileBadge badge, params string[] permissions)
        {
            var missing = (permissions ?? new string[0]).Where(p => !HasPermission(p)).ToList();
            return new AdminTile
            {
                Title = title,
                Icon = icon,
                Url = ResolveUrl(WithFromMarker(url)),
                Badge = badge,
                LockedReason = missing.Count == 0 ? null : "Needs permission: " + string.Join(", ", missing)
            };
        }

        /// <summary>Adds ?from=itsmadmin before any #panel anchor so the target page shows the back button.</summary>
        private static string WithFromMarker(string url)
        {
            var hash = url.IndexOf('#');
            var path = hash < 0 ? url : url.Substring(0, hash);
            var anchor = hash < 0 ? string.Empty : url.Substring(hash);
            return path + (path.IndexOf('?') < 0 ? "?" : "&") + FromQueryKey + "=" + FromQueryValue + anchor;
        }

        private static TileBadge SlaCalendarBadge(ItsmAdminHomeStatus status)
        {
            if (status.SlaCalendarBranchInstalled && status.EnrolledBranchesMissingSlaCalendar > 0)
            {
                return Badge(
                    Num(status.EnrolledBranchesMissingSlaCalendar) + " branches need a calendar",
                    ToneWarn,
                    "Enrolled branches with no active SLA calendar; those tickets use the company fallback calendar");
            }

            return Active(status.ActiveCalendars, ToneWarn);
        }

        private static TileBadge MailTimingBadge(ItsmAdminHomeStatus status)
        {
            if (!status.MailTimingTableInstalled)
            {
                return Badge("Not installed", ToneWarn, "Apply the approval mail timing table script, then reload.");
            }

            return status.NotifyLaterApproverInParallel
                ? Badge("Parallel", ToneInfo, "L2 is mailed with L1")
                : Badge("After L1", ToneOk, "L2 is mailed after L1 approves");
        }

        private static TileBadge Active(int count, string zeroTone)
        {
            return Count(count, "active", zeroTone, null);
        }

        private static TileBadge Count(int count, string noun, string zeroTone, string hint)
        {
            return count > 0
                ? Badge(Num(count) + " " + noun, ToneOk, hint)
                : Badge("None", zeroTone, hint);
        }

        private static TileBadge Badge(string text, string tone, string hint)
        {
            return new TileBadge { Text = text, Tone = tone, Hint = hint };
        }

        private static string Num(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }

        protected string RenderTile(object dataItem)
        {
            var tile = (AdminTile)dataItem;
            var html = new StringBuilder();
            var tooltip = tile.LockedReason ?? (tile.Badge == null ? null : tile.Badge.Hint);

            html.Append("<a class=\"btn btn-app itsm-admin-tile\"");
            if (tile.LockedReason == null)
            {
                html.Append(" href=\"").Append(HttpUtility.HtmlAttributeEncode(tile.Url)).Append("\"");
            }
            else
            {
                html.Append(" aria-disabled=\"true\" style=\"pointer-events: none; opacity: 0.4; cursor: not-allowed;\"");
            }

            if (!string.IsNullOrEmpty(tooltip))
            {
                html.Append(" title=\"").Append(HttpUtility.HtmlAttributeEncode(tooltip)).Append("\"");
            }

            html.Append(">");
            if (tile.Badge != null)
            {
                html.Append("<span class=\"badge ").Append(tile.Badge.Tone).Append("\">")
                    .Append(HttpUtility.HtmlEncode(tile.Badge.Text)).Append("</span>");
            }

            html.Append("<i class=\"fa ").Append(tile.Icon).Append("\"></i>")
                .Append(HttpUtility.HtmlEncode(tile.Title))
                .Append("</a>");
            return html.ToString();
        }

        private void ShowMessage(string message, bool success)
        {
            lblMessage.Text = message;
            lblMessage.ForeColor = success ? Color.Green : Color.Firebrick;
        }

        protected sealed class AdminSection
        {
            public AdminSection(int number, string title, string icon, string intro)
            {
                Number = number;
                Title = title;
                Icon = icon;
                Intro = intro;
                Tiles = new List<AdminTile>();
            }

            public int Number { get; private set; }
            public string Title { get; private set; }
            public string Icon { get; private set; }
            public string Intro { get; private set; }
            public List<AdminTile> Tiles { get; private set; }

            public bool EndsRow
            {
                get { return Number % 2 == 0; }
            }

            public void Add(AdminTile tile)
            {
                Tiles.Add(tile);
            }
        }

        protected sealed class AdminTile
        {
            public string Title { get; set; }
            public string Icon { get; set; }
            public string Url { get; set; }
            public TileBadge Badge { get; set; }
            public string LockedReason { get; set; }
        }

        protected sealed class TileBadge
        {
            public string Text { get; set; }
            public string Tone { get; set; }
            public string Hint { get; set; }
        }
    }
}
