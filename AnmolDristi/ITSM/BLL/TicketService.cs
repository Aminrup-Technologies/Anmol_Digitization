using System;
using System.Data;
using System.Data.Entity;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Text;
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
    /// When: 2026-11-09
    /// What: Allocate one request type's monthly ticket number under a
    ///       transaction-owned exclusive application lock. A duplicate
    ///       (RequestTypeId, TicketNumber) fails the create.
    /// Why:  BeginTransaction() uses read committed. Two creates could read
    ///       the same maximum and insert the same number. The lock is held
    ///       until commit or rollback, including the first number of a month.
    ///       The sequence parser accepts a 4-digit suffix after the actual
    ///       prefix. The previous length check required 10 characters and
    ///       ignored a 1-character prefix (9-character number).
    /// When: 2026-11-12
    /// What: Classify SQL errors 2601 and 2627 as a ticket-number collision
    ///       only when the error names Ticket.TicketNumberUniqueIndexName.
    /// Why:  A search for the substring TicketNumber also matched unrelated
    ///       unique-key violations. The transaction is still rolled back
    ///       before that collision is reported. Any other exception is
    ///       rethrown unchanged. The index name is declared on Ticket.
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
            Action<string, long> onStageEnd = null)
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
                        OnBegin(onStageBegin, "Requester/branch resolution");
                        var requester = context.UserMasters
                            .AsNoTracking()
                            .FirstOrDefault(u => u.EmployeeCode == requesterCode);

                        if (requester == null)
                        {
                            throw new InvalidOperationException(
                                "Requester was not found in MST_UserMaster for code: " + requesterCode);
                        }

                        if (!requester.CompanyId.HasValue || requester.CompanyId.Value <= 0)
                        {
                            throw new InvalidOperationException(
                                "Requester has no CompanyId on MST_UserMaster; ticket creation is blocked for tenant isolation.");
                        }

                        if (requester.EmployeeStatus != "Active")
                        {
                            throw new InvalidOperationException(
                                "Only an active employee can create a ticket.");
                        }

                        var branch = context.Branches
                            .AsNoTracking()
                            .FirstOrDefault(b => b.Branch_ID == requester.BranchId);

                        if (branch == null)
                        {
                            throw new InvalidOperationException(
                                "Requester BranchId " + requester.BranchId
                                + " does not resolve to MST_Branch.Branch_ID for EmployeeCode: "
                                + requester.EmployeeCode + ".");
                        }

                        var resolvedBranchId = branch.Id;

                        int? resolvedPlantId = ResolvePlantId(context, requester.PlantId);
                        OnEnd(onStageEnd, "Requester/branch resolution");

                        // ── Request type / priority / SLA / dispatch ──────────
                        OnBegin(onStageBegin, "Priority/SLA/dispatch");
                        var requestType = context.RequestTypes
                            .AsNoTracking()
                            .FirstOrDefault(r => r.Id == requestTypeId && r.IsActive);

                        if (requestType == null)
                        {
                            throw new InvalidOperationException(
                                "Request type was not found or is inactive: " + requestTypeId);
                        }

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
                        var dispatch = DispatchService.ResolveDispatch(
                            context,
                            requester.CompanyId.Value,
                            categoryId,
                            subCategoryId,
                            itemId);
                        if (!dispatch.IsRoutable)
                        {
                            throw new InvalidOperationException(dispatch.ConfigurationError);
                        }

                        var assigneeCode = dispatch.AssigneeCode;
                        OnEnd(onStageEnd, "Priority/SLA/dispatch");

                        // ── Ticket number generation ──────────────────────────
                        OnBegin(onStageBegin, "Ticket number generation");
                        var ticketNumber = GenerateTicketNumber(
                            context, requestType, createdOn);
                        OnEnd(onStageEnd, "Ticket number generation");

                        // ── Status resolution (WHO-1 seeding flags) ───────────
                        bool seedManagerApproval;
                        bool seedItHeadApproval;
                        ApprovalAuthorityRules.ResolveSeedingFlags(
                            requestType.Code,
                            requestType.RequiresManagerApproval,
                            requestType.RequiresItHeadApproval,
                            out seedManagerApproval,
                            out seedItHeadApproval);

                        string itHeadCode = null;
                        var skipDuplicateItHead = false;
                        if (seedItHeadApproval)
                        {
                            itHeadCode = ResolveActiveItHead(context);
                            var itHeadIsActive = context.UserMasters
                                .AsNoTracking()
                                .Any(u => u.EmployeeCode == itHeadCode && u.EmployeeStatus == "Active");
                            if (!itHeadIsActive)
                            {
                                throw new InvalidOperationException(
                                    "IT Head approval is enabled for this request type, "
                                    + "but no active IT Head approver is configured. "
                                    + "Please contact an ITSM administrator.");
                            }

                            if (string.Equals(
                                requester.EmployeeCode,
                                itHeadCode,
                                StringComparison.OrdinalIgnoreCase))
                            {
                                throw new InvalidOperationException(
                                    "Requester cannot be the IT Head approver on their own ticket.");
                            }

                            if (seedManagerApproval
                                && string.Equals(
                                    requester.ReportingManagerCode,
                                    itHeadCode,
                                    StringComparison.OrdinalIgnoreCase))
                            {
                                skipDuplicateItHead = true;
                            }
                        }

                        var statusId = ResolveInitialStatusId(
                            context, seedManagerApproval || seedItHeadApproval);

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

                        // ── Audit log ────────────────────────────────────────
                        var createDetail = ticket.TicketNumber;
                        if (skipDuplicateItHead)
                        {
                            createDetail = ticket.TicketNumber
                                + "; IT Head row skipped because that employee is already the Manager approver.";
                        }

                        context.TicketAuditLogs.Add(new TicketAuditLog
                        {
                            TicketId = ticket.Id,
                            CompanyId = ticket.CompanyId.Value,
                            ActionType = "Created",
                            OldValue = null,
                            NewValue = (seedManagerApproval || seedItHeadApproval)
                                ? "Pending Approval" : "New",
                            Detail = createDetail,
                            ActorCode = requester.EmployeeCode,
                            ActionedOn = createdOn
                        });
                        OnBegin(onStageBegin, "Audit log (SaveChanges)");
                        context.SaveChanges();
                        OnEnd(onStageEnd, "Audit log (SaveChanges)");

                        // ── Manager approval row (SR / non-CR WHO-1) ──────────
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
                                "Ticket " + ticket.TicketNumber + " is waiting for your approval.");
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
                            ItsmNotification.EnqueueForEmployee(
                                context,
                                ticket.Id,
                                itHeadCode,
                                "ITSM Approval Requested: " + ticket.TicketNumber,
                                "Ticket " + ticket.TicketNumber + " is waiting for your approval.");
                            OnEnd(onStageEnd, "IT Head approval");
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
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        if (IsDuplicateTicketNumber(ex))
                        {
                            throw new InvalidOperationException(
                                "A ticket with this number already exists. Create the ticket again.",
                                ex);
                        }

                        throw;
                    }
                }
            }
        }

        /// <summary>
        /// Resolves the active IT Head approver from itsm.MST_ApprovalConfiguration.
        /// Returns the EmployeeCode of the single active IT Head.
        /// Throws if no active configuration exists.
        /// </summary>
        private static string ResolveActiveItHead(ItsmDbContext context)
        {
            var config = context.ApprovalConfigurations
                .AsNoTracking()
                .FirstOrDefault(ac => ac.IsActive);

            if (config == null || string.IsNullOrWhiteSpace(config.ItHeadApproverCode))
            {
                throw new InvalidOperationException(
                    "IT Head approval is enabled for this request type, "
                    + "but no active IT Head approver is configured. "
                    + "Please contact an ITSM administrator.");
            }

            return config.ItHeadApproverCode;
        }

        /// <summary>
        /// Resolves legacy MST_UserMaster.PlantId (PlantID_ID business key) to
        /// MST_Plant.Id (identity PK) for the Tickets.PlantId FK.
        ///
        /// Returns NULL when:
        ///   - PlantId &lt;= 0 (no plant assignment — Corporate Office)
        ///   - Zero MST_Plant rows match PlantID_ID
        ///   - Multiple MST_Plant rows match PlantID_ID (ambiguous — data quality issue)
        ///
        /// Returns MST_Plant.Id only when exactly one row matches (deterministic).
        /// Does NOT use FirstOrDefault, Min, Max, or any ordering to break ties.
        /// </summary>
        private static int? ResolvePlantId(ItsmDbContext context, int legacyPlantId)
        {
            if (legacyPlantId <= 0)
            {
                return null;
            }

            var matchingPlantIds = context.Plants
                .AsNoTracking()
                .Where(p => p.PlantID_ID == legacyPlantId)
                .Select(p => (int?)p.Id)
                .ToList();

            if (matchingPlantIds.Count == 1)
            {
                return matchingPlantIds[0];
            }

            // Zero matches: PlantID_ID does not exist in MST_Plant.
            // Multiple matches: PlantID_ID is ambiguous (e.g. 3277 → Id 40 + 41).
            // In both cases, return NULL (Corporate Office / unresolved).
            return null;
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

            LockTicketNumberSeries(context, requestType.Id, numberPrefix);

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
                        if (n != null
                            && n.Length >= numberPrefix.Length + 4
                            && int.TryParse(n.Substring(n.Length - 4), out seq))
                        {
                            return seq;
                        }

                        return 0;
                    })
                    .DefaultIfEmpty(0)
                    .Max() + 1;
            }

            if (nextSequence > 9999)
            {
                throw new InvalidOperationException(
                    "Ticket number sequence for " + numberPrefix + " is exhausted.");
            }

            return numberPrefix + nextSequence.ToString("D4", CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Serializes allocation for one request type and monthly prefix.
        /// The lock owner is the current transaction, so it covers the insert
        /// and is released by commit or rollback. No schema object is added.
        /// </summary>
        private static void LockTicketNumberSeries(
            ItsmDbContext context,
            int requestTypeId,
            string numberPrefix)
        {
            var current = context.Database.CurrentTransaction;
            if (current == null)
            {
                throw new InvalidOperationException(
                    "Ticket number allocation requires an open transaction.");
            }

            var resource = "ITSM.TicketNumber."
                + requestTypeId.ToString(CultureInfo.InvariantCulture)
                + "."
                + numberPrefix;
            var connection = context.Database.Connection;
            if (connection.State != ConnectionState.Open)
            {
                connection.Open();
            }

            using (var command = connection.CreateCommand())
            {
                command.Transaction = current.UnderlyingTransaction;
                command.CommandText =
                    "DECLARE @result int; "
                    + "EXEC @result = sp_getapplock "
                    + "@Resource = @resource, @LockMode = 'Exclusive', "
                    + "@LockOwner = 'Transaction', @LockTimeout = 10000; "
                    + "SELECT @result;";
                var parameter = command.CreateParameter();
                parameter.ParameterName = "@resource";
                parameter.Value = resource;
                command.Parameters.Add(parameter);

                var lockResult = Convert.ToInt32(
                    command.ExecuteScalar(),
                    CultureInfo.InvariantCulture);
                if (lockResult < 0)
                {
                    throw new InvalidOperationException(
                        "Ticket number allocation is busy. Create the ticket again.");
                }
            }
        }

        private static bool IsDuplicateTicketNumber(Exception exception)
        {
            for (var current = exception; current != null; current = current.InnerException)
            {
                var sqlException = current as SqlException;
                if (sqlException == null)
                {
                    continue;
                }

                foreach (SqlError error in sqlException.Errors)
                {
                    if (error == null
                        || (error.Number != 2601 && error.Number != 2627)
                        || error.Message == null
                        || error.Message.IndexOf(
                            "'" + Ticket.TicketNumberUniqueIndexName + "'",
                            StringComparison.Ordinal) < 0)
                    {
                        continue;
                    }

                    return true;
                }
            }

            return false;
        }

        private static int ResolveInitialStatusId(ItsmDbContext context, bool requiresApproval)
        {
            var statusName = requiresApproval ? "Pending Approval" : "New";
            var statusId = context.TicketStatuses
                .AsNoTracking()
                .Where(s => s.IsActive && s.Name == statusName)
                .Select(s => (int?)s.Id)
                .FirstOrDefault();

            if (statusId.HasValue)
            {
                return statusId.Value;
            }

            // Fallback to any active non-terminal status if seed names differ.
            var fallback = context.TicketStatuses
                .AsNoTracking()
                .Where(s => s.IsActive && !s.IsTerminal)
                .OrderBy(s => s.Id)
                .Select(s => (int?)s.Id)
                .FirstOrDefault();

            if (!fallback.HasValue)
            {
                throw new InvalidOperationException(
                    "No active ticket status found in MST_TicketStatus. Seed statuses before creating tickets.");
            }

            return fallback.Value;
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
                }
            }

            if (string.IsNullOrWhiteSpace(recipientEmail))
            {
                return;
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

            var body = new StringBuilder();
            body.Append("<p>A new ITSM ticket has been created.</p>");
            body.Append("<p><strong>Ticket:</strong> ").Append(ticket.TicketNumber).Append("<br/>");
            body.Append("<strong>Title:</strong> ").Append(System.Net.WebUtility.HtmlEncode(ticket.Title)).Append("<br/>");
            if (slaStartTime.HasValue && slaDueDate.HasValue)
            {
                body.Append("<strong>SLA Start:</strong> ").Append(slaStartTime.Value.ToString("dd-MMM-yyyy HH:mm")).Append("<br/>");
                body.Append("<strong>SLA Due:</strong> ").Append(slaDueDate.Value.ToString("dd-MMM-yyyy HH:mm"));
            }
            else
            {
                body.Append("<strong>SLA:</strong> Not configured (no applicable R7 policy)");
            }
            body.Append("</p>");
            body.Append("<p><a href=\"").Append(ticketLink).Append("\">View ticket</a></p>");
            body.Append("<hr />");
            body.Append("<p style=\"color:#666;font-size:12px;\">");
            body.Append("This is an automated message from the ITSM system. ");
            body.Append("<strong>Do not reply to this email.</strong> ");
            body.Append("To view or update this ticket, use the link above.");
            body.Append("</p>");

            ItsmNotification.Enqueue(
                context,
                ticket.Id,
                recipientEmail,
                recipientName,
                "ITSM Ticket Created: " + ticket.TicketNumber,
                body.ToString());
        }
    }
}
