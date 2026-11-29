using InstitutionalDiwan.Application.Abstractions.Messaging;

namespace InstitutionalDiwan.Application.Features.Organization.Departments;

/// <summary>
/// Removes a department from the database for good. It is accepted only when nothing points at the
/// department: it is neither the Central Diwan nor the archive diwan, has no child departments, and
/// no employee, record or other row references it. Anything linked is refused with
/// <c>Department.HasChildren</c> or <c>Department.InUse</c> (409); a department that is merely no
/// longer used should be deactivated through <see cref="DeleteDepartmentCommand"/> instead.
/// </summary>
public sealed record PermanentlyDeleteDepartmentCommand(Guid DepartmentId) : ICommand;
