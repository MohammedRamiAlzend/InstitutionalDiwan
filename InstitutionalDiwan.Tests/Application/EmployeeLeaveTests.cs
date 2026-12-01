using InstitutionalDiwan.Application.Features.Identity.Employees;
using InstitutionalDiwan.Domain.Common;
using InstitutionalDiwan.Domain.Entities.Identity;
using InstitutionalDiwan.Domain.Entities.Organization;
using InstitutionalDiwan.Domain.Errors;
using InstitutionalDiwan.Tests.Support;

namespace InstitutionalDiwan.Tests.Application;

/// <summary>
/// Phase 4 of <c>plans/employee-hr-basics.md</c>: leave recording rules and the annual paid ledger.
/// </summary>
public sealed class EmployeeLeaveTests
{
    private static readonly Guid DepartmentId = Guid.NewGuid();
    private static readonly DateTime FrozenNow = new(2026, 6, 1, 9, 0, 0, DateTimeKind.Utc);

    private static Employee NewEmployee(int? paidLeaveOverride = null)
    {
        var employee = Employee.Create(
            "أحمد علي",
            DepartmentId,
            hireDate: new DateTime(2025, 1, 1),
            utcNow: FrozenNow);
        Assert.True(employee.IsSuccess);

        if (paidLeaveOverride is { } days)
        {
            var updated = employee.Value.Update(
                "أحمد علي",
                DepartmentId,
                paidLeaveOverride: days,
                utcNow: FrozenNow);
            Assert.True(updated.IsSuccess);
        }

        return employee.Value;
    }

    private static InstitutionSetting NewSetting(int defaultAnnualPaidLeaveDays = 15)
    {
        var setting = InstitutionSetting.Create(
            "الديوان",
            1,
            1,
            defaultAnnualPaidLeaveDays: defaultAnnualPaidLeaveDays,
            utcNow: FrozenNow);
        Assert.True(setting.IsSuccess);
        return setting.Value;
    }

    private static FakeLookupRepository LookupWithLeaveTypes()
    {
        var lookup = new FakeLookupRepository();
        lookup.Add(
            EmployeeLeaveCalendar.LeaveTypeCatalog,
            LeaveType.Create(LeaveType.PaidId, "Paid", "مدفوعة", isPaid: true).Value);
        lookup.Add(
            EmployeeLeaveCalendar.LeaveTypeCatalog,
            LeaveType.Create(LeaveType.UnpaidId, "Unpaid", "غير مدفوعة").Value);
        lookup.Add(
            EmployeeLeaveCalendar.LeaveTypeCatalog,
            LeaveType.Create(LeaveType.SickId, "Sick", "مرضية").Value);
        return lookup;
    }

    private static (RecordEmployeeLeaveCommandHandler Handler, FakeEmployeeLeaveRepository Leaves,
        FakeEmployeeRepository Employees)
        RecordHandler(Employee employee, InstitutionSetting? setting = null)
    {
        var employees = new FakeEmployeeRepository();
        employees.Add(employee);
        var leaves = new FakeEmployeeLeaveRepository();
        var settings = new FakeInstitutionSettingRepository();
        if (setting is not null)
            settings.Add(setting);

        return (new RecordEmployeeLeaveCommandHandler(
            employees,
            leaves,
            settings,
            LookupWithLeaveTypes(),
            new FakeUnitOfWork { UtcNow = FrozenNow }), leaves, employees);
    }

    [Fact]
    public void Create_EndBeforeStart_Fails()
    {
        var result = EmployeeLeave.Create(
            Guid.NewGuid(),
            LeaveType.PaidId,
            new DateTime(2026, 6, 5),
            new DateTime(2026, 6, 4));

        Assert.True(result.IsFailure);
        Assert.Equal(DomainErrors.Identity.LeaveDateRangeInvalid.Code, result.Error.Code);
    }

    [Fact]
    public void Create_DaysIncludeBothEnds()
    {
        var result = EmployeeLeave.Create(
            Guid.NewGuid(),
            LeaveType.PaidId,
            new DateTime(2026, 6, 1),
            new DateTime(2026, 6, 5));

        Assert.True(result.IsSuccess);
        Assert.Equal(5, result.Value.Days);
    }

    [Fact]
    public async Task Record_OverlappingLeave_Fails()
    {
        var employee = NewEmployee();
        var (handler, leaves, _) = RecordHandler(employee);
        leaves.Add(EmployeeLeave.Create(
            employee.EmployeeId, LeaveType.PaidId,
            new DateTime(2026, 6, 1), new DateTime(2026, 6, 5)).Value);

        var result = await handler.Handle(
            new RecordEmployeeLeaveCommand(
                employee.EmployeeId, LeaveType.UnpaidId,
                new DateTime(2026, 6, 5), new DateTime(2026, 6, 8)),
            CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(DomainErrors.Identity.LeaveOverlaps.Code, result.Error.Code);
    }

    [Fact]
    public async Task Record_LeaveCrossingTwoYears_Fails()
    {
        var employee = NewEmployee();
        var (handler, _, _) = RecordHandler(employee);

        var result = await handler.Handle(
            new RecordEmployeeLeaveCommand(
                employee.EmployeeId, LeaveType.UnpaidId,
                new DateTime(2026, 12, 30), new DateTime(2027, 1, 3)),
            CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(DomainErrors.Identity.LeaveDateRangeInvalid.Code, result.Error.Code);
    }

    [Fact]
    public async Task Record_PaidDaysBeyondEntitlement_Fails()
    {
        var employee = NewEmployee();
        var (handler, leaves, _) = RecordHandler(employee, NewSetting(15));
        leaves.Add(EmployeeLeave.Create(
            employee.EmployeeId, LeaveType.PaidId,
            new DateTime(2026, 5, 1), new DateTime(2026, 5, 10)).Value);

        var result = await handler.Handle(
            new RecordEmployeeLeaveCommand(
                employee.EmployeeId, LeaveType.PaidId,
                new DateTime(2026, 6, 1), new DateTime(2026, 6, 6)),
            CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(DomainErrors.Identity.PaidLeaveExceeded.Code, result.Error.Code);
    }

    [Fact]
    public async Task Record_UnpaidType_IgnoresThePaidEntitlement()
    {
        var employee = NewEmployee();
        var (handler, leaves, _) = RecordHandler(employee, NewSetting(15));
        leaves.Add(EmployeeLeave.Create(
            employee.EmployeeId, LeaveType.PaidId,
            new DateTime(2026, 5, 1), new DateTime(2026, 5, 15)).Value);

        var result = await handler.Handle(
            new RecordEmployeeLeaveCommand(
                employee.EmployeeId, LeaveType.UnpaidId,
                new DateTime(2026, 6, 1), new DateTime(2026, 6, 30), "ظرف عائلي"),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.False(result.Value.IsPaid);
        Assert.Equal(30, result.Value.Days);
    }

    [Fact]
    public async Task Summary_UsesThePerEmployeeOverrideAndCountsOnlyTheYear()
    {
        var employee = NewEmployee(paidLeaveOverride: 20);
        var repository = new FakeEmployeeLeaveRepository();
        repository.Add(EmployeeLeave.Create(
            employee.EmployeeId, LeaveType.PaidId,
            new DateTime(2026, 3, 1), new DateTime(2026, 3, 5)).Value);
        repository.Add(EmployeeLeave.Create(
            employee.EmployeeId, LeaveType.UnpaidId,
            new DateTime(2026, 4, 1), new DateTime(2026, 4, 2)).Value);
        repository.Add(EmployeeLeave.Create(
            employee.EmployeeId, LeaveType.PaidId,
            new DateTime(2025, 3, 1), new DateTime(2025, 3, 5)).Value);

        var employees = new FakeEmployeeRepository();
        employees.Add(employee);
        var settings = new FakeInstitutionSettingRepository();
        settings.Add(NewSetting(21));

        var handler = new GetEmployeeLeaveSummaryQueryHandler(
            employees,
            repository,
            settings,
            LookupWithLeaveTypes(),
            new FakeUnitOfWork { UtcNow = FrozenNow });

        var result = await handler.Handle(
            new GetEmployeeLeaveSummaryQuery(employee.EmployeeId, 2026),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(2026, result.Value.Year);
        Assert.Equal(20, result.Value.EntitledDays);
        Assert.Equal(5, result.Value.UsedPaidDays);
        Assert.Equal(15, result.Value.RemainingPaidDays);
        Assert.Equal(2, result.Value.UnpaidDays);
        Assert.Equal(2, result.Value.Leaves.Count);
    }

    [Fact]
    public async Task Summary_WithoutOverride_FallsBackToTheInstitutionDefault()
    {
        var employee = NewEmployee();
        var employees = new FakeEmployeeRepository();
        employees.Add(employee);
        var settings = new FakeInstitutionSettingRepository();
        settings.Add(NewSetting(18));

        var handler = new GetEmployeeLeaveSummaryQueryHandler(
            employees,
            new FakeEmployeeLeaveRepository(),
            settings,
            LookupWithLeaveTypes(),
            new FakeUnitOfWork { UtcNow = FrozenNow });

        var result = await handler.Handle(
            new GetEmployeeLeaveSummaryQuery(employee.EmployeeId, 2026),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(18, result.Value.EntitledDays);
        Assert.Equal(18, result.Value.RemainingPaidDays);
    }

    [Fact]
    public async Task Delete_LeaveOfAnotherEmployee_Fails()
    {
        var employee = NewEmployee();
        var otherEmployee = NewEmployee();
        var leave = EmployeeLeave.Create(
            otherEmployee.EmployeeId, LeaveType.PaidId,
            new DateTime(2026, 6, 1), new DateTime(2026, 6, 2)).Value;

        var repository = new FakeEmployeeLeaveRepository();
        repository.Add(leave);

        var handler = new DeleteEmployeeLeaveCommandHandler(
            repository, new FakeUnitOfWork { UtcNow = FrozenNow });

        var result = await handler.Handle(
            new DeleteEmployeeLeaveCommand(employee.EmployeeId, leave.EmployeeLeaveId),
            CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(DomainErrors.Identity.LeaveNotFound.Code, result.Error.Code);
        Assert.Single(repository.Leaves);
    }

    [Fact]
    public void Employee_PaidLeaveOverrideBelowMinimum_Fails()
    {
        var employee = NewEmployee();

        var result = employee.Update(
            "أحمد علي",
            DepartmentId,
            paidLeaveOverride: PaidLeavePolicy.MinimumPaidDays - 1,
            utcNow: FrozenNow);

        Assert.True(result.IsFailure);
        Assert.Equal(DomainErrors.Identity.PaidLeaveBelowMinimum.Code, result.Error.Code);
    }

    [Fact]
    public void InstitutionSetting_DefaultPaidLeaveBelowMinimum_Fails()
    {
        var result = InstitutionSetting.Create(
            "الديوان", 1, 1,
            defaultAnnualPaidLeaveDays: PaidLeavePolicy.MinimumPaidDays - 1);

        Assert.True(result.IsFailure);
        Assert.Equal(DomainErrors.Identity.PaidLeaveMinimumInvalid.Code, result.Error.Code);
    }
}
