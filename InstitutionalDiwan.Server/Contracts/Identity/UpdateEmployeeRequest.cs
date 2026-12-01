namespace InstitutionalDiwan.Server.Contracts.Identity;

/// <summary>Payload submitted to <c>PUT /api/employees/{employeeId}</c>. The employee id is immutable.</summary>
public sealed record UpdateEmployeeRequest(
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
    int? PaidLeaveOverride = null);
