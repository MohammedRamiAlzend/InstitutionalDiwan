using InstitutionalDiwan.Domain.Common;
using InstitutionalDiwan.Domain.Errors;
using InstitutionalDiwan.Domain.Repositories;

namespace InstitutionalDiwan.Application.Features.Movements;

/// <summary>
/// Enforces the mandatory Central Diwan hub: a document moving between two departments must have
/// the Central Diwan on at least one side of the hop. A transfer between two ordinary departments
/// is rejected and must be split into two movements through the Central Diwan (for example
/// source → Central Diwan, then Central Diwan → destination). The institution setting
/// <c>RequireCentralDiwanRouting</c> turns the hub rule off, leaving every other routing rule in
/// place.
/// </summary>
internal sealed class CentralDiwanRouting
{
    private readonly IInstitutionSettingRepository _settingRepository;

    public CentralDiwanRouting(IInstitutionSettingRepository settingRepository)
    {
        _settingRepository = settingRepository;
    }

    /// <summary>
    /// Returns the configured Central Diwan department, or null when none is designated. Callers
    /// that route through the hub fall back to their own target when this answers null.
    /// </summary>
    public async Task<Guid?> GetCentralDiwanDepartmentIdAsync(
        CancellationToken cancellationToken)
    {
        var setting = await _settingRepository.GetSingletonAsync(cancellationToken);
        return setting?.CentralDiwanDepartmentId is { } centralDiwanDepartmentId &&
               centralDiwanDepartmentId != Guid.Empty
            ? centralDiwanDepartmentId
            : null;
    }

    /// <summary>
    /// Allows same-department routing (hand-off to an assignee) and any hop that starts or ends at
    /// the Central Diwan. Every other department pair is refused, unless the hub rule is turned off
    /// in the institution settings.
    /// </summary>
    public async Task<Result> ValidateRouteAsync(
        Guid sourceDepartmentId,
        Guid destinationDepartmentId,
        CancellationToken cancellationToken)
    {
        if (sourceDepartmentId == destinationDepartmentId)
            return Result.Success();

        var setting = await _settingRepository.GetSingletonAsync(cancellationToken);
        if (setting is null || !setting.RequireCentralDiwanRouting)
            return Result.Success();

        if (setting.CentralDiwanDepartmentId is not { } centralDiwanDepartmentId ||
            centralDiwanDepartmentId == Guid.Empty)
        {
            return Result.Failure(DomainErrors.Movements.CentralDiwanNotConfigured);
        }

        if (sourceDepartmentId == centralDiwanDepartmentId ||
            destinationDepartmentId == centralDiwanDepartmentId)
        {
            return Result.Success();
        }

        return Result.Failure(DomainErrors.Movements.CentralDiwanRoutingRequired);
    }
}
