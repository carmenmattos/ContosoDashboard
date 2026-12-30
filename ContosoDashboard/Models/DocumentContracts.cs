using Microsoft.AspNetCore.Http;

namespace ContosoDashboard.Models;

public sealed class DocumentUploadRequest
{
    public string Title { get; set; } = "";
    public string? Description { get; set; }
    public string Category { get; set; } = "";
    public int? ProjectId { get; init; }
    public int? TaskId { get; init; }
    public IReadOnlyList<string> Tags { get; init; } = Array.Empty<string>();
}

public sealed record DocumentUploadResult(string FileName, bool Success, int? DocumentId, string? ErrorCode, string? Message);
