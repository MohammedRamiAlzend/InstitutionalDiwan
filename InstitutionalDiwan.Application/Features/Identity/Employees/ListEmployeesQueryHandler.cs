using InstitutionalDiwan.Application.Abstractions.Messaging;
using InstitutionalDiwan.Application.Common;
using InstitutionalDiwan.Domain.Common;
using InstitutionalDiwan.Domain.Repositories;

namespace InstitutionalDiwan.Application.Features.Identity.Employees;

internal sealed class ListEmployeesQueryHandler
    : IQueryHandler<ListEmployeesQuery, PagedResult<EmployeeResponse>>
{
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IDepartmentRepository _departmentRepository;
    private readonly ILookupRepository _lookupRepository;

    public ListEmployeesQueryHandler(
        IEmployeeRepository employeeRepository,
        IDepartmentRepository departmentRepository,
        ILookupRepository lookupRepository)
    {
        _employeeRepository = employeeRepository;
        _departmentRepository = departmentRepository;
        _lookupRepository = lookupRepository;
    }

    public async Task<Result<PagedResult<EmployeeResponse>>> Handle(
        ListEmployeesQuery request,
        CancellationToken cancellationToken)
    {
        var page = new PageRequest(request.Page, request.PageSize, request.Search, request.SortBy, request.SortDescending);
        var departmentIds = await ResolveDepartmentIdsAsync(request, cancellationToken);
        var employees = await _employeeRepository.ListPagedAsync(page, departmentIds, cancellationToken);

        // One read per catalog keeps the labels in the page without an N+1 query.
        var jobTitles = (await _lookupRepository.ListAsync(
                EmployeeLookups.JobTitleCatalog, includeInactive: true, cancellationToken))
            .ToDictionary(entry => entry.Id, entry => entry.DescAr);
        var contractTypes = (await _lookupRepository.ListAsync(
                EmployeeLookups.ContractTypeCatalog, includeInactive: true, cancellationToken))
            .ToDictionary(entry => entry.Id, entry => entry.DescAr);

        return Result.Success(new PagedResult<EmployeeResponse>(
            employees.Items.Select(employee => EmployeeResponse.From(
                employee,
                employee.JobTitleId is { } jobTitleId && jobTitles.TryGetValue(jobTitleId, out var jobTitleNameAr)
                    ? jobTitleNameAr
                    : null,
                employee.ContractTypeId is { } contractTypeId && contractTypes.TryGetValue(contractTypeId, out var contractTypeNameAr)
                    ? contractTypeNameAr
                    : null)).ToList(),
            page.NormalizedPage,
            page.NormalizedPageSize,
            employees.TotalCount));
    }

    private async Task<IReadOnlyCollection<Guid>?> ResolveDepartmentIdsAsync(
        ListEmployeesQuery request,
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
