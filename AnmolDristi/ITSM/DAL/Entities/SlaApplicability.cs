using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AnmolDristi.ITSM.DAL.Entities
{
    [Table("MST_SlaApplicability", Schema = "itsm")]
    public class SlaApplicability
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        public int PolicyId { get; set; }

        [Required]
        public int CompanyId { get; set; }

        public int? BranchId { get; set; }

        public int? RequestTypeId { get; set; }

        public int? PriorityId { get; set; }

        public int? CategoryId { get; set; }

        public int? SubCategoryId { get; set; }

        public int? ItemId { get; set; }

        public int? SupportGroupId { get; set; }

        [Required]
        public bool IsActive { get; set; }

        [ForeignKey("PolicyId")]
        public virtual SlaPolicy Policy { get; set; }
    }
}
