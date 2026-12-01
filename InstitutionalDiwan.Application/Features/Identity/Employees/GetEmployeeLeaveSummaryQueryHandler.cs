using InstitutionalDiwan.Application.Abstractions.Messaging;
using InstitutionalDiwan.Domain.Common;
using InstitutionalDiwan.Domain.Entities.Identity;
using InstitutionalDiwan.Domain.Errors;
using InstitutionalDiwan.Domain.Repositories;

namespace InstitutionalDiwan.Application.Features.Identity.Employees;

internal sealed class GetEmployeeLeaveSummaryQueryHandler
    : IQueryHandler<GetEmployeeLeaveSummaryQuery, EmployeeLeaveSummaryResponse>
{
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IEmployeeLeaveRepository _leaveRepository;
    private readonly IInstitutionSettingRepository _settingRepository;
    private readonly ILookupRepository _lookupRepository;
    private readonly IUnitOfWork _unitOfWork;

    public GetEmployeeLeaveSummaryQueryHandler(
        IEmployeeRepository employeeRepository,
        IEmployeeLeaveRepository leaveRepository,
        IInstitutionSettingRepository settingRepository,
        ILookupRepository lookupRepository,
        IUnitOfWork unitOfWork)
    {
        _employeeRepository = employeeRepository;
        _leaveRepository = leaveRepository;
        _settingRepository = settingRepository;
        _lookupRepository = lookupRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<EmployeeLeaveSummaryResponse>> Handle(
        GetEmployeeLeaveSummaryQuery request,
        CancellationToken cancellationToken)
    {
        var employee = await _employeeRepository.GetByIdAsync(request.EmployeeId, cancellationToken);
        if (employee is null)
            return Result.Failure<EmployeeLeaveSummaryResponse>(DomainErrors.Identity.EmployeeNotFound);

        var setting = await _settingRepository.GetSingletonAsync(cancellationToken);
        var timezone = setting?.DefaultTimezone;
        var year = request.Year ?? EmployeeLeaveCalendar.YearOf(_unitOfWork.UtcNow, timezone);

        var entitlement = employee.PaidLeaveOverride ??
                          setting?.DefaultAnnualPaidLeaveDays ??
                          PaidLeavePolicy.MinimumPaidDays;

        var types = await _lookupRepository.ListAsync(
            EmployeeLeaveCalendar.LeaveTypeCatalog, includeInactive: true, cancellationToken);
        var typeById = types.OfType<LeaveType>().ToDictionary(type => type.Id);

        var leaves = (await _leaveRepository.ListByEmployeeAsync(employee.EmployeeId, cancellationToken))
            .Where(leave => EmployeeLeaveCalendar.YearOf(leave.StartDate, timezone) == year)
            .ToList();

        var items = leaves.Select(leave =>
        {
            typeById.TryGetValue(leave.LeaveTypeId, out var type);
            return EmployeeLeaveResponse.From(leave, type?.DescAr, type?.IsPaid ?? false);
        }).ToList();

        var usedPaidDays = items.Where(item => item.IsPaid).Sum(item => item.Days);
        var unpaidDays = items.Where(item => !item.IsPaid).Sum(item => item.Days);

        return Result.Success(new EmployeeLeaveSummaryResponse(
            year,
            entitlement,
            usedPaidDays,
            entitlement - usedPaidDays,
            unpaidDays,
            items));
    }
}
