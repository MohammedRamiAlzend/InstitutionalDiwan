using InstitutionalDiwan.Application.Abstractions.Messaging;
using InstitutionalDiwan.Domain.Common;
using InstitutionalDiwan.Domain.Entities.Identity;
using InstitutionalDiwan.Domain.Errors;
using InstitutionalDiwan.Domain.Repositories;

namespace InstitutionalDiwan.Application.Features.Identity.Employees;

internal sealed class ListEmployeeLeavesQueryHandler
    : IQueryHandler<ListEmployeeLeavesQuery, IReadOnlyList<EmployeeLeaveResponse>>
{
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IEmployeeLeaveRepository _leaveRepository;
    private readonly IInstitutionSettingRepository _settingRepository;
    private readonly ILookupRepository _lookupRepository;

    public ListEmployeeLeavesQueryHandler(
        IEmployeeRepository employeeRepository,
        IEmployeeLeaveRepository leaveRepository,
        IInstitutionSettingRepository settingRepository,
        ILookupRepository lookupRepository)
    {
        _employeeRepository = employeeRepository;
        _leaveRepository = leaveRepository;
        _settingRepository = settingRepository;
        _lookupRepository = lookupRepository;
    }

    public async Task<Result<IReadOnlyList<EmployeeLeaveResponse>>> Handle(
        ListEmployeeLeavesQuery request,
        CancellationToken cancellationToken)
    {
        if (await _employeeRepository.GetByIdAsync(request.EmployeeId, cancellationToken) is null)
            return Result.Failure<IReadOnlyList<EmployeeLeaveResponse>>(
                DomainErrors.Identity.EmployeeNotFound);

        var setting = await _settingRepository.GetSingletonAsync(cancellationToken);
        var timezone = setting?.DefaultTimezone;

        var types = await _lookupRepository.ListAsync(
            EmployeeLeaveCalendar.LeaveTypeCatalog, includeInactive: true, cancellationToken);
        var typeById = types.OfType<LeaveType>().ToDictionary(type => type.Id);

        var leaves = await _leaveRepository.ListByEmployeeAsync(request.EmployeeId, cancellationToken);

        var items = leaves
            .Where(leave => request.Year is not { } year ||
                            EmployeeLeaveCalendar.YearOf(leave.StartDate, timezone) == year)
            .Select(leave =>
            {
                typeById.TryGetValue(leave.LeaveTypeId, out var type);
                return EmployeeLeaveResponse.From(leave, type?.DescAr, type?.IsPaid ?? false);
            })
            .ToList();

        return Result.Success<IReadOnlyList<EmployeeLeaveResponse>>(items);
    }
}
