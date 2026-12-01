using InstitutionalDiwan.Domain.Common;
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

    public async Task<PagedList<EmployeeLeave>> ListPagedAsync(
        PageRequest page,
        DateTime? fromDate = null,
        DateTime? toDate = null,
        IReadOnlyCollection<Guid>? departmentIds = null,
        int? leaveTypeId = null,
        bool? isPaid = null,
        CancellationToken cancellationToken = default)
    {
        var query = _context.EmployeeLeaves.AsNoTracking();

        if (fromDate is { } from)
            query = query.Where(leave => leave.StartDate >= from.Date);

        if (toDate is { } to)
            query = query.Where(leave => leave.StartDate <= to.Date);

        if (departmentIds is not null)
        {
            if (departmentIds.Count == 0)
                return new PagedList<EmployeeLeave>(Array.Empty<EmployeeLeave>(), 0);

            query = query.Where(leave => _context.Employees.Any(employee =>
                employee.EmployeeId == leave.EmployeeId && departmentIds.Contains(employee.DepartmentId)));
        }

        if (leaveTypeId is { } typeId)
            query = query.Where(leave => leave.LeaveTypeId == typeId);

        if (isPaid is { } paid)
        {
            var paidTypeIds = _context.LeaveTypes
                .Where(type => type.IsPaid == paid)
                .Select(type => type.Id);
            query = query.Where(leave => paidTypeIds.Contains(leave.LeaveTypeId));
        }

        if (page.NormalizedSearch is { } search)
        {
            var pattern = $"%{search}%";
            query = query.Where(leave =>
                (leave.Note != null && EF.Functions.Like(leave.Note, pattern)) ||
                _context.Employees.Any(employee =>
                    employee.EmployeeId == leave.EmployeeId &&
                    (EF.Functions.Like(employee.FullNameAr, pattern) ||
                     (employee.EmployeeNumber != null && EF.Functions.Like(employee.EmployeeNumber, pattern)))));
        }

        var ordered = (page.SortBy?.ToLowerInvariant(), page.SortDescending) switch
        {
            ("days", false) => query.OrderBy(leave => leave.Days),
            ("days", true) => query.OrderByDescending(leave => leave.Days),
            ("createdat", false) => query.OrderBy(leave => leave.CreatedAt),
            ("createdat", true) => query.OrderByDescending(leave => leave.CreatedAt),
            (_, false) => query.OrderBy(leave => leave.StartDate),
            _ => query.OrderByDescending(leave => leave.StartDate)
        };
        query = ordered.ThenBy(leave => leave.EmployeeLeaveId);

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .Skip(page.Skip)
            .Take(page.Take)
            .ToListAsync(cancellationToken);

        return new PagedList<EmployeeLeave>(items, totalCount);
    }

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
