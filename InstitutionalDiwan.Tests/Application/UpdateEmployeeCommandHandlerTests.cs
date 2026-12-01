using InstitutionalDiwan.Application.Features.Identity.Employees;
using InstitutionalDiwan.Domain.Common;
using InstitutionalDiwan.Domain.Entities.Identity;
using InstitutionalDiwan.Domain.Entities.Organization;
using InstitutionalDiwan.Domain.Errors;
using InstitutionalDiwan.Tests.Support;

namespace InstitutionalDiwan.Tests.Application;

public sealed class UpdateEmployeeCommandHandlerTests
{
    private static (FakeEmployeeRepository Employees, FakeDepartmentRepository Departments, Employee Employee)
        Setup()
    {
        var departments = new FakeDepartmentRepository();
        var department = Department.Create("HR", "الموارد البشرية", DepartmentType.SectionId);
        Assert.True(department.IsSuccess);
        departments.Add(department.Value);

        var employee = Employee.Create("أحمد علي", department.Value.DepartmentId, "EMP-001");
        Assert.True(employee.IsSuccess);

        var employees = new FakeEmployeeRepository();
        employees.Add(employee.Value);

        return (employees, departments, employee.Value);
    }

    private static UpdateEmployeeCommandHandler CreateHandler(
        FakeEmployeeRepository employees,
        FakeDepartmentRepository departments,
        FakeEmployeeTransferRepository? transfers = null,
        FakeLookupRepository? lookups = null,
        FakeUnitOfWork? unitOfWork = null) =>
        new(
            employees,
            transfers ?? new FakeEmployeeTransferRepository(),
            departments,
            lookups ?? new FakeLookupRepository(),
            new FakeUserContext(),
            unitOfWork ?? new FakeUnitOfWork());

    [Fact]
    public async Task Handle_WithValidRequest_UpdatesEmployeeAndSaves()
    {
        var (employees, departments, employee) = Setup();
        var unitOfWork = new FakeUnitOfWork();

        var result = await CreateHandler(employees, departments, unitOfWork: unitOfWork).Handle(
            new UpdateEmployeeCommand(employee.EmployeeId, "محمد كريم", employee.DepartmentId),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("محمد كريم", result.Value.FullNameAr);
        Assert.Equal(1, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task Handle_WhenDepartmentChanges_AppendsATransferLine()
    {
        var (employees, departments, employee) = Setup();
        var transfers = new FakeEmployeeTransferRepository();
        var target = Department.Create("IT", "تقنية المعلومات", DepartmentType.SectionId).Value;
        departments.Add(target);
        var previousDepartmentId = employee.DepartmentId;

        var result = await CreateHandler(employees, departments, transfers).Handle(
            new UpdateEmployeeCommand(employee.EmployeeId, "أحمد علي", target.DepartmentId),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        var line = Assert.Single(transfers.Transfers);
        Assert.Equal(previousDepartmentId, line.FromDepartmentId);
        Assert.Equal(target.DepartmentId, line.ToDepartmentId);
        Assert.Equal(target.DepartmentId, employee.DepartmentId);
        Assert.Equal(DateTime.UtcNow.Date, line.EffectiveDate);
    }

    [Fact]
    public async Task Handle_WhenDepartmentIsUnchanged_WritesNoTransferLine()
    {
        var (employees, departments, employee) = Setup();
        var transfers = new FakeEmployeeTransferRepository();

        var result = await CreateHandler(employees, departments, transfers).Handle(
            new UpdateEmployeeCommand(employee.EmployeeId, "أحمد علي", employee.DepartmentId),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Empty(transfers.Transfers);
    }

    [Fact]
    public async Task Handle_WithNationalIdOfAnotherEmployee_Fails()
    {
        var (employees, departments, employee) = Setup();
        employees.Add(Employee.Create(
            "موظف آخر", departments.Departments[0].DepartmentId, nationalId: "0123456789").Value);

        var result = await CreateHandler(employees, departments).Handle(
            new UpdateEmployeeCommand(
                employee.EmployeeId,
                "أحمد علي",
                employee.DepartmentId,
                NationalId: "0123456789"),
            CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(DomainErrors.Identity.EmployeeNationalIdTaken.Code, result.Error.Code);
    }

    [Fact]
    public async Task Handle_WhenEmployeeMissing_ReturnsNotFound()
    {
        var result = await CreateHandler(new FakeEmployeeRepository(), new FakeDepartmentRepository()).Handle(
            new UpdateEmployeeCommand(Guid.NewGuid(), "أحمد علي", Guid.NewGuid()),
            CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(DomainErrors.Identity.EmployeeNotFound.Code, result.Error.Code);
        Assert.Equal(ErrorType.NotFound, result.Error.Type);
    }

    [Fact]
    public async Task Handle_WhenDepartmentMissing_ReturnsNotFound()
    {
        var (employees, _, employee) = Setup();

        var result = await CreateHandler(employees, new FakeDepartmentRepository()).Handle(
            new UpdateEmployeeCommand(employee.EmployeeId, "أحمد علي", Guid.NewGuid()),
            CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(DomainErrors.Department.NotFound.Code, result.Error.Code);
    }
}
