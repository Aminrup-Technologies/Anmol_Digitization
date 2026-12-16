// ========================================================================
// When: 2026-12-16
// What: Company and request-type on/off rows for ITSM lifecycle mail.
// Why:  RequestTypeId null = company global. A non-null RequestTypeId is the
//       IR/SR/CR override. Default when no row exists is On (not stored).
// ========================================================================

using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AnmolDristi.ITSM.DAL.Entities
{
    [Table("TicketNotificationSetting", Schema = "itsm")]
    public class TicketNotificationSetting
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        public int CompanyId { get; set; }

        /// <summary>
        /// Null = company-global matrix. Non-null = request-type override.
        /// </summary>
        public int? RequestTypeId { get; set; }

        [Required]
        [StringLength(50)]
        [Column(TypeName = "varchar")]
        public string EventKey { get; set; }

        [Required]
        public bool IsEnabled { get; set; }

        [Required]
        public DateTime ModifiedOn { get; set; }

        [StringLength(50)]
        [Column(TypeName = "varchar")]
        public string ModifiedByCode { get; set; }
    }
}
