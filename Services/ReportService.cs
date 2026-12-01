using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using System.Globalization;
using TaskManagement.Data;
using TaskManagement.Enums;
using TaskManagement.Exceptions;
// Adjust these to your project's namespaces:
// using TaskManagement.Data;        // AppDbContext
// using TaskManagement.Exceptions;  // NotFoundException (handled as 404 by GlobalExceptionHandler)

namespace TaskManagement.Services;

public sealed record ReportFile(string FileName, byte[] Content);

public class ReportService
{
    private readonly AppDbContext _db;
    private readonly TaskService _tasks;

    public ReportService(AppDbContext db, TaskService tasks)
    {
        _db = db;
        _tasks = tasks;
    }

    private sealed record Entry(DateTime Local, Guid ProjectId, string ProjectName, string Description);
    private sealed record ProjectGroup(string Name, List<Entry> Tasks);
    private sealed record Day(DateOnly Date, List<ProjectGroup> Projects);

    public async Task<ReportFile> MonthlyTasksAsync(
        Guid userId, UserRole role, Guid? employeeId, DateOnly month, TimeZoneInfo tz, CancellationToken ct)
    {
        var targetId = await ResolveTargetAsync(userId, role, employeeId, ct);

        var localStart = month.ToDateTime(TimeOnly.MinValue); 
        var fromUtc = ToUtc(localStart, tz);
        var toUtc = ToUtc(localStart.AddMonths(1), tz);

        var rows = await (
            from t in _tasks.Visible(userId, role)
            where t.CreatedById == targetId && t.CreatedAt >= fromUtc && t.CreatedAt < toUtc
            join p in _db.Projects on t.ProjectId equals p.Id
            orderby t.CreatedAt
            select new { t.CreatedAt, t.Description, ProjectId = p.Id, ProjectName = p.Name }
        ).AsNoTracking().ToListAsync(ct);

        var employeeName = await _db.Users.Where(u => u.Id == targetId).Select(u => u.FullName).FirstAsync(ct);
        var generatedBy = await _db.Users.Where(u => u.Id == userId).Select(u => u.FullName).FirstAsync(ct);

        var days = rows
            .Select(r => new Entry(
                TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(r.CreatedAt, DateTimeKind.Utc), tz),
                r.ProjectId, r.ProjectName, r.Description))
            .GroupBy(e => DateOnly.FromDateTime(e.Local))
            .OrderBy(g => g.Key)
            .Select(g => new Day(
                g.Key,
                g.GroupBy(e => e.ProjectId)
                 .Select(pg => new ProjectGroup(pg.First().ProjectName, pg.OrderBy(e => e.Local).ToList()))
                 .OrderBy(pg => pg.Tasks[0].Local)
                 .ToList()))
            .ToList();

        var pdf = Render(employeeName, generatedBy, month, tz, days, rows.Count);
        return new ReportFile($"tasks-{month:yyyy-MM}-{Slug(employeeName)}.pdf", pdf);
    }

    private async Task<Guid> ResolveTargetAsync(Guid userId, UserRole role, Guid? employeeId, CancellationToken ct)
    {
        if (role == UserRole.Employee) return userId;

        var target = employeeId ?? throw new NotFoundException("Employee not found.");

        if (role == UserRole.Manager)
        {
            var onRoster = await _db.EmployeeManagers
                .AnyAsync(em => em.ManagerId == userId && em.EmployeeId == target && em.IsActive, ct);
            if (!onRoster) throw new NotFoundException("Employee not found.");
        }
        else
        {
            var exists = await _db.Users.AnyAsync(u => u.Id == target && u.Role == UserRole.Employee, ct);
            if (!exists) throw new NotFoundException("Employee not found.");
        }
        return target;
    }

    private static DateTime ToUtc(DateTime local, TimeZoneInfo tz)
    {
        if (tz.IsInvalidTime(local)) local = local.AddHours(1);
        return TimeZoneInfo.ConvertTimeToUtc(local, tz);
    }

    private static string Slug(string name)
    {
        var chars = name.ToLowerInvariant().Select(c => char.IsAsciiLetterOrDigit(c) ? c : '-').ToArray();
        var slug = string.Join('-', new string(chars).Split('-', StringSplitOptions.RemoveEmptyEntries));
        return slug.Length == 0 ? "employee" : slug;
    }

    private static byte[] Render(string employeeName, string generatedBy, DateOnly month, TimeZoneInfo tz,
                                 List<Day> days, int total)
    {
        var inv = CultureInfo.InvariantCulture;
        var monthLabel = month.ToString("MMMM yyyy", inv);
        var projectCount = days.SelectMany(d => d.Projects).Select(p => p.Name).Distinct().Count();
        var summary = $"{total} task{(total == 1 ? "" : "s")} · {days.Count} day{(days.Count == 1 ? "" : "s")} · {projectCount} project{(projectCount == 1 ? "" : "s")}";
        var nowLocal = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, tz);

        return Document.Create(doc =>
        {
            doc.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(36);
                page.DefaultTextStyle(x => x.FontSize(10));

                page.Header().Column(h =>
                {
                    h.Item().Text("Monthly task report").FontSize(18).Bold();
                    h.Item().Text($"{employeeName} · {monthLabel}").FontSize(12);
                    h.Item().PaddingTop(2).Text(summary).FontColor(Colors.Grey.Darken1);
                    h.Item().PaddingTop(6).LineHorizontal(0.75f).LineColor(Colors.Grey.Lighten1);
                });

                page.Content().PaddingVertical(10).Column(col =>
                {
                    if (days.Count == 0)
                    {
                        col.Item().Text("No tasks recorded this month.").FontColor(Colors.Grey.Darken1);
                        return;
                    }

                    foreach (var day in days)
                    {
                        col.Item().EnsureSpace(70).PaddingTop(10)
                           .Text(day.Date.ToString("dddd, d MMMM yyyy", inv)).Bold().FontSize(11.5f);

                        foreach (var project in day.Projects)
                        {
                            col.Item().EnsureSpace(50).PaddingTop(4).PaddingLeft(6)
                               .Text(project.Name).SemiBold().FontColor(Colors.Grey.Darken3);

                            foreach (var t in project.Tasks)
                            {
                                col.Item().PaddingLeft(6)
                                   .BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).PaddingVertical(3)
                                   .Row(r =>
                                   {
                                       r.ConstantItem(54).Text(t.Local.ToString("hh:mm tt", inv)).FontColor(Colors.Grey.Darken1);
                                       r.RelativeItem().Text(t.Description);
                                   });
                            }
                        }
                    }
                });

                page.Footer().Row(r =>
                {
                    r.RelativeItem().Text($"Generated by {generatedBy} on {nowLocal.ToString("d MMM yyyy, hh:mm tt", inv)} ({tz.Id})")
                     .FontSize(8).FontColor(Colors.Grey.Darken1);
                    r.AutoItem().Text(t =>
                    {
                        t.DefaultTextStyle(x => x.FontSize(8).FontColor(Colors.Grey.Darken1));
                        t.Span("Page "); t.CurrentPageNumber(); t.Span(" of "); t.TotalPages();
                    });
                });
            });
        }).GeneratePdf();
    }
}