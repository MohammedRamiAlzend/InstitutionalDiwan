namespace InstitutionalDiwan.Server.Contracts.Identity;

/// <summary>Payload submitted to <c>POST /api/employees/{employeeId}/transfer</c>.</summary>
public sealed record TransferEmployeeRequest(
    Guid DepartmentId,
    DateTime EffectiveDate,
    string? Reason = null);
