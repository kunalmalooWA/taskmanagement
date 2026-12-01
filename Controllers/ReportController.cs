using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskManagement.Enums;
using TaskManagement.Extensions;
using TaskManagement.Services;

namespace TaskManagement.Controllers;

[ApiController]
[Route("api/reports")]
[Authorize]
public class ReportsController : ControllerBase
{
    private readonly ReportService _reports;
    public ReportsController(ReportService reports) => _reports = reports;

    /// GET /api/reports/tasks?month=2026-11&tz=Asia/Kolkata&employeeId=...
    /// Employee: own tasks (employeeId ignored). Manager / SuperAdmin: employeeId required.
    [HttpGet("tasks")]
    public async Task<IActionResult> MonthlyTasks(
        [FromQuery] string? month, 
        [FromQuery] string? tz, 
        [FromQuery] Guid? employeeId, 
        CancellationToken ct)
    {
        if (!DateOnly.TryParseExact($"{month}-01", "yyyy-MM-dd", CultureInfo.InvariantCulture,
                                    DateTimeStyles.None, out var monthStart))
            return Problem(statusCode: 400, title: "Invalid month", detail: "Use the format YYYY-MM, for example 2026-11.");

        TimeZoneInfo zone;
        try { zone = TimeZoneInfo.FindSystemTimeZoneById(string.IsNullOrWhiteSpace(tz) ? "UTC" : tz); }
        catch (Exception e) when (e is TimeZoneNotFoundException or InvalidTimeZoneException)
        { return Problem(statusCode: 400, title: "Invalid time zone", detail: "Use an IANA id such as Asia/Kolkata."); }
        var role = User.GetRole();

        if (role != UserRole.Employee && employeeId is null)
            return Problem(statusCode: 400, title: "Employee required", detail: "Choose an employee to download a report for.");

        var report = await _reports.MonthlyTasksAsync(User.GetUserId(), role, employeeId, monthStart, zone, ct);

        Response.Headers.CacheControl = "no-store"; // personal work records, never cache
        return File(report.Content, "application/pdf", report.FileName);
    }
}