using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using TaskManagement.Data;
using TaskManagement.Dtos;
using TaskManagement.Enums;
using TaskManagement.Exceptions;
using TaskManagement.Models;

namespace TaskManagement.Services;

public class TaskService(AppDbContext db)
{
    // Single source of truth for "which tasks can this user see?". Every read/update goes through it.
    public IQueryable<TaskEntry> Visible(Guid userId, UserRole role) 
    {   
        var baseQuery = db.TaskEntries.Where(t => !t.IsDeleted);
        return role switch
        {
            UserRole.SuperAdmin => baseQuery,

            // Tasks inside projects I own. Members were roster-checked when added.
            UserRole.Manager => baseQuery.Where(t => t.Project.OwnerId == userId),

            // Only MY tasks, and only while I'm still an active member (or it's my personal project).
            _ => baseQuery.Where(t => t.CreatedById == userId &&
                    (t.Project.OwnerId == userId ||
                     db.ProjectMembers.Any(pm => pm.ProjectId == t.ProjectId
                                                 && pm.MemberId == userId && pm.IsActive)))
        };
    }

    private static readonly Expression<Func<TaskEntry, TaskResponse>> ToResponse = t => new TaskResponse(
        t.Id, t.ProjectId, t.Project.Name,
        t.CreatedById, t.CreatedBy.FullName,
        t.Description, t.CreatedAt, t.UpdatedAt, t.Version);

    public async Task<List<TaskResponse>> ListAsync(Guid userId, UserRole role, CancellationToken ct) =>
        await Visible(userId, role).AsNoTracking()
            .OrderByDescending(t => t.CreatedAt)
            .Take(200)
            .Select(ToResponse)
            .ToListAsync(ct);

    public async Task<TaskResponse> CreateAsync(Guid userId, CreateTaskRequest req, CancellationToken ct)
    {
        if (req.ProjectId == Guid.Empty)
            throw new ConflictException("ProjectId is required.");

        // Personal project I own, OR a project where I'm an ACTIVE member.
        var allowed = await db.Projects.AnyAsync(p => p.Id == req.ProjectId &&
            ((p.IsPersonalProject && p.OwnerId == userId) ||
             db.ProjectMembers.Any(pm => pm.ProjectId == p.Id && pm.MemberId == userId && pm.IsActive)), ct);

        // 404, not 403: don't reveal whether a project I can't use exists.
        if (!allowed) throw new NotFoundException("Project not found.");

        var now = DateTime.UtcNow;
        var task = new TaskEntry
        {
            Id = Guid.CreateVersion7(),
            ProjectId = req.ProjectId,
            CreatedById = userId,            // from the JWT, never the body
            Description = req.Description.Trim(),
            CreatedAt = now,
            UpdatedAt = now
        };
        db.TaskEntries.Add(task);
        await db.SaveChangesAsync(ct);

        return await db.TaskEntries.AsNoTracking()
            .Where(t => t.Id == task.Id).Select(ToResponse).FirstAsync(ct);
    }

    public async Task<TaskResponse> UpdateAsync(
        Guid id, Guid userId, UpdateTaskRequest req, CancellationToken ct)
    {
        // Tracked on purpose (no AsNoTracking). Visibility = ownership + membership in one query.
        var task = await Visible(userId, UserRole.Employee)
            .FirstOrDefaultAsync(t => t.Id == id, ct)
            ?? throw new NotFoundException("Task not found.");

        // Optimistic concurrency: tell EF what version the client SAW, not what is loaded now.
        db.Entry(task).Property(t => t.Version).OriginalValue = req.Version;

        task.Description = req.Description.Trim();
        task.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync(ct);   // stale version -> DbUpdateConcurrencyException -> 409 via handler

        return await db.TaskEntries.AsNoTracking()
            .Where(t => t.Id == id).Select(ToResponse).FirstAsync(ct);
    }
    public async Task DeleteAsync(Guid id, Guid userId, UserRole role, uint version)
    {
        var task = await Visible(userId, role).FirstOrDefaultAsync(t => t.Id == id && t.CreatedById == userId)
            ?? throw new NotFoundException("Task not found.");

        db.Entry(task).Property(t => t.Version).OriginalValue = version;

        task.IsDeleted = true;
        task.DeletedAt = DateTime.UtcNow;
        task.DeletedById = userId;
        task.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync();
    }
}