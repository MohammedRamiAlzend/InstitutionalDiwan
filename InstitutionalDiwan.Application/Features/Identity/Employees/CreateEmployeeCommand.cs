using InstitutionalDiwan.Application.Abstractions.Messaging;

namespace InstitutionalDiwan.Application.Features.Identity.Employees;

/// <summary>Creates a new employee record attached to a department.</summary>
public sealed record CreateEmployeeCommand(
    string FullNameAr,
    Guid DepartmentId,
    string? EmployeeNumber = null,
    string? FullNameEn = null,
    string? Email = null,
    string? Phone = null,
    DateTime? HireDate = null,
    int? ContractTypeId = null,
    string? NationalId = null,
    int? JobTitleId = null) : ICommand<EmployeeResponse>;
