// ========================================================================
// When: 2026-08-21
// What: Ticket detail from Ticket.CompanyId; AsNoTracking Select into DTO;
//       CompanyName via dbo.MST_Company.Company_ID; CanViewTicket;
//       CanAddInternalNote requires CanProcessTicket. The conversation is
//       visible to the requester, the assignee, every approver, and the
//       agents who hold the ticket or will take it. Internal notes stay
//       hidden from the requester.
// Why: View is not process. People on the transaction can read the
//      conversation. Only the assignee who can process may add an
//      internal note.
// ========================================================================

using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Data.SqlClient;
using System.Linq;
using AnmolDristi.ITSM.DAL;

namespace AnmolDristi.ITSM.BLL
{
    public class TicketDetailDto
    {
        public int Id { get; set; }
        public string TicketNumber { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public string RequesterCode { get; set; }
        public string RequesterName { get; set; }
        public string AssigneeCode { get; set; }
        public string AssigneeName { get; set; }
        public int RequestTypeId { get; set; }
        public string RequestTypeCode { get; set; }
        public string RequestTypeName { get; set; }
        public string CategoryName { get; set; }
        public string SubCategoryName { get; set; }
        public string ItemName { get; set; }
        public string BranchName { get; set; }
        public string ImpactName { get; set; }
        public string UrgencyName { get; set; }
        public int ImpactId { get; set; }
        public int UrgencyId { get; set; }
        public string PriorityName { get; set; }
        public int PriorityId { get; set; }
        public int StatusId { get; set; }
        public string StatusName { get; set; }
        public bool IsTerminal { get; set; }
        public string ResolutionText { get; set; }
        public byte? CsatScore { get; set; }
        public string CsatFeedback { get; set; }
        public DateTime CreatedOn { get; set; }
        public DateTime? ResolvedOn { get; set; }
        public DateTime? ClosedOn { get; set; }
        public string CreatedByCode { get; set; }
        public int? CompanyId { get; set; }
        public string CompanyName { get; set; }
        public bool CanApprove { get; set; }
        public bool CanReject { get; set; }
        public bool CanProcess { get; set; }
        public bool CanTakeOwnership { get; set; }
        public bool CanGroupAssign { get; set; }
        public bool CanComment { get; set; }
        public bool CanAddInternalNote { get; set; }
        public int BranchId { get; set; }

        /// <summary>Tickets.ServiceBranchId (MST_Branch.Id); null = none.</summary>
        public int? ServiceBranchId { get; set; }

        /// <summary>MST_Branch.Branch_Description of ServiceBranchId; null = none.</summary>
        public string ServiceBranchName { get; set; }
        public int CategoryId { get; set; }
        public int SubCategoryId { get; set; }
        public int? ItemId { get; set; }
        public int? SupportGroupId { get; set; }

        /// <summary>
        /// Group used for team actions after a HOD-to-Team-Leader handoff.
        /// Equals SupportGroupId when no handoff applies.
        /// </summary>
        public int? WorkingSupportGroupId { get; set; }

        public byte[] RowVersion { get; set; }
        public List<TicketCommentDto> Comments { get; set; }
        public List<TicketMailLogDto> MailLog { get; set; }
        public List<TicketMailStepDto> MailSteps { get; set; }
        public bool MailLogShowsAll { get; set; }
        public List<TicketApprovalDto> Approvals { get; set; }
        public List<TicketAuditLogDto> AuditHistory { get; set; }
        public List<TicketStatusDto> AvailableStatuses { get; set; }
        public List<TicketAttachmentDto> Attachments { get; set; }
        public bool HasResolutionAttachment { get; set; }
        public bool HasCurrentResolutionAttachment { get; set; }
    }

    /// <summary>
    /// A person on the ticket (assignee or requester), for the profile panel
    /// opened from the Assignee and Requester cards.
    /// Read-only identity details from dbo.MST_UserMaster; no credentials.
    /// </summary>
    public class EmployeeProfileDto
    {
        public string EmployeeCode { get; set; }
        public string EmployeeName { get; set; }
        public string Email { get; set; }
        public string Mobile { get; set; }
        public string BranchName { get; set; }
        public string ReportingManagerName { get; set; }
        public string ReportingManagerCode { get; set; }
    }

    public class TicketAttachmentDto
    {
        public int Id { get; set; }
        public string FileName { get; set; }
        public DateTime UploadedOn { get; set; }
        public string AttachmentPurpose { get; set; }
        public string UploadedByName { get; set; }
    }

    public class TicketMailStepDto
    {
        public string EventKey { get; set; }
        public string Label { get; set; }
        public string Status { get; set; }
        public int LatestQueueId { get; set; }
        public List<TicketMailLogDto> Notices { get; set; }
    }

    public class TicketMailLogDto
    {
        public int Id { get; set; }
        public string EventKey { get; set; }
        public string EventLabel { get; set; }
        public string RecipientName { get; set; }
        public string QueuedAddress { get; set; }
        public string CurrentAddress { get; set; }
        public string Subject { get; set; }
        public string BodyText { get; set; }
        public string Status { get; set; }
        public string ErrorMessage { get; set; }
        public string QueuedOnText { get; set; }
        public string SentOnText { get; set; }
    }

    /// <summary>
    /// Column shape for the shared queue read. Names match dbo.NotificationQueue.
    /// </summary>
    public class TicketMailQueueRow
    {
        public int Id { get; set; }
        public string RecipientName { get; set; }
        public string RecipientEmail { get; set; }
        public string Subject { get; set; }
        public string Body { get; set; }
        public string Status { get; set; }
        public string ErrorMessage { get; set; }
        public DateTime CreatedOn { get; set; }
        public DateTime? SentOn { get; set; }
    }

    public class TicketCommentDto
    {
        public int Id { get; set; }
        public string CommentText { get; set; }
        public string CreatedByCode { get; set; }
        public string CreatedByName { get; set; }
        public DateTime CreatedOn { get; set; }
        public bool IsInternal { get; set; }
    }

    public class TicketApprovalDto
    {
        public int Id { get; set; }
        public string ApprovalLevel { get; set; }
        public string ApproverCode { get; set; }
        public string ApproverName { get; set; }
        public string ApprovalStatus { get; set; }
        public string Comments { get; set; }
        public DateTime? ActionedOn { get; set; }
        public DateTime CreatedOn { get; set; }
        public string GapText { get; set; }
    }

    public class TicketAuditLogDto
    {
        public string ActionType { get; set; }
        public string OldValue { get; set; }
        public string NewValue { get; set; }
        public string Detail { get; set; }
        public string ActorName { get; set; }
        public string ActorCode { get; set; }
        public string GapText { get; set; }
        public DateTime ActionedOn { get; set; }
    }

    public class TicketStatusDto
    {
        public int Id { get; set; }
        public string Name { get; set; }
    }

    /// <summary>
    /// Read-only ticket detail. Tenant is Ticket.CompanyId (immutable snapshot).
    /// View uses CanViewTicket; TicketId is not sufficient authorization.
    /// </summary>
    public class TicketDetailService
    {
        /// <summary>
        /// Profile of the assignee or requester of a ticket. Call only after
        /// <see cref="GetTicketDetail"/> has authorized the viewer; the
        /// employee code comes from that ticket. Returns null when the
        /// code is blank or has no user row.
        /// MST_UserMaster.BranchId holds the legacy Branch_ID business key,
        /// so the branch is matched on Branch_ID, not MST_Branch.Id.
        /// </summary>
        public EmployeeProfileDto GetEmployeeProfile(string employeeCode)
        {
            if (string.IsNullOrWhiteSpace(employeeCode))
            {
                return null;
            }

            var code = employeeCode.Trim();
            using (var context = new ItsmDbContext())
            {
                var user = context.UserMasters.AsNoTracking()
                    .Where(u => u.EmployeeCode == code)
                    .Select(u => new
                    {
                        u.EmployeeCode,
                        u.EmployeeName,
                        u.Email,
                        u.Mobile,
                        u.BranchId,
                        u.ReportingManager,
                        u.ReportingManagerCode
                    })
                    .FirstOrDefault();
                if (user == null)
                {
                    return null;
                }

                var branchName = context.Branches.AsNoTracking()
                    .Where(b => b.Branch_ID == user.BranchId)
                    .Select(b => b.Branch_Description)
                    .FirstOrDefault();

                var managerCode = string.IsNullOrWhiteSpace(user.ReportingManagerCode)
                    ? null
                    : user.ReportingManagerCode.Trim();
                var managerName = string.IsNullOrWhiteSpace(user.ReportingManager)
                    ? null
                    : user.ReportingManager.Trim();
                if (managerName == null && managerCode != null)
                {
                    managerName = context.UserMasters.AsNoTracking()
                        .Where(m => m.EmployeeCode == managerCode)
                        .Select(m => m.EmployeeName)
                        .FirstOrDefault();
                }

                return new EmployeeProfileDto
                {
                    EmployeeCode = user.EmployeeCode,
                    EmployeeName = user.EmployeeName,
                    Email = user.Email,
                    Mobile = user.Mobile,
                    BranchName = branchName,
                    ReportingManagerName = managerName,
                    ReportingManagerCode = managerCode
                };
            }
        }

        /// <summary>
        /// Returns ticket detail with full authorization check.
        /// The hasTicketViewPermission and authorizedCompanyId parameters
        /// are resolved by the UI layer (BasePage.HasPermission + tenant
        /// resolution). BLL remains System.Web-agnostic.
        /// </summary>
        public TicketDetailDto GetTicketDetail(
            int ticketId,
            string actorCode,
            bool hasTicketViewPermission,
            int authorizedCompanyId)
        {
            if (string.IsNullOrWhiteSpace(actorCode))
            {
                throw new ArgumentException("Actor is required.", "actorCode");
            }

            var actorCompanyId = ItsmTenantContext.ResolveCompanyId(actorCode);
            if (actorCompanyId <= 0 || actorCompanyId != authorizedCompanyId)
            {
                return null;
            }

            using (var context = new ItsmDbContext())
            {
                var dto = (from t in context.Tickets.AsNoTracking()
                           where t.Id == ticketId && t.CompanyId == actorCompanyId
                           join c in context.Companies.AsNoTracking()
                               on t.CompanyId equals (int?)c.Company_ID into companyJoin
                           from c in companyJoin.DefaultIfEmpty()
                           select new TicketDetailDto
                           {
                               Id = t.Id,
                               TicketNumber = t.TicketNumber,
                               Title = t.Title,
                               Description = t.Description,
                               RequesterCode = t.RequesterCode,
                               RequesterName = t.Requester != null ? t.Requester.EmployeeName : t.RequesterCode,
                               AssigneeCode = t.AssigneeCode,
                               AssigneeName = t.Assignee != null ? t.Assignee.EmployeeName : "Unassigned",
                               RequestTypeId = t.RequestTypeId,
                               RequestTypeCode = t.RequestType.Code,
                               RequestTypeName = t.RequestType.Code + " - " + t.RequestType.Name,
                               CategoryName = t.Category.Name,
                               SubCategoryName = t.SubCategory != null ? t.SubCategory.Name : null,
                               ItemName = t.Item != null ? t.Item.Name : null,
                               BranchName = t.Branch.Branch_Description,
                               ImpactName = t.Impact.Name,
                               UrgencyName = t.Urgency.Name,
                               ImpactId = t.ImpactId,
                               UrgencyId = t.UrgencyId,
                               PriorityName = t.Priority.Name,
                               PriorityId = t.PriorityId,
                               StatusId = t.StatusId,
                               StatusName = t.Status.Name,
                               IsTerminal = t.Status.IsTerminal,
                               ResolutionText = t.ResolutionText,
                               CsatScore = t.CsatScore,
                               CsatFeedback = t.CsatFeedback,
                               CreatedOn = t.CreatedOn,
                               ResolvedOn = t.ResolvedOn,
                               ClosedOn = t.ClosedOn,
                               CreatedByCode = t.CreatedByCode,
                               CompanyId = t.CompanyId,
                               CompanyName = c != null ? c.Company_Description : null,
                               BranchId = t.BranchId,
                               ServiceBranchId = t.ServiceBranchId,
                               CategoryId = t.CategoryId,
                               SubCategoryId = t.SubCategoryId,
                               ItemId = t.ItemId,
                               SupportGroupId = t.SupportGroupId,
                               RowVersion = t.RowVersion
                           }).FirstOrDefault();

                if (dto == null)
                {
                    return null;
                }

                dto.AssigneeName = MasterDataApprovalRules.AssigneeDisplay(
                    dto.RequestTypeCode,
                    dto.AssigneeCode,
                    string.Equals(dto.AssigneeName, MasterDataApprovalRules.UnassignedLabel, StringComparison.OrdinalIgnoreCase)
                        ? null
                        : dto.AssigneeName);

                if (dto.ServiceBranchId.HasValue)
                {
                    var serviceBranchId = dto.ServiceBranchId.Value;
                    var serviceBranchName = context.Branches.AsNoTracking()
                        .Where(b => b.Id == serviceBranchId)
                        .Select(b => b.Branch_Description)
                        .FirstOrDefault();
                    dto.ServiceBranchName = ServiceBranchLookupService.BranchName(serviceBranchName, serviceBranchId);
                }

                if (!ItsmTicketAccess.CanViewTicket(
                    context,
                    ticketId,
                    actorCode,
                    dto.RequesterCode,
                    dto.AssigneeCode,
                    hasTicketViewPermission,
                    authorizedCompanyId,
                    dto.CompanyId,
                    dto.BranchId,
                    dto.CategoryId,
                    dto.SubCategoryId,
                    dto.ItemId,
                    dto.SupportGroupId))
                {
                    return null;
                }

                // 2026-12-28: also the QA owner's row while a delegation runs.
                var actionable = MasterDataApprovalAccess.FindActionable(
                    context, ticketId, dto.CompanyId, actorCode);
                var pendingLevel = actionable == null ? null : actionable.Row.ApprovalLevel;
                var managerStillPending = context.TicketApprovals
                    .AsNoTracking()
                    .Any(a => a.TicketId == ticketId
                              && a.ApprovalLevel == "Manager"
                              && a.ApprovalStatus == "Pending");
                var actorIsRequester = TicketActionPolicy.SameCode(actorCode, dto.RequesterCode);
                dto.CanReject = pendingLevel != null
                    && !actorIsRequester
                    && dto.StatusName == "Pending Approval";
                dto.CanApprove = dto.CanReject
                    && ApprovalPendingSelectionRules.CanApproveSelectedLevel(pendingLevel, managerStillPending);
                dto.CanProcess = ItsmTicketAccess.CanProcessTicket(actorCode, dto.AssigneeCode)
                    && !dto.IsTerminal
                    && dto.StatusName != "Pending Approval";
                dto.CanComment = ItsmTicketAccess.CanComment(actorCode, dto.RequesterCode, dto.AssigneeCode);
                dto.CanAddInternalNote = dto.CanProcess;

                var isUnassigned = string.IsNullOrWhiteSpace(dto.AssigneeCode)
                    && !dto.IsTerminal
                    && MasterDataApprovalRules.AgentAssignmentExpected(dto.RequestTypeCode);
                // Phase E (2026-12-04): mapped-agent check is company-scoped
                // (Ticket.CompanyId). A missing company is never a mapped agent.
                // 2026-12-21: it routes with the ticket's request type and
                // service branch, never the home branch (BranchId).
                var isMappedAgent = isUnassigned
                    && dto.CompanyId.HasValue
                    && DispatchService.IsMappedAgent(
                        context,
                        dto.CompanyId.Value,
                        dto.RequestTypeId,
                        dto.ServiceBranchId,
                        dto.CategoryId,
                        dto.SubCategoryId,
                        dto.ItemId,
                        actorCode);
                // What: Group membership for claim (unassigned) and peer reassign
                //       (already assigned). Admin/Manager roles alone do not grant.
                // Why:  Phase E allows any active same-group member to reassign an
                //       already-assigned group ticket with a mandatory reason.
                // When: 2026-12-04
                var workingGroupId = dto.CompanyId.HasValue
                    ? HodTeamLeaderHandoffAccess.ResolveWorkingGroupId(
                        context, dto.SupportGroupId, dto.AssigneeCode, dto.CompanyId.Value)
                    : dto.SupportGroupId;
                dto.WorkingSupportGroupId = workingGroupId;
                var isActiveGroupMember = !dto.IsTerminal
                    && dto.CompanyId.HasValue
                    && workingGroupId.HasValue
                    && ItsmTicketAccess.IsActiveGroupMember(
                        context, workingGroupId.Value, actorCode, dto.CompanyId.Value);
                var isGroupMemberUnassigned = isUnassigned && isActiveGroupMember;
                var canClaimFromTeamLeader = !dto.IsTerminal
                    && !isUnassigned
                    && dto.CompanyId.HasValue
                    && workingGroupId.HasValue
                    && HodTeamLeaderHandoffRules.CanTakeOwnershipFromTeamLeader(
                        ItsmTicketAccess.LoadGroupMemberRows(
                            context, workingGroupId.Value, actorCode, dto.AssigneeCode),
                        workingGroupId.Value,
                        dto.CompanyId.Value,
                        dto.AssigneeCode,
                        actorCode,
                        ItsmTicketAccess.LoadEmployee(context, actorCode));

                // Group-owned: membership required (mapped-only insufficient).
                // Pending Approval: hide Take ownership (BLL still enforces).
                // A team member may also take a ticket held by that group's
                // Team Leader after a HOD handoff.
                dto.CanTakeOwnership = MasterDataApprovalRules.AgentAssignmentExpected(dto.RequestTypeCode)
                    && !string.Equals(
                        dto.StatusName,
                        PendingApprovalAssignmentRules.PendingApprovalStatus,
                        StringComparison.Ordinal)
                    && (SupportGroupRules.AllowTakeOwnership(
                            workingGroupId,
                            isMappedAgent,
                            isGroupMemberUnassigned)
                        || canClaimFromTeamLeader);
                dto.CanGroupAssign = isActiveGroupMember
                    && MasterDataApprovalRules.AgentAssignmentExpected(dto.RequestTypeCode);

                var commentsQuery = context.TicketComments
                    .AsNoTracking()
                    .Where(c => c.TicketId == ticketId);

                var isAssignee = TicketActionPolicy.SameCode(actorCode, dto.AssigneeCode);
                var isApprover = context.TicketApprovals
                    .AsNoTracking()
                    .Any(a => a.TicketId == ticketId
                              && a.ApproverCode == actorCode
                              && a.ApprovalStatus != WorkflowRetriggerRules.SupersededStatus)
                    || actionable != null
                    || MasterDataApprovalAccess.ActedAsDelegate(context, ticketId, actorCode);
                var willAct = isMappedAgent || isActiveGroupMember;
                var seesInternalNotes = !actorIsRequester
                    && (isAssignee || isApprover || willAct);
                if (!seesInternalNotes)
                {
                    commentsQuery = commentsQuery.Where(c => !c.IsInternal);
                }

                dto.Comments = commentsQuery
                    .OrderByDescending(c => c.CreatedOn)
                    .Select(c => new TicketCommentDto
                    {
                        Id = c.Id,
                        CommentText = c.CommentText,
                        CreatedByCode = c.CreatedByCode,
                        CreatedByName = c.CreatedBy != null
                            ? c.CreatedBy.EmployeeName
                            : c.CreatedByCode,
                        CreatedOn = c.CreatedOn,
                        IsInternal = c.IsInternal
                    })
                    .ToList();

                var approvalRows = context.TicketApprovals
                    .AsNoTracking()
                    .Where(a => a.TicketId == ticketId)
                    .Select(a => new TicketApprovalDto
                    {
                        Id = a.Id,
                        ApprovalLevel = a.ApprovalLevel,
                        ApproverCode = a.ApproverCode,
                        ApproverName = a.Approver != null
                            ? a.Approver.EmployeeName
                            : a.ApproverCode,
                        ApprovalStatus = a.ApprovalStatus,
                        Comments = a.Comments,
                        ActionedOn = a.ActionedOn,
                        CreatedOn = a.CreatedOn
                    })
                    .ToList();
                MarkDelegatedApproval(context, ticketId, approvalRows);
                dto.Approvals = ApprovalHistoryDisplay.Order(
                    approvalRows,
                    a => a.ApprovalLevel,
                    a => a.CreatedOn,
                    a => a.Id);

                dto.AuditHistory = (from a in context.TicketAuditLogs.AsNoTracking()
                                    where a.TicketId == ticketId
                                    join u in context.UserMasters.AsNoTracking()
                                        on a.ActorCode equals u.EmployeeCode into actorJoin
                                    from u in actorJoin.DefaultIfEmpty()
                                    orderby a.ActionedOn descending
                                    select new TicketAuditLogDto
                                    {
                                        ActionType = a.ActionType,
                                        OldValue = a.OldValue,
                                        NewValue = a.NewValue,
                                        Detail = a.Detail,
                                        ActorName = u != null ? u.EmployeeName : a.ActorCode,
                                        ActorCode = a.ActorCode,
                                        ActionedOn = a.ActionedOn
                                    }).ToList();

                dto.Attachments = (from a in context.TicketAttachments.AsNoTracking()
                                   where a.TicketId == ticketId
                                   join u in context.UserMasters.AsNoTracking()
                                       on a.UploadedByCode equals u.EmployeeCode into uploaderJoin
                                   from u in uploaderJoin.DefaultIfEmpty()
                                   orderby a.UploadedOn, a.Id
                                   select new TicketAttachmentDto
                                   {
                                       Id = a.Id,
                                       FileName = a.FileName,
                                       UploadedOn = a.UploadedOn,
                                       AttachmentPurpose = a.AttachmentPurpose,
                                       UploadedByName = u != null ? u.EmployeeName : a.UploadedByCode
                                   }).ToList();
                ApplyResolutionFlags(dto);

                var allowedNames = TicketActionPolicy.AllowedTargetNames(
                    dto.StatusName,
                    dto.IsTerminal,
                    actorCode,
                    dto.RequesterCode,
                    dto.AssigneeCode,
                    authorizedCompanyId,
                    dto.CompanyId,
                    dto.ResolvedOn,
                    DateTime.Now);
                dto.AvailableStatuses = context.TicketStatuses
                    .AsNoTracking()
                    .Where(s => s.IsActive && allowedNames.Contains(s.Name))
                    .OrderBy(s => s.Name)
                    .Select(s => new TicketStatusDto
                    {
                        Id = s.Id,
                        Name = s.Name
                    })
                    .ToList();
                LoadMailLog(context, dto, actorCode);
                return dto;
            }
        }

        private static void LoadMailLog(ItsmDbContext context, TicketDetailDto dto, string actorCode)
        {
            // Ticket Detail already passed CanViewTicket. Lifecycle email
            // status is ticket-scoped for every authorized viewer so the
            // matrix steps stay visible to agents and admins, not only the
            // current assignee.
            dto.MailLogShowsAll = true;
            var actorName = context.UserMasters
                .AsNoTracking()
                .Where(u => u.EmployeeCode == actorCode)
                .Select(u => u.EmployeeName)
                .FirstOrDefault();
            var queued = context.Database.SqlQuery<TicketMailQueueRow>(
                "SELECT Id, RecipientName, RecipientEmail, Subject, Body, Status, ErrorMessage, CreatedOn, SentOn "
                + "FROM dbo.NotificationQueue "
                + "WHERE FormSubmissionId = @ticketId AND SourceModule = 'ITSM' "
                + "ORDER BY CreatedOn, Id",
                new SqlParameter("@ticketId", dto.Id)).ToList();

            var people = dto.CompanyId.HasValue
                ? context.UserMasters.AsNoTracking()
                    .Where(user => user.CompanyId == dto.CompanyId.Value && user.EmployeeStatus == "Active")
                    .Select(user => new { user.EmployeeCode, user.EmployeeName, user.Email })
                    .ToList()
                    .Select(user => new ItsmMailResend.Person
                    {
                        Code = user.EmployeeCode,
                        Name = user.EmployeeName,
                        Email = user.Email
                    })
                    .ToList()
                : new List<ItsmMailResend.Person>();
            dto.MailLog = new List<TicketMailLogDto>();
            for (var i = 0; i < queued.Count; i++)
            {
                var row = queued[i];
                if (!dto.MailLogShowsAll
                    && !ItsmNotificationMailLogRules.IsAddressedTo(row.RecipientName, actorName))
                {
                    continue;
                }

                ItsmMailResend.Person current;
                ItsmMailResend.MatchByName(people, row.RecipientName, out current);
                var eventKey = ItsmNotificationMailStepRules.ResolveEventKey(row.Subject);
                dto.MailLog.Add(new TicketMailLogDto
                {
                    Id = row.Id,
                    EventKey = eventKey,
                    EventLabel = ItsmNotificationMailStepRules.ResolveLabel(eventKey),
                    RecipientName = row.RecipientName ?? string.Empty,
                    QueuedAddress = row.RecipientEmail ?? string.Empty,
                    CurrentAddress = current == null ? string.Empty : (current.Email ?? string.Empty).Trim(),
                    Subject = row.Subject ?? string.Empty,
                    BodyText = ItsmNotificationMailLogRules.ToReadableBody(row.Body),
                    Status = row.Status ?? string.Empty,
                    ErrorMessage = row.ErrorMessage ?? string.Empty,
                    QueuedOnText = row.CreatedOn.ToString("dd-MMM-yyyy HH:mm"),
                    SentOnText = row.SentOn.HasValue
                        ? row.SentOn.Value.ToString("dd-MMM-yyyy HH:mm")
                        : string.Empty
                });
            }

            dto.MailSteps = BuildMailSteps(dto.MailLog);
        }

        private static List<TicketMailStepDto> BuildMailSteps(List<TicketMailLogDto> notices)
        {
            var steps = new List<TicketMailStepDto>();
            if (notices == null || notices.Count == 0)
            {
                return steps;
            }

            var byKey = new Dictionary<string, TicketMailStepDto>(StringComparer.OrdinalIgnoreCase);
            var catalog = ItsmNotificationEventKeys.All();
            for (var c = 0; c < catalog.Count; c++)
            {
                var definition = catalog[c];
                var step = new TicketMailStepDto
                {
                    EventKey = definition.EventKey,
                    Label = definition.Label,
                    Notices = new List<TicketMailLogDto>()
                };
                byKey[definition.EventKey] = step;
                steps.Add(step);
            }

            TicketMailStepDto otherStep = null;
            for (var i = 0; i < notices.Count; i++)
            {
                var notice = notices[i];
                var key = string.IsNullOrWhiteSpace(notice.EventKey)
                    ? ItsmNotificationMailStepRules.OtherEventKey
                    : notice.EventKey;
                TicketMailStepDto step;
                if (!byKey.TryGetValue(key, out step))
                {
                    if (otherStep == null)
                    {
                        otherStep = new TicketMailStepDto
                        {
                            EventKey = ItsmNotificationMailStepRules.OtherEventKey,
                            Label = ItsmNotificationMailStepRules.OtherLabel,
                            Notices = new List<TicketMailLogDto>()
                        };
                        byKey[ItsmNotificationMailStepRules.OtherEventKey] = otherStep;
                        steps.Add(otherStep);
                    }

                    step = otherStep;
                }

                step.Notices.Add(notice);
                if (notice.Id >= step.LatestQueueId)
                {
                    step.LatestQueueId = notice.Id;
                }
            }

            var visible = new List<TicketMailStepDto>();
            for (var s = 0; s < steps.Count; s++)
            {
                var step = steps[s];
                if (step.Notices == null || step.Notices.Count == 0)
                {
                    continue;
                }

                var statuses = new List<string>();
                for (var n = 0; n < step.Notices.Count; n++)
                {
                    statuses.Add(step.Notices[n].Status);
                }

                step.Status = ItsmNotificationMailStepRules.SummariseStatus(statuses);
                visible.Add(step);
            }

            return visible;
        }

        /// <summary>
        /// The approval row keeps the QA owner as approver. When a delegate
        /// decided it, the card names both people.
        /// </summary>
        private static void MarkDelegatedApproval(
            ItsmDbContext context, int ticketId, List<TicketApprovalDto> rows)
        {
            if (!rows.Any(r => MasterDataApprovalRules.IsMasterOwnerLevel(r.ApprovalLevel)))
            {
                return;
            }

            var request = SkuRequestService.Find(context, ticketId);
            if (request == null || string.IsNullOrWhiteSpace(request.OnBehalfOfCode))
            {
                return;
            }

            var row = rows.FirstOrDefault(r =>
                MasterDataApprovalRules.IsMasterOwnerLevel(r.ApprovalLevel)
                && TicketActionPolicy.SameCode(r.ApproverCode, request.OnBehalfOfCode)
                && string.Equals(r.ApprovalStatus, request.FinalAction, StringComparison.OrdinalIgnoreCase));
            if (row != null)
            {
                row.ApproverName = MasterDataApprovalAccess.PersonText(context, request.FinalActionByCode)
                    + " on behalf of " + row.ApproverName;
            }
        }

        private static void ApplyResolutionFlags(TicketDetailDto dto)
        {
            dto.HasResolutionAttachment = false;
            dto.HasCurrentResolutionAttachment = false;
            if (dto.Attachments == null)
            {
                return;
            }

            for (var i = 0; i < dto.Attachments.Count; i++)
            {
                var attachment = dto.Attachments[i];
                if (!string.Equals(
                    attachment.AttachmentPurpose,
                    ResolutionAttachmentRules.PurposeResolution,
                    StringComparison.Ordinal))
                {
                    continue;
                }

                dto.HasResolutionAttachment = true;
                if (ResolutionAttachmentRules.IsCurrent(attachment.UploadedOn, dto.ResolvedOn))
                {
                    dto.HasCurrentResolutionAttachment = true;
                }
            }
        }
    }
}
