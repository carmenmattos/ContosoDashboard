using Microsoft.EntityFrameworkCore;
using ContosoDashboard.Data;
using ContosoDashboard.Models;

namespace ContosoDashboard.Services;

public enum DocumentPermission { None, Read, Manage }

public interface IDocumentAuthorizationService
{
    Task<DocumentPermission> GetPermissionAsync(int documentId, int userId);
    Task<bool> CanUploadToProjectAsync(int userId, int projectId);
}

public sealed class DocumentAuthorizationService : IDocumentAuthorizationService
{
    private readonly ApplicationDbContext _context;

    public DocumentAuthorizationService(ApplicationDbContext context) => _context = context;

    public async Task<bool> CanUploadToProjectAsync(int userId, int projectId)
    {
        var user = await _context.Users.FindAsync(userId);
        if (user == null) return false;
        if (user.Role == UserRole.Administrator) return true;
        var project = await _context.Projects.FindAsync(projectId);
        if (project == null) return false;
        if (project.ProjectManagerId == userId) return true;
        return await _context.ProjectMembers.AnyAsync(pm => pm.ProjectId == projectId && pm.UserId == userId);
    }

    public async Task<DocumentPermission> GetPermissionAsync(int documentId, int userId)
    {
        var document = await _context.Documents
            .Include(d => d.AccessGrants)
            .FirstOrDefaultAsync(d => d.DocumentId == documentId);
        if (document == null) return DocumentPermission.None;

        var user = await _context.Users.FindAsync(userId);
        if (user == null) return DocumentPermission.None;
        if (document.UploaderId == userId) return DocumentPermission.Manage;
        if (user.Role == UserRole.Administrator) return DocumentPermission.Read;

        if (document.ProjectId.HasValue)
        {
            var project = await _context.Projects
                .Include(p => p.ProjectMembers)
                .FirstOrDefaultAsync(p => p.ProjectId == document.ProjectId.Value);
            if (project != null)
            {
                if (project.ProjectManagerId == userId) return DocumentPermission.Manage;
                if (await _context.ProjectMembers.AnyAsync(pm => pm.ProjectId == project.ProjectId && pm.UserId == userId))
                    return DocumentPermission.Read;
            }
        }

        var sharesProjectTeamWithUploader = await _context.ProjectMembers
            .Where(requester => requester.UserId == userId)
            .Join(_context.ProjectMembers.Where(uploaderMember => uploaderMember.UserId == document.UploaderId),
                requester => requester.ProjectId,
                uploaderMember => uploaderMember.ProjectId,
                (requester, uploaderMember) => requester.ProjectId)
            .AnyAsync();
        if (user.Role == UserRole.TeamLead && sharesProjectTeamWithUploader)
            return DocumentPermission.Read;

        var hasDirectGrant = document.AccessGrants.Any(g => g.UserId == userId);
        var grantedProjectIds = document.AccessGrants
            .Where(g => g.ProjectId.HasValue)
            .Select(g => g.ProjectId!.Value)
            .Distinct()
            .ToList();

        var hasProjectGrant = grantedProjectIds.Count > 0 &&
            await _context.ProjectMembers.AnyAsync(pm =>
                pm.UserId == userId && grantedProjectIds.Contains(pm.ProjectId));

        if (hasDirectGrant || hasProjectGrant)
            return DocumentPermission.Read;

        return DocumentPermission.None;
    }
}
