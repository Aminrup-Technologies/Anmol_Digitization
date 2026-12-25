using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AnmolDristi.ITSM.DAL.Entities
{
    /// <summary>
    /// Maps to itsm.TicketDrafts: a Change Request kept by an IT Team member
    /// before it is submitted. A draft is not a ticket: it has no number,
    /// no status, no approvals and no SLA clock. Only the owner can see it.
    /// Only the request type is required; the other selections stay null
    /// until the owner fills them in. Submitting creates the real ticket
    /// through TicketService and then deletes the draft.
    /// </summary>
    [Table("TicketDrafts", Schema = "itsm")]
    public class TicketDraft
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        /// <summary>The IT Team member who owns the draft (MST_UserMaster.EmployeeCode).</summary>
        [Required]
        [StringLength(50)]
        public string OwnerCode { get; set; }

        /// <summary>Owner's company at save time (tenant scope).</summary>
        public int CompanyId { get; set; }

        public int RequestTypeId { get; set; }

        public int? CategoryId { get; set; }

        public int? SubCategoryId { get; set; }

        public int? ItemId { get; set; }

        public int? ImpactId { get; set; }

        public int? UrgencyId { get; set; }

        /// <summary>The branch picked on the form (branch routing layer), when offered.</summary>
        public int? ServiceBranchId { get; set; }

        [Required]
        [StringLength(200)]
        public string Title { get; set; }

        public string Description { get; set; }

        /// <summary>Optional date by which the owner intends to submit.</summary>
        [Column(TypeName = "date")]
        public DateTime? PlannedSubmitDate { get; set; }

        public DateTime CreatedOn { get; set; }

        public DateTime UpdatedOn { get; set; }
    }

    /// <summary>
    /// Maps to itsm.TicketDraftAttachments: file metadata for a draft. The
    /// bytes live under UploadedFiles/ITSM/drafts/{DraftId}/ and move to the
    /// ticket folder when the draft is submitted.
    /// </summary>
    [Table("TicketDraftAttachments", Schema = "itsm")]
    public class TicketDraftAttachment
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        public int DraftId { get; set; }

        [Required]
        [StringLength(255)]
        public string FileName { get; set; }

        [Required]
        [StringLength(500)]
        public string FilePath { get; set; }

        public DateTime UploadedOn { get; set; }

        /// <summary>
        /// Mapped so EF deletes a draft's files before the draft in one
        /// SaveChanges. Without it EF does not know the foreign key exists.
        /// </summary>
        [ForeignKey("DraftId")]
        public virtual TicketDraft Draft { get; set; }
    }
}
