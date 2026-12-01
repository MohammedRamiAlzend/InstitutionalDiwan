namespace InstitutionalDiwan.Domain.Entities.Identity;

/// <summary>
/// The kinds of employee leave (paid, unpaid, sick). Reuses <see cref="LookupEntity"/> and adds the
/// one column the annual summary needs: whether the days count against the paid entitlement.
/// </summary>
public sealed class LeaveType : LookupEntity
{
    public const int PaidId = 1;
    public const int UnpaidId = 2;
    public const int SickId = 3;

    /// <summary>True when days of this type consume the annual paid entitlement.</summary>
    public bool IsPaid { get; private set; }

    private LeaveType()
    {
    }

    public static Result<LeaveType> Create(int id, string? desc, string? descAr, bool isPaid = false)
    {
        if (id <= 0)
            return Result.Failure<LeaveType>(DomainErrors.Lookup.InvalidId);

        if (string.IsNullOrWhiteSpace(desc) || string.IsNullOrWhiteSpace(descAr))
            return Result.Failure<LeaveType>(DomainErrors.Lookup.LabelEmpty);

        return Result.Success(new LeaveType
        {
            Id = id,
            Desc = desc.Trim(),
            DescAr = descAr.Trim(),
            IsActive = true,
            IsDefault = false,
            CreatedAt = DateTime.UtcNow,
            IsPaid = isPaid
        });
    }
}
