// ========================================================================
// When: 2026-12-30
// What: Load and save the company L2 approval mail timing flag, and decide
//       whether a later approver should be queued now.
// Why:  Missing table or missing row is sequential, so ticket create does
//       not fail before the DBA script has run. The config page reports
//       the missing table.
// ========================================================================

using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.Entity;
using System.Data.SqlClient;
using System.Linq;
using AnmolDristi.ITSM.DAL;
using AnmolDristi.ITSM.DAL.Entities;

namespace AnmolDristi.ITSM.BLL
{
    public sealed class ApprovalMailTimingSaveResult
    {
        public bool Success { get; set; }

        public string Error { get; set; }

        public static ApprovalMailTimingSaveResult Ok()
        {
            return new ApprovalMailTimingSaveResult { Success = true };
        }

        public static ApprovalMailTimingSaveResult Fail(string error)
        {
            return new ApprovalMailTimingSaveResult
            {
                Success = false,
                Error = error
            };
        }
    }

    public sealed class ApprovalMailTimingPageState
    {
        public bool TableInstalled { get; set; }

        public bool NotifyLaterApproverInParallel { get; set; }
    }

    public class ApprovalMailTimingService
    {
        public const string MissingTableMessage =
            "Approval mail timing is not installed. Apply Database/Deployments/ITSM_TicketApprovalMailTiming_20261230.sql on this environment, then reload this page.";

        private static volatile bool _installed;

        public ApprovalMailTimingPageState Load(int companyId)
        {
            var state = new ApprovalMailTimingPageState();
            if (companyId <= 0)
            {
                return state;
            }

            using (var context = new ItsmDbContext())
            {
                state.TableInstalled = IsInstalled(context);
                if (!state.TableInstalled)
                {
                    return state;
                }

                state.NotifyLaterApproverInParallel = ReadParallel(context, companyId);
            }

            return state;
        }

        public ApprovalMailTimingSaveResult Save(
            int companyId,
            bool notifyLaterApproverInParallel,
            string actorCode)
        {
            if (companyId <= 0)
            {
                return ApprovalMailTimingSaveResult.Fail("Company is required.");
            }

            using (var context = new ItsmDbContext())
            {
                if (!IsInstalled(context))
                {
                    return ApprovalMailTimingSaveResult.Fail(MissingTableMessage);
                }

                var now = DateTime.Now;
                var actor = string.IsNullOrWhiteSpace(actorCode) ? null : actorCode.Trim();
                var row = context.TicketApprovalMailTimings
                    .FirstOrDefault(t => t.CompanyId == companyId);
                if (row == null)
                {
                    context.TicketApprovalMailTimings.Add(new TicketApprovalMailTiming
                    {
                        CompanyId = companyId,
                        NotifyLaterApproverInParallel = notifyLaterApproverInParallel,
                        ModifiedOn = now,
                        ModifiedByCode = actor
                    });
                }
                else
                {
                    row.NotifyLaterApproverInParallel = notifyLaterApproverInParallel;
                    row.ModifiedOn = now;
                    row.ModifiedByCode = actor;
                }

                context.SaveChanges();
            }

            return ApprovalMailTimingSaveResult.Ok();
        }

        internal static bool IsInstalled(ItsmDbContext context)
        {
            if (context == null)
            {
                return false;
            }

            if (_installed)
            {
                return true;
            }

            try
            {
                _installed = context.Database.SqlQuery<int>(
                    "SELECT CASE WHEN OBJECT_ID(N'itsm.TicketApprovalMailTiming', N'U') IS NOT NULL "
                    + "THEN 1 ELSE 0 END").FirstOrDefault() == 1;
            }
            catch (DataException)
            {
                return false;
            }

            return _installed;
        }

        internal static bool IsParallel(ItsmDbContext context, int? companyId)
        {
            if (context == null || !companyId.HasValue || companyId.Value <= 0)
            {
                return false;
            }

            if (!IsInstalled(context))
            {
                return false;
            }

            return ReadParallel(context, companyId.Value);
        }

        internal static bool ShouldNotifyLaterAtCreate(
            ItsmDbContext context,
            int? companyId,
            bool managerStepPending)
        {
            return ApprovalMailTimingRules.ShouldNotifyLaterApproverAtCreate(
                managerStepPending,
                IsParallel(context, companyId));
        }

        /// <summary>
        /// After a partial approval, mail each still-pending later approver
        /// who does not already have an Approval Requested notice on this ticket.
        /// </summary>
        internal static void NotifyLaterApproversIfNotQueued(ItsmDbContext context, Ticket ticket)
        {
            if (context == null || ticket == null)
            {
                return;
            }

            var pending = context.TicketApprovals
                .Where(a => a.TicketId == ticket.Id && a.ApprovalStatus == "Pending")
                .ToList();

            for (var i = 0; i < pending.Count; i++)
            {
                var row = pending[i];
                if (!ApprovalMailTimingRules.IsLaterApproverLevel(row.ApprovalLevel))
                {
                    continue;
                }

                var alreadyQueued = HasApprovalRequestedNotice(context, ticket.Id, row.ApproverCode);
                if (!ApprovalMailTimingRules.ShouldNotifyLaterApproverAfterManagerApproval(
                    true,
                    alreadyQueued))
                {
                    continue;
                }

                if (MasterDataApprovalRules.IsMasterOwnerLevel(row.ApprovalLevel))
                {
                    MasterDataApprovalAccess.NotifyOwnerStep(context, ticket, row.ApproverCode, null);
                    continue;
                }

                ItsmNotification.EnqueueForEmployee(
                    context,
                    ticket.Id,
                    row.ApproverCode,
                    "ITSM Approval Requested: " + ticket.TicketNumber,
                    "Please approve this ticket. It stays waiting until you do.",
                    ItsmNotificationAudience.Executor,
                    ItsmNotificationEventKeys.ApprovalRequested);
            }
        }

        internal static bool HasApprovalRequestedNotice(
            ItsmDbContext context,
            int ticketId,
            string employeeCode)
        {
            if (context == null || ticketId <= 0 || string.IsNullOrWhiteSpace(employeeCode))
            {
                return false;
            }

            var user = context.UserMasters.AsNoTracking()
                .FirstOrDefault(u => u.EmployeeCode == employeeCode);
            if (user == null)
            {
                return false;
            }

            List<ApprovalMailQueueMatchRow> rows;
            try
            {
                rows = context.Database.SqlQuery<ApprovalMailQueueMatchRow>(
                    "SELECT RecipientEmail, RecipientName, Subject "
                    + "FROM dbo.NotificationQueue "
                    + "WHERE FormSubmissionId = @ticketId AND SourceModule = 'ITSM'",
                    new SqlParameter("@ticketId", ticketId)).ToList();
            }
            catch (DataException)
            {
                return false;
            }

            var testExecutor = ConfigurationManager.AppSettings[
                ItsmNotificationRecipientRules.TestExecutorSettingName];
            for (var i = 0; i < rows.Count; i++)
            {
                var row = rows[i];
                if (row == null || !ApprovalMailTimingRules.IsApprovalRequestedSubject(row.Subject))
                {
                    continue;
                }

                if (ApprovalMailTimingRules.QueueRowMatchesEmployee(
                    row.RecipientEmail,
                    row.RecipientName,
                    user.Email,
                    user.EmployeeName,
                    testExecutor))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool ReadParallel(ItsmDbContext context, int companyId)
        {
            var stored = context.TicketApprovalMailTimings.AsNoTracking()
                .Where(t => t.CompanyId == companyId)
                .Select(t => (bool?)t.NotifyLaterApproverInParallel)
                .FirstOrDefault();
            return ApprovalMailTimingRules.ResolveParallel(stored);
        }

        private sealed class ApprovalMailQueueMatchRow
        {
            public string RecipientEmail { get; set; }

            public string RecipientName { get; set; }

            public string Subject { get; set; }
        }
    }
}
