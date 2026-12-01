using InstitutionalDiwan.Domain.Entities.Identity;

namespace InstitutionalDiwan.Application.Features.Identity.Employees;

/// <summary>One permanent line of an employee's department history.</summary>
public sealed record EmployeeTransferResponse(
    Guid EmployeeTransferId,
    Guid EmployeeId,
    Guid? FromDepartmentId,
    Guid ToDepartmentId,
    DateTime EffectiveDate,
    string? Reason,
    Guid? RecordedByUserId,
    DateTime CreatedAt)
{
    public static EmployeeTransferResponse From(EmployeeTransfer transfer) => new(
        transfer.EmployeeTransferId,
        transfer.EmployeeId,
        transfer.FromDepartmentId,
        transfer.ToDepartmentId,
        transfer.EffectiveDate,
        transfer.Reason,
        transfer.RecordedByUserId,
        transfer.CreatedAt);
}
