using InstitutionalDiwan.Domain.Entities.Identity;

namespace InstitutionalDiwan.Application.Features.Identity.Employees;

/// <summary>
/// One leave in the institution-wide leaves grid, carrying the employee and department labels so the
/// table needs no second round trip per row.
/// </summary>
public sealed record EmployeeLeaveListItemResponse(
    Guid EmployeeLeaveId,
    Guid EmployeeId,
    string EmployeeNameAr,
    string? EmployeeNumber,
    Guid DepartmentId,
    string? DepartmentNameAr,
    int LeaveTypeId,
    string? LeaveTypeNameAr,
    bool IsPaid,
    DateTime StartDate,
    DateTime EndDate,
    int Days,
    string? Note,
    DateTime CreatedAt)
{
    public static EmployeeLeaveListItemResponse From(
        EmployeeLeave leave,
        Employee? employee,
        string? departmentNameAr,
        string? leaveTypeNameAr,
        bool isPaid) => new(
        leave.EmployeeLeaveId,
        leave.EmployeeId,
        employee?.FullNameAr ?? string.Empty,
        employee?.EmployeeNumber,
        employee?.DepartmentId ?? Guid.Empty,
        departmentNameAr,
        leave.LeaveTypeId,
        leaveTypeNameAr,
        isPaid,
        leave.StartDate,
        leave.EndDate,
        leave.Days,
        leave.Note,
        leave.CreatedAt);
}
