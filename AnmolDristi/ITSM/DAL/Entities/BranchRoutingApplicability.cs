// ========================================================================
// When: 2026-12-21
// What: Whether branch routing steps apply for a request type and Parent
//       Category. RequestTypeId null = all types.
// Why:  Decision O-4, option B (docs/itsm_branch_routing_layer_design.md
//       §4.5). A combination without a row applies, so an empty table
//       changes nothing.
// ========================================================================

using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AnmolDristi.ITSM.DAL.Entities
{
    [Table("MST_BranchRoutingApplicability", Schema = "itsm")]
    public class BranchRoutingApplicability
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        public int CompanyId { get; set; }

        /// <summary>Null = all request types.</summary>
        public int? RequestTypeId { get; set; }

        /// <summary>Parent Category (itsm.MST_Category.Id).</summary>
        [Required]
        public int CategoryId { get; set; }

        [Required]
        public bool BranchRoutingApplies { get; set; }

        [Required]
        public DateTime CreatedOn { get; set; }

        [StringLength(50)]
        [Column(TypeName = "varchar")]
        public string CreatedByCode { get; set; }

        public DateTime? ModifiedOn { get; set; }

        [StringLength(50)]
        [Column(TypeName = "varchar")]
        public string ModifiedByCode { get; set; }
    }
}
