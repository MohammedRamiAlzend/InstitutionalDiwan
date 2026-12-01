using InstitutionalDiwan.Application.Abstractions.Messaging;
using InstitutionalDiwan.Application.Common;
using InstitutionalDiwan.Domain.Common;
using InstitutionalDiwan.Domain.Entities.Identity;
using InstitutionalDiwan.Domain.Repositories;

namespace InstitutionalDiwan.Application.Features.Identity.Employees;

internal sealed class ListInstitutionLeavesQueryHandler
    : IQueryHandler<ListInstitutionLeavesQuery, PagedResult<EmployeeLeaveListItemResponse>>
{
    /// <summary>The window the year filter accepts; a stray value must not filter everything out.</summary>
    private const int MinYear = 1900;
    private const int MaxYear = 2200;

    private readonly IEmployeeLeaveRepository _leaveRepository;
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IDepartmentRepository _departmentRepository;
    private readonly ILookupRepository _lookupRepository;

    public ListInstitutionLeavesQueryHandler(
        IEmployeeLeaveRepository leaveRepository,
        IEmployeeRepository employeeRepository,
        IDepartmentRepository departmentRepository,
        ILookupRepository lookupRepository)
    {
        _leaveRepository = leaveRepository;
        _employeeRepository = employeeRepository;
        _departmentRepository = departmentRepository;
        _lookupRepository = lookupRepository;
    }

    public async Task<Result<PagedResult<EmployeeLeaveListItemResponse>>> Handle(
        ListInstitutionLeavesQuery request,
        CancellationToken cancellationToken)
    {
        var page = new PageRequest(
            request.Page,
            request.PageSize,
            request.Search,
            request.SortBy,
            request.SortDescending);

        var year = request.Year is >= MinYear and <= MaxYear ? request.Year : null;
        var fromDate = year is { } first ? new DateTime(first, 1, 1) : (DateTime?)null;
        var toDate = year is { } last ? new DateTime(last, 12, 31) : (DateTime?)null;

        var departmentIds = await ResolveDepartmentIdsAsync(request, cancellationToken);
        var leaves = await _leaveRepository.ListPagedAsync(
            page,
            fromDate,
            toDate,
            departmentIds,
            request.LeaveTypeId,
            request.IsPaid,
            cancellationToken);

        if (leaves.Items.Count == 0)
            return Result.Success(new PagedResult<EmployeeLeaveListItemResponse>(
                Array.Empty<EmployeeLeaveListItemResponse>(),
                page.NormalizedPage,
                page.NormalizedPageSize,
                leaves.TotalCount));

        // Three reads for the whole page: the employees, the departments and the leave-type labels.
        var employees = (await _employeeRepository.ListByIdsAsync(
                leaves.Items.Select(leave => leave.EmployeeId).Distinct().ToArray(),
                cancellationToken))
            .ToDictionary(employee => employee.EmployeeId);
        var departmentNames = (await _departmentRepository.ListAllAsync(cancellationToken))
            .ToDictionary(department => department.DepartmentId, department => department.NameAr);
        var leaveTypes = (await _lookupRepository.ListAsync(
                EmployeeLeaveCalendar.LeaveTypeCatalog, includeInactive: true, cancellationToken))
            .OfType<LeaveType>()
            .ToDictionary(entry => entry.Id);

        var items = leaves.Items
            .Select(leave =>
            {
                employees.TryGetValue(leave.EmployeeId, out var employee);
                var departmentNameAr = employee is not null &&
                                       departmentNames.TryGetValue(employee.DepartmentId, out var name)
                    ? name
                    : null;
                leaveTypes.TryGetValue(leave.LeaveTypeId, out var leaveType);

                return EmployeeLeaveListItemResponse.From(
                    leave,
                    employee,
                    departmentNameAr,
                    leaveType?.DescAr,
                    leaveType?.IsPaid ?? false);
            })
            .ToList();

        return Result.Success(new PagedResult<EmployeeLeaveListItemResponse>(
            items,
            page.NormalizedPage,
            page.NormalizedPageSize,
            leaves.TotalCount));
    }

    private async Task<IReadOnlyCollection<Guid>?> ResolveDepartmentIdsAsync(
        ListInstitutionLeavesQuery request,
        CancellationToken cancellationToken)
    {
        if (request.DepartmentId is not { } departmentId)
            return null;

        if (!request.IncludeSubDepartments)
            return new[] { departmentId };

        var ids = new HashSet<Guid> { departmentId };
        ids.UnionWith(await _departmentRepository.GetDescendantIdsAsync(departmentId, cancellationToken));
        return ids;
    }
}
