using InstitutionalDiwan.Application.Abstractions.Messaging;
using InstitutionalDiwan.Domain.Common;
using InstitutionalDiwan.Domain.Entities.Identity;
using InstitutionalDiwan.Domain.Errors;
using InstitutionalDiwan.Domain.Repositories;

namespace InstitutionalDiwan.Application.Features.Identity.Employees;

internal sealed class RecordEmployeeLeaveCommandHandler
    : ICommandHandler<RecordEmployeeLeaveCommand, EmployeeLeaveResponse>
{
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IEmployeeLeaveRepository _leaveRepository;
    private readonly IInstitutionSettingRepository _settingRepository;
    private readonly ILookupRepository _lookupRepository;
    private readonly IUnitOfWork _unitOfWork;

    public RecordEmployeeLeaveCommandHandler(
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

    public async Task<Result<EmployeeLeaveResponse>> Handle(
        RecordEmployeeLeaveCommand request,
        CancellationToken cancellationToken)
    {
        var employee = await _employeeRepository.GetByIdAsync(request.EmployeeId, cancellationToken);
        if (employee is null)
            return Result.Failure<EmployeeLeaveResponse>(DomainErrors.Identity.EmployeeNotFound);

        var leaveType = await _lookupRepository.GetByIdAsync(
            EmployeeLeaveCalendar.LeaveTypeCatalog, request.LeaveTypeId, cancellationToken);

        if (leaveType is null || !leaveType.IsActive)
            return Result.Failure<EmployeeLeaveResponse>(DomainErrors.Identity.LeaveTypeInvalid);

        var setting = await _settingRepository.GetSingletonAsync(cancellationToken);
        var timezone = setting?.DefaultTimezone;

        var createResult = EmployeeLeave.Create(
            employee.EmployeeId,
            request.LeaveTypeId,
            request.StartDate,
            request.EndDate,
            request.Note,
            _unitOfWork.UtcNow);

        if (createResult.IsFailure)
            return Result.Failure<EmployeeLeaveResponse>(createResult.Error);

        var leave = createResult.Value;

        // The annual summary is per calendar year, so a leave may not straddle two of them.
        if (EmployeeLeaveCalendar.SpansTwoYears(leave.StartDate, leave.EndDate, timezone))
            return Result.Failure<EmployeeLeaveResponse>(DomainErrors.Identity.LeaveDateRangeInvalid);

        if (await _leaveRepository.OverlapsAsync(
                employee.EmployeeId, leave.StartDate, leave.EndDate, cancellationToken: cancellationToken))
            return Result.Failure<EmployeeLeaveResponse>(DomainErrors.Identity.LeaveOverlaps);

        var isPaid = leaveType is LeaveType { IsPaid: true };
        if (isPaid)
        {
            var year = EmployeeLeaveCalendar.YearOf(leave.StartDate, timezone);
            var entitlement = employee.PaidLeaveOverride ??
                              setting?.DefaultAnnualPaidLeaveDays ??
                              PaidLeavePolicy.MinimumPaidDays;

            var usedPaidDays = await CountPaidDaysAsync(
                employee.EmployeeId, year, timezone, cancellationToken);

            if (usedPaidDays + leave.Days > entitlement)
                return Result.Failure<EmployeeLeaveResponse>(DomainErrors.Identity.PaidLeaveExceeded);
        }

        _leaveRepository.Add(leave);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return EmployeeLeaveResponse.From(leave, leaveType.DescAr, isPaid);
    }

    private async Task<int> CountPaidDaysAsync(
        Guid employeeId,
        int year,
        string? timezone,
        CancellationToken cancellationToken)
    {
        var leaves = await _leaveRepository.ListByEmployeeAsync(employeeId, cancellationToken);
        var paidTypeIds = (await _lookupRepository.ListAsync(
                EmployeeLeaveCalendar.LeaveTypeCatalog, includeInactive: true, cancellationToken))
            .OfType<LeaveType>()
            .Where(type => type.IsPaid)
            .Select(type => type.Id)
            .ToHashSet();

        return leaves
            .Where(leave => EmployeeLeaveCalendar.YearOf(leave.StartDate, timezone) == year &&
                            paidTypeIds.Contains(leave.LeaveTypeId))
            .Sum(leave => leave.Days);
    }
}
