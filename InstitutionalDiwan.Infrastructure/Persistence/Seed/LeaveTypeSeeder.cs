using InstitutionalDiwan.Domain.Entities.Identity;
using Microsoft.EntityFrameworkCore;

namespace InstitutionalDiwan.Infrastructure.Persistence.Seed;

/// <summary>
/// Seeds the employee leave-type lookup (Order 46, every environment). Paid, unpaid and sick carry the
/// stable ids on <see cref="LeaveType"/>; only the paid type consumes the annual entitlement.
/// </summary>
public sealed class LeaveTypeSeeder : ISeeder
{
    public int Order => 46;

    public IReadOnlyCollection<string> Environments { get; } = new[] { SeedingEnvironments.All };

    private static readonly (int Id, string Desc, string DescAr, bool IsPaid)[] Catalog =
    {
        (LeaveType.PaidId, "Paid", "مدفوعة", true),
        (LeaveType.UnpaidId, "Unpaid", "غير مدفوعة", false),
        (LeaveType.SickId, "Sick", "مرضية", false),
    };

    public async Task SeedAsync(SeederContext context, CancellationToken cancellationToken = default)
    {
        var db = context.Db;

        var existingIds = (await db.LeaveTypes
                .Select(leaveType => leaveType.Id)
                .ToListAsync(cancellationToken))
            .ToHashSet();

        var added = 0;
        foreach (var (id, desc, descAr, isPaid) in Catalog)
        {
            if (existingIds.Contains(id))
                continue;

            var typeResult = LeaveType.Create(id, desc, descAr, isPaid);
            if (typeResult.IsFailure)
                throw new InvalidOperationException(
                    $"Invalid leave type seed data '{desc}': {typeResult.Error.Code} - {typeResult.Error.Description}");

            db.LeaveTypes.Add(typeResult.Value);
            added++;
        }

        if (added > 0)
            await db.SaveChangesAsync(cancellationToken);
    }
}
