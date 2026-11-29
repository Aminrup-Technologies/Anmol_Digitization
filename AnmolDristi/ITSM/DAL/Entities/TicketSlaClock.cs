using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AnmolDristi.ITSM.DAL.Entities
{
    [Table("TicketSlaClock", Schema = "itsm")]
    public class TicketSlaClock
    {
        public const string StateOk = "Ok";
        public const string StateWarning = "Warning";
        public const string StateBreached = "Breached";

        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        public int TicketId { get; set; }

        [Required]
        public int CompanyId { get; set; }

        [Required]
        [StringLength(40)]
        public string MetricCode { get; set; }

        [Required]
        public int PolicyId { get; set; }

        [Required]
        public int SnapshotId { get; set; }

        [Required]
        public int CalendarVersionId { get; set; }

        [Required]
        public DateTime ClockStart { get; set; }

        [Required]
        public DateTime TargetDue { get; set; }

        public DateTime? WarningDue { get; set; }

        public DateTime? PausedAt { get; set; }

        [Required]
        public int AccumulatedPauseMinutes { get; set; }

        public DateTime? StoppedAt { get; set; }

        [StringLength(40)]
        public string StopReason { get; set; }

        [Required]
        [StringLength(20)]
        public string BreachState { get; set; }

        [Timestamp]
        public byte[] RowVersion { get; set; }

        [ForeignKey("TicketId")]
        public virtual Ticket Ticket { get; set; }

        [ForeignKey("SnapshotId")]
        public virtual SlaPolicySnapshot Snapshot { get; set; }
    }
}
