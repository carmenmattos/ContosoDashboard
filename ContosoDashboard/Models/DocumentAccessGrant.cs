using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ContosoDashboard.Models;

public class DocumentAccessGrant
{
    [Key]
    public int DocumentAccessGrantId { get; set; }
    [Required]
    public int DocumentId { get; set; }
    public int? UserId { get; set; }
    public int? ProjectId { get; set; }
    [Required]
    public int GrantedByUserId { get; set; }
    public DateTime GrantedAtUtc { get; set; } = DateTime.UtcNow;

    [ForeignKey(nameof(DocumentId))]
    public virtual Document Document { get; set; } = null!;
    [ForeignKey(nameof(UserId))]
    public virtual User? User { get; set; }
    [ForeignKey(nameof(ProjectId))]
    public virtual Project? Project { get; set; }
    [ForeignKey(nameof(GrantedByUserId))]
    public virtual User GrantedByUser { get; set; } = null!;
}
