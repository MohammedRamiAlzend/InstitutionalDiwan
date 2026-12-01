using InstitutionalDiwan.Domain.Entities.Identity;

namespace InstitutionalDiwan.Application.Features.Identity.Employees;

/// <summary>One recorded employee leave, with the catalog label the grid shows.</summary>
public sealed record EmployeeLeaveResponse(
    Guid EmployeeLeaveId,
    Guid EmployeeId,
    int LeaveTypeId,
    string? LeaveTypeNameAr,
    bool IsPaid,
    DateTime StartDate,
    DateTime EndDate,
    int Days,
    string? Note,
    DateTime CreatedAt)
{
    public static EmployeeLeaveResponse From(EmployeeLeave leave, string? leaveTypeNameAr = null, bool isPaid = false) =>
        new(
            leave.EmployeeLeaveId,
            leave.EmployeeId,
            leave.LeaveTypeId,
            leaveTypeNameAr,
            isPaid,
            leave.StartDate,
            leave.EndDate,
            leave.Days,
            leave.Note,
            leave.CreatedAt);
}

/// <summary>The per-year entitlement, consumption and the leaves that produced it.</summary>
public sealed record EmployeeLeaveSummaryResponse(
    int Year,
    int EntitledDays,
    int UsedPaidDays,
    int RemainingPaidDays,
    int UnpaidDays,
    IReadOnlyList<EmployeeLeaveResponse> Leaves);
