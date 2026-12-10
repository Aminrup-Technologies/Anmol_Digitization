// ========================================================================
// File:    Configuration.cs
// Layer:   DAL — EF6 migrations
// When:    2026-08-21
// What:    TicketStatus seed now runs only when the table is empty.
//          2026-11-30: Also inserts missing named statuses without updating
//          existing IsActive / IsTerminal values.
// Why:     Unconditional AddOrUpdate overwrote production IsActive / IsTerminal
//          on every app-pool recycle / Update-Database. Empty-only seeding
//          left UAT without On Hold / Cancelled / Rejected once the first
//          five rows existed, so approval rejection could not terminate.
// ========================================================================

namespace AnmolDristi.ITSM.DAL.Migrations
{
    using System.Data.Entity.Migrations;
    using System.Linq;
    using AnmolDristi.ITSM.DAL.Entities;

    internal sealed class Configuration : DbMigrationsConfiguration<AnmolDristi.ITSM.DAL.ItsmDbContext>
    {
        public Configuration()
        {
            AutomaticMigrationsEnabled = false;
            MigrationsDirectory = @"ITSM\DAL\Migrations";
        }

        protected override void Seed(AnmolDristi.ITSM.DAL.ItsmDbContext context)
        {
            EnsureTicketStatus(context, "New", isTerminal: false);
            EnsureTicketStatus(context, "Pending Approval", isTerminal: false);
            EnsureTicketStatus(context, "In Progress", isTerminal: false);
            EnsureTicketStatus(context, "On Hold", isTerminal: false);
            EnsureTicketStatus(context, "Resolved", isTerminal: false);
            EnsureTicketStatus(context, "Closed", isTerminal: true);
            EnsureTicketStatus(context, "Cancelled", isTerminal: true);
            EnsureTicketStatus(context, "Rejected", isTerminal: true);
        }

        private static void EnsureTicketStatus(
            AnmolDristi.ITSM.DAL.ItsmDbContext context,
            string name,
            bool isTerminal)
        {
            if (context.TicketStatuses.Any(s => s.Name == name))
            {
                return;
            }

            context.TicketStatuses.Add(new TicketStatus
            {
                Name = name,
                IsTerminal = isTerminal,
                IsActive = true
            });
        }
    }
}
