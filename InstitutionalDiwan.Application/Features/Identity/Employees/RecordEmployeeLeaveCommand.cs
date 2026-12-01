using InstitutionalDiwan.Application.Abstractions.Messaging;

namespace InstitutionalDiwan.Application.Features.Identity.Employees;

/// <summary>
/// Records one leave. Days are inclusive; the leave must stay inside one calendar year (in the
/// institution's timezone) and may not overlap another leave of the same employee.
/// </summary>
public sealed record RecordEmployeeLeaveCommand(
    Guid EmployeeId,
    int LeaveTypeId,
    DateTime StartDate,
    DateTime EndDate,
    string? Note = null) : ICommand<EmployeeLeaveResponse>;
