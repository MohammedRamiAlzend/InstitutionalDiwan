using InstitutionalDiwan.Application.Abstractions.Messaging;

namespace InstitutionalDiwan.Application.Features.Identity.Employees;

/// <summary>Updates an employee's details and department. The employee id is immutable.</summary>
public sealed record UpdateEmployeeCommand(
    Guid EmployeeId,
    string FullNameAr,
    Guid DepartmentId,
    string? EmployeeNumber = null,
    string? FullNameEn = null,
    string? Email = null,
    string? Phone = null,
    DateTime? HireDate = null,
    int? ContractTypeId = null,
    string? NationalId = null,
    int? JobTitleId = null,
    int? PaidLeaveOverride = null) : ICommand<EmployeeResponse>;
