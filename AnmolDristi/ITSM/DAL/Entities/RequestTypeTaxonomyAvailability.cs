using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AnmolDristi.ITSM.DAL.Entities
{
    /// <summary>
    /// TAX-DISP-1 / C5: Request Type-specific availability of shared taxonomy
    /// masters for Create Ticket. Does not drive Support Group routing.
    /// Maps to itsm.MST_RequestTypeTaxonomyAvailability.
    /// Parent-only rows have SubCategoryId and ItemId null.
    /// </summary>
    [Table("MST_RequestTypeTaxonomyAvailability", Schema = "itsm")]
    public class RequestTypeTaxonomyAvailability
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        public int RequestTypeId { get; set; }

        /// <summary>Parent Category (MST_Category).</summary>
        [Required]
        public int CategoryId { get; set; }

        /// <summary>Category (MST_SubCategory). Null = parent-level availability.</summary>
        public int? SubCategoryId { get; set; }

        /// <summary>Line Item / Sub-Category leaf (MST_Item). Null = category-level.</summary>
        public int? ItemId { get; set; }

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

        [ForeignKey("RequestTypeId")]
        public virtual RequestType RequestType { get; set; }

        [ForeignKey("CategoryId")]
        public virtual Category Category { get; set; }

        [ForeignKey("SubCategoryId")]
        public virtual SubCategory SubCategory { get; set; }

        [ForeignKey("ItemId")]
        public virtual Item Item { get; set; }
    }
}
