// ========================================================================
// When: 2026-12-21
// What: Branches a company serves for ITSM, enrolled by an admin from
//       dbo.MST_Branch.
// Why:  dbo.MST_Branch has no company column and no active flag, and it is
//       shared with HRMS / VMS, so ITSM keeps its own list (decision O-1,
//       docs/itsm_branch_routing_layer_design.md §4.4). A company with no
//       active row here does not offer a service branch on Create Ticket.
// ========================================================================

using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AnmolDristi.ITSM.DAL.Entities
{
    [Table("MST_CompanyBranch", Schema = "itsm")]
    public class CompanyBranch
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        public int CompanyId { get; set; }

        /// <summary>FK → dbo.MST_Branch.Id (identity PK, not Branch_ID).</summary>
        [Required]
        public int BranchId { get; set; }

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
