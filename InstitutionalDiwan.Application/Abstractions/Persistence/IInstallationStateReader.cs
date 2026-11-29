using InstitutionalDiwan.Application.Features.SystemTransfer;

namespace InstitutionalDiwan.Application.Abstractions.Persistence;

/// <summary>
/// Counts the rows that decide whether an installation is still in its initial state, following
/// <see cref="InitialStateCatalog"/>: the exempt rows are never counted, and the two identity tables
/// discount the seeded superadmin account and the seeded <c>CENTRAL_DIWAN</c> department.
/// </summary>
public interface IInstallationStateReader
{
    Task<InstallationStateSnapshot> ReadAsync(CancellationToken cancellationToken = default);
}
