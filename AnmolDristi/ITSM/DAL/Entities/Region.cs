// ========================================================================
// When: 2026-12-29
// What: Read-only map of dbo.MST_Region for ITSM dashboard region labels.
// Why: MST_UserMaster.RegionId is an INT; live join is
//      MST_Region.Region_ID = CONVERT(varchar, RegionId). No EF FK.
// ========================================================================

using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AnmolDristi.ITSM.DAL.Entities
{
    /// <summary>
    /// Read-only map of dbo.MST_Region. Region_ID is a varchar business key,
    /// not an identity FK target for UserMaster.RegionId.
    /// </summary>
    [Table("MST_Region", Schema = "dbo")]
    public class Region
    {
        [Key]
        [StringLength(50)]
        [Column("Region_ID", TypeName = "varchar")]
        public string Region_ID { get; set; }

        [StringLength(100)]
        [Column("Region_Description", TypeName = "varchar")]
        public string Region_Description { get; set; }
    }
}
