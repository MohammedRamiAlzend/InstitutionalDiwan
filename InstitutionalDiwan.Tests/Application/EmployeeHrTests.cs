using InstitutionalDiwan.Application.Features.Identity.Employees;
using InstitutionalDiwan.Domain.Entities.Identity;
using InstitutionalDiwan.Domain.Errors;

namespace InstitutionalDiwan.Tests.Application;

public sealed class EmployeeHrTests
{
    private static readonly Guid DepartmentId = Guid.NewGuid();

    [Fact]
    public void Create_WithFutureHireDate_Fails()
    {
        var result = Employee.Create(
            "أحمد علي",
            DepartmentId,
            hireDate: DateTime.UtcNow.AddDays(3),
            utcNow: new DateTime(2026, 11, 30, 10, 0, 0, DateTimeKind.Utc));

        Assert.True(result.IsFailure);
        Assert.Equal(DomainErrors.Identity.EmployeeHireDateInvalid.Code, result.Error.Code);
    }

    [Fact]
    public void Create_WithoutHireDate_FallsBackToCreationDay()
    {
        var now = new DateTime(2026, 11, 30, 10, 0, 0, DateTimeKind.Utc);

        var result = Employee.Create("أحمد علي", DepartmentId, utcNow: now);

        Assert.True(result.IsSuccess);
        Assert.Equal(now.Date, result.Value.HireDate);
    }

    [Theory]
    [InlineData("12AB5")]
    [InlineData("123")]
    [InlineData("1234567890123456789012345678901")]
    public void Create_WithInvalidNationalId_Fails(string nationalId)
    {
        var result = Employee.Create("أحمد علي", DepartmentId, nationalId: nationalId);

        Assert.True(result.IsFailure);
        Assert.Equal(DomainErrors.Identity.EmployeeNationalIdInvalid.Code, result.Error.Code);
    }

    [Fact]
    public void NormalizeNationalId_ConvertsArabicDigitsAndDropsSeparators()
    {
        var result = Employee.NormalizeNationalId(" ٠١٢٣-٤٥٦٧٨ ");

        Assert.True(result.IsSuccess);
        Assert.Equal("012345678", result.Value);
    }

    [Fact]
    public void Create_WithZeroJobTitle_Fails()
    {
        var result = Employee.Create("أحمد علي", DepartmentId, jobTitleId: 0);

        Assert.True(result.IsFailure);
        Assert.Equal(DomainErrors.Identity.EmployeeJobTitleInvalid.Code, result.Error.Code);
    }

    [Fact]
    public void Update_WithoutHireDate_KeepsTheStoredOne()
    {
        var hireDate = new DateTime(2024, 3, 1);
        var employee = Employee.Create("أحمد علي", DepartmentId, hireDate: hireDate).Value;

        var result = employee.Update(
            "أحمد علي",
            DepartmentId,
            utcNow: hireDate.AddYears(1));

        Assert.True(result.IsSuccess);
        Assert.Equal(hireDate, employee.HireDate);
    }

    [Fact]
    public void CreateValidator_RequiresHireDate()
    {
        var validator = new CreateEmployeeCommandValidator();

        var result = validator.Validate(new CreateEmployeeCommand("أحمد علي", DepartmentId));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.ErrorCode == "Identity.EmployeeHireDateInvalid");
    }

    [Fact]
    public void UpdateValidator_RejectsNonPositiveContractType()
    {
        var validator = new UpdateEmployeeCommandValidator();

        var result = validator.Validate(new UpdateEmployeeCommand(
            Guid.NewGuid(),
            "أحمد علي",
            DepartmentId,
            ContractTypeId: -1));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.ErrorCode == "Identity.EmployeeContractTypeInvalid");
    }
}
