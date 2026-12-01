namespace InstitutionalDiwan.Domain.Entities.Identity;

/// <summary>
/// One recorded leave of an employee. Days are inclusive of both ends; the annual paid summary is
/// computed from these rows, so a leave is never rewritten — it is recorded or deleted.
/// </summary>
public sealed class EmployeeLeave : AggregateRoot<Guid>
{
    public const int MaxNoteLength = 500;

    public Guid EmployeeLeaveId
    {
        get => Id;
        private set => Id = value;
    }

    // FK → Employee.EmployeeId (InstitutionalDiwan.Domain.Entities.Identity.Employee)
    public Guid EmployeeId { get; private set; }
    // FK → LeaveType.Id (InstitutionalDiwan.Domain.Entities.Identity.LeaveType)
    public int LeaveTypeId { get; private set; }
    public DateTime StartDate { get; private set; }
    public DateTime EndDate { get; private set; }
    /// <summary>Inclusive day count: (EndDate - StartDate).Days + 1.</summary>
    public int Days { get; private set; }
    public string? Note { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private EmployeeLeave()
    {
    }

    public static Result<EmployeeLeave> Create(
        Guid employeeId,
        int leaveTypeId,
        DateTime startDate,
        DateTime endDate,
        string? note = null,
        DateTime? utcNow = null)
    {
        if (employeeId == Guid.Empty)
            return Result.Failure<EmployeeLeave>(DomainErrors.Identity.EmployeeNotFound);

        if (leaveTypeId <= 0)
            return Result.Failure<EmployeeLeave>(DomainErrors.Identity.LeaveTypeInvalid);

        var start = startDate.Date;
        var end = endDate.Date;

        if (start == default || end == default || end < start)
            return Result.Failure<EmployeeLeave>(DomainErrors.Identity.LeaveDateRangeInvalid);

        if (note is { } text && text.Trim().Length > MaxNoteLength)
            return Result.Failure<EmployeeLeave>(DomainErrors.Identity.LeaveNoteTooLong);

        return Result.Success(new EmployeeLeave
        {
            EmployeeLeaveId = Guid.NewGuid(),
            EmployeeId = employeeId,
            LeaveTypeId = leaveTypeId,
            StartDate = start,
            EndDate = end,
            Days = (end - start).Days + 1,
            Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim(),
            CreatedAt = utcNow ?? DateTime.UtcNow
        });
    }
}
