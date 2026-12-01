using InstitutionalDiwan.Application.Abstractions.Messaging;

namespace InstitutionalDiwan.Application.Features.Identity.Employees;

/// <summary>Deletes one recorded leave of an employee. The annual summary is recomputed from what remains.</summary>
public sealed record DeleteEmployeeLeaveCommand(Guid EmployeeId, Guid EmployeeLeaveId) : ICommand;
