using InstitutionalDiwan.Application.Abstractions.Messaging;

namespace InstitutionalDiwan.Application.Features.Identity.Employees;

/// <summary>The append-only department history of one employee, newest effective date first.</summary>
public sealed record GetEmployeeTransfersQuery(Guid EmployeeId)
    : IQuery<IReadOnlyList<EmployeeTransferResponse>>;
