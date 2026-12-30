using Microsoft.EntityFrameworkCore;
using ContosoDashboard.Data;
using ContosoDashboard.Models;
using ContosoDashboard.Services;
using Xunit;

namespace ContosoDashboard.Tests;

public class DocumentAuthorizationTests
{
    private static ApplicationDbContext CreateContext(string name)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(name).Options;
        var context = new ApplicationDbContext(options);
        context.Users.AddRange(
            new User { UserId = 1, Email = "owner@contoso.com", DisplayName = "Owner", Role = UserRole.Employee },
            new User { UserId = 2, Email = "member@contoso.com", DisplayName = "Member", Role = UserRole.Employee },
            new User { UserId = 3, Email = "lead@contoso.com", DisplayName = "Lead", Role = UserRole.TeamLead },
            new User { UserId = 4, Email = "admin@contoso.com", DisplayName = "Admin", Role = UserRole.Administrator });
        context.Projects.Add(new Project { ProjectId = 1, Name = "P", ProjectManagerId = 2 });
        context.ProjectMembers.AddRange(
            new ProjectMember { ProjectMemberId = 1, ProjectId = 1, UserId = 1, Role = "Developer" },
            new ProjectMember { ProjectMemberId = 2, ProjectId = 1, UserId = 2, Role = "ProjectManager" },
            new ProjectMember { ProjectMemberId = 3, ProjectId = 1, UserId = 3, Role = "TeamLead" });
        context.SaveChanges();
        return context;
    }

    [Fact]
    public async Task Owner_ProjectMember_Lead_Admin_AndDenied_Matrix()
    {
        await using var context = CreateContext(Guid.NewGuid().ToString());
        context.Documents.Add(new Document
        {
            DocumentId = 10, Title = "Plan", Category = DocumentCategory.ProjectDocuments,
            UploaderId = 1, SizeBytes = 10, OriginalFileName = "plan.txt",
            ContentType = "text/plain", StorageKey = "opaque", ProjectId = 1, IsAvailable = true
        });
        context.Documents.Add(new Document
        {
            DocumentId = 12, Title = "Personal plan", Category = DocumentCategory.PersonalFiles,
            UploaderId = 1, SizeBytes = 10, OriginalFileName = "personal.txt",
            ContentType = "text/plain", StorageKey = "opaque-personal", IsAvailable = true
        });
        await context.SaveChangesAsync();
        var auth = new DocumentAuthorizationService(context);

        Assert.Equal(DocumentPermission.Manage, await auth.GetPermissionAsync(10, 1));
        Assert.Equal(DocumentPermission.Manage, await auth.GetPermissionAsync(10, 2));
        Assert.Equal(DocumentPermission.Read, await auth.GetPermissionAsync(10, 3));
        Assert.Equal(DocumentPermission.Read, await auth.GetPermissionAsync(10, 4));
        Assert.Equal(DocumentPermission.None, await auth.GetPermissionAsync(10, 99));
        Assert.Equal(DocumentPermission.Read, await auth.GetPermissionAsync(12, 3));
        Assert.Equal(DocumentPermission.None, await auth.GetPermissionAsync(12, 2));
    }

    [Fact]
    public async Task ExplicitGrant_GrantsRecipientReadOnly()
    {
        await using var context = CreateContext(Guid.NewGuid().ToString());
        context.Documents.Add(new Document
        {
            DocumentId = 11, Title = "Private", Category = DocumentCategory.PersonalFiles,
            UploaderId = 1, SizeBytes = 10, OriginalFileName = "a.txt",
            ContentType = "text/plain", StorageKey = "opaque", IsAvailable = true
        });
        context.DocumentAccessGrants.Add(new DocumentAccessGrant
        {
            DocumentId = 11, UserId = 2, GrantedByUserId = 1
        });
        await context.SaveChangesAsync();
        var auth = new DocumentAuthorizationService(context);
        Assert.Equal(DocumentPermission.Read, await auth.GetPermissionAsync(11, 2));
        Assert.Equal(DocumentPermission.None, await auth.GetPermissionAsync(11, 99));
    }

    [Fact]
    public async Task ProjectUploadRequiresAccess()
    {
        await using var context = CreateContext(Guid.NewGuid().ToString());
        var auth = new DocumentAuthorizationService(context);
        Assert.True(await auth.CanUploadToProjectAsync(1, 1));
        Assert.True(await auth.CanUploadToProjectAsync(2, 1));
        Assert.False(await auth.CanUploadToProjectAsync(99, 1));
    }
}
