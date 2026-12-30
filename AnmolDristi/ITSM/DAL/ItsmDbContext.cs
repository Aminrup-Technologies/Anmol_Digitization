using System;
using System.Data.Entity;
using System.Linq;
using AnmolDristi.ITSM.DAL.Entities;

namespace AnmolDristi.ITSM.DAL
{
    /// <summary>
    /// EF6 DbContext for the ITSM modular monolith.
    /// Uses the shared <c>DbConn</c> connection string; new tables live in the <c>itsm</c> schema.
    /// Legacy <c>dbo</c> masters are read-only — <see cref="SaveChanges"/> rejects any tracked writes.
    /// When: 2026-08-21
    /// What: Added read-only Company (dbo.MST_Company) for ticket tenant display name.
    /// Why: Ticket.CompanyId snapshots MST_UserMaster.CompanyId (= MST_Company.Company_ID).
    /// When: 2026-08-22
    /// What: Added ApprovalConfiguration DbSet for configurable IT Head approval policy.
    /// Why: Prompt 1.6 — IT Head approver is administratively configurable, not hard-coded.
    /// </summary>
    public class ItsmDbContext : DbContext
    {
        // When: 2026-12-04 (DEF-001)
        // What: Disable EF6's default CreateDatabaseIfNotExists for this context
        //       before any instance can run InitializeDatabase.
        // Why:  Phase E UAT schema is DBA-owned (T-SQL). The default initializer
        //       compares the CLR model to itsm.__MigrationHistory and throws
        //       "model has changed" even when the physical schema is correct.
        //       AutomaticMigrationsEnabled remains false; no MigrateDatabaseToLatestVersion.
        static ItsmDbContext()
        {
            DisableDatabaseInitializer();
        }

        /// <summary>
        /// When: 2026-12-04 (DEF-001)
        /// What: Registers a null EF6 database initializer for <see cref="ItsmDbContext"/>.
        /// Why:  Application_Start and the type initializer must clear the default
        ///       CreateDatabaseIfNotExists compatibility gate for the DBA-owned schema path.
        /// </summary>
        public static void DisableDatabaseInitializer()
        {
            Database.SetInitializer<ItsmDbContext>(null);
        }

        public ItsmDbContext()
            : base("name=DbConn")
        {
            Configuration.LazyLoadingEnabled = false;
        }

        // --- Legacy dbo masters (read-only) ---

        public DbSet<UserMaster> UserMasters { get; set; }

        public DbSet<Plant> Plants { get; set; }

        public DbSet<Branch> Branches { get; set; }

        public DbSet<Department> Departments { get; set; }

        /// <summary>
        /// Read-only dbo.MST_Region. Join Region_ID to CONVERT(varchar, UserMaster.RegionId).
        /// No EF FK: Region_ID is varchar and RegionId is INT.
        /// </summary>
        public DbSet<Region> Regions { get; set; }

        public DbSet<Calendar> Calendars { get; set; }

        public DbSet<PlantTimings> PlantTimings { get; set; }

        /// <summary>
        /// Read-only dbo.MST_Company. Join on Company_ID (not Id) — that is the value stored on UserMaster/Ticket.CompanyId.
        /// </summary>
        public DbSet<Company> Companies { get; set; }

        // --- ITSM masters (itsm schema) ---

        public DbSet<RequestType> RequestTypes { get; set; }

        public DbSet<Category> Categories { get; set; }

        public DbSet<SubCategory> SubCategories { get; set; }

        public DbSet<Item> Items { get; set; }

        /// <summary>
        /// TAX-DISP-1 / C5. Empty until availability rows are configured.
        /// Does not drive Support Group routing.
        /// </summary>
        public DbSet<RequestTypeTaxonomyAvailability> RequestTypeTaxonomyAvailability { get; set; }

        /// <summary>
        /// C2 / C6. Company-Wide IT Team membership for Change Request creation.
        /// Not a Support Group and not RoleKey ITSM_Manager.
        /// </summary>
        public DbSet<CompanyItTeamMember> CompanyItTeamMembers { get; set; }

        public DbSet<Impact> Impacts { get; set; }

        public DbSet<Urgency> Urgencies { get; set; }

        public DbSet<Priority> Priorities { get; set; }

        public DbSet<PriorityMatrix> PriorityMatrices { get; set; }

        public DbSet<TicketStatus> TicketStatuses { get; set; }

        public DbSet<SupportMapping> SupportMappings { get; set; }

        /// <summary>
        /// R6 support groups (company + branch scoped).
        /// </summary>
        public DbSet<SupportGroup> SupportGroups { get; set; }

        public DbSet<SupportGroupMember> SupportGroupMembers { get; set; }

        public DbSet<SupportGroupMapping> SupportGroupMappings { get; set; }

        /// <summary>
        /// Branch routing layer (2026-12-21): branches enrolled per company,
        /// the routing order, and branch-routing applicability.
        /// </summary>
        public DbSet<CompanyBranch> CompanyBranches { get; set; }

        public DbSet<RoutingPolicyStep> RoutingPolicySteps { get; set; }

        public DbSet<BranchRoutingApplicability> BranchRoutingApplicabilities { get; set; }

        /// <summary>
        /// Global IT Head approver configuration. Only one active row permitted.
        /// </summary>
        public DbSet<ApprovalConfiguration> ApprovalConfigurations { get; set; }

        /// <summary>
        /// Company and request-type on/off rows for lifecycle mail.
        /// </summary>
        public DbSet<TicketNotificationSetting> TicketNotificationSettings { get; set; }

        /// <summary>
        /// Company L2 approval mail timing. Missing row means sequential.
        /// Query only after ApprovalMailTimingService.IsInstalled.
        /// </summary>
        public DbSet<TicketApprovalMailTiming> TicketApprovalMailTimings { get; set; }

        // --- R7 SLA / TAT (itsm schema) ---

        public DbSet<SlaCalendar> SlaCalendars { get; set; }

        public DbSet<SlaCalendarVersion> SlaCalendarVersions { get; set; }

        public DbSet<SlaBusinessHours> SlaBusinessHours { get; set; }

        public DbSet<SlaCalendarHoliday> SlaCalendarHolidays { get; set; }

        public DbSet<SlaMetricDefinition> SlaMetricDefinitions { get; set; }

        public DbSet<SlaPolicy> SlaPolicies { get; set; }

        public DbSet<SlaPolicyTarget> SlaPolicyTargets { get; set; }

        public DbSet<SlaPolicyPauseStatus> SlaPolicyPauseStatuses { get; set; }

        public DbSet<SlaApplicability> SlaApplicabilities { get; set; }

        public DbSet<SlaPolicySnapshot> SlaPolicySnapshots { get; set; }

        public DbSet<TicketSlaClock> TicketSlaClocks { get; set; }

        public DbSet<TicketSlaMonitorEvent> TicketSlaMonitorEvents { get; set; }

        // --- ITSM transactional ---

        public DbSet<Ticket> Tickets { get; set; }

        public DbSet<TicketComment> TicketComments { get; set; }

        public DbSet<TicketAttachment> TicketAttachments { get; set; }

        public DbSet<TicketApproval> TicketApprovals { get; set; }

        /// <summary>
        /// Change Request drafts (2026-12-25). Not tickets: no number, status or SLA.
        /// </summary>
        public DbSet<TicketDraft> TicketDrafts { get; set; }

        public DbSet<TicketDraftAttachment> TicketDraftAttachments { get; set; }

        /// <summary>
        /// SKU and tare weight requests (2026-12-28). Query these three sets only
        /// after MasterDataApprovalAccess.IsInstalled; the tables may not exist yet.
        /// </summary>
        public DbSet<SkuMasterRequest> SkuMasterRequests { get; set; }

        public DbSet<MasterDataOwner> MasterDataOwners { get; set; }

        public DbSet<ApprovalDelegation> ApprovalDelegations { get; set; }

        /// <summary>
        /// Immutable ITGC audit trail for ticket mutations (what / who / when).
        /// </summary>
        public DbSet<TicketAuditLog> TicketAuditLogs { get; set; }

        protected override void OnModelCreating(DbModelBuilder modelBuilder)
        {
            modelBuilder.HasDefaultSchema("itsm");
            // Disable global cascade deletes for required Foreign Keys
            modelBuilder.Conventions.Remove<System.Data.Entity.ModelConfiguration.Conventions.OneToManyCascadeDeleteConvention>();
            // Ticket.CompanyId is an integer snapshot of MST_Company.Company_ID, not an FK to Company.Id.
            // No navigation is mapped; do not invent a relationship.
            // EF6 sends decimals with scale 2 unless told otherwise; this column is decimal(18,4).
            modelBuilder.Entity<SkuMasterRequest>().Property(r => r.SkuWeight).HasPrecision(18, 4);
            base.OnModelCreating(modelBuilder);
        }

        public override int SaveChanges()
        {
            AssertNoLegacyMasterWrites();
            return base.SaveChanges();
        }

        /// <summary>
        /// Blocks Added / Modified / Deleted states for legacy dbo.* entities.
        /// </summary>
        private void AssertNoLegacyMasterWrites()
        {
            var hasLegacyWrite = ChangeTracker.Entries()
                .Any(e =>
                    (e.State == EntityState.Added
                     || e.State == EntityState.Modified
                     || e.State == EntityState.Deleted)
                    && IsLegacyMaster(e.Entity));

            if (hasLegacyWrite)
            {
                throw new InvalidOperationException(
                    "CRITICAL: The ITSM module is strictly forbidden from modifying legacy dbo.* master tables.");
            }
        }

        private static bool IsLegacyMaster(object entity)
        {
            // Use 'is' so EF dynamic proxies still match the legacy CLR types.
            return entity is UserMaster
                || entity is Plant
                || entity is Branch
                || entity is Department
                || entity is Region
                || entity is Calendar
                || entity is PlantTimings
                || entity is Company;
        }
    }
}
