using InstitutionalDiwan.Domain.Entities.Identity;
using InstitutionalDiwan.Domain.Repositories;
using Microsoft.EntityFrameworkCore;

namespace InstitutionalDiwan.Infrastructure.Persistence.Repositories;

internal sealed class EmployeeLeaveRepository : IEmployeeLeaveRepository
{
    private readonly DiwanDbContext _context;

    public EmployeeLeaveRepository(DiwanDbContext context) => _context = context;

    public Task<EmployeeLeave?> GetByIdAsync(
        Guid employeeLeaveId,
        CancellationToken cancellationToken = default) =>
        _context.EmployeeLeaves.FirstOrDefaultAsync(
            leave => leave.EmployeeLeaveId == employeeLeaveId, cancellationToken);

    public async Task<IReadOnlyList<EmployeeLeave>> ListByEmployeeAsync(
        Guid employeeId,
        CancellationToken cancellationToken = default) =>
        await _context.EmployeeLeaves
            .AsNoTracking()
            .Where(leave => leave.EmployeeId == employeeId)
            .OrderByDescending(leave => leave.StartDate)
            .ThenByDescending(leave => leave.EmployeeLeaveId)
            .ToListAsync(cancellationToken);

    public Task<bool> OverlapsAsync(
        Guid employeeId,
        DateTime startDate,
        DateTime endDate,
        Guid? excludeEmployeeLeaveId = null,
        CancellationToken cancellationToken = default) =>
        _context.EmployeeLeaves.AnyAsync(
            leave => leave.EmployeeId == employeeId &&
                     (excludeEmployeeLeaveId == null || leave.EmployeeLeaveId != excludeEmployeeLeaveId) &&
                     leave.StartDate <= endDate.Date &&
                     leave.EndDate >= startDate.Date,
            cancellationToken);

    public void Add(EmployeeLeave leave) => _context.EmployeeLeaves.Add(leave);

    public void Remove(EmployeeLeave leave) => _context.EmployeeLeaves.Remove(leave);
}
