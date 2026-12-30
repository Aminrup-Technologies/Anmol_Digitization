using System;
using System.Data.Entity;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using AnmolDristi.ITSM.DAL;
using AnmolDristi.ITSM.DAL.Entities;

namespace AnmolDristi.ITSM.BLL
{
    /// <summary>
    /// Master orchestrator for new-ticket creation (schema §5.1–5.4).
    /// When: 2026-08-21
    /// What: Snapshot requester.CompanyId onto Ticket.CompanyId at create.
    /// Why: Ticket tenant must be immutable; live Requester.CompanyId can change in HRMS.
    /// When: 2026-08-22
    /// What: Resolve legacy BranchId (MST_Branch.Branch_ID) → MST_Branch.Id for
    ///       Tickets.BranchId FK (reporting; Phase E routing is company-wide and
    ///       no longer uses branch). Resolve PlantId
    ///       deterministically — return NULL when PlantID_ID maps to multiple
    ///       MST_Plant rows (ambiguous) or zero rows (missing).
    /// Why: MST_UserMaster.BranchId stores legacy Branch_ID (not MST_Branch.Id).
    ///      MST_UserMaster.PlantId stores legacy PlantID_ID (not MST_Plant.Id).
    ///      Tickets.BranchId FK references MST_Branch.Id. Tickets.PlantId FK
    ///      references MST_Plant.Id. PlantID_ID is not globally unique (e.g.
    ///      PlantID_ID=3277 → Id 40 "Greater Noida" + Id 41 "Nirmali").
    ///      Branch is mandatory (routing + dispatch); Plant is optional (location context).
    /// When: 2026-08-22
    /// What: IT Head approver is now read from itsm.MST_ApprovalConfiguration
    ///       (configurable) instead of being hard-coded.
    /// Why: Prompt 1.6 — approval policy is administratively configurable.
    ///      Only one active IT Head configuration is permitted.
    ///      Manager/ITHead approval rows are created only when the request
    ///      type flags are enabled. Supports: Manager-only, ITHead-only,
    ///      both, or neither.
    /// When: 2026-11-30
    /// What: WHO-1 seeding via ApprovalAuthorityRules.ResolveSeedingFlags.
    /// Why: SR Manager = ReportingManagerCode; CR never seeds Reporting Manager
    ///      and uses IT Head/HOD instead (including misconfigured CR Manager flag).
    /// When: 2026-12-04
    /// What: Phase E company-wide dispatch; unroutable create throws before
    ///      ticket-number generation and persistence.
    /// Why: A ticket must always have an eligible agent, group, or company
    ///      default group; no partial records on a routing configuration gap.
    /// When: 2026-12-07
    /// What: The ticket-created notice returns before building its body when
    ///       ItsmNotification.TicketUrl is null (missing or invalid ITSM origin).
    /// Why: An unusable origin must not produce an empty link; ticket creation
    ///      itself still commits.
    /// When: 2026-12-21
    /// What: Optional serviceBranchId, validated by the planner against the
    ///       company's enrolled branches and stored in Tickets.ServiceBranchId;
    ///       dispatch routes with it. BranchId stays the home branch.
    /// Why: Branch routing layer (docs/itsm_branch_routing_layer_design.md §3.1).
    ///      With no enrolled branch the value is null and routing is unchanged.
    /// When: 2026-12-28
    /// What: CreateMasterDataTicket raises MD tickets through the same code and
    ///       saves the SKU request details in the same transaction.
    /// Why: SKU and tare weight requests from the QA forms.
    /// </summary>
    public class TicketService
    {
        private readonly PriorityCalculationService _priorityService =
            new PriorityCalculationService();

        private readonly DispatchService _dispatchService =
            new DispatchService();

        /// <summary>
        /// Creates a ticket: resolves requester context, priority, assignee,
        /// ticket number, optional manager/IT Head approval, and queues an email notification.
        /// </summary>
        /// <param name="onStageBegin">
        /// Optional diagnostic callback invoked BEFORE each major execution
        /// boundary. Parameter: stage name. Does not affect behavior.
        /// </param>
        /// <param name="onStageEnd">
        /// Optional diagnostic callback invoked AFTER each major execution
        /// boundary completes. Parameters: stage name, elapsed milliseconds.
        /// Does not affect behavior.
        /// </param>
        /// <returns>The Id of the newly created ticket.</returns>
        public int CreateTicket(
            string requesterCode,
            int requestTypeId,
            string title,
            string description,
            int categoryId,
            int subCategoryId,
            int? itemId,
            int impactId,
            int urgencyId,
            Action<string> onStageBegin = null,
            Action<string, long> onStageEnd = null,
            int? serviceBranchId = null)
        {
            return CreateTicketCore(
                requesterCode, requestTypeId, title, description, categoryId, subCategoryId, itemId,
                impactId, urgencyId, onStageBegin, onStageEnd, serviceBranchId, null);
        }

        /// <summary>
        /// Raises a Master Data ticket. <paramref name="saveDetails"/> runs in
        /// the ticket transaction once the ticket has its Id; an exception
        /// from it rolls the ticket back.
        /// </summary>
        internal int CreateMasterDataTicket(
            string requesterCode,
            int requestTypeId,
            string title,
            string description,
            int categoryId,
            int subCategoryId,
            int impactId,
            int urgencyId,
            int? serviceBranchId,
            Action<ItsmDbContext, Ticket> saveDetails)
        {
            if (saveDetails == null)
            {
                throw new ArgumentNullException("saveDetails");
            }

            return CreateTicketCore(
                requesterCode, requestTypeId, title, description, categoryId, subCategoryId, null,
                impactId, urgencyId, null, null, serviceBranchId, saveDetails);
        }

        private int CreateTicketCore(
            string requesterCode,
            int requestTypeId,
            string title,
            string description,
            int categoryId,
            int subCategoryId,
            int? itemId,
            int impactId,
            int urgencyId,
            Action<string> onStageBegin,
            Action<string, long> onStageEnd,
            int? serviceBranchId,
            Action<ItsmDbContext, Ticket> saveDetails)
        {
            if (string.IsNullOrWhiteSpace(requesterCode))
            {
                throw new ArgumentException("Requester code is required.", nameof(requesterCode));
            }

            if (string.IsNullOrWhiteSpace(title))
            {
                throw new ArgumentException("Title is required.", nameof(title));
            }

            using (var context = new ItsmDbContext())
            {
                OnBegin(onStageBegin, "ItsmDbContext");
                OnEnd(onStageEnd, "ItsmDbContext");

                OnBegin(onStageBegin, "BeginTransaction");
                using (var transaction = context.Database.BeginTransaction())
                {
                    OnEnd(onStageEnd, "BeginTransaction");

                    try
                    {
                        // ── Requester/branch resolution ──────────────────────
                        // The decisions below (requester, request type, CR gate,
                        // taxonomy availability, dispatch, approval seeding, IT
                        // Head checks, initial status) live in
                        // TicketCreationPlanner so the read-only Routing Dry Run
                        // page runs exactly the same code. Order and messages
                        // are unchanged; a block is thrown as before.
                        OnBegin(onStageBegin, "Requester/branch resolution");
                        var plan = TicketCreationPlanner.BeginPlan(context, requesterCode);
                        ThrowIfBlocked(plan);
                        TicketCreationPlanner.PlanServiceBranch(context, plan, serviceBranchId, false);
                        ThrowIfBlocked(plan);
                        var requester = plan.Requester;
                        var resolvedBranchId = plan.ResolvedBranchId;
                        int? resolvedPlantId = plan.ResolvedPlantId;
                        OnEnd(onStageEnd, "Requester/branch resolution");

                        // ── Request type / priority / SLA / dispatch ──────────
                        OnBegin(onStageBegin, "Priority/SLA/dispatch");
                        TicketCreationPlanner.PlanRequestType(
                            context, plan, requestTypeId, categoryId, subCategoryId, itemId, saveDetails != null);
                        ThrowIfBlocked(plan);
                        var requestType = plan.RequestType;

                        var priorityId = _priorityService.CalculatePriorityId(impactId, urgencyId);
                        var createdOn = DateTime.Now;

                        // R7: do not call legacy SlaService (wall-clock / VMS branch key).
                        // Due dates come only from bound TicketSlaClock rows.
                        // When: 2026-12-04 (Phase E)
                        // What: Company-wide dispatch — branch is NOT a routing input.
                        //       Agent eligibility (Active, same company) is evaluated
                        //       inside ResolveDispatch, so the old post-hoc
                        //       soft-unassign block is removed. An unroutable result
                        //       throws here, before GenerateTicketNumber and before
                        //       any SaveChanges, so no ticket, number, approval or
                        //       audit row is written.
                        // Why:  A ticket with no destination must not be created
                        //       silently unrouted. Tickets.BranchId is still stored
                        //       (resolvedBranchId) for reporting only.
                        // When: 2026-12-21
                        // What: Dispatch, WHO-1 approval seeding, QUEUE-1 / C3, the
                        //       IT Head checks and the initial status are one
                        //       planner phase (TicketCreationPlanner), shared
                        //       with the read-only Routing Dry Run page.
                        TicketCreationPlanner.PlanDestinationAndApprovals(
                            context, plan, categoryId, subCategoryId, itemId, false);
                        ThrowIfBlocked(plan);
                        var dispatch = plan.Dispatch.Outcome;

                        var assigneeCode = dispatch.AssigneeCode;
                        OnEnd(onStageEnd, "Priority/SLA/dispatch");

                        // ── Ticket number generation ──────────────────────────
                        OnBegin(onStageBegin, "Ticket number generation");
                        var ticketNumber = GenerateTicketNumber(
                            context, requestType, createdOn);
                        OnEnd(onStageEnd, "Ticket number generation");

                        // ── Status resolution (planned above) ─────────────────
                        var seedManagerApproval = plan.SeedManagerApproval;
                        var seedItHeadApproval = plan.SeedItHeadApproval;
                        var managerRowOmitted = plan.ManagerRowOmitted;
                        var itHeadCode = plan.ItHeadCode;
                        var skipDuplicateItHead = plan.SkipDuplicateItHead;
                        var statusId = plan.StatusId;

                        // ── Ticket persist (SaveChanges) ──────────────────────
                        var ticket = new Ticket
                        {
                            TicketNumber = ticketNumber,
                            RequestTypeId = requestType.Id,
                            Title = title.Trim(),
                            Description = description,
                            RequesterCode = requester.EmployeeCode,
                            AssigneeCode = assigneeCode,
                            SupportGroupId = dispatch.SupportGroupId,
                            PlantId = resolvedPlantId,
                            BranchId = resolvedBranchId,
                            ServiceBranchId = plan.ServiceBranchId,
                            CompanyId = requester.CompanyId,
                            CategoryId = categoryId,
                            SubCategoryId = subCategoryId,
                            ItemId = itemId,
                            ImpactId = impactId,
                            UrgencyId = urgencyId,
                            PriorityId = priorityId,
                            StatusId = statusId,
                            CreatedOn = createdOn,
                            CreatedByCode = requester.EmployeeCode
                        };

                        context.Tickets.Add(ticket);
                        OnBegin(onStageBegin, "Ticket persist (SaveChanges)");
                        context.SaveChanges();
                        OnEnd(onStageEnd, "Ticket persist (SaveChanges)");
                        if (saveDetails != null)
                        {
                            saveDetails(context, ticket);
                        }

                        // ── Audit log ────────────────────────────────────────
                        var createDetail = ticket.TicketNumber;
                        if (skipDuplicateItHead)
                        {
                            createDetail = ticket.TicketNumber
                                + "; IT Head row skipped because that employee is already the Manager approver.";
                        }
                        else if (managerRowOmitted)
                        {
                            createDetail = ticket.TicketNumber
                                + "; Manager row omitted because the reporting manager is not an active employee of the requester company.";
                        }
                        else if (plan.ApprovalNote != null)
                        {
                            createDetail = ticket.TicketNumber + "; " + plan.ApprovalNote;
                        }

                        context.TicketAuditLogs.Add(new TicketAuditLog
                        {
                            TicketId = ticket.Id,
                            CompanyId = ticket.CompanyId.Value,
                            ActionType = "Created",
                            OldValue = null,
                            NewValue = (seedManagerApproval || seedItHeadApproval || plan.SeedMasterOwnerApproval)
                                ? "Pending Approval" : "New",
                            Detail = createDetail,
                            ActorCode = requester.EmployeeCode,
                            ActionedOn = createdOn
                        });
                        OnBegin(onStageBegin, "Audit log (SaveChanges)");
                        context.SaveChanges();
                        OnEnd(onStageEnd, "Audit log (SaveChanges)");

                        // ── Manager approval row (SR; CR raised by the Global IT Head) ──
                        if (seedManagerApproval)
                        {
                            if (string.IsNullOrWhiteSpace(requester.ReportingManagerCode))
                            {
                                throw new InvalidOperationException(
                                    "Manager approval is enabled for this request type, "
                                    + "but the requester has no ReportingManagerCode on MST_UserMaster.");
                            }

                            if (string.Equals(
                                requester.EmployeeCode,
                                requester.ReportingManagerCode,
                                StringComparison.OrdinalIgnoreCase))
                            {
                                throw new InvalidOperationException(
                                    "Separation of Duties violation: RequesterCode cannot match ApproverCode.");
                            }

                            context.TicketApprovals.Add(new TicketApproval
                            {
                                TicketId = ticket.Id,
                                ApprovalLevel = "Manager",
                                ApproverCode = requester.ReportingManagerCode,
                                ApprovalStatus = "Pending",
                                CreatedOn = createdOn
                            });
                            OnBegin(onStageBegin, "Manager approval (SaveChanges)");
                            context.SaveChanges();
                            OnEnd(onStageEnd, "Manager approval (SaveChanges)");
                            ItsmNotification.EnqueueForEmployee(
                                context,
                                ticket.Id,
                                requester.ReportingManagerCode,
                                "ITSM Approval Requested: " + ticket.TicketNumber,
                                "Please approve this ticket. It stays waiting until you do.",
                                ItsmNotificationAudience.Executor,
                                ItsmNotificationEventKeys.ApprovalRequested);
                        }

                        // ── IT Head approval row (CR WHO-1 / flag-driven) ─────
                        if (seedItHeadApproval && !skipDuplicateItHead)
                        {
                            OnBegin(onStageBegin, "IT Head approval");
                            context.TicketApprovals.Add(new TicketApproval
                            {
                                TicketId = ticket.Id,
                                ApprovalLevel = "ItHead",
                                ApproverCode = itHeadCode,
                                ApprovalStatus = "Pending",
                                CreatedOn = createdOn
                            });
                            OnBegin(onStageBegin, "IT Head approval (SaveChanges)");
                            context.SaveChanges();
                            OnEnd(onStageEnd, "IT Head approval (SaveChanges)");
                            // Sequential default: IT Head is mailed after Manager approval.
                            if (ApprovalMailTimingService.ShouldNotifyLaterAtCreate(
                                context, ticket.CompanyId, seedManagerApproval))
                            {
                                ItsmNotification.EnqueueForEmployee(
                                    context,
                                    ticket.Id,
                                    itHeadCode,
                                    "ITSM Approval Requested: " + ticket.TicketNumber,
                                    "Please approve this ticket. It stays waiting until you do.",
                                    ItsmNotificationAudience.Executor,
                                    ItsmNotificationEventKeys.ApprovalRequested);
                            }
                            OnEnd(onStageEnd, "IT Head approval");
                        }

                        // ── QA owner approval row (MD) ───────────────────────
                        // Sequential default: mailed now when there is no
                        // Manager step, else on manager approval. Parallel
                        // mail queues the owner at create as well.
                        if (plan.SeedMasterOwnerApproval)
                        {
                            context.TicketApprovals.Add(new TicketApproval
                            {
                                TicketId = ticket.Id,
                                ApprovalLevel = MasterDataApprovalRules.MasterOwnerLevel,
                                ApproverCode = plan.MasterOwnerCode,
                                ApprovalStatus = "Pending",
                                CreatedOn = createdOn
                            });
                            context.SaveChanges();
                            // Sequential default: the QA owner is mailed after Manager approval.
                            if (ApprovalMailTimingService.ShouldNotifyLaterAtCreate(
                                context, ticket.CompanyId, seedManagerApproval))
                            {
                                MasterDataApprovalAccess.NotifyOwnerStep(
                                    context, ticket, plan.MasterOwnerCode, plan.ApprovalNote);
                            }
                        }

                        // ── R7 SLA clocks (Response + Resolution) ────────────
                        OnBegin(onStageBegin, "SLA clock bind");
                        var clocksBound = new SlaClockService()
                            .BindClocksForNewTicket(context, ticket, createdOn);
                        OnEnd(onStageEnd, "SLA clock bind");

                        DateTime? notifyStart = null;
                        DateTime? notifyDue = null;
                        if (clocksBound)
                        {
                            var resolutionClock = context.TicketSlaClocks
                                .AsNoTracking()
                                .FirstOrDefault(c =>
                                    c.TicketId == ticket.Id
                                    && c.MetricCode == SlaMetricDefinition.Resolution);
                            if (resolutionClock != null)
                            {
                                notifyStart = resolutionClock.ClockStart;
                                notifyDue = resolutionClock.TargetDue;
                            }
                        }
                        else
                        {
                            // Auditable no-policy: never invent a legacy due date.
                            context.TicketAuditLogs.Add(new TicketAuditLog
                            {
                                TicketId = ticket.Id,
                                CompanyId = ticket.CompanyId.Value,
                                ActionType = "SlaNoPolicy",
                                OldValue = null,
                                NewValue = "Unbound",
                                Detail = "No applicable R7 SLA policy/calendar; clocks not bound. Legacy SlaService due date suppressed.",
                                ActorCode = requester.EmployeeCode,
                                ActionedOn = createdOn
                            });
                            context.SaveChanges();
                        }

                        // ── Notification queue ───────────────────────────────
                        OnBegin(onStageBegin, "Notification queue");
                        EnqueueTicketCreatedNotification(
                            context, ticket, requester, assigneeCode,
                            notifyStart, notifyDue);
                        OnEnd(onStageEnd, "Notification queue");

                        // ── Transaction commit ───────────────────────────────
                        OnBegin(onStageBegin, "Transaction commit");
                        transaction.Commit();
                        OnEnd(onStageEnd, "Transaction commit");

                        return ticket.Id;
                    }
                    catch
                    {
                        transaction.Rollback();
                        throw;
                    }
                }
            }
        }

        /// <summary>
        /// Rethrows a blocked plan exactly as the pre-planner code did: an
        /// InvalidOperationException carrying the same message.
        /// </summary>
        private static void ThrowIfBlocked(TicketCreationPlan plan)
        {
            if (plan.IsBlocked)
            {
                throw new InvalidOperationException(plan.BlockMessage);
            }
        }

        private static string GenerateTicketNumber(
            ItsmDbContext context,
            RequestType requestType,
            DateTime createdOn)
        {
            var prefix = (requestType.Prefix ?? requestType.Code ?? "XX").Trim();
            if (prefix.Length > 2)
            {
                prefix = prefix.Substring(0, 2);
            }

            var yy = createdOn.ToString("yy", CultureInfo.InvariantCulture);
            var mm = createdOn.ToString("MM", CultureInfo.InvariantCulture);
            var numberPrefix = prefix + yy + mm; // e.g. CR2608

            var maxExisting = context.Tickets
                .AsNoTracking()
                .Where(t =>
                    t.RequestTypeId == requestType.Id
                    && t.TicketNumber.StartsWith(numberPrefix))
                .Select(t => t.TicketNumber)
                .ToList();

            var nextSequence = 1;
            if (maxExisting.Count > 0)
            {
                nextSequence = maxExisting
                    .Select(n =>
                    {
                        int seq;
                        if (n != null && n.Length >= 10
                            && int.TryParse(n.Substring(n.Length - 4), out seq))
                        {
                            return seq;
                        }

                        return 0;
                    })
                    .DefaultIfEmpty(0)
                    .Max() + 1;
            }

            return numberPrefix + nextSequence.ToString("D4", CultureInfo.InvariantCulture);
        }

        private static void OnBegin(Action<string> cb, string stage)
        {
            if (cb != null) cb(stage);
        }

        private static void OnEnd(Action<string, long> cb, string stage)
        {
            if (cb != null) cb(stage, 0);
        }

        private static void EnqueueTicketCreatedNotification(
            ItsmDbContext context,
            Ticket ticket,
            UserMaster requester,
            string assigneeCode,
            DateTime? slaStartTime,
            DateTime? slaDueDate)
        {
            var recipientEmail = requester.Email;
            var recipientName = requester.EmployeeName;
            var audience = ItsmNotificationAudience.Requester;

            // Prefer notifying the assigned agent when one was resolved.
            if (!string.IsNullOrWhiteSpace(assigneeCode))
            {
                var assignee = context.UserMasters
                    .AsNoTracking()
                    .FirstOrDefault(u => u.EmployeeCode == assigneeCode);

                if (assignee != null && !string.IsNullOrWhiteSpace(assignee.Email))
                {
                    recipientEmail = assignee.Email;
                    recipientName = assignee.EmployeeName;
                    audience = ItsmNotificationAudience.Executor;
                }
            }

            var ticketLink = ItsmNotification.TicketUrl(ticket.Id);
            if (ticketLink == null)
            {
                // Fail closed: no usable ITSM origin means no notice and never an
                // empty link. The ticket and its transaction are unaffected.
                Trace.TraceWarning(
                    "ITSM ticket-created notification skipped for ticket " + ticket.Id
                    + ". " + ItsmNotification.OriginSettingName
                    + " is missing or is not a valid absolute http or https origin.");
                return;
            }

            var lead = audience == ItsmNotificationAudience.Executor
                ? "A new ticket is in your queue."
                : "Your ticket has been raised.";
            var body = ItsmNotification.ComposeBody(context, ticket.Id, lead, null, ticketLink, slaDueDate, slaStartTime);
            ItsmNotification.Enqueue(
                context,
                ticket.Id,
                recipientEmail,
                recipientName,
                ItsmNotificationMessage.SubjectWithTitle("ITSM Ticket Created: " + ticket.TicketNumber, ticket.Title),
                body,
                audience,
                ItsmNotificationEventKeys.TicketCreated);
        }
    }
}
