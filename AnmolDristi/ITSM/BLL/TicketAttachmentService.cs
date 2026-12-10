using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Data.Entity.Infrastructure;
using System.Data.SqlClient;
using System.Linq;
using AnmolDristi.ITSM.DAL;
using AnmolDristi.ITSM.DAL.Entities;

namespace AnmolDristi.ITSM.BLL
{
    /// <summary>
    /// Persists attachment metadata after the ticket transaction has committed,
    /// and resolves an authorized download. Paths stay under the ITSM root.
    /// </summary>
    public sealed class TicketAttachmentService
    {
        public List<AttachmentFailure> SaveAfterCreate(
            int ticketId,
            string uploadedByCode,
            string attachmentRoot,
            IList<IncomingAttachment> files)
        {
            if (string.IsNullOrWhiteSpace(uploadedByCode))
            {
                throw new ArgumentException("Uploader is required.", "uploadedByCode");
            }

            return AttachmentUploadService.SaveFiles(
                attachmentRoot,
                ticketId,
                files,
                (relativePath, displayName) =>
                    Insert(ticketId, uploadedByCode, relativePath, displayName));
        }

        /// <summary>
        /// Stores one optional resolution file for the current assignee while
        /// the ticket is Resolved. An empty selection does nothing.
        ///
        /// Failure-safe sequence:
        /// 1. Write the new bytes to a new guid path. The previous file is not touched.
        /// 2. In one database transaction, lock the ticket and any resolution row,
        ///    re-read status and company, then insert or update the row and its audit together.
        /// 3. If that transaction does not commit, the new file is deleted. The previous
        ///    file and row stay.
        /// 4. Only after commit, delete the previous file. If that delete fails, the
        ///    database already points at the new file; the old bytes are an unreferenced
        ///    orphan and are traced. The resolution itself is a separate, earlier transaction.
        /// </summary>
        public List<AttachmentFailure> SaveResolutionFile(
            int ticketId,
            string actorCode,
            string attachmentRoot,
            IList<IncomingAttachment> files)
        {
            if (string.IsNullOrWhiteSpace(actorCode))
            {
                throw new ArgumentException("Actor is required.", "actorCode");
            }

            var replacedPaths = new List<string>();
            var failures = AttachmentUploadService.SaveFiles(
                attachmentRoot,
                ticketId,
                files,
                (relativePath, displayName) =>
                {
                    string replacedPath;
                    var error = PersistResolution(
                        ticketId,
                        actorCode,
                        relativePath,
                        displayName,
                        out replacedPath);
                    if (error == null && !string.IsNullOrEmpty(replacedPath))
                    {
                        replacedPaths.Add(replacedPath);
                    }

                    return error;
                });

            for (var i = 0; i < replacedPaths.Count; i++)
            {
                AttachmentUploadService.DeleteStoredFile(attachmentRoot, replacedPaths[i]);
            }

            return failures;
        }

        public AttachmentDownload ResolveDownload(
            int attachmentId,
            string actorCode,
            bool hasTicketViewPermission,
            int authorizedCompanyId,
            string attachmentRoot)
        {
            using (var context = new ItsmDbContext())
            {
                var row = (from attachment in context.TicketAttachments.AsNoTracking()
                           join ticket in context.Tickets.AsNoTracking()
                               on attachment.TicketId equals ticket.Id
                           where attachment.Id == attachmentId
                           select new
                           {
                               attachment.FileName,
                               attachment.FilePath,
                               attachment.TicketId,
                              ticket.RequesterCode,
                              ticket.AssigneeCode,
                              ticket.CompanyId,
                              ticket.BranchId,
                              ticket.CategoryId,
                              ticket.SubCategoryId,
                              ticket.ItemId,
                              ticket.SupportGroupId
                          }).FirstOrDefault();

                if (row == null)
                {
                    return null;
                }

                var canView = ItsmTicketAccess.CanViewTicket(
                    context,
                    row.TicketId,
                    actorCode,
                    row.RequesterCode,
                    row.AssigneeCode,
                    hasTicketViewPermission,
                    authorizedCompanyId,
                    row.CompanyId,
                    row.BranchId,
                    row.CategoryId,
                    row.SubCategoryId,
                    row.ItemId,
                    row.SupportGroupId);

                if (AttachmentAccessRules.ConcealDownload(true, canView))
                {
                    return null;
                }

                var fullPath = AttachmentUploadService.ResolveExistingFile(
                    attachmentRoot,
                    row.FilePath);
                if (fullPath == null)
                {
                    return null;
                }

                return new AttachmentDownload
                {
                    PhysicalPath = fullPath,
                    DownloadName = row.FileName
                };
            }
        }

        private static Exception PersistResolution(
            int ticketId,
            string actorCode,
            string relativePath,
            string displayName,
            out string replacedRelativePath)
        {
            replacedRelativePath = null;
            using (var context = new ItsmDbContext())
            using (var transaction = context.Database.BeginTransaction(IsolationLevel.ReadCommitted))
            {
                try
                {
                    if (context.Database.CurrentTransaction == null)
                    {
                        return new InvalidOperationException("Resolution file transaction was not started.");
                    }

                    var actorCompanyId = context.UserMasters
                        .AsNoTracking()
                        .Where(user => user.EmployeeCode == actorCode)
                        .Select(user => user.CompanyId)
                        .FirstOrDefault();
                    var companyError = ResolutionAttachmentRules.AuthorizeCompany(actorCompanyId);
                    if (companyError != null)
                    {
                        return new ResolutionAttachmentRejectedException(companyError);
                    }

                    var gate = LockTicket(context, ticketId, actorCompanyId.Value);
                    if (gate == null || !gate.CompanyId.HasValue || gate.CompanyId.Value != actorCompanyId.Value)
                    {
                        return new ResolutionAttachmentRejectedException(ResolutionAttachmentRules.NotFound);
                    }

                    var actorError = ResolutionAttachmentRules.AuthorizeActor(
                        actorCode,
                        gate.AssigneeCode,
                        gate.StatusName);
                    if (actorError != null)
                    {
                        return new ResolutionAttachmentRejectedException(actorError);
                    }

                    var existing = LockResolutionFile(context, ticketId);
                    var existingId = existing == null ? (int?)null : existing.Id;
                    var existingUploadedOn = existing == null ? (DateTime?)null : existing.UploadedOn;
                    var decision = ResolutionAttachmentRules.Decide(
                        existingId,
                        existingUploadedOn,
                        gate.ResolvedOn);
                    if (decision == ResolutionAttachmentRules.WriteKind.RefuseAlreadyStored)
                    {
                        return new ResolutionAttachmentRejectedException(ResolutionAttachmentRules.AlreadyStored);
                    }

                    var now = DateTime.Now;
                    int attachmentId;
                    string previousPath = null;
                    if (decision == ResolutionAttachmentRules.WriteKind.Update)
                    {
                        var row = context.TicketAttachments.FirstOrDefault(attachment =>
                            attachment.Id == existing.Id
                            && attachment.TicketId == ticketId
                            && attachment.AttachmentPurpose == ResolutionAttachmentRules.PurposeResolution);
                        if (row == null)
                        {
                            return new ResolutionAttachmentRejectedException(
                                AttachmentValidationService.ReasonSave);
                        }

                        previousPath = row.FilePath;
                        row.FileName = displayName;
                        row.FilePath = relativePath;
                        row.UploadedByCode = actorCode;
                        row.UploadedOn = now;
                        attachmentId = row.Id;
                    }
                    else
                    {
                        var row = new TicketAttachment
                        {
                            TicketId = ticketId,
                            FileName = displayName,
                            FilePath = relativePath,
                            UploadedByCode = actorCode,
                            UploadedOn = now,
                            AttachmentPurpose = ResolutionAttachmentRules.PurposeResolution
                        };
                        context.TicketAttachments.Add(row);
                        context.SaveChanges();
                        attachmentId = row.Id;
                    }

                    var auditTicket = new Ticket
                    {
                        Id = gate.Id,
                        CompanyId = gate.CompanyId
                    };
                    var auditError = TicketAuditWriter.Add(
                        context,
                        auditTicket,
                        ResolutionAttachmentRules.AuditActionType,
                        null,
                        ResolutionAttachmentRules.AuditNewValue(attachmentId),
                        ResolutionAttachmentRules.AuditDetail(displayName),
                        actorCode,
                        now);
                    if (auditError != null)
                    {
                        RollbackIfOpen(transaction);
                        return new ResolutionAttachmentRejectedException(auditError);
                    }

                    context.SaveChanges();
                    transaction.Commit();
                    if (!string.IsNullOrEmpty(previousPath)
                        && !string.Equals(previousPath, relativePath, StringComparison.OrdinalIgnoreCase))
                    {
                        replacedRelativePath = previousPath;
                    }

                    return null;
                }
                catch (DbUpdateException ex)
                {
                    RollbackIfOpen(transaction);
                    if (IsUniqueViolation(ex))
                    {
                        return new ResolutionAttachmentRejectedException(
                            ResolutionAttachmentRules.AlreadyStored);
                    }

                    return ex;
                }
                catch (SqlException ex)
                {
                    RollbackIfOpen(transaction);
                    return ex;
                }
            }
        }

        private static ResolutionTicketLock LockTicket(
            ItsmDbContext context,
            int ticketId,
            int companyId)
        {
            using (var command = context.Database.Connection.CreateCommand())
            {
                command.Transaction = context.Database.CurrentTransaction.UnderlyingTransaction;
                command.CommandText =
                    @"SELECT t.Id, t.CompanyId, t.AssigneeCode, t.ResolvedOn, s.Name
                      FROM itsm.Tickets AS t WITH (UPDLOCK, HOLDLOCK)
                      INNER JOIN itsm.MST_TicketStatus AS s ON s.Id = t.StatusId
                      WHERE t.Id = @ticketId AND t.CompanyId = @companyId";
                AddParameter(command, "@ticketId", ticketId);
                AddParameter(command, "@companyId", companyId);
                using (var reader = command.ExecuteReader())
                {
                    if (!reader.Read())
                    {
                        return null;
                    }

                    return new ResolutionTicketLock
                    {
                        Id = reader.GetInt32(0),
                        CompanyId = reader.IsDBNull(1) ? (int?)null : reader.GetInt32(1),
                        AssigneeCode = reader.IsDBNull(2) ? null : reader.GetString(2),
                        ResolvedOn = reader.IsDBNull(3) ? (DateTime?)null : reader.GetDateTime(3),
                        StatusName = reader.IsDBNull(4) ? null : reader.GetString(4)
                    };
                }
            }
        }

        private static ResolutionFileLock LockResolutionFile(ItsmDbContext context, int ticketId)
        {
            using (var command = context.Database.Connection.CreateCommand())
            {
                command.Transaction = context.Database.CurrentTransaction.UnderlyingTransaction;
                command.CommandText =
                    @"SELECT a.Id, a.FilePath, a.UploadedOn
                      FROM itsm.TicketAttachments AS a WITH (UPDLOCK, HOLDLOCK)
                      WHERE a.TicketId = @ticketId
                        AND a.AttachmentPurpose = @purpose";
                AddParameter(command, "@ticketId", ticketId);
                AddParameter(command, "@purpose", ResolutionAttachmentRules.PurposeResolution);
                using (var reader = command.ExecuteReader())
                {
                    if (!reader.Read())
                    {
                        return null;
                    }

                    return new ResolutionFileLock
                    {
                        Id = reader.GetInt32(0),
                        FilePath = reader.IsDBNull(1) ? null : reader.GetString(1),
                        UploadedOn = reader.GetDateTime(2)
                    };
                }
            }
        }

        private static void AddParameter(IDbCommand command, string name, object value)
        {
            var parameter = command.CreateParameter();
            parameter.ParameterName = name;
            parameter.Value = value ?? DBNull.Value;
            command.Parameters.Add(parameter);
        }

        private static void RollbackIfOpen(DbContextTransaction transaction)
        {
            try
            {
                transaction.Rollback();
            }
            catch (InvalidOperationException)
            {
            }
            catch (SqlException)
            {
            }
        }

        private static bool IsUniqueViolation(Exception ex)
        {
            for (var current = ex; current != null; current = current.InnerException)
            {
                var sql = current as SqlException;
                if (sql != null && (sql.Number == 2601 || sql.Number == 2627))
                {
                    return true;
                }
            }

            return false;
        }

        private static Exception Insert(
            int ticketId,
            string uploadedByCode,
            string relativePath,
            string displayName)
        {
            try
            {
                using (var context = new ItsmDbContext())
                {
                    var requester = context.Tickets
                        .AsNoTracking()
                        .Where(ticket => ticket.Id == ticketId)
                        .Select(ticket => ticket.RequesterCode)
                        .FirstOrDefault();

                    if (!string.Equals(
                        requester,
                        uploadedByCode,
                        StringComparison.OrdinalIgnoreCase))
                    {
                        return new InvalidOperationException(
                            "Attachment uploader does not match the ticket requester.");
                    }

                    context.TicketAttachments.Add(new TicketAttachment
                    {
                        TicketId = ticketId,
                        FileName = displayName,
                        FilePath = relativePath,
                        UploadedByCode = uploadedByCode,
                        UploadedOn = DateTime.Now,
                        AttachmentPurpose = ResolutionAttachmentRules.PurposeCreate
                    });
                    context.SaveChanges();
                    return null;
                }
            }
            catch (DataException ex)
            {
                return ex;
            }
            catch (InvalidOperationException ex)
            {
                return ex;
            }
        }

        private sealed class ResolutionTicketLock
        {
            public int Id { get; set; }

            public int? CompanyId { get; set; }

            public string AssigneeCode { get; set; }

            public DateTime? ResolvedOn { get; set; }

            public string StatusName { get; set; }
        }

        private sealed class ResolutionFileLock
        {
            public int Id { get; set; }

            public string FilePath { get; set; }

            public DateTime UploadedOn { get; set; }
        }
    }
}
