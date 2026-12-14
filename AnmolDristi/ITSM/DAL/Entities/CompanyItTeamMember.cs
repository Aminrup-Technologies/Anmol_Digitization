using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AnmolDristi.ITSM.DAL.Entities
{
    /// <summary>
    /// C6: Company-Wide IT Team membership for CR create eligibility.
    /// Maps to itsm.MST_CompanyItTeamMember. Not Support Group membership
    /// and not RoleKey ITSM_Manager.
    /// </summary>
    [Table("MST_CompanyItTeamMember", Schema = "itsm")]
    public class CompanyItTeamMember
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        public int CompanyId { get; set; }

        [Required]
        [StringLength(50)]
        [Column(TypeName = "varchar")]
        public string EmployeeCode { get; set; }

        [Required]
        public bool IsActive { get; set; }

        [Required]
        public DateTime CreatedOn { get; set; }

        public DateTime? ModifiedOn { get; set; }

        [StringLength(50)]
        [Column(TypeName = "varchar")]
        public string CreatedByCode { get; set; }

        [StringLength(50)]
        [Column(TypeName = "varchar")]
        public string ModifiedByCode { get; set; }

        [ForeignKey("EmployeeCode")]
        public virtual UserMaster Employee { get; set; }
    }
}
