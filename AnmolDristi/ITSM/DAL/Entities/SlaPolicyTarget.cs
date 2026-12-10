using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AnmolDristi.ITSM.DAL.Entities
{
    [Table("MST_SlaPolicyTarget", Schema = "itsm")]
    public class SlaPolicyTarget
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        public int PolicyId { get; set; }

        [Required]
        [StringLength(40)]
        public string MetricCode { get; set; }

        [Required]
        public int TargetHours { get; set; }

        [ForeignKey("PolicyId")]
        public virtual SlaPolicy Policy { get; set; }
    }
}
