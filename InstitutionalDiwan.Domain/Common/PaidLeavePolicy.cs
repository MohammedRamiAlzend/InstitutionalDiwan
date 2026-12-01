namespace InstitutionalDiwan.Domain.Common;

/// <summary>
/// The one paid-leave floor shared by the institution-wide default and the per-employee override,
/// and enforced again by the API validator so the client and the server cannot drift.
/// </summary>
public static class PaidLeavePolicy
{
    /// <summary>Minimum paid annual-leave days an employee is entitled to in the current year.</summary>
    public const int MinimumPaidDays = 15;
}
