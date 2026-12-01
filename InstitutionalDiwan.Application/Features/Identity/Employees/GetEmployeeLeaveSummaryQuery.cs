using InstitutionalDiwan.Application.Abstractions.Messaging;

namespace InstitutionalDiwan.Application.Features.Identity.Employees;

/// <summary>
/// The paid-leave ledger of one employee for one calendar year: entitlement (the employee override
/// or the institution default), paid days used, what remains, and the days that were not paid.
/// A null <paramref name="Year"/> means the current year in the institution's timezone.
/// </summary>
public sealed record GetEmployeeLeaveSummaryQuery(Guid EmployeeId, int? Year = null)
    : IQuery<EmployeeLeaveSummaryResponse>;
