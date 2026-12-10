using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AnmolDristi.ITSM.DAL.Entities
{
    /// <summary>
    /// Idempotent Warning/Breached detection row. Unique (ClockId, EventType).
    /// </summary>
    [Table("TicketSlaMonitorEvent", Schema = "itsm")]
    public class TicketSlaMonitorEvent
    {
        public const string Warning = "Warning";
        public const string Breached = "Breached";

        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        public int TicketId { get; set; }

        [Required]
        public int CompanyId { get; set; }

        [Required]
        public int ClockId { get; set; }

        [Required]
        [StringLength(40)]
        public string MetricCode { get; set; }

        [Required]
        [StringLength(20)]
        public string EventType { get; set; }

        [Required]
        public DateTime DetectedOn { get; set; }

        [ForeignKey("ClockId")]
        public virtual TicketSlaClock Clock { get; set; }
    }
}
