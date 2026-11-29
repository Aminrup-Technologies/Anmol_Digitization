using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AnmolDristi.ITSM.DAL.Entities
{
    /// <summary>
    /// Immutable calendar version once referenced by a policy snapshot.
    /// </summary>
    [Table("MST_SlaCalendarVersion", Schema = "itsm")]
    public class SlaCalendarVersion
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        public int CalendarId { get; set; }

        [Required]
        public int VersionNumber { get; set; }

        [Required]
        public DateTime EffectiveFrom { get; set; }

        public DateTime? EffectiveTo { get; set; }

        [Required]
        public DateTime CreatedOn { get; set; }

        [StringLength(50)]
        public string CreatedByCode { get; set; }

        [ForeignKey("CalendarId")]
        public virtual SlaCalendar Calendar { get; set; }

        public virtual ICollection<SlaBusinessHours> BusinessHours { get; set; }

        public virtual ICollection<SlaCalendarHoliday> Holidays { get; set; }

        public SlaCalendarVersion()
        {
            BusinessHours = new HashSet<SlaBusinessHours>();
            Holidays = new HashSet<SlaCalendarHoliday>();
        }
    }
}
