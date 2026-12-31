using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AnmolDristi.ITSM.DAL.Entities
{
    /// <summary>
    /// Maps to itsm.MST_SupportMapping.
    /// What: Phase E company-wide taxonomy → support agent mapping (Intelligent
    ///       Dispatch). Routing is keyed by CompanyId + Category / SubCategory /
    ///       Item; branch is NOT an input to routing.
    /// Why:  Owner-confirmed company-wide routing. IsBranchDefault is retained
    ///       only so historical rows survive the migration; code must not read
    ///       it for routing.
    /// When: 2026-12-04 (Phase E).
    ///       2026-12-21: BranchId is the mapping scope for the branch routing
    ///       layer (null = company-wide).
    ///       2026-12-31: AllowOtherHomeBranch and OtherHomeBranchReason are
    ///       stored on the table after the deployment script. They are not
    ///       mapped here, so ticket create keeps working until that script
    ///       is run. Reads and writes go through
    ///       SupportMappingHomeBranchOverrideAccess.
    /// </summary>
    [Table("MST_SupportMapping", Schema = "itsm")]
    public class SupportMapping
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        /// <summary>
        /// Tenant key — Phase E routing scope. Aligned with
        /// Tickets.CompanyId / MST_UserMaster.CompanyId.
        /// </summary>
        [Required]
        public int CompanyId { get; set; }

        /// <summary>
        /// Mapping scope. Null = company-wide. A value = this branch only,
        /// used by the branch routing steps (2026-12-21). Phase E retired the
        /// column from routing on 2026-12-04; the branch layer gives it this
        /// new meaning. FK → dbo.MST_Branch.Id.
        /// </summary>
        public int? BranchId { get; set; }

        public int? CategoryId { get; set; }

        public int? SubCategoryId { get; set; }

        public int? ItemId { get; set; }

        /// <summary>
        /// FK → dbo.MST_UserMaster.EmployeeCode.
        /// </summary>
        [Required]
        [StringLength(50)]
        public string SupportAgentCode { get; set; }

        /// <summary>
        /// Historical only (branch-wide fallback row). No longer used by routing.
        /// </summary>
        public bool IsBranchDefault { get; set; }

        public bool IsActive { get; set; }

        public DateTime CreatedOn { get; set; }

        public DateTime? ModifiedOn { get; set; }

        [StringLength(50)]
        public string CreatedByCode { get; set; }

        [StringLength(50)]
        public string ModifiedByCode { get; set; }

        [ForeignKey("BranchId")]
        public virtual Branch Branch { get; set; }

        [ForeignKey("CategoryId")]
        public virtual Category Category { get; set; }

        [ForeignKey("SubCategoryId")]
        public virtual SubCategory SubCategory { get; set; }

        [ForeignKey("ItemId")]
        public virtual Item Item { get; set; }

        [ForeignKey("SupportAgentCode")]
        public virtual UserMaster SupportAgent { get; set; }

        public SupportMapping()
        {
            IsActive = true;
        }
    }
}
