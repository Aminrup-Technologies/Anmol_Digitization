using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AnmolDristi.ITSM.DAL.Entities
{
    /// <summary>
    /// Maps to itsm.MST_MasterDataOwner: the QA owner who gives the second
    /// approval on Master Data (MD) tickets. One active row per company;
    /// replaced rows are kept with the time and person who ended them.
    /// </summary>
    [Table("MST_MasterDataOwner", Schema = "itsm")]
    public class MasterDataOwner
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        public int CompanyId { get; set; }

        [Required]
        [StringLength(50)]
        [Column(TypeName = "varchar")]
        public string OwnerCode { get; set; }

        public bool IsActive { get; set; }

        public DateTime CreatedOn { get; set; }

        [Required]
        [StringLength(50)]
        [Column(TypeName = "varchar")]
        public string CreatedByCode { get; set; }

        public DateTime? EndedOn { get; set; }

        [StringLength(50)]
        [Column(TypeName = "varchar")]
        public string EndedByCode { get; set; }
    }

    /// <summary>
    /// Maps to itsm.ApprovalDelegation: a period in which another employee may
    /// approve or reject at the QA owner step on the owner's behalf. Rows are
    /// ended, never deleted. One open row per owner.
    /// </summary>
    [Table("ApprovalDelegation", Schema = "itsm")]
    public class ApprovalDelegation
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        public int CompanyId { get; set; }

        [Required]
        [StringLength(50)]
        [Column(TypeName = "varchar")]
        public string OwnerCode { get; set; }

        [Required]
        [StringLength(50)]
        [Column(TypeName = "varchar")]
        public string DelegateCode { get; set; }

        [Column(TypeName = "date")]
        public DateTime FromDate { get; set; }

        /// <summary>Last day of the period, inclusive.</summary>
        [Column(TypeName = "date")]
        public DateTime ToDate { get; set; }

        [Required]
        [StringLength(400)]
        public string Reason { get; set; }

        public DateTime CreatedOn { get; set; }

        [Required]
        [StringLength(50)]
        [Column(TypeName = "varchar")]
        public string CreatedByCode { get; set; }

        public DateTime? EndedOn { get; set; }

        [StringLength(50)]
        [Column(TypeName = "varchar")]
        public string EndedByCode { get; set; }

        [StringLength(400)]
        public string EndReason { get; set; }
    }
}
