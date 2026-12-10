using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AnmolDristi.ITSM.DAL.Entities
{
    [Table("MST_SlaPolicy", Schema = "itsm")]
    public class SlaPolicy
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
        public int CalendarId { get; set; }

        [Required]
        public bool IsActive { get; set; }

        [Required]
        public DateTime EffectiveFrom { get; set; }

        public DateTime? EffectiveTo { get; set; }

        /// <summary>
        /// Percent of target hours for warning (0 = no warning due).
        /// </summary>
        [Required]
        public int WarningPercent { get; set; }

        [Required]
        public DateTime CreatedOn { get; set; }

        public DateTime? ModifiedOn { get; set; }

        [StringLength(50)]
        public string CreatedByCode { get; set; }

        [StringLength(50)]
        public string ModifiedByCode { get; set; }

        [ForeignKey("CalendarId")]
        public virtual SlaCalendar Calendar { get; set; }

        public virtual ICollection<SlaPolicyTarget> Targets { get; set; }

        public virtual ICollection<SlaPolicyPauseStatus> PauseStatuses { get; set; }

        public virtual ICollection<SlaApplicability> Applicabilities { get; set; }

        public SlaPolicy()
        {
            Targets = new HashSet<SlaPolicyTarget>();
            PauseStatuses = new HashSet<SlaPolicyPauseStatus>();
            Applicabilities = new HashSet<SlaApplicability>();
            IsActive = true;
        }
    }
}
