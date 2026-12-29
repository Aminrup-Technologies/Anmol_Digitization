using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AnmolDristi.ITSM.DAL.Entities
{
    /// <summary>
    /// Read-only map of dbo.MST_Department — organizational context for prioritization.
    /// When: 2026-12-29
    /// What: Maps Department_ID, the business key stored on MST_UserMaster.DepartmentId.
    /// Why: HRMS insert/update write TRY_CONVERT(INT, Department_ID) into DepartmentId.
    ///      Live joins compare CAST(DepartmentId AS varchar) to Department_ID.
    ///      Identity Id is not the dashboard display key. No EF FK: Department_ID is varchar.
    /// </summary>
    [Table("MST_Department", Schema = "dbo")]
    public class Department
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        /// <summary>
        /// Business key. dbo.MST_UserMaster.DepartmentId stores this value
        /// (as INT), not MST_Department.Id. Join as CONVERT(varchar, DepartmentId).
        /// </summary>
        [StringLength(50)]
        [Column("Department_ID", TypeName = "varchar")]
        public string Department_ID { get; set; }

        [StringLength(100)]
        [Column(TypeName = "varchar")]
        public string Department_Description { get; set; }

        public virtual ICollection<UserMaster> Users { get; set; }

        public Department()
        {
            Users = new HashSet<UserMaster>();
        }
    }
}
