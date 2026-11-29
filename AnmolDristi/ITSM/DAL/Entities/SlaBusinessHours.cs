using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AnmolDristi.ITSM.DAL.Entities
{
    /// <summary>
    /// Open/close window for one weekday on a calendar version.
    /// DayOfWeek: 0 = Sunday … 6 = Saturday (.NET DayOfWeek).
    /// </summary>
    [Table("MST_SlaBusinessHours", Schema = "itsm")]
    public class SlaBusinessHours
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        public int CalendarVersionId { get; set; }

        [Required]
        public byte DayOfWeek { get; set; }

        [Required]
        public TimeSpan OpenTime { get; set; }

        [Required]
        public TimeSpan CloseTime { get; set; }

        [ForeignKey("CalendarVersionId")]
        public virtual SlaCalendarVersion CalendarVersion { get; set; }
    }
}
