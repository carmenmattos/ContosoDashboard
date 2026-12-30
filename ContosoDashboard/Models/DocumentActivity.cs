using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ContosoDashboard.Models;

public enum DocumentActivityAction
{
    Upload, Download, Preview, UpdateMetadata, ReplaceFile, Delete, Share, RevokeShare
}

public enum DocumentActivityOutcome
{
    Success, Denied
}

public class DocumentActivity
{
    [Key]
    public int DocumentActivityId { get; set; }
    public int? DocumentId { get; set; }
    [Required]
    public DocumentActivityAction Action { get; set; }
    [Required]
    public int ActorUserId { get; set; }
    public DateTime OccurredAtUtc { get; set; } = DateTime.UtcNow;
    public int? ProjectId { get; set; }
    public int? TaskId { get; set; }
    [Required]
    public DocumentActivityOutcome Outcome { get; set; }

    [ForeignKey(nameof(DocumentId))]
    public virtual Document? Document { get; set; }
    [ForeignKey(nameof(ActorUserId))]
    public virtual User ActorUser { get; set; } = null!;
}
