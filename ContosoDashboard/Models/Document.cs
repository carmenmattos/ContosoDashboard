using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ContosoDashboard.Models;

public enum DocumentCategory
{
    ProjectDocuments,
    TeamResources,
    PersonalFiles,
    Reports,
    Presentations,
    Other
}

public enum DocumentMalwareStatus
{
    Pending,
    PassedSimulation,
    Rejected
}

public class Document
{
    [Key]
    public int DocumentId { get; set; }
    [Required, MaxLength(255)]
    public string Title { get; set; } = string.Empty;
    [MaxLength(2000)]
    public string? Description { get; set; }
    [Required]
    public DocumentCategory Category { get; set; }
    [Required]
    public int UploaderId { get; set; }
    public DateTime UploadDateUtc { get; set; } = DateTime.UtcNow;
    [Range(1, 26214400)]
    public long SizeBytes { get; set; }
    [Required, MaxLength(255)]
    public string OriginalFileName { get; set; } = string.Empty;
    [Required, MaxLength(255)]
    public string ContentType { get; set; } = string.Empty;
    [Required, MaxLength(255)]
    public string StorageKey { get; set; } = string.Empty;
    public int? ProjectId { get; set; }
    public int? TaskId { get; set; }
    public DocumentMalwareStatus MalwareStatus { get; set; } = DocumentMalwareStatus.Pending;
    public bool IsAvailable { get; set; }

    [ForeignKey(nameof(UploaderId))]
    public virtual User Uploader { get; set; } = null!;
    [ForeignKey(nameof(ProjectId))]
    public virtual Project? Project { get; set; }
    [ForeignKey(nameof(TaskId))]
    public virtual TaskItem? Task { get; set; }
    public virtual ICollection<DocumentTag> Tags { get; set; } = new List<DocumentTag>();
    public virtual ICollection<DocumentAccessGrant> AccessGrants { get; set; } = new List<DocumentAccessGrant>();
    public virtual ICollection<DocumentActivity> Activities { get; set; } = new List<DocumentActivity>();
}
