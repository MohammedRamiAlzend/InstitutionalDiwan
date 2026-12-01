using InstitutionalDiwan.Domain.Entities.Identity;
using InstitutionalDiwan.Domain.Repositories;
using Microsoft.EntityFrameworkCore;

namespace InstitutionalDiwan.Infrastructure.Persistence.Repositories;

internal sealed class EmployeeTransferRepository : IEmployeeTransferRepository
{
    private readonly DiwanDbContext _context;

    public EmployeeTransferRepository(DiwanDbContext context) => _context = context;

    public async Task<IReadOnlyList<EmployeeTransfer>> ListByEmployeeAsync(
        Guid employeeId,
        CancellationToken cancellationToken = default) =>
        await _context.EmployeeTransfers
            .AsNoTracking()
            .Where(transfer => transfer.EmployeeId == employeeId)
            .OrderByDescending(transfer => transfer.EffectiveDate)
            .ThenByDescending(transfer => transfer.CreatedAt)
            .ThenByDescending(transfer => transfer.EmployeeTransferId)
            .ToListAsync(cancellationToken);

    public void Add(EmployeeTransfer transfer) => _context.EmployeeTransfers.Add(transfer);
}
