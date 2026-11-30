using Microsoft.EntityFrameworkCore;
using TaskManagement.Data;
using TaskManagement.DTOs;
using TaskManagement.Enums;
using TaskManagement.Exceptions;
using TaskManagement.Models;

namespace TaskManagement.Services;

public class ProjectService(AppDbContext db)
{
    public async Task<CreateProjectResponse> CreateAsync(
        Guid managerId, CreateProjectRequest request, CancellationToken ct)
    {
        var memberIds = await ValidateRosterAsync(managerId, request.MemberIds, ct);
        var now = DateTime.UtcNow;
        var project = new Project
        {
            Id = Guid.CreateVersion7(),
            Name = request.Name.Trim(),
            OwnerId = managerId,              // from the JWT, never from the body
            IsPersonalProject = false,     // personal projects are created with the account
            CreatedAt = now,
            UpdatedAt = now
        };

        foreach (var id in memberIds)
            db.ProjectMembers.Add(new ProjectMember
            { ProjectId = project.Id, MemberId = id, IsActive = true, AddedAt = now });

        db.Projects.Add(project);
        await db.SaveChangesAsync(ct);
        return new CreateProjectResponse(project.Id, project.Name, project.IsPersonalProject);
    }

    public async Task<ProjectDetailResponse> GetDetailAsync(
    Guid projectId, Guid userId, UserRole role, CancellationToken ct)
    {
        // Ownership inside the query: someone else's project looks like "not found".
        var project = await db.Projects.AsNoTracking()
            .Where(p => p.Id == projectId && (role == UserRole.SuperAdmin || p.OwnerId == userId))
            .Select(p => new { p.Id, p.Name, p.IsPersonalProject })
            .FirstOrDefaultAsync(ct)
            ?? throw new NotFoundException("Project not found.");

        var members = await db.ProjectMembers.AsNoTracking()
            .Where(pm => pm.ProjectId == projectId)
            .OrderBy(pm => pm.Member.FullName)
            .Select(pm => new MemberResponse(pm.MemberId, pm.Member.FullName, pm.Member.Email!, pm.IsActive, pm.AddedAt))
            .ToListAsync(ct);

        return new ProjectDetailResponse(project.Id, project.Name, project.IsPersonalProject, members);
    }

    public async Task<ProjectDetailResponse> AddMembersAsync(
    Guid projectId, Guid managerId, Guid[] memberIds, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);

        var project = await db.Projects.FirstOrDefaultAsync(
            p => p.Id == projectId && p.OwnerId == managerId, ct)
            ?? throw new NotFoundException("Project not found.");

        if (project.IsPersonalProject)
            throw new ConflictException("Personal projects cannot have other members.");

        var ids = await ValidateRosterAsync(managerId, memberIds, ct);
        var existing = await db.ProjectMembers
            .Where(pm => pm.ProjectId == projectId && ids.Contains(pm.MemberId)).ToListAsync(ct);

        var now = DateTime.UtcNow;
        foreach (var id in ids)
        {
            var row = existing.FirstOrDefault(x => x.MemberId == id);
            if (row is null)
                db.ProjectMembers.Add(new ProjectMember
                { ProjectId = projectId, MemberId = id, IsActive = true, AddedAt = now });
            else
                row.IsActive = true;        // re-add: flip the soft-deleted row back on
        }
        project.UpdatedAt = now;

        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return await GetDetailAsync(projectId, managerId, UserRole.Manager, ct);
    }

    public async Task RemoveMemberAsync(Guid projectId, Guid managerId, Guid memberId, CancellationToken ct)
    {
        var updated = await db.ProjectMembers
            .Where(pm => pm.ProjectId == projectId && pm.MemberId == memberId
                         && pm.IsActive && pm.Project.OwnerId == managerId)
            .ExecuteUpdateAsync(s => s.SetProperty(pm => pm.IsActive, false), ct);

        if (updated == 0) throw new NotFoundException("Active member not found in this project.");
    }

    // THE roster invariant: every path that adds a member must call this.
    private async Task<List<Guid>> ValidateRosterAsync(Guid managerId, Guid[]? ids, CancellationToken ct)
    {
        var distinct = ids?.Distinct().ToList() ?? [];
        if (distinct.Count == 0) return distinct;

        var onRoster = await db.EmployeeManagers.CountAsync(em =>
            em.ManagerId == managerId && em.IsActive && distinct.Contains(em.EmployeeId), ct);

        if (onRoster != distinct.Count)
            throw new ForbiddenException("One or more people are not on your active roster.");
        return distinct;
    }

    public async Task<List<CreateProjectResponse>> GetMineAsync(
        Guid userId, UserRole role, CancellationToken ct)
    {
        IQueryable<Project> query = db.Projects.AsNoTracking();

        query = role switch
        {
            UserRole.SuperAdmin => query,
            UserRole.Manager => query.Where(p => p.OwnerId == userId),
            _ => query.Where(p => p.OwnerId == userId ||
                    db.ProjectMembers.Any(m =>
                        m.ProjectId == p.Id && m.MemberId == userId && m.IsActive))
        };

        return await query
            .OrderBy(p => p.Name)
            .Select(p => new CreateProjectResponse(p.Id, p.Name, p.IsPersonalProject))
            .ToListAsync(ct);
    }
}