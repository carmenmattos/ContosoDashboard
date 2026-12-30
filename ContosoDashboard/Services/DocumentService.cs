using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using ContosoDashboard.Data;
using ContosoDashboard.Models;

namespace ContosoDashboard.Services;

public interface IDocumentService
{
    Task<List<DocumentUploadResult>> UploadAsync(int uploaderId, IFormFileCollection files, DocumentUploadRequest request, CancellationToken cancellationToken = default);
    Task<List<Document>> GetPersonalDocumentsAsync(int userId);
    Task<Document?> GetAsync(int documentId);
}

public sealed class DocumentService : IDocumentService
{
    private readonly ApplicationDbContext _context;
    private readonly IDocumentStorageService _storage;
    private readonly IDocumentAuthorizationService _authorization;

    private static readonly HashSet<string> PdfMime = new(StringComparer.OrdinalIgnoreCase) { "application/pdf" };
    private static readonly HashSet<string> ImageMime = new(StringComparer.OrdinalIgnoreCase) { "image/jpeg", "image/png" };
    private static readonly HashSet<string> OfficeMime = new(StringComparer.OrdinalIgnoreCase)
    {
        "application/msword",
        "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
        "application/vnd.ms-excel",
        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
        "application/vnd.ms-powerpoint",
        "application/vnd.openxmlformats-officedocument.presentationml.presentation",
        "text/plain"
    };
    private const string TrainingMalwareMarker = "CONTOSO-TRAINING-MALWARE-SIMULATION";

    public DocumentService(ApplicationDbContext context, IDocumentStorageService storage, IDocumentAuthorizationService authorization)
    {
        _context = context;
        _storage = storage;
        _authorization = authorization;
    }

    public async Task<List<DocumentUploadResult>> UploadAsync(int uploaderId, IFormFileCollection files, DocumentUploadRequest request, CancellationToken cancellationToken = default)
    {
        var results = new List<DocumentUploadResult>();
        var effectiveProjectId = request.ProjectId;

        if (request.TaskId.HasValue)
        {
            var task = await _context.Tasks.FindAsync(new object[] { request.TaskId.Value }, cancellationToken);
            if (task == null || !task.ProjectId.HasValue)
            {
                RecordActivity(null, uploaderId, DocumentActivityAction.Upload, DocumentActivityOutcome.Denied, request.ProjectId, request.TaskId);
                await _context.SaveChangesAsync(cancellationToken);
                return files.Select(f => new DocumentUploadResult(f.FileName, false, null, "INVALID_TASK_PROJECT", "Task must belong to a valid project")).ToList();
            }

            if (effectiveProjectId.HasValue && effectiveProjectId.Value != task.ProjectId.Value)
            {
                RecordActivity(null, uploaderId, DocumentActivityAction.Upload, DocumentActivityOutcome.Denied, request.ProjectId, request.TaskId);
                await _context.SaveChangesAsync(cancellationToken);
                return files.Select(f => new DocumentUploadResult(f.FileName, false, null, "INVALID_TASK_PROJECT", "Task must belong to the selected project")).ToList();
            }

            effectiveProjectId = task.ProjectId.Value;
        }

        if (effectiveProjectId.HasValue && !await _authorization.CanUploadToProjectAsync(uploaderId, effectiveProjectId.Value))
        {
            RecordActivity(null, uploaderId, DocumentActivityAction.Upload, DocumentActivityOutcome.Denied, effectiveProjectId, request.TaskId);
            await _context.SaveChangesAsync(cancellationToken);
            return files.Select(f => new DocumentUploadResult(f.FileName, false, null, "UNAUTHORIZED_PROJECT", "Requester cannot upload to the selected project")).ToList();
        }
        foreach (var file in files)
        {
            var validation = await ValidateUploadAsync(file, request, cancellationToken);
            if (validation != null)
            {
                RecordActivity(null, uploaderId, DocumentActivityAction.Upload, DocumentActivityOutcome.Denied, effectiveProjectId, request.TaskId);
                await _context.SaveChangesAsync(cancellationToken);
                results.Add(new DocumentUploadResult(file.FileName, false, null, validation, "Upload validation failed"));
                continue;
            }

            var category = ParseCategory(request.Category);
            var key = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
            Document? document = null;
            DocumentActivity? activity = null;
            try
            {
                await using var source = file.OpenReadStream();
                await _storage.WriteAsync(key, source, cancellationToken);

                document = new Document
                {
                    Title = request.Title.Trim(),
                    Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
                    Category = category,
                    UploaderId = uploaderId,
                    UploadDateUtc = DateTime.UtcNow,
                    SizeBytes = file.Length,
                    OriginalFileName = Path.GetFileName(file.FileName),
                    ContentType = DetectConfirmedContentType(file),
                    StorageKey = key,
                    ProjectId = effectiveProjectId,
                    TaskId = request.TaskId,
                    MalwareStatus = DocumentMalwareStatus.PassedSimulation,
                    IsAvailable = true
                };

                var normalizedTags = request.Tags
                    .Where(t => !string.IsNullOrWhiteSpace(t))
                    .Select(t => t.Trim())
                    .Where(t => t.Length <= 50)
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .Select(t => new DocumentTag { Name = t })
                    .ToList();
                document.Tags = normalizedTags;
                activity = new DocumentActivity
                {
                    Document = document,
                    ActorUserId = uploaderId,
                    Action = DocumentActivityAction.Upload,
                    OccurredAtUtc = DateTime.UtcNow,
                    ProjectId = document.ProjectId,
                    TaskId = document.TaskId,
                    Outcome = DocumentActivityOutcome.Success
                };
                document.Activities.Add(activity);
                _context.Documents.Add(document);
                await _context.SaveChangesAsync(cancellationToken);
                results.Add(new DocumentUploadResult(file.FileName, true, document.DocumentId, null, null));
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or DbUpdateException)
            {
                DetachFailedUpload(document, activity);
                var cleanupSucceeded = await _storage.DeleteAsync(key, CancellationToken.None);
                if (exception is not DbUpdateException)
                {
                    RecordActivity(null, uploaderId, DocumentActivityAction.Upload, DocumentActivityOutcome.Denied, effectiveProjectId, request.TaskId);
                    await _context.SaveChangesAsync(cancellationToken);
                }

                results.Add(cleanupSucceeded
                    ? new DocumentUploadResult(file.FileName, false, null, "UPLOAD_FAILED", "Upload could not be committed")
                    : new DocumentUploadResult(file.FileName, false, null, "UPLOAD_CLEANUP_FAILED", "Upload failed and temporary file cleanup could not be confirmed."));
            }
            catch (OperationCanceledException)
            {
                DetachFailedUpload(document, activity);
                if (!await _storage.DeleteAsync(key, CancellationToken.None))
                    throw new IOException("Cancelled upload could not be cleaned up from local storage.");
                throw;
            }
        }

        return results;
    }

    private async Task<string?> ValidateUploadAsync(IFormFile file, DocumentUploadRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Title) || request.Title.Trim().Length > 255) return "INVALID_TITLE";
        if (request.Description?.Length > 2000) return "INVALID_DESCRIPTION";
        if (!EnumTryParseCategory(request.Category)) return "INVALID_CATEGORY";
        if (string.IsNullOrWhiteSpace(file.FileName)) return "INVALID_FILE";
        if (Path.GetFileName(file.FileName).Length > 255) return "INVALID_FILE_NAME";
        if (file.Length <= 0 || file.Length > 26214400) return "INVALID_SIZE";
        if (request.Tags.Any(tag => !string.IsNullOrWhiteSpace(tag) && tag.Trim().Length > 50)) return "INVALID_TAG";
        var mime = DetectConfirmedContentType(file);
        if (!PdfMime.Contains(mime) && !ImageMime.Contains(mime) && !OfficeMime.Contains(mime) && mime != "text/plain") return "UNSUPPORTED_TYPE";
        await using var stream = file.OpenReadStream();
        var signatureValid = await HasSupportedSignatureAsync(stream, mime, cancellationToken);
        if (!signatureValid) return "INVALID_SIGNATURE";
        if (await ContainsTrainingMalwareMarkerAsync(stream, cancellationToken)) return "MALWARE_DETECTED";
        return null;
    }

    private static async Task<bool> HasSupportedSignatureAsync(Stream stream, string mime, CancellationToken cancellationToken)
    {
        stream.Position = 0;
        var buffer = new byte[8];
        var read = await stream.ReadAsync(buffer.AsMemory(), cancellationToken);
        stream.Position = 0;
        if (mime == "application/pdf") return read >= 4 && buffer[0] == 0x25 && buffer[1] == 0x50 && buffer[2] == 0x44 && buffer[3] == 0x46;
        if (mime == "image/jpeg") return read >= 3 && buffer[0] == 0xFF && buffer[1] == 0xD8 && buffer[2] == 0xFF;
        if (mime == "image/png") return read >= 8 && buffer[0] == 0x89 && buffer[1] == 0x50 && buffer[2] == 0x4E && buffer[3] == 0x47;
        return true;
    }

    private static async Task<bool> ContainsTrainingMalwareMarkerAsync(Stream stream, CancellationToken cancellationToken)
    {
        var buffer = new byte[81920];
        var overlap = string.Empty;
        var overlapLength = TrainingMalwareMarker.Length - 1;
        stream.Position = 0;
        int read;
        while ((read = await stream.ReadAsync(buffer.AsMemory(), cancellationToken)) > 0)
        {
            var text = overlap + Encoding.ASCII.GetString(buffer, 0, read);
            if (text.Contains(TrainingMalwareMarker, StringComparison.Ordinal))
                return true;
            overlap = text.Length <= overlapLength ? text : text[^overlapLength..];
        }

        stream.Position = 0;
        return false;
    }

    private static string DetectConfirmedContentType(IFormFile file)
    {
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        return ext switch
        {
            ".pdf" => "application/pdf",
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            ".doc" => "application/msword",
            ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            ".xls" => "application/vnd.ms-excel",
            ".xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            ".ppt" => "application/vnd.ms-powerpoint",
            ".pptx" => "application/vnd.openxmlformats-officedocument.presentationml.presentation",
            ".txt" => "text/plain",
            _ => "application/octet-stream"
        };
    }

    private static bool EnumTryParseCategory(string value)
    {
        return value switch
        {
            "Project Documents" or "Team Resources" or "Personal Files" or "Reports" or "Presentations" or "Other" => true,
            _ => false
        };
    }

    private static DocumentCategory ParseCategory(string value) => value switch
    {
        "Project Documents" => DocumentCategory.ProjectDocuments,
        "Team Resources" => DocumentCategory.TeamResources,
        "Personal Files" => DocumentCategory.PersonalFiles,
        "Reports" => DocumentCategory.Reports,
        "Presentations" => DocumentCategory.Presentations,
        _ => DocumentCategory.Other
    };

    public async Task<List<Document>> GetPersonalDocumentsAsync(int userId) =>
        await _context.Documents.AsNoTracking()
            .Include(d => d.Tags)
            .Include(d => d.Project)
            .Where(d => d.UploaderId == userId && d.IsAvailable)
            .OrderByDescending(d => d.UploadDateUtc)
            .ToListAsync();

    public Task<Document?> GetAsync(int documentId) => _context.Documents.Include(d => d.Tags).FirstOrDefaultAsync(d => d.DocumentId == documentId);

    private void DetachFailedUpload(Document? document, DocumentActivity? activity)
    {
        if (activity != null) _context.Entry(activity).State = EntityState.Detached;
        if (document == null) return;
        foreach (var tag in document.Tags)
            _context.Entry(tag).State = EntityState.Detached;
        _context.Entry(document).State = EntityState.Detached;
    }

    private void RecordActivity(int? documentId, int actorId, DocumentActivityAction action, DocumentActivityOutcome outcome, int? projectId, int? taskId)
    {
        _context.DocumentActivities.Add(new DocumentActivity
        {
            DocumentId = documentId,
            ActorUserId = actorId,
            Action = action,
            OccurredAtUtc = DateTime.UtcNow,
            ProjectId = projectId,
            TaskId = taskId,
            Outcome = outcome
        });
    }
}
