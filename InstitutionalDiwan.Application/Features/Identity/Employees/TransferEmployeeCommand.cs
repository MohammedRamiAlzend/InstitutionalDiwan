using InstitutionalDiwan.Application.Abstractions.Messaging;

namespace InstitutionalDiwan.Application.Features.Identity.Employees;

/// <summary>
/// Moves an employee to another department and appends the matching history line. The previous
/// department is never rewritten.
/// </summary>
public sealed record TransferEmployeeCommand(
    Guid EmployeeId,
    Guid DepartmentId,
    DateTime EffectiveDate,
    string? Reason = null) : ICommand<EmployeeResponse>;
