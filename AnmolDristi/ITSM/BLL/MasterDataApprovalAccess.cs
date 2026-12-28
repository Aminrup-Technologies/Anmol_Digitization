// ========================================================================
// When: 2026-12-28
// What: Database reads for Master Data approvals: is the feature installed,
//       who is the QA owner, and which pending approval rows an employee may
//       act on (their own, or the QA owner's while a delegation runs).
// Why:  Queue, ticket access, ticket page and Approve / Reject must use one
//       answer. TicketApprovals keeps the QA owner as ApproverCode; the
//       person who acted is recorded on itsm.SkuMasterRequest and in audit.
// Before the deployment script has run, IsInstalled is false and every method
// here behaves as if delegation did not exist, so other approvals are
// unaffected.
// Language level: C# 5 compatible.
// ========================================================================

using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Linq;
using AnmolDristi.ITSM.DAL;
using AnmolDristi.ITSM.DAL.Entities;

namespace AnmolDristi.ITSM.BLL
{
    internal sealed class ActionableApproval
    {
        public TicketApproval Row { get; set; }

        /// <summary>The QA owner being represented; null when the actor is the approver.</summary>
        public string OnBehalfOfCode { get; set; }
    }

    internal static class MasterDataApprovalAccess
    {
        private const string Pending = "Pending";
        private const string Approved = "Approved";

        // Only a true answer is kept, so the feature appears without an
        // application restart once the script has run.
        private static volatile bool _installed;

        public static bool IsInstalled(ItsmDbContext context)
        {
            if (_installed)
            {
                return true;
            }

            try
            {
                _installed = context.Database.SqlQuery<int>(
                    "SELECT CASE WHEN OBJECT_ID(N'itsm.SkuMasterRequest', N'U') IS NOT NULL "
                    + "AND OBJECT_ID(N'itsm.MST_MasterDataOwner', N'U') IS NOT NULL "
                    + "AND OBJECT_ID(N'itsm.ApprovalDelegation', N'U') IS NOT NULL "
                    + "AND OBJECT_ID(N'dbo.usp_ApplyApprovedSkuRequest', N'P') IS NOT NULL "
                    + "THEN 1 ELSE 0 END").FirstOrDefault() == 1;
            }
            catch (DataException)
            {
                return false;
            }

            return _installed;
        }

        public static string ActiveOwnerCode(ItsmDbContext context, int companyId)
        {
            if (companyId <= 0 || !IsInstalled(context))
            {
                return null;
            }

            return context.MasterDataOwners.AsNoTracking()
                .Where(o => o.CompanyId == companyId && o.IsActive)
                .Select(o => o.OwnerCode)
                .FirstOrDefault();
        }

        /// <summary>The employee who may act for this owner today, or null.</summary>
        public static string ActiveDelegateCode(ItsmDbContext context, int companyId, string ownerCode)
        {
            if (companyId <= 0 || string.IsNullOrWhiteSpace(ownerCode) || !IsInstalled(context))
            {
                return null;
            }

            var today = DateTime.Today;
            return (from d in context.ApprovalDelegations.AsNoTracking()
                    where d.CompanyId == companyId
                          && d.OwnerCode == ownerCode
                          && d.EndedOn == null
                          && d.FromDate <= today
                          && d.ToDate >= today
                    join u in context.UserMasters.AsNoTracking()
                        on d.DelegateCode equals u.EmployeeCode
                    where u.EmployeeStatus == "Active" && u.CompanyId == companyId
                    select d.DelegateCode).FirstOrDefault();
        }

        /// <summary>
        /// Pending approval rows the employee may act on in their company:
        /// their own rows, plus QA owner rows delegated to them today. A
        /// delegated row is left out when the employee raised the request or
        /// already approved it as Reporting Manager (DelegateMayAct).
        /// </summary>
        public static IQueryable<TicketApproval> PendingRowsFor(
            ItsmDbContext context, string actorCode, int companyId)
        {
            var pending = context.TicketApprovals.Where(a => a.ApprovalStatus == Pending);
            var owners = OwnersRepresentedBy(context, actorCode, companyId);
            if (owners.Count == 0)
            {
                return pending.Where(a => a.ApproverCode == actorCode);
            }

            var approvals = context.TicketApprovals;
            return pending.Where(a =>
                a.ApproverCode == actorCode
                || (a.ApprovalLevel == MasterDataApprovalRules.MasterOwnerLevel
                    && owners.Contains(a.ApproverCode)
                    && a.Ticket.CompanyId == companyId
                    && a.Ticket.RequesterCode != actorCode
                    && !approvals.Any(m =>
                        m.TicketId == a.TicketId
                        && m.ApprovalLevel == WorkflowRetriggerRules.ManagerLevel
                        && m.ApproverCode == actorCode
                        && m.ApprovalStatus == Approved)));
        }

        /// <summary>The pending row the employee may act on for one ticket; null when there is none.</summary>
        public static ActionableApproval FindActionable(
            ItsmDbContext context, int ticketId, int? companyId, string actorCode)
        {
            if (string.IsNullOrWhiteSpace(actorCode))
            {
                return null;
            }

            // The actor's own row first, exactly as before delegation existed.
            var own = context.TicketApprovals.FirstOrDefault(a =>
                a.TicketId == ticketId
                && a.ApproverCode == actorCode
                && a.ApprovalStatus == Pending);
            if (own != null)
            {
                return new ActionableApproval { Row = own };
            }

            if (!companyId.HasValue
                || OwnersRepresentedBy(context, actorCode, companyId.Value).Count == 0)
            {
                return null;
            }

            var delegated = PendingRowsFor(context, actorCode, companyId.Value)
                .FirstOrDefault(a => a.TicketId == ticketId);
            return delegated == null
                ? null
                : new ActionableApproval { Row = delegated, OnBehalfOfCode = delegated.ApproverCode };
        }

        /// <summary>True when the employee decided this ticket on the QA owner's behalf.</summary>
        public static bool ActedAsDelegate(ItsmDbContext context, int ticketId, string actorCode)
        {
            return !string.IsNullOrWhiteSpace(actorCode)
                && IsInstalled(context)
                && context.SkuMasterRequests.AsNoTracking().Any(r =>
                    r.TicketId == ticketId
                    && r.FinalActionByCode == actorCode
                    && r.OnBehalfOfCode != null);
        }

        /// <summary>
        /// Mails the QA owner and today's delegate that the request waits for
        /// them. The delegate is skipped when they may not act on this ticket.
        /// </summary>
        public static void NotifyOwnerStep(ItsmDbContext context, Ticket ticket, string ownerCode, string note)
        {
            const string intro = "Please approve this SKU request. The SKU master is updated when you approve it.";
            var subject = "ITSM Approval Requested: " + ticket.TicketNumber;
            ItsmNotification.EnqueueForEmployee(
                context, ticket.Id, ownerCode, subject, intro,
                ItsmNotificationAudience.Executor, note, ItsmNotificationEventKeys.ApprovalRequested);

            var delegateCode = ticket.CompanyId.HasValue
                ? ActiveDelegateCode(context, ticket.CompanyId.Value, ownerCode)
                : null;
            if (delegateCode == null)
            {
                return;
            }

            var ticketId = ticket.Id;
            // Local also covers a manager approval that is not saved yet.
            var managers = context.TicketApprovals
                .Where(a => a.TicketId == ticketId && a.ApprovalLevel == WorkflowRetriggerRules.ManagerLevel)
                .ToList()
                .Where(a => a.ApprovalStatus == Approved)
                .Select(a => a.ApproverCode);
            if (!MasterDataApprovalRules.DelegateMayAct(delegateCode, ticket.RequesterCode, managers))
            {
                return;
            }

            ItsmNotification.EnqueueForEmployee(
                context, ticket.Id, delegateCode, subject, intro,
                ItsmNotificationAudience.Executor,
                "You can approve this on behalf of " + PersonText(context, ownerCode)
                    + ", the QA owner." + (string.IsNullOrWhiteSpace(note) ? string.Empty : " " + note),
                ItsmNotificationEventKeys.ApprovalRequested);
        }

        /// <summary>"Name (CODE)", or the code when the employee is not found.</summary>
        public static string PersonText(ItsmDbContext context, string employeeCode)
        {
            var name = context.UserMasters.AsNoTracking()
                .Where(u => u.EmployeeCode == employeeCode)
                .Select(u => u.EmployeeName)
                .FirstOrDefault();
            return string.IsNullOrWhiteSpace(name)
                ? employeeCode
                : name.Trim() + " (" + employeeCode.Trim() + ")";
        }

        private static List<string> OwnersRepresentedBy(ItsmDbContext context, string actorCode, int companyId)
        {
            if (companyId <= 0 || string.IsNullOrWhiteSpace(actorCode) || !IsInstalled(context))
            {
                return new List<string>();
            }

            var today = DateTime.Today;
            return (from d in context.ApprovalDelegations.AsNoTracking()
                    where d.CompanyId == companyId
                          && d.DelegateCode == actorCode
                          && d.EndedOn == null
                          && d.FromDate <= today
                          && d.ToDate >= today
                    join u in context.UserMasters.AsNoTracking()
                        on d.DelegateCode equals u.EmployeeCode
                    where u.EmployeeStatus == "Active" && u.CompanyId == companyId
                    select d.OwnerCode).Distinct().ToList();
        }
    }
}
