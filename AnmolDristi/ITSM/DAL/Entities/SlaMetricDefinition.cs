using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AnmolDristi.ITSM.DAL.Entities
{
    /// <summary>
    /// Metric catalog. CompanyId null = system-wide seed (Response / Resolution).
    /// </summary>
    [Table("MST_SlaMetricDefinition", Schema = "itsm")]
    public class SlaMetricDefinition
    {
        public const string Response = "Response";
        public const string Resolution = "Resolution";

        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        public int? CompanyId { get; set; }

        [Required]
        [StringLength(40)]
        public string Code { get; set; }

        [Required]
        [StringLength(100)]
        public string Name { get; set; }

        [Required]
        public bool IsActive { get; set; }
    }
}
