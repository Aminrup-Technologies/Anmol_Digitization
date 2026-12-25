// ========================================================================
// When: 2026-12-25
// What: Change Request drafts. An IT Team member can keep a CR unfinished,
//       attach files, set a planned submit date, and submit it later.
// Why:  The team wants to prepare CRs ahead and raise only the finalized
//       ones, on the requirement or the schedule.
// How:  A draft lives in itsm.TicketDrafts and is NOT a ticket: no number,
//       status, approvals, SLA clock, queue entry or mail. Submitting calls
//       the unchanged TicketService.CreateTicket, so every gate (CR
//       eligibility, hierarchy, routing, approver seeding) runs at submit
//       time on the then-current data. Only the owner can see a draft.
// ========================================================================

using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Globalization;
using System.IO;
using System.Linq;
using AnmolDristi.ITSM.DAL;
using AnmolDristi.ITSM.DAL.Entities;

namespace AnmolDristi.ITSM.BLL
{
    public sealed class CrDraftInput
    {
        public int RequestTypeId { get; set; }

        public int? CategoryId { get; set; }

        public int? SubCategoryId { get; set; }

        public int? ItemId { get; set; }

        public int? ImpactId { get; set; }

        public int? UrgencyId { get; set; }

        public int? ServiceBranchId { get; set; }

        public string Title { get; set; }

        public string Description { get; set; }

        public DateTime? PlannedSubmitDate { get; set; }
    }

    public sealed class CrDraftFile
    {
        public int Id { get; set; }

        public string FileName { get; set; }
    }

    public sealed class CrDraftDetail
    {
        public int Id { get; set; }

        public int RequestTypeId { get; set; }

        public int? CategoryId { get; set; }

        public int? SubCategoryId { get; set; }

        public int? ItemId { get; set; }

        public int? ImpactId { get; set; }

        public int? UrgencyId { get; set; }

        public int? ServiceBranchId { get; set; }

        public string Title { get; set; }

        public string Description { get; set; }

        public DateTime? PlannedSubmitDate { get; set; }

        public DateTime UpdatedOn { get; set; }

        public List<CrDraftFile> Files { get; set; }
    }

    public sealed class CrDraftListItem
    {
        public int Id { get; set; }

        public string Title { get; set; }

        public string ParentCategory { get; set; }

        public string Category { get; set; }

        public string Impact { get; set; }

        public string Urgency { get; set; }

        public DateTime? PlannedSubmitDate { get; set; }

        public DateTime UpdatedOn { get; set; }

        public int FileCount { get; set; }

        public string DueLabel { get; set; }

        public bool IsOverdue { get; set; }

        public bool IsDueToday { get; set; }
    }

    public sealed class CrDraftService
    {
        /// <summary>
        /// False when the draft tables have not been created in this database.
        /// Lets the pages hide the feature instead of failing before the
        /// deployment script has run.
        /// </summary>
        public bool IsInstalled()
        {
            try
            {
                using (var context = new ItsmDbContext())
                {
                    var found = context.Database
                        .SqlQuery<int>(
                            "SELECT CASE WHEN OBJECT_ID(N'itsm.TicketDrafts', N'U') IS NOT NULL "
                            + "AND OBJECT_ID(N'itsm.TicketDraftAttachments', N'U') IS NOT NULL "
                            + "THEN 1 ELSE 0 END")
                        .FirstOrDefault();
                    return found == 1;
                }
            }
            catch (DataException)
            {
                return false;
            }
        }

        /// <summary>
        /// Null when this employee may keep Change Request drafts: the same
        /// people who may raise a Change Request.
        /// </summary>
        public string EligibilityBlock(string ownerCode)
        {
            var code = SupportGroupRules.NormalizeEmployeeCode(ownerCode);
            if (code == null)
            {
                return CrDraftRules.NotEligible;
            }

            using (var context = new ItsmDbContext())
            {
                var block = CompanyItTeamAccess.ChangeRequestBlockReason(
                    context,
                    code,
                    ItsmTenantContext.ResolveCompanyId(code));
                return block == null ? null : CrDraftRules.NotEligible;
            }
        }

        /// <summary>Id of the active Change Request type, or 0 when none exists.</summary>
        public int ChangeRequestTypeId()
        {
            using (var context = new ItsmDbContext())
            {
                return context.RequestTypes.AsNoTracking()
                    .Where(r => r.IsActive && r.Code == ApprovalAuthorityRules.ChangeRequestCode)
                    .Select(r => r.Id)
                    .FirstOrDefault();
            }
        }

        /// <summary>
        /// Creates a draft, or updates one the caller owns. Returns its id.
        /// Throws <see cref="InvalidOperationException"/> with a user-facing
        /// message when the draft is refused.
        /// </summary>
        public int Save(string ownerCode, int? draftId, CrDraftInput input, DateTime now)
        {
            if (input == null)
            {
                throw new ArgumentNullException("input");
            }

            var code = SupportGroupRules.NormalizeEmployeeCode(ownerCode);
            if (EligibilityBlock(code) != null)
            {
                throw new InvalidOperationException(CrDraftRules.NotEligible);
            }

            using (var context = new ItsmDbContext())
            {
                var requestTypeCode = context.RequestTypes.AsNoTracking()
                    .Where(r => r.Id == input.RequestTypeId && r.IsActive)
                    .Select(r => r.Code)
                    .FirstOrDefault();
                var titleError = CrDraftRules.ValidateForSave(
                    ApprovalAuthorityRules.IsChangeRequest(requestTypeCode),
                    input.Title);
                if (titleError != null)
                {
                    throw new InvalidOperationException(titleError);
                }

                TicketDraft draft = null;
                if (draftId.HasValue)
                {
                    draft = context.TicketDrafts.FirstOrDefault(
                        d => d.Id == draftId.Value && d.OwnerCode == code);
                    if (draft == null)
                    {
                        throw new InvalidOperationException(CrDraftRules.DraftNotFound);
                    }
                }

                var dateError = CrDraftRules.PlannedDateError(
                    input.PlannedSubmitDate,
                    draft == null ? null : draft.PlannedSubmitDate,
                    now);
                if (dateError != null)
                {
                    throw new InvalidOperationException(dateError);
                }

                var companyId = ItsmTenantContext.ResolveCompanyId(code);
                if (companyId <= 0)
                {
                    throw new InvalidOperationException(CrDraftRules.NotEligible);
                }

                if (draft == null)
                {
                    draft = new TicketDraft
                    {
                        OwnerCode = code,
                        CreatedOn = now
                    };
                    context.TicketDrafts.Add(draft);
                }

                draft.CompanyId = companyId;
                draft.RequestTypeId = input.RequestTypeId;
                draft.CategoryId = input.CategoryId;
                draft.SubCategoryId = input.SubCategoryId;
                draft.ItemId = input.ItemId;
                draft.ImpactId = input.ImpactId;
                draft.UrgencyId = input.UrgencyId;
                draft.ServiceBranchId = input.ServiceBranchId;
                draft.Title = input.Title.Trim();
                draft.Description = string.IsNullOrWhiteSpace(input.Description)
                    ? null
                    : input.Description.Trim();
                draft.PlannedSubmitDate = input.PlannedSubmitDate.HasValue
                    ? input.PlannedSubmitDate.Value.Date
                    : (DateTime?)null;
                draft.UpdatedOn = now;
                context.SaveChanges();
                return draft.Id;
            }
        }

        /// <summary>The owner's draft with its files, or null when it is not theirs.</summary>
        public CrDraftDetail Get(string ownerCode, int draftId)
        {
            var code = SupportGroupRules.NormalizeEmployeeCode(ownerCode);
            if (code == null)
            {
                return null;
            }

            using (var context = new ItsmDbContext())
            {
                var draft = context.TicketDrafts.AsNoTracking()
                    .FirstOrDefault(d => d.Id == draftId && d.OwnerCode == code);
                if (draft == null)
                {
                    return null;
                }

                var files = context.TicketDraftAttachments.AsNoTracking()
                    .Where(a => a.DraftId == draftId)
                    .OrderBy(a => a.Id)
                    .Select(a => new CrDraftFile { Id = a.Id, FileName = a.FileName })
                    .ToList();

                return new CrDraftDetail
                {
                    Id = draft.Id,
                    RequestTypeId = draft.RequestTypeId,
                    CategoryId = draft.CategoryId,
                    SubCategoryId = draft.SubCategoryId,
                    ItemId = draft.ItemId,
                    ImpactId = draft.ImpactId,
                    UrgencyId = draft.UrgencyId,
                    ServiceBranchId = draft.ServiceBranchId,
                    Title = draft.Title,
                    Description = draft.Description,
                    PlannedSubmitDate = draft.PlannedSubmitDate,
                    UpdatedOn = draft.UpdatedOn,
                    Files = files
                };
            }
        }

        /// <summary>The owner's drafts, dated first (earliest date first), then undated.</summary>
        public List<CrDraftListItem> List(string ownerCode, DateTime today)
        {
            var code = SupportGroupRules.NormalizeEmployeeCode(ownerCode);
            if (code == null)
            {
                return new List<CrDraftListItem>();
            }

            using (var context = new ItsmDbContext())
            {
                var rows = (from d in context.TicketDrafts.AsNoTracking()
                            where d.OwnerCode == code
                            join c in context.Categories.AsNoTracking()
                                on d.CategoryId equals (int?)c.Id into cj
                            from c in cj.DefaultIfEmpty()
                            join s in context.SubCategories.AsNoTracking()
                                on d.SubCategoryId equals (int?)s.Id into sj
                            from s in sj.DefaultIfEmpty()
                            join i in context.Impacts.AsNoTracking()
                                on d.ImpactId equals (int?)i.Id into ij
                            from i in ij.DefaultIfEmpty()
                            join u in context.Urgencies.AsNoTracking()
                                on d.UrgencyId equals (int?)u.Id into uj
                            from u in uj.DefaultIfEmpty()
                            select new DraftRow
                            {
                                Id = d.Id,
                                Title = d.Title,
                                ParentCategory = c.Name,
                                Category = s.Name,
                                Impact = i.Name,
                                Urgency = u.Name,
                                PlannedSubmitDate = d.PlannedSubmitDate,
                                UpdatedOn = d.UpdatedOn,
                                FileCount = context.TicketDraftAttachments
                                    .Count(a => a.DraftId == d.Id)
                            }).ToList();

                rows.Sort((a, b) => CrDraftRules.Compare(
                    a.PlannedSubmitDate, a.UpdatedOn, b.PlannedSubmitDate, b.UpdatedOn));

                return rows
                    .Select(r => new CrDraftListItem
                    {
                        Id = r.Id,
                        Title = r.Title,
                        ParentCategory = r.ParentCategory,
                        Category = r.Category,
                        Impact = r.Impact,
                        Urgency = r.Urgency,
                        PlannedSubmitDate = r.PlannedSubmitDate,
                        UpdatedOn = r.UpdatedOn,
                        FileCount = r.FileCount,
                        DueLabel = CrDraftRules.DueLabel(r.PlannedSubmitDate, today),
                        IsOverdue = CrDraftRules.IsOverdue(r.PlannedSubmitDate, today),
                        IsDueToday = CrDraftRules.DaysUntil(r.PlannedSubmitDate, today) == 0
                    })
                    .ToList();
            }
        }

        public int CountFor(string ownerCode)
        {
            var code = SupportGroupRules.NormalizeEmployeeCode(ownerCode);
            if (code == null)
            {
                return 0;
            }

            using (var context = new ItsmDbContext())
            {
                return context.TicketDrafts.AsNoTracking().Count(d => d.OwnerCode == code);
            }
        }

        /// <summary>
        /// Stores new files for a draft the caller owns. A bad file is reported,
        /// not fatal, exactly like ticket attachments.
        /// </summary>
        public List<AttachmentFailure> AddFiles(
            string ownerCode,
            int draftId,
            string attachmentRoot,
            IList<IncomingAttachment> files)
        {
            if (Get(ownerCode, draftId) == null)
            {
                throw new InvalidOperationException(CrDraftRules.DraftNotFound);
            }

            return AttachmentUploadService.SaveDraftFiles(
                attachmentRoot,
                draftId,
                files,
                (relativePath, displayName) => InsertFile(draftId, relativePath, displayName));
        }

        /// <summary>Removes the named files from a draft the caller owns.</summary>
        public void RemoveFiles(
            string ownerCode,
            int draftId,
            IEnumerable<int> attachmentIds,
            string attachmentRoot)
        {
            var ids = attachmentIds == null ? new List<int>() : attachmentIds.ToList();
            if (ids.Count == 0 || Get(ownerCode, draftId) == null)
            {
                return;
            }

            List<string> paths;
            using (var context = new ItsmDbContext())
            {
                var rows = context.TicketDraftAttachments
                    .Where(a => a.DraftId == draftId && ids.Contains(a.Id))
                    .ToList();
                paths = rows.Select(a => a.FilePath).ToList();
                context.TicketDraftAttachments.RemoveRange(rows);
                context.SaveChanges();
            }

            foreach (var path in paths)
            {
                AttachmentUploadService.DeleteStoredFile(attachmentRoot, path);
            }

            AttachmentUploadService.RemoveFolderIfEmpty(
                attachmentRoot,
                AttachmentUploadService.DraftFolder(draftId));
        }

        /// <summary>Deletes a draft the caller owns, with its files. False when not found.</summary>
        public bool Delete(string ownerCode, int draftId, string attachmentRoot)
        {
            var code = SupportGroupRules.NormalizeEmployeeCode(ownerCode);
            if (code == null)
            {
                return false;
            }

            List<string> paths;
            using (var context = new ItsmDbContext())
            {
                var draft = context.TicketDrafts
                    .FirstOrDefault(d => d.Id == draftId && d.OwnerCode == code);
                if (draft == null)
                {
                    return false;
                }

                var files = context.TicketDraftAttachments
                    .Where(a => a.DraftId == draftId)
                    .ToList();
                paths = files.Select(a => a.FilePath).ToList();
                context.TicketDraftAttachments.RemoveRange(files);
                context.TicketDrafts.Remove(draft);
                context.SaveChanges();
            }

            foreach (var path in paths)
            {
                AttachmentUploadService.DeleteStoredFile(attachmentRoot, path);
            }

            AttachmentUploadService.RemoveFolderIfEmpty(
                attachmentRoot,
                AttachmentUploadService.DraftFolder(draftId));
            return true;
        }

        /// <summary>
        /// Called after the ticket was created from the draft. Moves the draft's
        /// kept files to the ticket folder, records them as the ticket's Create
        /// attachments, and deletes the draft, all in one database write.
        /// Files the owner ticked for removal are discarded. A file that could
        /// not be moved is reported; it never blocks the ticket.
        /// </summary>
        public List<AttachmentFailure> CompleteSubmit(
            string ownerCode,
            int draftId,
            int ticketId,
            IEnumerable<int> removedAttachmentIds,
            string attachmentRoot)
        {
            var failures = new List<AttachmentFailure>();
            var code = SupportGroupRules.NormalizeEmployeeCode(ownerCode);
            if (code == null || ticketId <= 0)
            {
                return failures;
            }

            var removed = new HashSet<int>(removedAttachmentIds ?? new int[0]);
            var moved = new List<MovedFile>();
            using (var context = new ItsmDbContext())
            {
                var draft = context.TicketDrafts
                    .FirstOrDefault(d => d.Id == draftId && d.OwnerCode == code);
                if (draft == null)
                {
                    return failures;
                }

                var files = context.TicketDraftAttachments
                    .Where(a => a.DraftId == draftId)
                    .OrderBy(a => a.Id)
                    .ToList();

                foreach (var file in files)
                {
                    if (removed.Contains(file.Id))
                    {
                        AttachmentUploadService.DeleteStoredFile(attachmentRoot, file.FilePath);
                        continue;
                    }

                    var target = ticketId.ToString(CultureInfo.InvariantCulture)
                        + "/"
                        + Guid.NewGuid().ToString("N")
                        + Path.GetExtension(file.FilePath);
                    if (AttachmentUploadService.MoveStoredFile(attachmentRoot, file.FilePath, target))
                    {
                        moved.Add(new MovedFile { FileName = file.FileName, From = file.FilePath, To = target });
                    }
                    else
                    {
                        failures.Add(new AttachmentFailure
                        {
                            FileName = file.FileName,
                            Reason = AttachmentValidationService.ReasonSave
                        });
                    }
                }

                try
                {
                    var now = DateTime.Now;
                    foreach (var file in moved)
                    {
                        context.TicketAttachments.Add(new TicketAttachment
                        {
                            TicketId = ticketId,
                            FileName = file.FileName,
                            FilePath = file.To,
                            UploadedByCode = code,
                            UploadedOn = now,
                            AttachmentPurpose = ResolutionAttachmentRules.PurposeCreate
                        });
                    }

                    context.TicketDraftAttachments.RemoveRange(files);
                    context.TicketDrafts.Remove(draft);
                    context.SaveChanges();
                }
                catch (DataException ex)
                {
                    System.Diagnostics.Trace.TraceError(
                        "ITSM draft submit could not record attachments: " + ex.GetType().Name);
                    foreach (var file in moved)
                    {
                        AttachmentUploadService.MoveStoredFile(attachmentRoot, file.To, file.From);
                        failures.Add(new AttachmentFailure
                        {
                            FileName = file.FileName,
                            Reason = "It stayed on the draft because it could not be attached."
                        });
                    }

                    return failures;
                }
            }

            AttachmentUploadService.RemoveFolderIfEmpty(
                attachmentRoot,
                AttachmentUploadService.DraftFolder(draftId));
            return failures;
        }

        private static Exception InsertFile(int draftId, string relativePath, string displayName)
        {
            try
            {
                using (var context = new ItsmDbContext())
                {
                    context.TicketDraftAttachments.Add(new TicketDraftAttachment
                    {
                        DraftId = draftId,
                        FileName = displayName,
                        FilePath = relativePath,
                        UploadedOn = DateTime.Now
                    });
                    context.SaveChanges();
                    return null;
                }
            }
            catch (DataException ex)
            {
                return ex;
            }
        }

        private sealed class MovedFile
        {
            public string FileName { get; set; }

            public string From { get; set; }

            public string To { get; set; }
        }

        internal sealed class DraftRow
        {
            public int Id { get; set; }

            public string Title { get; set; }

            public string ParentCategory { get; set; }

            public string Category { get; set; }

            public string Impact { get; set; }

            public string Urgency { get; set; }

            public DateTime? PlannedSubmitDate { get; set; }

            public DateTime UpdatedOn { get; set; }

            public int FileCount { get; set; }
        }
    }
}
