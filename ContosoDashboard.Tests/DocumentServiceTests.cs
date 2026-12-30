using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using ContosoDashboard.Data;
using ContosoDashboard.Models;
using ContosoDashboard.Services;
using Xunit;

namespace ContosoDashboard.Tests;

public class DocumentServiceTests
{
    private static ApplicationDbContext CreateContext(string name)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(name).Options;
        var context = new ApplicationDbContext(options);
        context.Users.Add(new User { UserId = 1, Email = "u@contoso.com", DisplayName = "User", Role = UserRole.Employee });
        context.Projects.Add(new Project { ProjectId = 1, Name = "P", ProjectManagerId = 1 });
        context.Tasks.Add(new TaskItem { TaskId = 1, Title = "Task", AssignedUserId = 1, CreatedByUserId = 1, ProjectId = 1 });
        context.SaveChanges();
        return context;
    }

    [Fact]
    public async Task UploadValidation_RejectsTitle_Category_Size_AndSignature()
    {
        await using var context = CreateContext(Guid.NewGuid().ToString());
        var storage = new InMemoryStorage();
        var auth = new DocumentAuthorizationService(context);
        var service = new DocumentService(context, storage, auth);
        var files = new FormFileCollection();

        var pdf = new byte[] { 0x25, 0x50, 0x44, 0x46 };
        files.Add(new FormFile(new MemoryStream(pdf), 0, pdf.Length, "file", "bad.txt"));
        var badTitle = await service.UploadAsync(1, files, new DocumentUploadRequest { Title = "", Category = "Reports" });
        Assert.False(badTitle[0].Success);
        Assert.Equal("INVALID_TITLE", badTitle[0].ErrorCode);

        files = new FormFileCollection();
        files.Add(new FormFile(new MemoryStream(pdf), 0, pdf.Length, "file", "plan.pdf"));
        var badCategory = await service.UploadAsync(1, files, new DocumentUploadRequest { Title = "Plan", Category = "Unknown" });
        Assert.False(badCategory[0].Success);
        Assert.Equal("INVALID_CATEGORY", badCategory[0].ErrorCode);

        files = new FormFileCollection();
        files.Add(new FormFile(new MemoryStream(new byte[] { 1, 2, 3 }), 0, 3, "file", "image.png"));
        var badSignature = await service.UploadAsync(1, files, new DocumentUploadRequest { Title = "Image", Category = "Reports" });
        Assert.False(badSignature[0].Success);
        Assert.Equal("INVALID_SIGNATURE", badSignature[0].ErrorCode);

        files = new FormFileCollection();
        var oversized = new byte[26214401];
        files.Add(new FormFile(new MemoryStream(oversized), 0, oversized.Length, "file", "large.pdf"));
        var badSize = await service.UploadAsync(1, files, new DocumentUploadRequest { Title = "Large", Category = "Reports" });
        Assert.False(badSize[0].Success);
        Assert.Equal("INVALID_SIZE", badSize[0].ErrorCode);

        files = new FormFileCollection();
        var malwareMarker = System.Text.Encoding.ASCII.GetBytes("CONTOSO-TRAINING-MALWARE-SIMULATION");
        files.Add(new FormFile(new MemoryStream(malwareMarker), 0, malwareMarker.Length, "file", "test.txt"));
        var detectedMalware = await service.UploadAsync(1, files, new DocumentUploadRequest { Title = "Test", Category = "Reports" });
        Assert.False(detectedMalware[0].Success);
        Assert.Equal("MALWARE_DETECTED", detectedMalware[0].ErrorCode);
    }

    [Fact]
    public async Task UploadValidation_RejectsLongDescriptionAndTags()
    {
        await using var context = CreateContext(Guid.NewGuid().ToString());
        var service = new DocumentService(context, new InMemoryStorage(), new DocumentAuthorizationService(context));
        var pdf = new byte[] { 0x25, 0x50, 0x44, 0x46 };

        var descriptionFiles = new FormFileCollection
        {
            new FormFile(new MemoryStream(pdf), 0, pdf.Length, "file", "plan.pdf")
        };
        var longDescription = await service.UploadAsync(1, descriptionFiles, new DocumentUploadRequest
        {
            Title = "Plan",
            Category = "Reports",
            Description = new string('x', 2001)
        });
        Assert.Equal("INVALID_DESCRIPTION", longDescription[0].ErrorCode);

        var tagFiles = new FormFileCollection
        {
            new FormFile(new MemoryStream(pdf), 0, pdf.Length, "file", "plan.pdf")
        };
        var longTag = await service.UploadAsync(1, tagFiles, new DocumentUploadRequest
        {
            Title = "Plan",
            Category = "Reports",
            Tags = new[] { new string('x', 51) }
        });
        Assert.Equal("INVALID_TAG", longTag[0].ErrorCode);
    }

    [Fact]
    public async Task InterruptedUpload_Record_CompensatingResult()
    {
        await using var context = CreateContext(Guid.NewGuid().ToString());
        var storage = new FailingStorage();
        var auth = new DocumentAuthorizationService(context);
        var service = new DocumentService(context, storage, auth);
        var files = new FormFileCollection();
        files.Add(new FormFile(new MemoryStream(new byte[] { 0x25, 0x50, 0x44, 0x46 }), 0, 4, "file", "plan.pdf"));
        var result = await service.UploadAsync(1, files, new DocumentUploadRequest { Title = "Plan", Category = "Reports" });
        Assert.False(result[0].Success);
        Assert.Equal("UPLOAD_FAILED", result[0].ErrorCode);
    }

    [Fact]
    public async Task TaskUpload_MustInheritProject()
    {
        await using var context = CreateContext(Guid.NewGuid().ToString());
        var service = new DocumentService(context, new InMemoryStorage(), new DocumentAuthorizationService(context));
        var files = new FormFileCollection();
        files.Add(new FormFile(new MemoryStream(new byte[] { 0x25, 0x50, 0x44, 0x46 }), 0, 4, "file", "plan.pdf"));
        var result = await service.UploadAsync(1, files, new DocumentUploadRequest
        {
            Title = "Plan",
            Category = "Project Documents",
            TaskId = 1
        });
        Assert.True(result[0].Success);
        Assert.NotNull(result[0].DocumentId);

        var saved = await context.Documents.FindAsync(result[0].DocumentId);
        Assert.NotNull(saved);
        Assert.Equal(1, saved!.ProjectId);
        Assert.Equal(1, saved.TaskId);
    }

    private sealed class InMemoryStorage : IDocumentStorageService
    {
        public Task<string> WriteAsync(string storageKey, Stream content, CancellationToken cancellationToken = default) => Task.FromResult(storageKey);
        public Task<Stream?> OpenReadAsync(string storageKey, CancellationToken cancellationToken = default) => Task.FromResult<Stream?>(new MemoryStream());
        public Task<bool> DeleteAsync(string storageKey, CancellationToken cancellationToken = default) => Task.FromResult(true);
    }

    private sealed class FailingStorage : IDocumentStorageService
    {
        public Task<string> WriteAsync(string storageKey, Stream content, CancellationToken cancellationToken = default) => throw new IOException("storage unavailable");
        public Task<Stream?> OpenReadAsync(string storageKey, CancellationToken cancellationToken = default) => Task.FromResult<Stream?>(null);
        public Task<bool> DeleteAsync(string storageKey, CancellationToken cancellationToken = default) => Task.FromResult(true);
    }
}
