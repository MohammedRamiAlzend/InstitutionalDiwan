namespace InstitutionalDiwan.Server.Contracts.Identity;

/// <summary>Payload submitted to <c>POST /api/employees/{employeeId}/leaves</c>.</summary>
public sealed record RecordEmployeeLeaveRequest(
    int LeaveTypeId,
    DateTime StartDate,
    DateTime EndDate,
    string? Note = null);
