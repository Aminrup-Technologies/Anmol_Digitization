// ========================================================================
// When: 2026-12-29
// What: Pure ITSM dashboard page-open and scope gates. No EF, no System.Web.
// Why: Agents open Self; managers open Reportee when they have a same-company
//      reportee; Region, Department, and company ops require ITSM.Queue.View.
//      A refused requested scope falls back to Self.
// ========================================================================

using System;
using System.Collections.Generic;

namespace AnmolDristi.ITSM.BLL
{
    /// <summary>Dashboard tab availability and selection. Presentation only.</summary>
    public static class DashboardTabRules
    {
        public const string Overview = "overview";
        public const string Agents = "agents";
        public const string Workload = "workload";
        public const string Insights = "insights";

        public static List<string> AvailableTabs(bool pageLoaded, bool hasWorkload, bool hasInsights)
        {
            var tabs = new List<string>();
            if (!pageLoaded)
            {
                return tabs;
            }

            tabs.Add(Overview);
            tabs.Add(Agents);
            if (hasWorkload)
            {
                tabs.Add(Workload);
            }

            if (hasInsights)
            {
                tabs.Add(Insights);
            }

            return tabs;
        }

        /// <summary>The requested tab when available, else the first available, else null.</summary>
        public static string ResolveTab(string requested, IList<string> available)
        {
            if (available == null || available.Count == 0)
            {
                return null;
            }

            var key = (requested ?? string.Empty).Trim();
            foreach (var tab in available)
            {
                if (string.Equals(tab, key, StringComparison.OrdinalIgnoreCase))
                {
                    return tab;
                }
            }

            return available[0];
        }

        public static string Label(string tab, bool companyView)
        {
            switch (tab)
            {
                case Overview: return "Overview";
                case Agents: return "Agent performance";
                case Workload: return companyView ? "Aging & approvals" : "Aging & counts";
                case Insights: return companyView ? "Trends & breakdown" : "Breakdown";
                default: return string.Empty;
            }
        }
    }

    /// <summary>
    /// Pure dashboard authorization. UI permission bits and the reportee
    /// existence flag are resolved by the caller; this type does not read
    /// Session or the database.
    /// </summary>
    public static class DashboardAccessRules
    {
        public const string PermissionDashboardView = "ITSM.Dashboard.View";

        public const string PermissionQueueView = "ITSM.Queue.View";

        public const string ScopeSelf = "Self";

        public const string ScopeReportee = "Reportee";

        public const string ScopeRegion = "Region";

        public const string ScopeDepartment = "Department";

        public static bool CanOpenPage(
            bool hasDashboardView,
            bool hasQueueView,
            bool hasSameCompanyReportee)
        {
            return hasDashboardView || hasQueueView || hasSameCompanyReportee;
        }

        public static bool CanViewCompanyOps(bool hasQueueView)
        {
            return hasQueueView;
        }

        public static bool CanUseScope(
            string requestedScope,
            bool hasDashboardView,
            bool hasQueueView,
            bool hasSameCompanyReportee)
        {
            if (!CanOpenPage(hasDashboardView, hasQueueView, hasSameCompanyReportee))
            {
                return false;
            }

            var scope = NormalizeScope(requestedScope);
            if (scope == null)
            {
                return false;
            }

            if (string.Equals(scope, ScopeSelf, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            if (string.Equals(scope, ScopeReportee, StringComparison.OrdinalIgnoreCase))
            {
                return hasSameCompanyReportee;
            }

            if (string.Equals(scope, ScopeRegion, StringComparison.OrdinalIgnoreCase)
                || string.Equals(scope, ScopeDepartment, StringComparison.OrdinalIgnoreCase))
            {
                return hasQueueView;
            }

            return false;
        }

        /// <summary>
        /// Returns an allowed scope. A missing, unknown, or refused request
        /// becomes Self when the page can open; otherwise null.
        /// </summary>
        public static string ResolveScope(
            string requestedScope,
            bool hasDashboardView,
            bool hasQueueView,
            bool hasSameCompanyReportee)
        {
            if (!CanOpenPage(hasDashboardView, hasQueueView, hasSameCompanyReportee))
            {
                return null;
            }

            if (CanUseScope(requestedScope, hasDashboardView, hasQueueView, hasSameCompanyReportee))
            {
                return NormalizeScope(requestedScope);
            }

            return ScopeSelf;
        }

        public static List<string> AllowedScopes(
            bool hasDashboardView,
            bool hasQueueView,
            bool hasSameCompanyReportee)
        {
            var scopes = new List<string>();
            if (!CanOpenPage(hasDashboardView, hasQueueView, hasSameCompanyReportee))
            {
                return scopes;
            }

            scopes.Add(ScopeSelf);
            if (hasSameCompanyReportee)
            {
                scopes.Add(ScopeReportee);
            }

            if (hasQueueView)
            {
                scopes.Add(ScopeRegion);
                scopes.Add(ScopeDepartment);
            }

            return scopes;
        }

        public static string NormalizeScope(string requestedScope)
        {
            if (string.IsNullOrWhiteSpace(requestedScope))
            {
                return ScopeSelf;
            }

            var value = requestedScope.Trim();
            if (string.Equals(value, ScopeSelf, StringComparison.OrdinalIgnoreCase))
            {
                return ScopeSelf;
            }

            if (string.Equals(value, ScopeReportee, StringComparison.OrdinalIgnoreCase))
            {
                return ScopeReportee;
            }

            if (string.Equals(value, ScopeRegion, StringComparison.OrdinalIgnoreCase))
            {
                return ScopeRegion;
            }

            if (string.Equals(value, ScopeDepartment, StringComparison.OrdinalIgnoreCase)
                || string.Equals(value, "Dept", StringComparison.OrdinalIgnoreCase))
            {
                return ScopeDepartment;
            }

            return null;
        }
    }
}
