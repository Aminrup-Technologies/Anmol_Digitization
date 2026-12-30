// ========================================================================
// When: 2026-12-24
// What: ITSM Admin approval-workflow re-trigger.
//       PreviewRestart: read-only; the approvers a restart would seed today.
//       RestartFlow: every Pending approval row becomes Superseded, the
//       approval rows are seeded again by TicketCreationPlanner.PlanApprovals
//       (the same rules as ticket creation, read against today's employee
//       master and IT Head configuration), New becomes Pending Approval when
//       approvals are seeded, and fresh approval requests are queued.
//       RerouteStep: one Pending row becomes Superseded and a Pending row of
//       the same level is added for the chosen approver.
//       Assignee, support group, priority and SLA clocks are not touched;
//       New -> Pending Approval goes through SlaClockService.OnStatusChanged.
// Why:  Tickets raised while the reporting manager was unmapped or had a
//       wrong email could not be routed again after creation.
//       The permission (WorkflowRetriggerRules.ManagePermission) is checked
//       by the page; this layer stays System.Web-agnostic and scopes every
//       call to the actor's company like TicketUpdateService.
// When: 2026-12-28
// What: QA owner steps (Master Data requests). A pending QA owner step can be
//       re-routed to the current QA owner even after the manager approved.
// Why:  Otherwise a change of QA owner would leave waiting requests stuck.
// ========================================================================

using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Data.Entity.Infrastructure;
using System.Linq;
using AnmolDristi.ITSM.DAL;
using AnmolDristi.ITSM.DAL.Entities;

namespace AnmolDristi.ITSM.BLL
{
    public sealed class WorkflowRetriggerStep
    {
        public int ApprovalId { get; set; }
        public string ApprovalLevel { get; set; }
        public string LevelLabel { get; set; }
        public string ApproverCode { get; set; }
        public string ApproverName { get; set; }
        public string ApproverEmail { get; set; }
    }

    public sealed class WorkflowRetriggerPreview
    {
        public WorkflowRetriggerPreview()
        {
            CurrentPending = new List<WorkflowRetriggerStep>();
            Planned = new List<WorkflowRetriggerStep>();
            Notes = new List<string>();
        }

        /// <summary>Null when the ticket may be re-triggered.</summary>
        public string Refusal { get; set; }

        /// <summary>Null when a restart can be planned; the restart is then allowed.</summary>
        public string RestartRefusal { get; set; }

        public List<WorkflowRetriggerStep> CurrentPending { get; private set; }
        public List<WorkflowRetriggerStep> Planned { get; private set; }
        public string PlannedStatusName { get; set; }
        public List<string> Notes { get; private set; }
    }

    public class WorkflowRetriggerService
    {
        private const string ApprovalRequestIntro =
            "Please approve this ticket. It stays waiting until you do.";

        public WorkflowRetriggerPreview PreviewRestart(int ticketId, string actorCode)
        {
            var preview = new WorkflowRetriggerPreview();
            using (var context = new ItsmDbContext())
            {
                var ticket = LoadForRead(context, ticketId, actorCode);
                if (ticket == null || !ticket.CompanyId.HasValue)
                {
                    preview.Refusal = "Ticket not found or access denied.";
                    return preview;
                }

                var status = context.TicketStatuses.AsNoTracking()
                    .FirstOrDefault(s => s.Id == ticket.StatusId);
                var approvals = context.TicketApprovals.AsNoTracking()
                    .Where(a => a.TicketId == ticket.Id)
                    .OrderBy(a => a.CreatedOn)
                    .ThenBy(a => a.Id)
                    .ToList();

                preview.Refusal = WorkflowRetriggerRules.EligibilityRefusal(
                    status == null ? null : status.Name,
                    status != null && status.IsTerminal,
                    approvals.Select(a => a.ApprovalStatus),
                    approvals.Any(IsPendingOwnerStep));

                var pending = approvals
                    .Where(a => WorkflowRetriggerRules.IsPending(a.ApprovalStatus))
                    .ToList();
                var people = LoadPeople(
                    context,
                    pending.Select(a => a.ApproverCode));
                for (var i = 0; i < pending.Count; i++)
                {
                    preview.CurrentPending.Add(Step(pending[i].Id, pending[i].ApprovalLevel, pending[i].ApproverCode, people));
                }

                if (preview.Refusal != null)
                {
                    return preview;
                }

                // A granted approval still rules out a restart, not a re-route.
                preview.RestartRefusal = WorkflowRetriggerRules.EligibilityRefusal(
                    status == null ? null : status.Name,
                    status != null && status.IsTerminal,
                    approvals.Select(a => a.ApprovalStatus));
                if (preview.RestartRefusal != null)
                {
                    return preview;
                }

                TicketCreationPlan plan;
                preview.RestartRefusal = BuildPlan(context, ticket, out plan);
                if (preview.RestartRefusal != null)
                {
                    return preview;
                }

                var planned = PlannedRows(plan);
                if (planned.Count == 0)
                {
                    preview.RestartRefusal = NoApprovalMessage;
                    return preview;
                }

                people = LoadPeople(context, planned.Select(p => p.Value));
                for (var i = 0; i < planned.Count; i++)
                {
                    preview.Planned.Add(Step(0, planned[i].Key, planned[i].Value, people));
                }

                preview.PlannedStatusName = plan.StatusName;
                AddPlanNotes(preview, plan);
                return preview;
            }
        }

        public TicketUpdateResult RestartFlow(
            int ticketId,
            string actorCode,
            string reason,
            byte[] rowVersion)
        {
            var reasonError = WorkflowRetriggerRules.ReasonRefusal(reason);
            if (reasonError != null)
            {
                return TicketUpdateResult.Fail(reasonError);
            }

            var reasonText = reason.Trim();
            using (var context = new ItsmDbContext())
            using (var transaction = context.Database.BeginTransaction())
            {
                try
                {
                    string loadError;
                    var ticket = TicketUpdateService.LoadMutableTicket(
                        context, ticketId, actorCode, rowVersion, out loadError);
                    if (ticket != null)
                    {
                        ticket = TicketUpdateService.RequireRecordedTenant(ticket, out loadError);
                    }

                    if (ticket == null)
                    {
                        return TicketUpdateResult.Fail(loadError);
                    }

                    var currentStatus = context.TicketStatuses
                        .FirstOrDefault(s => s.Id == ticket.StatusId);
                    var approvals = context.TicketApprovals
                        .Where(a => a.TicketId == ticket.Id)
                        .ToList();
                    var refusal = WorkflowRetriggerRules.EligibilityRefusal(
                        currentStatus == null ? null : currentStatus.Name,
                        currentStatus != null && currentStatus.IsTerminal,
                        approvals.Select(a => a.ApprovalStatus));
                    if (refusal != null)
                    {
                        return TicketUpdateResult.Fail(refusal);
                    }

                    TicketCreationPlan plan;
                    var planError = BuildPlan(context, ticket, out plan);
                    if (planError != null)
                    {
                        return TicketUpdateResult.Fail(planError);
                    }

                    var planned = PlannedRows(plan);
                    if (planned.Count == 0)
                    {
                        return TicketUpdateResult.Fail(NoApprovalMessage);
                    }

                    var now = DateTime.Now;
                    var superseded = approvals
                        .Where(a => WorkflowRetriggerRules.IsPending(a.ApprovalStatus))
                        .OrderBy(a => a.CreatedOn)
                        .ThenBy(a => a.Id)
                        .ToList();
                    for (var i = 0; i < superseded.Count; i++)
                    {
                        superseded[i].ApprovalStatus = WorkflowRetriggerRules.SupersededStatus;
                        superseded[i].ActionedOn = now;
                        superseded[i].Comments = "Superseded by a workflow restart: " + reasonText;
                    }

                    for (var i = 0; i < planned.Count; i++)
                    {
                        context.TicketApprovals.Add(new TicketApproval
                        {
                            TicketId = ticket.Id,
                            ApprovalLevel = planned[i].Key,
                            ApproverCode = planned[i].Value,
                            ApprovalStatus = WorkflowRetriggerRules.PendingStatus,
                            CreatedOn = now
                        });
                    }

                    var previousStatusName = currentStatus.Name;
                    var statusChanged = ticket.StatusId != plan.StatusId;
                    if (statusChanged)
                    {
                        ticket.StatusId = plan.StatusId;
                    }

                    ticket.ModifiedOn = now;
                    ticket.ModifiedByCode = actorCode;

                    var auditError = TicketAuditWriter.Add(
                        context,
                        ticket,
                        WorkflowRetriggerRules.RestartAuditAction,
                        WorkflowRetriggerRules.StepSummary(superseded.Select(a =>
                            new KeyValuePair<string, string>(a.ApprovalLevel, a.ApproverCode))),
                        WorkflowRetriggerRules.StepSummary(planned),
                        RestartDetail(reasonText, plan),
                        actorCode,
                        now);
                    if (auditError != null)
                    {
                        return TicketUpdateResult.Fail(auditError);
                    }

                    if (statusChanged)
                    {
                        // Separate StatusChange so TAT pause reconstruction sees it.
                        var statusAuditError = TicketAuditWriter.Add(
                            context,
                            ticket,
                            "StatusChange",
                            previousStatusName,
                            plan.StatusName,
                            "Approval workflow restarted by an ITSM administrator.",
                            actorCode,
                            now);
                        if (statusAuditError != null)
                        {
                            return TicketUpdateResult.Fail(statusAuditError);
                        }

                        try
                        {
                            new SlaClockService().OnStatusChanged(
                                context, ticket, previousStatusName, plan.StatusName, actorCode, now);
                        }
                        catch (InvalidOperationException ex)
                        {
                            TicketUpdateService.RollbackPreservingOriginal(transaction);
                            return TicketUpdateResult.Fail(ex.Message);
                        }
                    }

                    context.SaveChanges();
                    var note = "An ITSM administrator restarted the approval workflow. Reason: " + reasonText;
                    var notifyInParallel = ApprovalMailTimingService.IsParallel(context, ticket.CompanyId);
                    for (var i = 0; i < planned.Count; i++)
                    {
                        if (!ApprovalMailTimingRules.ShouldNotifyOnRestart(
                            planned[i].Key, plan.SeedManagerApproval, notifyInParallel))
                        {
                            continue;
                        }

                        if (MasterDataApprovalRules.IsMasterOwnerLevel(planned[i].Key))
                        {
                            MasterDataApprovalAccess.NotifyOwnerStep(context, ticket, planned[i].Value, note);
                            continue;
                        }

                        ItsmNotification.EnqueueForEmployee(
                            context,
                            ticket.Id,
                            planned[i].Value,
                            "ITSM Approval Requested: " + ticket.TicketNumber,
                            ApprovalRequestIntro,
                            ItsmNotificationAudience.Executor,
                            note,
                            ItsmNotificationEventKeys.ApprovalRequested);
                    }

                    transaction.Commit();
                    return TicketUpdateResult.Ok();
                }
                catch (DbUpdateConcurrencyException)
                {
                    TicketUpdateService.RollbackPreservingOriginal(transaction);
                    return TicketUpdateService.ConcurrencyFail();
                }
                catch (Exception)
                {
                    TicketUpdateService.RollbackPreservingOriginal(transaction);
                    throw;
                }
            }
        }

        public TicketUpdateResult RerouteStep(
            int ticketId,
            int approvalId,
            string newApproverCode,
            string actorCode,
            string reason,
            byte[] rowVersion)
        {
            var reasonError = WorkflowRetriggerRules.ReasonRefusal(reason);
            if (reasonError != null)
            {
                return TicketUpdateResult.Fail(reasonError);
            }

            var reasonText = reason.Trim();
            var targetCode = newApproverCode == null ? string.Empty : newApproverCode.Trim();
            using (var context = new ItsmDbContext())
            using (var transaction = context.Database.BeginTransaction())
            {
                try
                {
                    string loadError;
                    var ticket = TicketUpdateService.LoadMutableTicket(
                        context, ticketId, actorCode, rowVersion, out loadError);
                    if (ticket != null)
                    {
                        ticket = TicketUpdateService.RequireRecordedTenant(ticket, out loadError);
                    }

                    if (ticket == null)
                    {
                        return TicketUpdateResult.Fail(loadError);
                    }

                    var currentStatus = context.TicketStatuses
                        .FirstOrDefault(s => s.Id == ticket.StatusId);
                    var approvals = context.TicketApprovals
                        .Where(a => a.TicketId == ticket.Id)
                        .ToList();
                    var refusal = WorkflowRetriggerRules.EligibilityRefusal(
                        currentStatus == null ? null : currentStatus.Name,
                        currentStatus != null && currentStatus.IsTerminal,
                        approvals.Select(a => a.ApprovalStatus),
                        approvals.Any(a => a.Id == approvalId && IsPendingOwnerStep(a)));
                    if (refusal != null)
                    {
                        return TicketUpdateResult.Fail(refusal);
                    }

                    var row = approvals.FirstOrDefault(a =>
                        a.Id == approvalId && WorkflowRetriggerRules.IsPending(a.ApprovalStatus));
                    if (row == null)
                    {
                        return TicketUpdateResult.Fail(
                            "This approval step is no longer pending. Refresh the ticket and try again.");
                    }

                    var isOwnerStep = IsPendingOwnerStep(row);
                    if (isOwnerStep && targetCode.Length > 0)
                    {
                        var ownerCode = MasterDataApprovalAccess.ActiveOwnerCode(context, ticket.CompanyId.Value);
                        if (!TicketActionPolicy.SameCode(ownerCode, targetCode))
                        {
                            return TicketUpdateResult.Fail(
                                "The QA Owner step can only go to the current QA owner"
                                + (ownerCode == null
                                    ? ", and none is set"
                                    : ", " + MasterDataApprovalAccess.PersonText(context, ownerCode))
                                + ". Change the QA owner on Approval Config first, or use a delegation.");
                        }
                    }

                    var targets = targetCode.Length == 0
                        ? new List<UserMaster>()
                        : context.UserMasters.AsNoTracking()
                            .Where(u => u.EmployeeCode == targetCode)
                            .Take(2)
                            .ToList();
                    var target = targets.Count == 1 ? targets[0] : null;
                    var configuredItHead = context.ApprovalConfigurations.AsNoTracking()
                        .Where(c => c.IsActive)
                        .Select(c => c.ItHeadApproverCode)
                        .FirstOrDefault();
                    var targetError = WorkflowRetriggerRules.RerouteTargetRefusal(
                        row.ApprovalLevel,
                        targetCode,
                        target != null,
                        target == null ? null : target.EmployeeStatus,
                        target == null ? null : target.CompanyId,
                        target != null && !string.IsNullOrWhiteSpace(target.Email),
                        ticket.RequesterCode,
                        row.ApproverCode,
                        ticket.CompanyId.Value,
                        configuredItHead,
                        approvals
                            .Where(a => a.Id != row.Id && WorkflowRetriggerRules.IsPending(a.ApprovalStatus))
                            .Select(a => a.ApproverCode));
                    if (targetError != null)
                    {
                        return TicketUpdateResult.Fail(targetError);
                    }

                    var now = DateTime.Now;
                    var previousApprover = row.ApproverCode;
                    row.ApprovalStatus = WorkflowRetriggerRules.SupersededStatus;
                    row.ActionedOn = now;
                    row.Comments = "Re-routed to " + target.EmployeeCode + ": " + reasonText;
                    context.TicketApprovals.Add(new TicketApproval
                    {
                        TicketId = ticket.Id,
                        ApprovalLevel = row.ApprovalLevel,
                        ApproverCode = target.EmployeeCode,
                        ApprovalStatus = WorkflowRetriggerRules.PendingStatus,
                        CreatedOn = now
                    });

                    ticket.ModifiedOn = now;
                    ticket.ModifiedByCode = actorCode;

                    var auditError = TicketAuditWriter.Add(
                        context,
                        ticket,
                        WorkflowRetriggerRules.RerouteAuditAction,
                        WorkflowRetriggerRules.StepSummary(new[]
                        {
                            new KeyValuePair<string, string>(row.ApprovalLevel, previousApprover)
                        }),
                        WorkflowRetriggerRules.StepSummary(new[]
                        {
                            new KeyValuePair<string, string>(row.ApprovalLevel, target.EmployeeCode)
                        }),
                        reasonText,
                        actorCode,
                        now);
                    if (auditError != null)
                    {
                        return TicketUpdateResult.Fail(auditError);
                    }

                    context.SaveChanges();
                    var note = "An ITSM administrator assigned this approval step to you. Reason: " + reasonText;
                    var managerStillPending = context.TicketApprovals.Any(a =>
                        a.TicketId == ticket.Id
                        && a.ApprovalStatus == WorkflowRetriggerRules.PendingStatus
                        && a.ApprovalLevel == WorkflowRetriggerRules.ManagerLevel);
                    var notifyInParallel = ApprovalMailTimingService.IsParallel(context, ticket.CompanyId);
                    if (ApprovalMailTimingRules.ShouldNotifyOnReroute(
                        row.ApprovalLevel, managerStillPending, notifyInParallel))
                    {
                        if (isOwnerStep)
                        {
                            MasterDataApprovalAccess.NotifyOwnerStep(context, ticket, target.EmployeeCode, note);
                        }
                        else
                        {
                            ItsmNotification.EnqueueForEmployee(
                                context,
                                ticket.Id,
                                target.EmployeeCode,
                                "ITSM Approval Requested: " + ticket.TicketNumber,
                                ApprovalRequestIntro,
                                ItsmNotificationAudience.Executor,
                                note,
                                ItsmNotificationEventKeys.ApprovalRequested);
                        }
                    }

                    transaction.Commit();
                    return TicketUpdateResult.Ok();
                }
                catch (DbUpdateConcurrencyException)
                {
                    TicketUpdateService.RollbackPreservingOriginal(transaction);
                    return TicketUpdateService.ConcurrencyFail();
                }
                catch (Exception)
                {
                    TicketUpdateService.RollbackPreservingOriginal(transaction);
                    throw;
                }
            }
        }

        private const string NoApprovalMessage =
            "With the current employee master and request type settings this ticket needs no approval, so there is nothing to restart.";

        private static Ticket LoadForRead(ItsmDbContext context, int ticketId, string actorCode)
        {
            if (string.IsNullOrWhiteSpace(actorCode))
            {
                return null;
            }

            var actorCompanyId = context.UserMasters.AsNoTracking()
                .Where(u => u.EmployeeCode == actorCode)
                .Select(u => u.CompanyId)
                .FirstOrDefault();
            if (!actorCompanyId.HasValue || actorCompanyId.Value <= 0)
            {
                return null;
            }

            return context.Tickets.AsNoTracking()
                .FirstOrDefault(t => t.Id == ticketId && t.CompanyId == actorCompanyId.Value);
        }

        /// <summary>
        /// Plans the approval rows for the ticket's requester and request type
        /// as ticket creation would today. Returns the refusal, or null.
        /// </summary>
        private static string BuildPlan(ItsmDbContext context, Ticket ticket, out TicketCreationPlan plan)
        {
            plan = null;
            var requester = context.UserMasters.AsNoTracking()
                .FirstOrDefault(u => u.EmployeeCode == ticket.RequesterCode);
            if (requester == null)
            {
                return "The requester " + ticket.RequesterCode + " was not found in the employee master.";
            }

            if (!requester.CompanyId.HasValue || requester.CompanyId.Value != ticket.CompanyId.Value)
            {
                return "The requester now belongs to a different company than the ticket, so the approval flow cannot be planned again.";
            }

            var requestType = context.RequestTypes.AsNoTracking()
                .FirstOrDefault(r => r.Id == ticket.RequestTypeId);
            if (requestType == null)
            {
                return "The ticket's request type was not found.";
            }

            plan = new TicketCreationPlan
            {
                Requester = requester,
                RequestType = requestType
            };
            TicketCreationPlanner.PlanApprovals(context, plan);
            return plan.IsBlocked ? plan.BlockMessage : null;
        }

        /// <summary>Level and approver code in approval order, as TicketService seeds them.</summary>
        private static List<KeyValuePair<string, string>> PlannedRows(TicketCreationPlan plan)
        {
            var rows = new List<KeyValuePair<string, string>>();
            if (plan.SeedManagerApproval)
            {
                rows.Add(new KeyValuePair<string, string>(
                    WorkflowRetriggerRules.ManagerLevel,
                    plan.Requester.ReportingManagerCode.Trim()));
            }

            if (plan.SeedItHeadApproval && !plan.SkipDuplicateItHead)
            {
                rows.Add(new KeyValuePair<string, string>(
                    WorkflowRetriggerRules.ItHeadLevel,
                    plan.ItHeadCode.Trim()));
            }

            if (plan.SeedMasterOwnerApproval)
            {
                rows.Add(new KeyValuePair<string, string>(
                    MasterDataApprovalRules.MasterOwnerLevel,
                    plan.MasterOwnerCode.Trim()));
            }

            return rows;
        }

        private static bool IsPendingOwnerStep(TicketApproval row)
        {
            return WorkflowRetriggerRules.IsPending(row.ApprovalStatus)
                && MasterDataApprovalRules.IsMasterOwnerLevel(row.ApprovalLevel);
        }

        private static string RestartDetail(string reason, TicketCreationPlan plan)
        {
            var detail = reason;
            if (plan.ManagerRowOmitted)
            {
                detail += " | Manager step omitted: the reporting manager is still "
                    + ValidityText(plan.ManagerValidity) + ".";
            }
            else if (plan.SkipDuplicateItHead)
            {
                detail += " | IT Head step skipped: the reporting manager is the IT Head.";
            }
            else if (plan.ApprovalNote != null)
            {
                detail += " | " + plan.ApprovalNote;
            }

            return detail.Length <= ResolutionAttachmentRules.AuditDetailMax
                ? detail
                : detail.Substring(0, ResolutionAttachmentRules.AuditDetailMax);
        }

        private static void AddPlanNotes(WorkflowRetriggerPreview preview, TicketCreationPlan plan)
        {
            if (plan.ManagerRowOmitted)
            {
                preview.Notes.Add(
                    "The requester's reporting manager is still " + ValidityText(plan.ManagerValidity)
                    + ", so the restart sends this Service Request to the IT Head only. "
                    + "Correct the reporting manager in the employee master first if the manager must approve.");
            }

            if (plan.SkipDuplicateItHead)
            {
                preview.Notes.Add("The reporting manager is also the IT Head, so only one approval step is seeded.");
            }

            if (plan.ApprovalNote != null)
            {
                preview.Notes.Add(plan.ApprovalNote);
            }

            for (var i = 0; i < preview.Planned.Count; i++)
            {
                var step = preview.Planned[i];
                if (string.IsNullOrWhiteSpace(step.ApproverEmail))
                {
                    preview.Notes.Add(
                        step.ApproverName + " (" + step.ApproverCode + ") has no email address in the employee master; "
                        + "the approval request mail will not reach them.");
                }
            }

            var samePeople = preview.Planned.Count == preview.CurrentPending.Count
                && preview.Planned.All(p => preview.CurrentPending.Any(c =>
                    string.Equals(c.ApproverCode, p.ApproverCode, StringComparison.OrdinalIgnoreCase)
                    && string.Equals(c.LevelLabel, p.LevelLabel, StringComparison.Ordinal)));
            if (samePeople)
            {
                preview.Notes.Add(
                    "The approvers are unchanged. The restart sends the approval request again to the email address now on the employee master.");
            }
        }

        private static string ValidityText(ReportingManagerValidity validity)
        {
            switch (validity)
            {
                case ReportingManagerValidity.Missing:
                    return "not mapped";
                case ReportingManagerValidity.Inactive:
                    return "inactive or not found";
                case ReportingManagerValidity.CrossCompany:
                    return "in another company";
                case ReportingManagerValidity.Self:
                    return "the requester themselves";
                default:
                    return "valid";
            }
        }

        private static Dictionary<string, UserMaster> LoadPeople(ItsmDbContext context, IEnumerable<string> codes)
        {
            var list = (codes ?? Enumerable.Empty<string>())
                .Where(c => !string.IsNullOrWhiteSpace(c))
                .Select(c => c.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            var people = new Dictionary<string, UserMaster>(StringComparer.OrdinalIgnoreCase);
            if (list.Count == 0)
            {
                return people;
            }

            var rows = context.UserMasters.AsNoTracking()
                .Where(u => list.Contains(u.EmployeeCode))
                .ToList();
            for (var i = 0; i < rows.Count; i++)
            {
                var code = rows[i].EmployeeCode == null ? null : rows[i].EmployeeCode.Trim();
                if (code != null && !people.ContainsKey(code))
                {
                    people.Add(code, rows[i]);
                }
            }

            return people;
        }

        private static WorkflowRetriggerStep Step(
            int approvalId,
            string level,
            string approverCode,
            Dictionary<string, UserMaster> people)
        {
            var code = approverCode == null ? string.Empty : approverCode.Trim();
            UserMaster person;
            people.TryGetValue(code, out person);
            return new WorkflowRetriggerStep
            {
                ApprovalId = approvalId,
                ApprovalLevel = level,
                LevelLabel = WorkflowRetriggerRules.LevelLabel(level),
                ApproverCode = code,
                ApproverName = person != null && !string.IsNullOrWhiteSpace(person.EmployeeName)
                    ? person.EmployeeName.Trim()
                    : code,
                ApproverEmail = person == null ? null : person.Email
            };
        }
    }
}
