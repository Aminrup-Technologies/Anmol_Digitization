using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AnmolDristi.ITSM.DAL.Entities
{
    /// <summary>
    /// Routes Parent Category (CategoryId only), Category (SubCategoryId set) or
    /// Item (SubCategoryId + ItemId set) to a support group for a company.
    /// What: Phase E adds ItemId and audit codes; BranchId is retired from
    ///       routing and nullable.
    /// Why:  Company-wide routing with Item-level group mappings.
    /// When: 2026-12-04.
    /// </summary>
    [Table("MST_SupportGroupMapping", Schema = "itsm")]
    public class SupportGroupMapping
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        public int CompanyId { get; set; }

        /// <summary>
        /// Mapping scope. Null = company-wide. A value = this branch only,
        /// used by the branch routing steps (2026-12-21). Phase E retired the
        /// column from routing on 2026-12-04; the branch layer gives it this
        /// new meaning.
        /// </summary>
        public int? BranchId { get; set; }

        /// <summary>
        /// Parent Category (MST_Category). Always stored; required for every level.
        /// </summary>
        [Required]
        public int CategoryId { get; set; }

        /// <summary>
        /// UI Category (MST_SubCategory). Null = Parent Category mapping.
        /// </summary>
        public int? SubCategoryId { get; set; }

        /// <summary>
        /// Item (MST_Item). Null = Category / Parent Category mapping.
        /// </summary>
        public int? ItemId { get; set; }

        [Required]
        public int SupportGroupId { get; set; }

        [Required]
        public bool IsActive { get; set; }

        [Required]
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

        [ForeignKey("SupportGroupId")]
        public virtual SupportGroup SupportGroup { get; set; }
    }
}
