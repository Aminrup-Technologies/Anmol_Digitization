using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AnmolDristi.ITSM.DAL.Entities
{
    /// <summary>
    /// R7 ITSM-owned service calendar header (company-scoped).
    /// </summary>
    [Table("MST_SlaCalendar", Schema = "itsm")]
    public class SlaCalendar
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        public int CompanyId { get; set; }

        [Required]
        [StringLength(100)]
        public string Name { get; set; }

        [Required]
        [StringLength(100)]
        public string TimeZoneId { get; set; }

        [Required]
        public bool IsActive { get; set; }

        [Required]
        public DateTime CreatedOn { get; set; }

        public DateTime? ModifiedOn { get; set; }

        [StringLength(50)]
        public string CreatedByCode { get; set; }

        [StringLength(50)]
        public string ModifiedByCode { get; set; }

        public virtual ICollection<SlaCalendarVersion> Versions { get; set; }

        public SlaCalendar()
        {
            Versions = new HashSet<SlaCalendarVersion>();
            IsActive = true;
            TimeZoneId = "India Standard Time";
        }
    }
}
