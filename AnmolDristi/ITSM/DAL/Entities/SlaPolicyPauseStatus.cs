using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AnmolDristi.ITSM.DAL.Entities
{
    [Table("MST_SlaPolicyPauseStatus", Schema = "itsm")]
    public class SlaPolicyPauseStatus
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        public int PolicyId { get; set; }

        [Required]
        [StringLength(50)]
        public string StatusName { get; set; }

        [ForeignKey("PolicyId")]
        public virtual SlaPolicy Policy { get; set; }
    }
}
