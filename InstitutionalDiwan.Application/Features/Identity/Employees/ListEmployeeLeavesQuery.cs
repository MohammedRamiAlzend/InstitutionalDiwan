using InstitutionalDiwan.Application.Abstractions.Messaging;

namespace InstitutionalDiwan.Application.Features.Identity.Employees;

/// <summary>
/// The leaves of one employee, optionally restricted to one calendar year in the institution's
/// timezone. A null <paramref name="Year"/> returns every recorded leave.
/// </summary>
public sealed record ListEmployeeLeavesQuery(Guid EmployeeId, int? Year = null)
    : IQuery<IReadOnlyList<EmployeeLeaveResponse>>;
