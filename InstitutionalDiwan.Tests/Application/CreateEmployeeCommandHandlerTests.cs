using InstitutionalDiwan.Application.Features.Identity.Employees;
using InstitutionalDiwan.Domain.Common;
using InstitutionalDiwan.Domain.Entities.Identity;
using InstitutionalDiwan.Domain.Entities.Organization;
using InstitutionalDiwan.Domain.Errors;
using InstitutionalDiwan.Tests.Support;

namespace InstitutionalDiwan.Tests.Application;

public sealed class CreateEmployeeCommandHandlerTests
{
    private static FakeDepartmentRepository DepartmentsWithOne()
    {
        var departments = new FakeDepartmentRepository();
        var department = Department.Create("HR", "الموارد البشرية", DepartmentType.SectionId);
        Assert.True(department.IsSuccess);
        departments.Add(department.Value);
        return departments;
    }

    private static FakeLookupRepository LookupsWithCatalogs(int jobTitleId = JobTitle.AccountantId)
    {
        var lookups = new FakeLookupRepository();
        lookups.Add(
            EmployeeLookups.JobTitleCatalog,
            JobTitle.Create(jobTitleId, "Accountant", "محاسب").Value);
        lookups.Add(
            EmployeeLookups.ContractTypeCatalog,
            ContractType.Create(ContractType.PermanentId, "Permanent", "دائم").Value);
        return lookups;
    }

    private static CreateEmployeeCommandHandler CreateHandler(
        FakeEmployeeRepository employees,
        FakeDepartmentRepository departments,
        FakeEmployeeTransferRepository? transfers = null,
        FakeLookupRepository? lookups = null,
        FakeUserContext? userContext = null,
        FakeUnitOfWork? unitOfWork = null) =>
        new(
            employees,
            transfers ?? new FakeEmployeeTransferRepository(),
            departments,
            lookups ?? LookupsWithCatalogs(),
            userContext ?? new FakeUserContext(),
            unitOfWork ?? new FakeUnitOfWork());

    [Fact]
    public async Task Handle_WithValidRequest_CreatesEmployeeAndSaves()
    {
        var employees = new FakeEmployeeRepository();
        var departments = DepartmentsWithOne();
        var unitOfWork = new FakeUnitOfWork();
        var departmentId = departments.Departments[0].DepartmentId;

        var result = await CreateHandler(employees, departments, unitOfWork: unitOfWork).Handle(
            new CreateEmployeeCommand("أحمد علي", departmentId, "EMP-001", "Ahmed Ali", "ahmed@example.com", "0770", HireDate: new DateTime(2024, 3, 1)),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("أحمد علي", result.Value.FullNameAr);
        Assert.Equal("Ahmed Ali", result.Value.FullNameEn);
        Assert.Equal(departmentId, result.Value.DepartmentId);
        Assert.Equal("EMP-001", result.Value.EmployeeNumber);
        Assert.True(result.Value.IsActive);
        Assert.Equal(1, unitOfWork.SaveChangesCallCount);

        var stored = Assert.Single(employees.Employees);
        Assert.Equal(result.Value.EmployeeId, stored.EmployeeId);
    }

    [Fact]
    public async Task Handle_WritesTheAppointmentLineOfTheHistory()
    {
        var employees = new FakeEmployeeRepository();
        var transfers = new FakeEmployeeTransferRepository();
        var departments = DepartmentsWithOne();
        var hireDate = new DateTime(2024, 3, 1);
        var userId = Guid.NewGuid();
        var userContext = new FakeUserContext { IsAuthenticated = true, UserId = userId };

        var result = await CreateHandler(
            employees, departments, transfers, userContext: userContext).Handle(
            new CreateEmployeeCommand(
                "أحمد علي",
                departments.Departments[0].DepartmentId,
                HireDate: hireDate),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        var line = Assert.Single(transfers.Transfers);
        Assert.Equal(result.Value.EmployeeId, line.EmployeeId);
        Assert.Null(line.FromDepartmentId);
        Assert.Equal(departments.Departments[0].DepartmentId, line.ToDepartmentId);
        Assert.Equal(hireDate, line.EffectiveDate);
        Assert.Equal(userId, line.RecordedByUserId);
    }

    [Fact]
    public async Task Handle_WithHrFields_StoresThemAndReturnsCatalogLabels()
    {
        var departments = DepartmentsWithOne();
        var hireDate = new DateTime(2024, 3, 1);

        var result = await CreateHandler(new FakeEmployeeRepository(), departments).Handle(
            new CreateEmployeeCommand(
                "أحمد علي",
                departments.Departments[0].DepartmentId,
                HireDate: hireDate,
                ContractTypeId: ContractType.PermanentId,
                NationalId: "٠١٢٣٤ ٥٦٧٨",
                JobTitleId: JobTitle.AccountantId),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(hireDate, result.Value.HireDate);
        Assert.Equal("012345678", result.Value.NationalId);
        Assert.Equal(JobTitle.AccountantId, result.Value.JobTitleId);
        Assert.Equal("محاسب", result.Value.JobTitleNameAr);
        Assert.Equal(ContractType.PermanentId, result.Value.ContractTypeId);
        Assert.Equal("دائم", result.Value.ContractTypeNameAr);
    }

    [Fact]
    public async Task Handle_WithUnknownOrInactiveJobTitle_Fails()
    {
        var departments = DepartmentsWithOne();

        var result = await CreateHandler(new FakeEmployeeRepository(), departments).Handle(
            new CreateEmployeeCommand("أحمد علي", departments.Departments[0].DepartmentId, JobTitleId: 999),
            CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(DomainErrors.Identity.EmployeeJobTitleInvalid.Code, result.Error.Code);
    }

    [Fact]
    public async Task Handle_WithDuplicateNationalId_Fails()
    {
        var departments = DepartmentsWithOne();
        var employees = new FakeEmployeeRepository();
        employees.Add(Employee.Create(
            "موظف آخر",
            departments.Departments[0].DepartmentId,
            nationalId: "0123456789").Value);

        var result = await CreateHandler(employees, departments).Handle(
            new CreateEmployeeCommand(
                "أحمد علي",
                departments.Departments[0].DepartmentId,
                NationalId: "0123456789"),
            CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(DomainErrors.Identity.EmployeeNationalIdTaken.Code, result.Error.Code);
        Assert.Equal(ErrorType.Conflict, result.Error.Type);
    }

    [Fact]
    public async Task Handle_WhenDepartmentMissing_ReturnsNotFound()
    {
        var result = await CreateHandler(new FakeEmployeeRepository(), new FakeDepartmentRepository()).Handle(
            new CreateEmployeeCommand("أحمد علي", Guid.NewGuid()),
            CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(DomainErrors.Department.NotFound.Code, result.Error.Code);
        Assert.Equal(ErrorType.NotFound, result.Error.Type);
    }

    [Fact]
    public async Task Handle_WithBlankName_ReturnsValidationError()
    {
        var departments = DepartmentsWithOne();

        var result = await CreateHandler(new FakeEmployeeRepository(), departments).Handle(
            new CreateEmployeeCommand("   ", departments.Departments[0].DepartmentId),
            CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(DomainErrors.Identity.EmployeeNameEmpty.Code, result.Error.Code);
    }
}
