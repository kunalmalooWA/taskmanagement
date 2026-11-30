using Microsoft.EntityFrameworkCore;
using TaskManagement.Data;
using TaskManagement.DTOs;

namespace TaskManagement.Services
{
    public class RosterService(AppDbContext db)
    {
        public Task<List<RosterEmployeeResponse>> ListAsync(Guid managerId, CancellationToken ct) =>
        db.EmployeeManagers.AsNoTracking()
            .Where(em => em.ManagerId == managerId && em.IsActive)
            .OrderBy(em => em.Employee.FullName)
            .Select(em => new RosterEmployeeResponse(em.EmployeeId, em.Employee.FullName, em.Employee.Email!))
            .ToListAsync(ct);
    }
}
