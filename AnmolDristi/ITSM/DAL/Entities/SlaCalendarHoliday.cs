using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AnmolDristi.ITSM.DAL.Entities
{
    [Table("MST_SlaCalendarHoliday", Schema = "itsm")]
    public class SlaCalendarHoliday
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        public int CalendarVersionId { get; set; }

        [Required]
        [Column(TypeName = "date")]
        public DateTime HolidayDate { get; set; }

        [StringLength(100)]
        public string Name { get; set; }

        [ForeignKey("CalendarVersionId")]
        public virtual SlaCalendarVersion CalendarVersion { get; set; }
    }
}
