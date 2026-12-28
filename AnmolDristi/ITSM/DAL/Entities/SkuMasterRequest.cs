using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AnmolDristi.ITSM.DAL.Entities
{
    /// <summary>
    /// Maps to itsm.SkuMasterRequest: what one Master Data (MD) ticket asks
    /// for, and what final approval did. One row per ticket, saved in the
    /// ticket transaction. AppliedSkuId and AppliedOn are written only by
    /// dbo.usp_ApplyApprovedSkuRequest.
    /// </summary>
    [Table("SkuMasterRequest", Schema = "itsm")]
    public class SkuMasterRequest
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        public int TicketId { get; set; }

        /// <summary>SkuRequestRules.KindNewSku or KindTareCorrection.</summary>
        [Required]
        [StringLength(20)]
        [Column(TypeName = "varchar")]
        public string RequestKind { get; set; }

        [Required]
        [StringLength(100)]
        [Column(TypeName = "varchar")]
        public string SourcePage { get; set; }

        public int PlantId { get; set; }

        [StringLength(255)]
        public string PlantName { get; set; }

        public int LineId { get; set; }

        [StringLength(255)]
        public string LineName { get; set; }

        public int ProductCategoryId { get; set; }

        [StringLength(255)]
        public string ProductCategoryName { get; set; }

        public int BrandId { get; set; }

        [Required]
        [StringLength(255)]
        public string BrandName { get; set; }

        /// <summary>MST_Brand_SKU.SKUId being corrected; null for a new SKU.</summary>
        [StringLength(50)]
        [Column(TypeName = "varchar")]
        public string TargetSkuId { get; set; }

        [Required]
        [StringLength(50)]
        [Column(TypeName = "varchar")]
        public string SkuName { get; set; }

        /// <summary>SKU name as a number (150 and 150.0 are the same SKU).</summary>
        public decimal? SkuWeight { get; set; }

        [StringLength(50)]
        [Column(TypeName = "varchar")]
        public string SkuOrientation { get; set; }

        /// <summary>Master tare when the request was raised; 0 when it was missing or text.</summary>
        public decimal? OldTareWeight { get; set; }

        public decimal NewTareWeight { get; set; }

        [StringLength(500)]
        public string Reason { get; set; }

        [Required]
        [StringLength(50)]
        [Column(TypeName = "varchar")]
        public string RequestedByCode { get; set; }

        public DateTime RequestedOn { get; set; }

        /// <summary>Approved or Rejected.</summary>
        [StringLength(20)]
        [Column(TypeName = "varchar")]
        public string FinalAction { get; set; }

        /// <summary>The person who acted, who may be a delegate.</summary>
        [StringLength(50)]
        [Column(TypeName = "varchar")]
        public string FinalActionByCode { get; set; }

        /// <summary>The QA owner the delegate acted for; null when nobody was represented.</summary>
        [StringLength(50)]
        [Column(TypeName = "varchar")]
        public string OnBehalfOfCode { get; set; }

        public DateTime? FinalActionOn { get; set; }

        [StringLength(50)]
        [Column(TypeName = "varchar")]
        public string AppliedSkuId { get; set; }

        public DateTime? AppliedOn { get; set; }

        [ForeignKey("TicketId")]
        public virtual Ticket Ticket { get; set; }
    }
}
