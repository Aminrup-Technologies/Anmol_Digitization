using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AnmolDristi.ITSM.DAL.Entities
{
    [Table("MST_SlaPolicySnapshot", Schema = "itsm")]
    public class SlaPolicySnapshot
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        public int PolicyId { get; set; }

        [Required]
        public int CompanyId { get; set; }

        [Required]
        public int CalendarVersionId { get; set; }

        [Required]
        public DateTime CapturedOn { get; set; }

        [Required]
        public string PayloadJson { get; set; }

        [ForeignKey("PolicyId")]
        public virtual SlaPolicy Policy { get; set; }

        [ForeignKey("CalendarVersionId")]
        public virtual SlaCalendarVersion CalendarVersion { get; set; }
    }
}
