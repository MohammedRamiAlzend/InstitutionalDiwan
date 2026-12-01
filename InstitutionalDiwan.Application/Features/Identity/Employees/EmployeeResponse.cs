using InstitutionalDiwan.Domain.Entities.Identity;

namespace InstitutionalDiwan.Application.Features.Identity.Employees;

/// <summary>Read model returned by the employee endpoints.</summary>
public sealed record EmployeeResponse(
    Guid EmployeeId,
    string? EmployeeNumber,
    string FullNameAr,
    string? FullNameEn,
    Guid DepartmentId,
    string? Email,
    string? Phone,
    DateTime HireDate,
    int? ContractTypeId,
    string? ContractTypeNameAr,
    string? NationalId,
    int? JobTitleId,
    string? JobTitleNameAr,
    int? PaidLeaveOverride,
    bool IsActive,
    DateTime CreatedAt,
    DateTime? UpdatedAt)
{
    public static EmployeeResponse From(
        Employee employee,
        string? jobTitleNameAr = null,
        string? contractTypeNameAr = null) => new(
        employee.EmployeeId,
        employee.EmployeeNumber,
        employee.FullNameAr,
        employee.FullNameEn,
        employee.DepartmentId,
        employee.Email,
        employee.Phone,
        employee.HireDate,
        employee.ContractTypeId,
        contractTypeNameAr,
        employee.NationalId,
        employee.JobTitleId,
        jobTitleNameAr,
        employee.PaidLeaveOverride,
        employee.IsActive,
        employee.CreatedAt,
        employee.UpdatedAt);
}
