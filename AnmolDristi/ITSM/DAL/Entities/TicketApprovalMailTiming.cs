// ========================================================================
// When: 2026-12-30
// What: Company flag for later-approver (L2) approval mail timing.
// Why:  Missing row means sequential: mail L2 after L1. Parallel is opt-in.
// ========================================================================

using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AnmolDristi.ITSM.DAL.Entities
{
    [Table("TicketApprovalMailTiming", Schema = "itsm")]
    public class TicketApprovalMailTiming
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.None)]
        public int CompanyId { get; set; }

        [Required]
        public bool NotifyLaterApproverInParallel { get; set; }

        [Required]
        public DateTime ModifiedOn { get; set; }

        [StringLength(50)]
        [Column(TypeName = "varchar")]
        public string ModifiedByCode { get; set; }
    }
}
