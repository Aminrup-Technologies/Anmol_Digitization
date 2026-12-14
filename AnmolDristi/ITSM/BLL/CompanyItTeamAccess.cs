// ========================================================================
// When: 2026-12-14
// What: EF lookup for C2/C6 Company-Wide IT Team CR eligibility.
// ========================================================================

using System;
using System.Data.Entity;
using System.Linq;
using AnmolDristi.ITSM.DAL;

namespace AnmolDristi.ITSM.BLL
{
    internal static class CompanyItTeamAccess
    {
        public static bool IsActiveCompanyItTeamMember(
            ItsmDbContext context,
            string employeeCode,
            int companyId)
        {
            var code = SupportGroupRules.NormalizeEmployeeCode(employeeCode);
            if (context == null || code == null || companyId <= 0)
            {
                return false;
            }

            var row = context.CompanyItTeamMembers.AsNoTracking()
                .Where(m => m.CompanyId == companyId
                            && m.EmployeeCode == code
                            && m.IsActive)
                .Select(m => new
                {
                    m.IsActive,
                    m.CompanyId,
                    EmployeeStatus = m.Employee != null ? m.Employee.EmployeeStatus : null,
                    EmployeeCompanyId = m.Employee != null ? m.Employee.CompanyId : (int?)null
                })
                .FirstOrDefault();

            if (row == null)
            {
                return false;
            }

            return CompanyItTeamRules.IsEligibleCrCreator(
                row.IsActive,
                row.EmployeeStatus,
                row.EmployeeCompanyId,
                row.CompanyId);
        }

        /// <summary>
        /// Null when this employee may create a Change Request.
        /// Global IT Head is refused even with an active membership row.
        /// </summary>
        public static string ChangeRequestBlockReason(
            ItsmDbContext context,
            string employeeCode,
            int companyId)
        {
            var code = SupportGroupRules.NormalizeEmployeeCode(employeeCode);
            if (context == null || code == null)
            {
                return CompanyItTeamRules.CrNotEligibleMessage;
            }

            return CompanyItTeamRules.ChangeRequestBlockReason(
                IsConfiguredItHead(context, code),
                IsActiveCompanyItTeamMember(context, code, companyId));
        }

        private static bool IsConfiguredItHead(ItsmDbContext context, string code)
        {
            var head = context.ApprovalConfigurations.AsNoTracking()
                .Where(row => row.IsActive)
                .Select(row => row.ItHeadApproverCode)
                .FirstOrDefault();
            var normalized = SupportGroupRules.NormalizeEmployeeCode(head);
            return normalized != null
                && string.Equals(normalized, code, StringComparison.OrdinalIgnoreCase);
        }
    }
}
