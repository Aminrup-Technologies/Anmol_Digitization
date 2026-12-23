// ========================================================================
// When: 2026-12-21
// What: One step of a company's routing order. A list per company with
//       RequestTypeId null ("All types") and optionally one per request type.
// Why:  Branch routing layer (docs/itsm_branch_routing_layer_design.md §3.3,
//       §4.3). With no rows the built-in default of RoutingPolicyRules
//       applies. The company default group and fail-closed are not steps:
//       they always run last.
// ========================================================================

using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AnmolDristi.ITSM.DAL.Entities
{
    [Table("MST_RoutingPolicyStep", Schema = "itsm")]
    public class RoutingPolicyStep
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        public int CompanyId { get; set; }

        /// <summary>Null = "All types". Non-null = request-type list.</summary>
        public int? RequestTypeId { get; set; }

        /// <summary>1-based position in the list.</summary>
        [Required]
        public int StepOrder { get; set; }

        /// <summary>RoutingPolicyRules.KindAgent / KindGroup.</summary>
        [Required]
        [StringLength(10)]
        [Column(TypeName = "varchar")]
        public string Kind { get; set; }

        /// <summary>RoutingPolicyRules.ScopeBranch / ScopeCompany.</summary>
        [Required]
        [StringLength(10)]
        [Column(TypeName = "varchar")]
        public string Scope { get; set; }

        /// <summary>RoutingPolicyRules.LevelSubCategory / LevelCategory / LevelParent.</summary>
        [Required]
        [StringLength(15)]
        [Column(TypeName = "varchar")]
        public string Level { get; set; }

        /// <summary>False = switched off; the row keeps its position.</summary>
        [Required]
        public bool IsActive { get; set; }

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
