// ========================================================================
// When: 2026-12-28
// What: Sets the QA owner of a company and the QA owner's delegate.
// Why:  Second approval step of Master Data (MD) requests. Rows are ended and
//       kept, never deleted, so who could approve on any date stays visible.
// Who:  Approval Config (ITSM.ApprovalConfig.Manage) sets the owner. The
//       owner sets their own delegate; an ITSM admin may set it for them. The
//       page passes actorIsAdmin after checking the permission; this layer
//       checks the owner itself.
// Language level: C# 5 compatible.
// ========================================================================

using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Data.Entity.Infrastructure;
using System.Globalization;
using System.Linq;
using AnmolDristi.ITSM.DAL;
using AnmolDristi.ITSM.DAL.Entities;

namespace AnmolDristi.ITSM.BLL
{
    public sealed class MasterDataOwnerRow
    {
        public string OwnerCode { get; set; }
        public string OwnerName { get; set; }
        public string OwnerStatus { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedOn { get; set; }
        public string CreatedByCode { get; set; }
        public DateTime? EndedOn { get; set; }
        public string EndedByCode { get; set; }
    }

    public sealed class ApprovalDelegationRow
    {
        public int Id { get; set; }
        public string OwnerCode { get; set; }
        public string OwnerName { get; set; }
        public string DelegateCode { get; set; }
        public string DelegateName { get; set; }
        public DateTime FromDate { get; set; }
        public DateTime ToDate { get; set; }
        public string Reason { get; set; }
        public DateTime CreatedOn { get; set; }
        public string CreatedByCode { get; set; }
        public DateTime? EndedOn { get; set; }
        public string EndedByCode { get; set; }
        public string EndReason { get; set; }

        /// <summary>Active, Starts later, Expired or Ended.</summary>
        public string State { get; set; }

        public bool CanEnd { get; set; }
    }

    public sealed class MasterDataApprovalAdminService
    {
        private const string NotInstalledMessage =
            "SKU requests are not installed in this database yet. Run the ITSM SKU request script first.";

        public bool IsInstalled()
        {
            using (var context = new ItsmDbContext())
            {
                return MasterDataApprovalAccess.IsInstalled(context);
            }
        }

        public bool IsCurrentOwner(string employeeCode)
        {
            var code = SupportGroupRules.NormalizeEmployeeCode(employeeCode);
            if (code == null)
            {
                return false;
            }

            using (var context = new ItsmDbContext())
            {
                return MasterDataApprovalAccess.IsInstalled(context)
                    && context.MasterDataOwners.AsNoTracking().Any(o => o.OwnerCode == code && o.IsActive);
            }
        }

        /// <summary>Active QA owner codes of every company, for the menu.</summary>
        public List<string> ListActiveOwnerCodes()
        {
            using (var context = new ItsmDbContext())
            {
                return MasterDataApprovalAccess.IsInstalled(context)
                    ? context.MasterDataOwners.AsNoTracking()
                        .Where(o => o.IsActive)
                        .Select(o => o.OwnerCode)
                        .ToList()
                    : new List<string>();
            }
        }

        /// <summary>The active owner first, then earlier owners, newest first.</summary>
        public List<MasterDataOwnerRow> ListOwners(int companyId)
        {
            using (var context = new ItsmDbContext())
            {
                if (companyId <= 0 || !MasterDataApprovalAccess.IsInstalled(context))
                {
                    return new List<MasterDataOwnerRow>();
                }

                return (from o in context.MasterDataOwners.AsNoTracking()
                        where o.CompanyId == companyId
                        join u in context.UserMasters.AsNoTracking()
                            on o.OwnerCode equals u.EmployeeCode into users
                        from u in users.DefaultIfEmpty()
                        orderby o.IsActive descending, o.CreatedOn descending
                        select new MasterDataOwnerRow
                        {
                            OwnerCode = o.OwnerCode,
                            OwnerName = u != null ? u.EmployeeName : o.OwnerCode,
                            OwnerStatus = u != null ? u.EmployeeStatus : null,
                            IsActive = o.IsActive,
                            CreatedOn = o.CreatedOn,
                            CreatedByCode = o.CreatedByCode,
                            EndedOn = o.EndedOn,
                            EndedByCode = o.EndedByCode
                        }).ToList();
            }
        }

        /// <summary>
        /// Replaces the QA owner. The earlier owner's delegation ends with
        /// them. Requests already waiting stay with the earlier owner.
        /// </summary>
        public TicketUpdateResult SetOwner(int companyId, string ownerCode, string actorCode)
        {
            var code = SupportGroupRules.NormalizeEmployeeCode(ownerCode);
            using (var context = new ItsmDbContext())
            {
                if (!MasterDataApprovalAccess.IsInstalled(context))
                {
                    return TicketUpdateResult.Fail(NotInstalledMessage);
                }

                using (var transaction = context.Database.BeginTransaction())
                {
                    try
                    {
                        var person = LoadPerson(context, code);
                        var refusal = MasterDataApprovalRules.OwnerRefusal(
                            code,
                            person != null,
                            person == null ? null : person.EmployeeStatus,
                            person == null ? null : person.CompanyId,
                            person != null && !string.IsNullOrWhiteSpace(person.Email),
                            companyId);
                        if (refusal != null)
                        {
                            return TicketUpdateResult.Fail(refusal);
                        }

                        var now = DateTime.Now;
                        var current = context.MasterDataOwners
                            .FirstOrDefault(o => o.CompanyId == companyId && o.IsActive);
                        if (current != null)
                        {
                            if (TicketActionPolicy.SameCode(current.OwnerCode, code))
                            {
                                return TicketUpdateResult.Fail("That employee is already the QA owner.");
                            }

                            current.IsActive = false;
                            current.EndedOn = now;
                            current.EndedByCode = actorCode;

                            var previous = current.OwnerCode;
                            var open = context.ApprovalDelegations
                                .Where(d => d.CompanyId == companyId && d.OwnerCode == previous && d.EndedOn == null)
                                .ToList();
                            foreach (var row in open)
                            {
                                End(row, actorCode, "The QA owner was changed.", now);
                            }

                            // Saved first: only one active owner row is allowed per company.
                            context.SaveChanges();
                        }

                        context.MasterDataOwners.Add(new MasterDataOwner
                        {
                            CompanyId = companyId,
                            OwnerCode = person.EmployeeCode,
                            IsActive = true,
                            CreatedOn = now,
                            CreatedByCode = actorCode
                        });
                        context.SaveChanges();
                        transaction.Commit();
                        return TicketUpdateResult.Ok();
                    }
                    catch (DbUpdateException ex)
                    {
                        System.Diagnostics.Trace.TraceError("QA owner update failed: " + ex);
                        TicketUpdateService.RollbackPreservingOriginal(transaction);
                        return TicketUpdateResult.Fail("The QA owner could not be saved. Refresh and try again.");
                    }
                }
            }
        }

        public List<ApprovalDelegationRow> ListDelegations(int companyId, DateTime today)
        {
            using (var context = new ItsmDbContext())
            {
                if (companyId <= 0 || !MasterDataApprovalAccess.IsInstalled(context))
                {
                    return new List<ApprovalDelegationRow>();
                }

                var rows = (from d in context.ApprovalDelegations.AsNoTracking()
                            where d.CompanyId == companyId
                            join o in context.UserMasters.AsNoTracking()
                                on d.OwnerCode equals o.EmployeeCode into owners
                            from o in owners.DefaultIfEmpty()
                            join p in context.UserMasters.AsNoTracking()
                                on d.DelegateCode equals p.EmployeeCode into people
                            from p in people.DefaultIfEmpty()
                            orderby d.Id descending
                            select new ApprovalDelegationRow
                            {
                                Id = d.Id,
                                OwnerCode = d.OwnerCode,
                                OwnerName = o != null ? o.EmployeeName : d.OwnerCode,
                                DelegateCode = d.DelegateCode,
                                DelegateName = p != null ? p.EmployeeName : d.DelegateCode,
                                FromDate = d.FromDate,
                                ToDate = d.ToDate,
                                Reason = d.Reason,
                                CreatedOn = d.CreatedOn,
                                CreatedByCode = d.CreatedByCode,
                                EndedOn = d.EndedOn,
                                EndedByCode = d.EndedByCode,
                                EndReason = d.EndReason
                            }).ToList();
                foreach (var row in rows)
                {
                    row.CanEnd = !row.EndedOn.HasValue && row.ToDate.Date >= today.Date;
                    row.State = row.EndedOn.HasValue
                        ? "Ended"
                        : row.ToDate.Date < today.Date
                            ? "Expired"
                            : row.FromDate.Date > today.Date ? "Starts later" : "Active";
                }

                return rows;
            }
        }

        /// <summary>Delegates the current QA owner's approvals for a period.</summary>
        public TicketUpdateResult Delegate(
            int companyId,
            string delegateCode,
            DateTime? fromDate,
            DateTime? toDate,
            string reason,
            string actorCode,
            bool actorIsAdmin)
        {
            var code = SupportGroupRules.NormalizeEmployeeCode(delegateCode);
            using (var context = new ItsmDbContext())
            {
                if (!MasterDataApprovalAccess.IsInstalled(context))
                {
                    return TicketUpdateResult.Fail(NotInstalledMessage);
                }

                using (var transaction = context.Database.BeginTransaction())
                {
                    try
                    {
                        var now = DateTime.Now;
                        var ownerCode = MasterDataApprovalAccess.ActiveOwnerCode(context, companyId);
                        if (ownerCode != null && !actorIsAdmin && !TicketActionPolicy.SameCode(ownerCode, actorCode))
                        {
                            return TicketUpdateResult.Fail("Only the QA owner or an ITSM administrator can set a delegate.");
                        }

                        var person = LoadPerson(context, code);
                        var refusal = MasterDataApprovalRules.DelegationRefusal(
                            ownerCode,
                            code,
                            person != null,
                            person == null ? null : person.EmployeeStatus,
                            person == null ? null : person.CompanyId,
                            person != null && !string.IsNullOrWhiteSpace(person.Email),
                            companyId,
                            fromDate,
                            toDate,
                            reason,
                            now.Date);
                        if (refusal != null)
                        {
                            return TicketUpdateResult.Fail(refusal);
                        }

                        var open = context.ApprovalDelegations
                            .FirstOrDefault(d => d.CompanyId == companyId && d.OwnerCode == ownerCode && d.EndedOn == null);
                        if (open != null)
                        {
                            if (open.ToDate.Date >= now.Date)
                            {
                                return TicketUpdateResult.Fail(
                                    "A delegation is already set up to "
                                    + open.ToDate.ToString("dd-MMM-yyyy", CultureInfo.InvariantCulture)
                                    + ". End it before adding another.");
                            }

                            End(open, actorCode, "The period was over.", now);
                            context.SaveChanges();
                        }

                        context.ApprovalDelegations.Add(new ApprovalDelegation
                        {
                            CompanyId = companyId,
                            OwnerCode = ownerCode,
                            DelegateCode = person.EmployeeCode,
                            FromDate = fromDate.Value.Date,
                            ToDate = toDate.Value.Date,
                            Reason = reason.Trim(),
                            CreatedOn = now,
                            CreatedByCode = actorCode
                        });
                        context.SaveChanges();
                        transaction.Commit();
                        return TicketUpdateResult.Ok();
                    }
                    catch (DbUpdateException ex)
                    {
                        System.Diagnostics.Trace.TraceError("Approval delegation failed: " + ex);
                        TicketUpdateService.RollbackPreservingOriginal(transaction);
                        return TicketUpdateResult.Fail("The delegation could not be saved. Refresh and try again.");
                    }
                }
            }
        }

        public TicketUpdateResult EndDelegation(
            int companyId, int delegationId, string reason, string actorCode, bool actorIsAdmin)
        {
            var reasonError = MasterDataApprovalRules.ReasonRefusal(reason);
            if (reasonError != null)
            {
                return TicketUpdateResult.Fail(reasonError);
            }

            using (var context = new ItsmDbContext())
            {
                if (!MasterDataApprovalAccess.IsInstalled(context))
                {
                    return TicketUpdateResult.Fail(NotInstalledMessage);
                }

                var row = context.ApprovalDelegations
                    .FirstOrDefault(d => d.Id == delegationId && d.CompanyId == companyId);
                if (row == null || row.EndedOn.HasValue)
                {
                    return TicketUpdateResult.Fail("This delegation was not found or has already ended.");
                }

                if (!actorIsAdmin && !TicketActionPolicy.SameCode(row.OwnerCode, actorCode))
                {
                    return TicketUpdateResult.Fail("Only the QA owner or an ITSM administrator can end a delegation.");
                }

                End(row, actorCode, reason.Trim(), DateTime.Now);
                context.SaveChanges();
                return TicketUpdateResult.Ok();
            }
        }

        private static void End(ApprovalDelegation row, string actorCode, string reason, DateTime now)
        {
            row.EndedOn = now;
            row.EndedByCode = actorCode;
            row.EndReason = reason;
        }

        private static UserMaster LoadPerson(ItsmDbContext context, string code)
        {
            if (code == null)
            {
                return null;
            }

            var rows = context.UserMasters.AsNoTracking()
                .Where(u => u.EmployeeCode == code)
                .Take(2)
                .ToList();
            return rows.Count == 1 ? rows[0] : null;
        }
    }
}
