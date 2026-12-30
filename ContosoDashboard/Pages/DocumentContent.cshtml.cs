using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using ContosoDashboard.Models;
using ContosoDashboard.Services;
using ContosoDashboard.Data;
using Microsoft.EntityFrameworkCore;

namespace ContosoDashboard.Pages;

[Authorize]
public class DocumentContentModel : PageModel
{
    private readonly IDocumentService _documents;
    private readonly IDocumentStorageService _storage;
    private readonly IDocumentAuthorizationService _authorization;
    private readonly ApplicationDbContext _context;

    public DocumentContentModel(IDocumentService documents, IDocumentStorageService storage,
        IDocumentAuthorizationService authorization, ApplicationDbContext context)
    {
        _documents = documents;
        _storage = storage;
        _authorization = authorization;
        _context = context;
    }

    private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0");

    public async Task<IActionResult> OnPostUploadAsync(
        [FromForm] IFormFileCollection files,
        [FromForm] string title,
        [FromForm] string category,
        [FromForm] string? description,
        [FromForm] int? projectId,
        [FromForm] int? taskId,
        [FromForm] string[]? tags)
    {
        if (files.Count == 0) return BadRequest(new { error = "At least one file is required." });
        var request = new DocumentUploadRequest
        {
            Title = title,
            Category = category,
            Description = description,
            ProjectId = projectId,
            TaskId = taskId,
            Tags = tags ?? Array.Empty<string>()
        };
        var results = await _documents.UploadAsync(CurrentUserId, files, request, HttpContext.RequestAborted);
        return new JsonResult(results);
    }

    public async Task<IActionResult> OnGetDownloadAsync(int documentId)
    {
        var permission = await _authorization.GetPermissionAsync(documentId, CurrentUserId);
        if (permission == DocumentPermission.None) return NotFound();
        var document = await _documents.GetAsync(documentId);
        if (document?.IsAvailable != true) return NotFound();
        var stream = await _storage.OpenReadAsync(document.StorageKey, HttpContext.RequestAborted);
        if (stream == null) return NotFound();
        return new FileStreamResult(stream, document.ContentType)
        {
            FileDownloadName = document.OriginalFileName
        };
    }

    public async Task<IActionResult> OnGetPreviewAsync(int documentId)
    {
        var permission = await _authorization.GetPermissionAsync(documentId, CurrentUserId);
        if (permission == DocumentPermission.None) return NotFound();
        var document = await _documents.GetAsync(documentId);
        if (document?.IsAvailable != true) return NotFound();
        if (document.ContentType != "application/pdf" && document.ContentType != "image/jpeg" && document.ContentType != "image/png")
            return BadRequest(new { error = "Preview is not supported for this file type." });
        var stream = await _storage.OpenReadAsync(document.StorageKey, HttpContext.RequestAborted);
        if (stream == null) return NotFound();
        Response.Headers["Content-Disposition"] = "inline";
        return new FileStreamResult(stream, document.ContentType);
    }

    public async Task<IActionResult> OnPostShareAsync(int documentId, [FromBody] DocumentShareRequest request)
    {
        var document = await _context.Documents.FindAsync(documentId);
        if (document == null) return NotFound();
        if (document.UploaderId != CurrentUserId) return Forbid();

        foreach (var userId in request.UserIds.Distinct())
        {
            if (!await _context.Users.AnyAsync(u => u.UserId == userId)) continue;
            if (!await _context.DocumentAccessGrants.AnyAsync(g => g.DocumentId == documentId && g.UserId == userId))
            {
                _context.DocumentAccessGrants.Add(new DocumentAccessGrant
                {
                    DocumentId = documentId,
                    UserId = userId,
                    GrantedByUserId = CurrentUserId
                });
                _context.Notifications.Add(new Notification
                {
                    UserId = userId,
                    DocumentId = documentId,
                    Type = NotificationType.DocumentShared,
                    Title = "Document shared",
                    Message = $"A document '{document.Title}' was shared with you."
                });
            }
        }

        foreach (var projectId in request.ProjectIds.Distinct())
        {
            if (!await _context.Projects.AnyAsync(p => p.ProjectId == projectId)) continue;
            if (!await _context.DocumentAccessGrants.AnyAsync(g => g.DocumentId == documentId && g.ProjectId == projectId))
            {
                _context.DocumentAccessGrants.Add(new DocumentAccessGrant
                {
                    DocumentId = documentId,
                    ProjectId = projectId,
                    GrantedByUserId = CurrentUserId
                });
            }
        }

        _context.DocumentActivities.Add(new DocumentActivity
        {
            DocumentId = documentId,
            ActorUserId = CurrentUserId,
            Action = DocumentActivityAction.Share,
            Outcome = DocumentActivityOutcome.Success,
            ProjectId = document.ProjectId,
            TaskId = document.TaskId
        });
        await _context.SaveChangesAsync();
        return new OkResult();
    }

    public async Task<IActionResult> OnDeleteAsync(int documentId)
    {
        var document = await _context.Documents.FindAsync(documentId);
        if (document == null) return NotFound();
        var permission = await _authorization.GetPermissionAsync(documentId, CurrentUserId);
        if (permission != DocumentPermission.Manage) return Forbid();

        if (!await _storage.DeleteAsync(document.StorageKey, HttpContext.RequestAborted))
            return StatusCode(500, new { error = "Document bytes could not be removed." });

        _context.Documents.Remove(document);
        _context.DocumentActivities.Add(new DocumentActivity
        {
            DocumentId = null,
            ActorUserId = CurrentUserId,
            Action = DocumentActivityAction.Delete,
            Outcome = DocumentActivityOutcome.Success,
            ProjectId = document.ProjectId,
            TaskId = document.TaskId
        });
        await _context.SaveChangesAsync();
        return new NoContentResult();
    }

    public async Task<IActionResult> OnDeleteRevokeShareAsync(int documentId, int grantId)
    {
        var document = await _context.Documents.FindAsync(documentId);
        if (document == null) return NotFound();
        if (document.UploaderId != CurrentUserId) return Forbid();
        var grant = await _context.DocumentAccessGrants.FindAsync(grantId);
        if (grant == null || grant.DocumentId != documentId) return NotFound();
        _context.DocumentAccessGrants.Remove(grant);
        _context.DocumentActivities.Add(new DocumentActivity
        {
            DocumentId = documentId,
            ActorUserId = CurrentUserId,
            Action = DocumentActivityAction.RevokeShare,
            Outcome = DocumentActivityOutcome.Success,
            ProjectId = document.ProjectId,
            TaskId = document.TaskId
        });
        await _context.SaveChangesAsync();
        return new NoContentResult();
    }
}

public sealed class DocumentShareRequest
{
    public int[] UserIds { get; set; } = Array.Empty<int>();
    public int[] ProjectIds { get; set; } = Array.Empty<int>();
}
