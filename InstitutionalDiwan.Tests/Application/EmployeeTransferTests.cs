using InstitutionalDiwan.Application.Features.Identity.Employees;
using InstitutionalDiwan.Domain.Entities.Identity;
using InstitutionalDiwan.Domain.Entities.Organization;
using InstitutionalDiwan.Domain.Errors;
using InstitutionalDiwan.Tests.Support;

namespace InstitutionalDiwan.Tests.Application;

public sealed class EmployeeTransferTests
{
    private static readonly Guid EmployeeId = Guid.NewGuid();
    private static readonly Guid FirstDepartmentId = Guid.NewGuid();
    private static readonly Guid SecondDepartmentId = Guid.NewGuid();

    [Fact]
    public void Create_WithSameFromAndTo_Fails()
    {
        var result = EmployeeTransfer.Create(
            EmployeeId, FirstDepartmentId, FirstDepartmentId, new DateTime(2026, 1, 1));

        Assert.True(result.IsFailure);
        Assert.Equal(DomainErrors.Identity.EmployeeTransferSameDepartment.Code, result.Error.Code);
    }

    [Fact]
    public void Create_WithoutEffectiveDate_Fails()
    {
        var result = EmployeeTransfer.Create(EmployeeId, FirstDepartmentId, SecondDepartmentId, default);

        Assert.True(result.IsFailure);
        Assert.Equal(DomainErrors.Identity.EmployeeTransferDateInvalid.Code, result.Error.Code);
    }

    [Fact]
    public void Create_WithLongReason_Fails()
    {
        var result = EmployeeTransfer.Create(
            EmployeeId,
            FirstDepartmentId,
            SecondDepartmentId,
            new DateTime(2026, 1, 1),
            new string('x', EmployeeTransfer.MaxReasonLength + 1));

        Assert.True(result.IsFailure);
        Assert.Equal(DomainErrors.Identity.EmployeeTransferReasonTooLong.Code, result.Error.Code);
    }

    [Fact]
    public void Create_KeepsTheDatePartAndTrimsTheReason()
    {
        var result = EmployeeTransfer.Create(
            EmployeeId,
            FirstDepartmentId,
            SecondDepartmentId,
            new DateTime(2026, 1, 1, 15, 30, 0),
            "  إعادة تنظيم  ");

        Assert.True(result.IsSuccess);
        Assert.Equal(new DateTime(2026, 1, 1), result.Value.EffectiveDate);
        Assert.Equal("إعادة تنظيم", result.Value.Reason);
        Assert.Null(result.Value.RecordedByUserId);
    }

    private static (FakeEmployeeRepository Employees, FakeDepartmentRepository Departments,
        FakeEmployeeTransferRepository Transfers, Employee Employee, Department Target)
        TransferSetup(DateTime? hireDate = null)
    {
        var departments = new FakeDepartmentRepository();
        var current = Department.Create("HR", "الموارد البشرية", DepartmentType.SectionId).Value;
        var target = Department.Create("IT", "تقنية المعلومات", DepartmentType.SectionId).Value;
        departments.Add(current);
        departments.Add(target);

        var employee = Employee.Create(
            "أحمد علي", current.DepartmentId, hireDate: hireDate).Value;
        var employees = new FakeEmployeeRepository();
        employees.Add(employee);

        return (employees, departments, new FakeEmployeeTransferRepository(), employee, target);
    }

    [Fact]
    public async Task Transfer_MovesTheEmployeeAndAppendsOneLine()
    {
        var (employees, departments, transfers, employee, target) = TransferSetup(
            new DateTime(2020, 1, 1));
        var userId = Guid.NewGuid();
        var userContext = new FakeUserContext { IsAuthenticated = true, UserId = userId };
        var unitOfWork = new FakeUnitOfWork();

        var result = await new TransferEmployeeCommandHandler(
            employees, transfers, departments, userContext, unitOfWork).Handle(
            new TransferEmployeeCommand(
                employee.EmployeeId,
                target.DepartmentId,
                new DateTime(2026, 5, 1),
                "إعادة تنظيم"),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(target.DepartmentId, employee.DepartmentId);
        Assert.Equal(1, unitOfWork.SaveChangesCallCount);

        var line = Assert.Single(transfers.Transfers);
        Assert.Equal(employee.EmployeeId, line.EmployeeId);
        Assert.NotEqual(line.FromDepartmentId, line.ToDepartmentId);
        Assert.Equal(target.DepartmentId, line.ToDepartmentId);
        Assert.Equal(new DateTime(2026, 5, 1), line.EffectiveDate);
        Assert.Equal("إعادة تنظيم", line.Reason);
        Assert.Equal(userId, line.RecordedByUserId);
    }

    [Fact]
    public async Task Transfer_ToTheSameDepartment_FailsAndWritesNothing()
    {
        var (employees, departments, transfers, employee, _) = TransferSetup();

        var result = await new TransferEmployeeCommandHandler(
            employees, transfers, departments, new FakeUserContext(), new FakeUnitOfWork()).Handle(
            new TransferEmployeeCommand(employee.EmployeeId, employee.DepartmentId, DateTime.UtcNow),
            CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(DomainErrors.Identity.EmployeeTransferSameDepartment.Code, result.Error.Code);
        Assert.Empty(transfers.Transfers);
    }

    [Fact]
    public async Task Transfer_WithFutureEffectiveDate_Fails()
    {
        var (employees, departments, transfers, employee, target) = TransferSetup();

        var result = await new TransferEmployeeCommandHandler(
            employees, transfers, departments, new FakeUserContext(), new FakeUnitOfWork()).Handle(
            new TransferEmployeeCommand(employee.EmployeeId, target.DepartmentId, DateTime.UtcNow.AddDays(1)),
            CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(DomainErrors.Identity.EmployeeTransferDateInvalid.Code, result.Error.Code);
    }

    [Fact]
    public async Task Transfer_BeforeTheHireDate_Fails()
    {
        var (employees, departments, transfers, employee, target) = TransferSetup(
            new DateTime(2026, 1, 1));

        var result = await new TransferEmployeeCommandHandler(
            employees, transfers, departments, new FakeUserContext(), new FakeUnitOfWork()).Handle(
            new TransferEmployeeCommand(employee.EmployeeId, target.DepartmentId, new DateTime(2025, 12, 31)),
            CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(DomainErrors.Identity.EmployeeTransferDateInvalid.Code, result.Error.Code);
    }

    [Fact]
    public async Task Transfer_WithUnknownDepartment_Fails()
    {
        var (employees, departments, transfers, employee, _) = TransferSetup();

        var result = await new TransferEmployeeCommandHandler(
            employees, transfers, departments, new FakeUserContext(), new FakeUnitOfWork()).Handle(
            new TransferEmployeeCommand(employee.EmployeeId, Guid.NewGuid(), DateTime.UtcNow),
            CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(DomainErrors.Department.NotFound.Code, result.Error.Code);
    }

    [Fact]
    public async Task GetTransfers_ReturnsNewestEffectiveDateFirst()
    {
        var (employees, _, transfers, employee, target) = TransferSetup(new DateTime(2020, 1, 1));

        var older = EmployeeTransfer.Create(
            employee.EmployeeId, null, employee.DepartmentId, new DateTime(2020, 1, 1)).Value;
        var newer = EmployeeTransfer.Create(
            employee.EmployeeId, employee.DepartmentId, target.DepartmentId, new DateTime(2026, 5, 1)).Value;
        transfers.Add(older);
        transfers.Add(newer);

        var result = await new GetEmployeeTransfersQueryHandler(employees, transfers).Handle(
            new GetEmployeeTransfersQuery(employee.EmployeeId),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(new[] { newer.EmployeeTransferId, older.EmployeeTransferId },
            result.Value.Select(line => line.EmployeeTransferId));
    }

    [Fact]
    public async Task GetTransfers_ForAnUnknownEmployee_ReturnsNotFound()
    {
        var result = await new GetEmployeeTransfersQueryHandler(
            new FakeEmployeeRepository(), new FakeEmployeeTransferRepository()).Handle(
            new GetEmployeeTransfersQuery(Guid.NewGuid()),
            CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(DomainErrors.Identity.EmployeeNotFound.Code, result.Error.Code);
    }
}
