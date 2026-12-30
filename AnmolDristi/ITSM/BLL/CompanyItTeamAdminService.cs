// ========================================================================
// When: 2026-12-14
// What: C6 controlled maintenance of Company-Wide IT Team membership.
//       BLL only — UI page can call these methods. No System.Web.
// ========================================================================

using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using AnmolDristi.ITSM.DAL;
using AnmolDristi.ITSM.DAL.Entities;

namespace AnmolDristi.ITSM.BLL
{
    public sealed class CompanyItTeamMemberDto
    {
        public int Id { get; set; }
        public int CompanyId { get; set; }
        public string EmployeeCode { get; set; }
        public string EmployeeName { get; set; }
        public bool IsActive { get; set; }
    }

    public sealed class CompanyItTeamAdminResult
    {
        public bool Success { get; private set; }
        public string Error { get; private set; }

        public static CompanyItTeamAdminResult Ok()
        {
            return new CompanyItTeamAdminResult { Success = true };
        }

        public static CompanyItTeamAdminResult Fail(string error)
        {
            return new CompanyItTeamAdminResult { Success = false, Error = error };
        }
    }

    public class CompanyItTeamAdminService
    {
        /// <summary>
        /// True when this employee is an active, same-company Company IT Team
        /// member eligible to raise a Change Request.
        /// </summary>
        public bool IsActiveMember(int companyId, string employeeCode)
        {
            if (companyId <= 0)
            {
                return false;
            }

            using (var context = new ItsmDbContext())
            {
                return CompanyItTeamAccess.IsActiveCompanyItTeamMember(
                    context, employeeCode, companyId);
            }
        }

        public List<CompanyItTeamMemberDto> ListMembers(int companyId)
        {
            if (companyId <= 0)
            {
                return new List<CompanyItTeamMemberDto>();
            }

            using (var context = new ItsmDbContext())
            {
                return context.CompanyItTeamMembers.AsNoTracking()
                    .Where(m => m.CompanyId == companyId)
                    .OrderByDescending(m => m.IsActive)
                    .ThenBy(m => m.EmployeeCode)
                    .Select(m => new CompanyItTeamMemberDto
                    {
                        Id = m.Id,
                        CompanyId = m.CompanyId,
                        EmployeeCode = m.EmployeeCode,
                        EmployeeName = m.Employee != null ? m.Employee.EmployeeName : m.EmployeeCode,
                        IsActive = m.IsActive
                    })
                    .ToList();
            }
        }

        public CompanyItTeamAdminResult AddOrActivate(
            int companyId,
            string employeeCode,
            string actorCode)
        {
            var code = SupportGroupRules.NormalizeEmployeeCode(employeeCode);
            if (companyId <= 0 || code == null)
            {
                return CompanyItTeamAdminResult.Fail("Company and employee are required.");
            }

            using (var context = new ItsmDbContext())
            {
                var employee = context.UserMasters.AsNoTracking()
                    .Where(u => u.EmployeeCode == code)
                    .Select(u => new { u.EmployeeStatus, u.CompanyId })
                    .FirstOrDefault();
                if (employee == null)
                {
                    return CompanyItTeamAdminResult.Fail("Employee was not found.");
                }

                if (!CompanyItTeamRules.IsEligibleCrCreator(
                    true, employee.EmployeeStatus, employee.CompanyId, companyId))
                {
                    return CompanyItTeamAdminResult.Fail(
                        "Employee must be Active and belong to the selected company.");
                }

                var existing = context.CompanyItTeamMembers
                    .FirstOrDefault(m => m.CompanyId == companyId && m.EmployeeCode == code);
                var now = DateTime.Now;
                if (existing == null)
                {
                    context.CompanyItTeamMembers.Add(new CompanyItTeamMember
                    {
                        CompanyId = companyId,
                        EmployeeCode = code,
                        IsActive = true,
                        CreatedOn = now,
                        CreatedByCode = actorCode
                    });
                }
                else
                {
                    existing.IsActive = true;
                    existing.ModifiedOn = now;
                    existing.ModifiedByCode = actorCode;
                }

                context.SaveChanges();
                return CompanyItTeamAdminResult.Ok();
            }
        }

        public CompanyItTeamAdminResult Deactivate(int membershipId, string actorCode)
        {
            if (membershipId <= 0)
            {
                return CompanyItTeamAdminResult.Fail("Membership id is required.");
            }

            using (var context = new ItsmDbContext())
            {
                var row = context.CompanyItTeamMembers.FirstOrDefault(m => m.Id == membershipId);
                if (row == null)
                {
                    return CompanyItTeamAdminResult.Fail("Membership was not found.");
                }

                row.IsActive = false;
                row.ModifiedOn = DateTime.Now;
                row.ModifiedByCode = actorCode;
                context.SaveChanges();
                return CompanyItTeamAdminResult.Ok();
            }
        }

        public CompanyItTeamAdminResult Activate(int membershipId, string actorCode)
        {
            if (membershipId <= 0)
            {
                return CompanyItTeamAdminResult.Fail("Membership id is required.");
            }

            using (var context = new ItsmDbContext())
            {
                var row = context.CompanyItTeamMembers.FirstOrDefault(m => m.Id == membershipId);
                if (row == null)
                {
                    return CompanyItTeamAdminResult.Fail("Membership was not found.");
                }

                var employee = context.UserMasters.AsNoTracking()
                    .Where(u => u.EmployeeCode == row.EmployeeCode)
                    .Select(u => new { u.EmployeeStatus, u.CompanyId })
                    .FirstOrDefault();
                if (employee == null
                    || !CompanyItTeamRules.IsEligibleCrCreator(
                        true, employee.EmployeeStatus, employee.CompanyId, row.CompanyId))
                {
                    return CompanyItTeamAdminResult.Fail(
                        "Employee must be Active and belong to the selected company.");
                }

                row.IsActive = true;
                row.ModifiedOn = DateTime.Now;
                row.ModifiedByCode = actorCode;
                context.SaveChanges();
                return CompanyItTeamAdminResult.Ok();
            }
        }
    }
}
