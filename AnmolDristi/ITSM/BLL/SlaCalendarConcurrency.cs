// ========================================================================
// When: 2026-11-29
// What: Shared UPDLOCK/HOLDLOCK protocol for SLA calendar versions.
// Why:  Admin mutations and ticket snapshot bind must serialize on the same
//       version rows so VersionNumber allocation and immutability are atomic.
//       Parameterized SQL only. No System.Web.
// ========================================================================

using System;
using System.Data;
using System.Data.Entity;
using AnmolDristi.ITSM.DAL;

namespace AnmolDristi.ITSM.BLL
{
    /// <summary>
    /// Compatible lock order:
    /// 1) Admin calendar mutate — <see cref="LockCalendarVersionRange"/> before
    ///    reading latest / allocating VersionNumber / updating EffectiveTo.
    /// 2) Ticket bind — <see cref="LockCalendarVersionRange"/> before re-selecting
    ///    the effective version and inserting <c>MST_SlaPolicySnapshot</c>.
    /// Both take UPDLOCK,HOLDLOCK on the calendar's version rows so they wait
    /// for each other under the caller's EF6 transaction.
    /// </summary>
    public static class SlaCalendarConcurrency
    {
        public static void LockCalendarVersionRange(ItsmDbContext context, int calendarId)
        {
            RequireAmbientTransaction(context, "LockCalendarVersionRange");
            using (var command = context.Database.Connection.CreateCommand())
            {
                command.Transaction = context.Database.CurrentTransaction.UnderlyingTransaction;
                command.CommandText =
                    @"SELECT Id
                      FROM itsm.MST_SlaCalendarVersion WITH (UPDLOCK, HOLDLOCK)
                      WHERE CalendarId = @calendarId";
                var parameter = command.CreateParameter();
                parameter.ParameterName = "@calendarId";
                parameter.Value = calendarId;
                command.Parameters.Add(parameter);
                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                    }
                }
            }
        }

        public static void LockCompanyPolicies(ItsmDbContext context, int companyId)
        {
            RequireAmbientTransaction(context, "LockCompanyPolicies");
            using (var command = context.Database.Connection.CreateCommand())
            {
                command.Transaction = context.Database.CurrentTransaction.UnderlyingTransaction;
                command.CommandText =
                    @"SELECT Id
                      FROM itsm.MST_SlaPolicy WITH (UPDLOCK, HOLDLOCK)
                      WHERE CompanyId = @companyId";
                var parameter = command.CreateParameter();
                parameter.ParameterName = "@companyId";
                parameter.Value = companyId;
                command.Parameters.Add(parameter);
                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                    }
                }
            }
        }

        private static void RequireAmbientTransaction(ItsmDbContext context, string operation)
        {
            if (context == null)
            {
                throw new ArgumentNullException("context");
            }

            if (context.Database.CurrentTransaction == null)
            {
                throw new InvalidOperationException(
                    "SlaCalendarConcurrency." + operation
                    + " requires an ambient EF6 transaction so UPDLOCK/HOLDLOCK"
                    + " participate in the caller's unit of work.");
            }

            EnsureConnectionOpen(context);
        }

        private static void EnsureConnectionOpen(ItsmDbContext context)
        {
            if (context.Database.Connection.State != ConnectionState.Open)
            {
                context.Database.Connection.Open();
            }
        }
    }
}
