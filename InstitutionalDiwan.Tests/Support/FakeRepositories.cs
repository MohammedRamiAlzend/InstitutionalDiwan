using InstitutionalDiwan.Domain.Common;
using InstitutionalDiwan.Domain.Entities.Identity;
using InstitutionalDiwan.Domain.Repositories;

namespace InstitutionalDiwan.Tests.Support;

internal sealed class FakeUserRepository : IUserRepository
{
    public List<User> Users { get; } = new();

    public Task<User?> GetByIdAsync(Guid userId, CancellationToken cancellationToken = default)
        => Task.FromResult(Users.FirstOrDefault(user => user.UserId == userId));

    public Task<User?> GetByUsernameAsync(string username, CancellationToken cancellationToken = default)
        => Task.FromResult(Users.FirstOrDefault(user => user.Username == username));

    public Task<IReadOnlyList<User>> ListAllAsync(CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<User>>(Users.OrderBy(user => user.Username).ToList());

    public Task<IReadOnlyList<User>> ListByIdsAsync(
        IReadOnlyCollection<Guid> userIds,
        CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<User>>(
            Users.Where(user => userIds.Contains(user.UserId)).ToList());

    public Task<PagedList<User>> ListPagedAsync(
        PageRequest page,
        CancellationToken cancellationToken = default)
    {
        var query = Users.AsEnumerable();

        if (page.NormalizedSearch is { } search)
            query = query.Where(user =>
                user.Username.Contains(search, StringComparison.OrdinalIgnoreCase));

        query = query.OrderBy(user => user.Username);

        var totalCount = query.Count();
        var items = query.Skip(page.Skip).Take(page.Take).ToList();
        return Task.FromResult(new PagedList<User>(items, totalCount));
    }

    public void Add(User user) => Users.Add(user);
}

internal sealed class FakeRoleRepository : IRoleRepository
{
    public List<Role> Roles { get; } = new();

    public Task<Role?> GetByIdAsync(Guid roleId, CancellationToken cancellationToken = default)
        => Task.FromResult(Roles.FirstOrDefault(role => role.RoleId == roleId));

    public Task<Role?> GetByCodeAsync(string code, CancellationToken cancellationToken = default)
        => Task.FromResult(Roles.FirstOrDefault(role => role.Code == code));

    public Task<IReadOnlyList<Role>> ListAllAsync(CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<Role>>(Roles.OrderBy(role => role.Code).ToList());

    public void Add(Role role) => Roles.Add(role);
}

internal sealed class FakePermissionRepository : IPermissionRepository
{
    public List<Permission> Permissions { get; } = new();

    public Task<Permission?> GetByCodeAsync(string code, CancellationToken cancellationToken = default)
    {
        var normalized = code.Trim().ToUpperInvariant();
        return Task.FromResult(Permissions.FirstOrDefault(permission => permission.Code == normalized));
    }

    public Task<IReadOnlyList<Permission>> ListAllAsync(CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<Permission>>(
            Permissions.OrderBy(permission => permission.ModuleName)
                .ThenBy(permission => permission.Code)
                .ToList());
}

internal sealed class FakeEmployeeRepository : IEmployeeRepository
{
    public List<Employee> Employees { get; } = new();

    public Task<Employee?> GetByIdAsync(Guid employeeId, CancellationToken cancellationToken = default)
        => Task.FromResult(Employees.FirstOrDefault(employee => employee.EmployeeId == employeeId));

    public Task<IReadOnlyList<Employee>> ListAllAsync(CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<Employee>>(
            Employees.OrderBy(employee => employee.FullNameAr).ToList());

    public Task<PagedList<Employee>> ListPagedAsync(
        PageRequest page,
        IReadOnlyCollection<Guid>? departmentIds = null,
        CancellationToken cancellationToken = default)
    {
        var query = Employees.AsEnumerable();

        if (departmentIds is not null)
            query = query.Where(employee => departmentIds.Contains(employee.DepartmentId));

        if (page.NormalizedSearch is { } search)
            query = query.Where(employee =>
                employee.FullNameAr.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                (employee.FullNameEn?.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false) ||
                (employee.EmployeeNumber?.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false));

        query = query.OrderBy(employee => employee.FullNameAr);

        var totalCount = query.Count();
        var items = query.Skip(page.Skip).Take(page.Take).ToList();
        return Task.FromResult(new PagedList<Employee>(items, totalCount));
    }

    public Task<bool> ExistsByNationalIdAsync(
        string nationalId,
        Guid? excludeEmployeeId = null,
        CancellationToken cancellationToken = default)
        => Task.FromResult(Employees.Any(employee =>
            employee.NationalId == nationalId &&
            (excludeEmployeeId is null || employee.EmployeeId != excludeEmployeeId)));

    public Task<IReadOnlyList<Employee>> ListByIdsAsync(
        IReadOnlyCollection<Guid> employeeIds,
        CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<Employee>>(
            Employees.Where(employee => employeeIds.Contains(employee.EmployeeId)).ToList());

    public void Add(Employee employee) => Employees.Add(employee);
}

internal sealed class FakeEmployeeTransferRepository : IEmployeeTransferRepository
{
    public List<EmployeeTransfer> Transfers { get; } = new();

    public Task<IReadOnlyList<EmployeeTransfer>> ListByEmployeeAsync(
        Guid employeeId,
        CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<EmployeeTransfer>>(
            Transfers.Where(transfer => transfer.EmployeeId == employeeId)
                .OrderByDescending(transfer => transfer.EffectiveDate)
                .ThenByDescending(transfer => transfer.CreatedAt)
                .ToList());

    public void Add(EmployeeTransfer transfer) => Transfers.Add(transfer);
}

internal sealed class FakeEmployeeLeaveRepository : IEmployeeLeaveRepository
{
    public List<EmployeeLeave> Leaves { get; } = new();

    /// <summary>Optional employees, so the paged read can filter by department and search by name.</summary>
    public FakeEmployeeRepository? Employees { get; set; }

    /// <summary>Paid flag per leave type; a type missing here counts as unpaid.</summary>
    public Dictionary<int, bool> PaidLeaveTypes { get; } = new();

    /// <summary>The department ids the last paged read was asked for, so a test can assert the resolution.</summary>
    public IReadOnlyCollection<Guid>? LastDepartmentIds { get; private set; }

    public Task<PagedList<EmployeeLeave>> ListPagedAsync(
        PageRequest page,
        DateTime? fromDate = null,
        DateTime? toDate = null,
        IReadOnlyCollection<Guid>? departmentIds = null,
        int? leaveTypeId = null,
        bool? isPaid = null,
        CancellationToken cancellationToken = default)
    {
        LastDepartmentIds = departmentIds;

        var query = Leaves.AsEnumerable();

        if (fromDate is { } from)
            query = query.Where(leave => leave.StartDate >= from.Date);

        if (toDate is { } to)
            query = query.Where(leave => leave.StartDate <= to.Date);

        if (departmentIds is not null)
        {
            var known = Employees?.Employees ?? new List<Employee>();
            query = query.Where(leave => known.Any(employee =>
                employee.EmployeeId == leave.EmployeeId && departmentIds.Contains(employee.DepartmentId)));
        }

        if (leaveTypeId is { } typeId)
            query = query.Where(leave => leave.LeaveTypeId == typeId);

        if (isPaid is { } paid)
            query = query.Where(leave =>
                PaidLeaveTypes.TryGetValue(leave.LeaveTypeId, out var value) && value == paid);

        if (page.NormalizedSearch is { } search)
        {
            var known = Employees?.Employees ?? new List<Employee>();
            query = query.Where(leave =>
                (leave.Note?.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false) ||
                known.Any(employee =>
                    employee.EmployeeId == leave.EmployeeId &&
                    (employee.FullNameAr.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                     (employee.EmployeeNumber?.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false))));
        }

        query = page.SortDescending
            ? query.OrderByDescending(leave => leave.StartDate)
            : query.OrderBy(leave => leave.StartDate);

        var totalCount = query.Count();
        return Task.FromResult(new PagedList<EmployeeLeave>(
            query.Skip(page.Skip).Take(page.Take).ToList(),
            totalCount));
    }

    public Task<EmployeeLeave?> GetByIdAsync(
        Guid employeeLeaveId,
        CancellationToken cancellationToken = default)
        => Task.FromResult(Leaves.FirstOrDefault(leave => leave.EmployeeLeaveId == employeeLeaveId));

    public Task<IReadOnlyList<EmployeeLeave>> ListByEmployeeAsync(
        Guid employeeId,
        CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<EmployeeLeave>>(
            Leaves.Where(leave => leave.EmployeeId == employeeId)
                .OrderByDescending(leave => leave.StartDate)
                .ToList());

    public Task<bool> OverlapsAsync(
        Guid employeeId,
        DateTime startDate,
        DateTime endDate,
        Guid? excludeEmployeeLeaveId = null,
        CancellationToken cancellationToken = default)
        => Task.FromResult(Leaves.Any(leave =>
            leave.EmployeeId == employeeId &&
            leave.EmployeeLeaveId != excludeEmployeeLeaveId &&
            leave.StartDate <= endDate.Date &&
            leave.EndDate >= startDate.Date));

    public void Add(EmployeeLeave leave) => Leaves.Add(leave);

    public void Remove(EmployeeLeave leave) => Leaves.Remove(leave);
}

internal sealed class FakeDocumentAccessGrantRepository : IDocumentAccessGrantRepository
{
    public List<DocumentAccessGrant> Grants { get; } = new();

    public Task<DocumentAccessGrant?> GetByIdAsync(Guid grantId, CancellationToken cancellationToken = default)
        => Task.FromResult(Grants.FirstOrDefault(grant => grant.GrantId == grantId));

    public Task<IReadOnlyList<DocumentAccessGrant>> ListByDocumentAsync(
        Guid documentId,
        CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<DocumentAccessGrant>>(
            Grants.Where(grant => grant.DocumentId == documentId)
                .OrderByDescending(grant => grant.GrantedAt)
                .ToList());

    public void Add(DocumentAccessGrant grant) => Grants.Add(grant);
}

internal sealed class FakeUnitOfWork : IUnitOfWork
{
    public int SaveChangesCallCount { get; private set; }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        SaveChangesCallCount++;
        return Task.FromResult(1);
    }

    /// <summary>The instant the fake stamps its writes with; tests override it to freeze time.</summary>
    public DateTime UtcNow { get; set; } = DateTime.UtcNow;
}
