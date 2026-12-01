namespace InstitutionalDiwan.Domain.Entities.Identity;

/// <summary>
/// One permanent line of an employee's department history. The entity is append-only: it has no
/// method that changes a stored line, and the current department still lives on <see cref="Employee"/>.
/// The first line of every employee has a null <see cref="FromDepartmentId"/> and records the
/// appointment.
/// </summary>
public sealed class EmployeeTransfer : AggregateRoot<Guid>
{
    public const int MaxReasonLength = 500;

    public Guid EmployeeTransferId
    {
        get => Id;
        private set => Id = value;
    }

    // FK → Employee.EmployeeId (InstitutionalDiwan.Domain.Entities.Identity.Employee)
    public Guid EmployeeId { get; private set; }
    // FK → Department.DepartmentId (InstitutionalDiwan.Domain.Entities.Organization.Department)
    // Null marks the appointment line.
    public Guid? FromDepartmentId { get; private set; }
    // FK → Department.DepartmentId (InstitutionalDiwan.Domain.Entities.Organization.Department)
    public Guid ToDepartmentId { get; private set; }
    public DateTime EffectiveDate { get; private set; }
    public string? Reason { get; private set; }
    // FK → User.UserId (InstitutionalDiwan.Domain.Entities.Identity.User)
    public Guid? RecordedByUserId { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private EmployeeTransfer()
    {
    }

    public static Result<EmployeeTransfer> Create(
        Guid employeeId,
        Guid? fromDepartmentId,
        Guid toDepartmentId,
        DateTime effectiveDate,
        string? reason = null,
        Guid? recordedByUserId = null,
        DateTime? utcNow = null)
    {
        if (employeeId == Guid.Empty)
            return Result.Failure<EmployeeTransfer>(DomainErrors.Identity.EmployeeNotFound);

        if (toDepartmentId == Guid.Empty || fromDepartmentId == Guid.Empty)
            return Result.Failure<EmployeeTransfer>(DomainErrors.Department.NotFound);

        if (fromDepartmentId is { } from && from == toDepartmentId)
            return Result.Failure<EmployeeTransfer>(DomainErrors.Identity.EmployeeTransferSameDepartment);

        if (effectiveDate == default)
            return Result.Failure<EmployeeTransfer>(DomainErrors.Identity.EmployeeTransferDateInvalid);

        if (reason is { } text && text.Trim().Length > MaxReasonLength)
            return Result.Failure<EmployeeTransfer>(DomainErrors.Identity.EmployeeTransferReasonTooLong);

        return Result.Success(new EmployeeTransfer
        {
            EmployeeTransferId = Guid.NewGuid(),
            EmployeeId = employeeId,
            FromDepartmentId = fromDepartmentId,
            ToDepartmentId = toDepartmentId,
            EffectiveDate = effectiveDate.Date,
            Reason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim(),
            RecordedByUserId = recordedByUserId == Guid.Empty ? null : recordedByUserId,
            CreatedAt = utcNow ?? DateTime.UtcNow
        });
    }
}
