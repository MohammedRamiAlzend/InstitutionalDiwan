using InstitutionalDiwan.Application.Abstractions.Persistence;
using InstitutionalDiwan.Application.Features.SystemTransfer;
using InstitutionalDiwan.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace InstitutionalDiwan.Infrastructure.Persistence;

/// <summary>
/// Counts the business rows of one installation with EF Core. It counts exactly the blocking tables of
/// <see cref="InitialStateCatalog"/> (a test asserts the two lists agree, so a new <c>DbSet</c> cannot
/// escape the guard silently) and never counts the seeded, reference or audit rows.
/// </summary>
public sealed class InstallationStateReader : IInstallationStateReader
{
    private static readonly IReadOnlyDictionary<string, Func<DiwanDbContext, CancellationToken, Task<int>>>
        Counters = new Dictionary<string, Func<DiwanDbContext, CancellationToken, Task<int>>>(StringComparer.Ordinal)
        {
            [InitialStateCatalog.Users] = (db, cancellationToken) =>
                db.Users.CountAsync(
                    user => user.Username != SeedAccount.SuperAdminUsername, cancellationToken),
            [InitialStateCatalog.Employees] = (db, cancellationToken) =>
                db.Employees.CountAsync(cancellationToken),
            [InitialStateCatalog.EmployeeTransfers] = (db, cancellationToken) =>
                db.EmployeeTransfers.CountAsync(cancellationToken),
            [InitialStateCatalog.EmployeeLeaves] = (db, cancellationToken) =>
                db.EmployeeLeaves.CountAsync(cancellationToken),
            [InitialStateCatalog.Departments] = (db, cancellationToken) =>
                db.Departments.CountAsync(
                    department => department.Code != SettingsPackageFormat.CentralDiwanCode, cancellationToken),
            [InitialStateCatalog.DocumentAccessGrants] = (db, cancellationToken) =>
                db.DocumentAccessGrants.CountAsync(cancellationToken),
            [InitialStateCatalog.Documents] = (db, cancellationToken) =>
                db.Documents.CountAsync(cancellationToken),
            [InitialStateCatalog.DocumentParticipants] = (db, cancellationToken) =>
                db.DocumentParticipants.CountAsync(cancellationToken),
            [InitialStateCatalog.DocumentStatusHistories] = (db, cancellationToken) =>
                db.DocumentStatusHistories.CountAsync(cancellationToken),
            [InitialStateCatalog.DocumentFields] = (db, cancellationToken) =>
                db.DocumentFields.CountAsync(cancellationToken),
            [InitialStateCatalog.DocumentTypeSchemaVersions] = (db, cancellationToken) =>
                db.DocumentTypeSchemaVersions.CountAsync(cancellationToken),
            [InitialStateCatalog.DocumentTypeSchemaVersionFields] = (db, cancellationToken) =>
                db.DocumentTypeSchemaVersionFields.CountAsync(cancellationToken),
            [InitialStateCatalog.DocumentFieldValues] = (db, cancellationToken) =>
                db.DocumentFieldValues.CountAsync(cancellationToken),
            [InitialStateCatalog.SystemErrors] = (db, cancellationToken) =>
                db.SystemErrors.CountAsync(cancellationToken),
            [InitialStateCatalog.UiLabelOverrides] = (db, cancellationToken) =>
                db.UiLabelOverrides.CountAsync(cancellationToken),
            [InitialStateCatalog.ExternalOrganizations] = (db, cancellationToken) =>
                db.ExternalOrganizations.CountAsync(cancellationToken),
            [InitialStateCatalog.Persons] = (db, cancellationToken) =>
                db.Persons.CountAsync(cancellationToken),
            [InitialStateCatalog.DocumentPersons] = (db, cancellationToken) =>
                db.DocumentPersons.CountAsync(cancellationToken),
            [InitialStateCatalog.DocumentNumbers] = (db, cancellationToken) =>
                db.DocumentNumbers.CountAsync(cancellationToken),
            [InitialStateCatalog.NumberingRegistries] = (db, cancellationToken) =>
                db.NumberingRegistries.CountAsync(cancellationToken),
            [InitialStateCatalog.NumberingCounters] = (db, cancellationToken) =>
                db.NumberingCounters.CountAsync(cancellationToken),
            [InitialStateCatalog.DocumentNumberHistories] = (db, cancellationToken) =>
                db.DocumentNumberHistories.CountAsync(cancellationToken),
            [InitialStateCatalog.DocumentRegistryVisits] = (db, cancellationToken) =>
                db.DocumentRegistryVisits.CountAsync(cancellationToken),
            [InitialStateCatalog.DepartmentRecordValues] = (db, cancellationToken) =>
                db.DepartmentRecordValues.CountAsync(cancellationToken),
            [InitialStateCatalog.DocumentMovements] = (db, cancellationToken) =>
                db.DocumentMovements.CountAsync(cancellationToken),
            [InitialStateCatalog.DocumentMovementSteps] = (db, cancellationToken) =>
                db.DocumentMovementSteps.CountAsync(cancellationToken),
            [InitialStateCatalog.DocumentMovementEvents] = (db, cancellationToken) =>
                db.DocumentMovementEvents.CountAsync(cancellationToken),
            [InitialStateCatalog.DocumentFiles] = (db, cancellationToken) =>
                db.DocumentFiles.CountAsync(cancellationToken),
            [InitialStateCatalog.DocumentFileVersions] = (db, cancellationToken) =>
                db.DocumentFileVersions.CountAsync(cancellationToken),
            [InitialStateCatalog.DocumentArchiveEvents] = (db, cancellationToken) =>
                db.DocumentArchiveEvents.CountAsync(cancellationToken),
            [InitialStateCatalog.SavedSearches] = (db, cancellationToken) =>
                db.SavedSearches.CountAsync(cancellationToken),
            [InitialStateCatalog.DocumentDecisions] = (db, cancellationToken) =>
                db.DocumentDecisions.CountAsync(cancellationToken),
            [InitialStateCatalog.DecisionAppeals] = (db, cancellationToken) =>
                db.DecisionAppeals.CountAsync(cancellationToken),
            [InitialStateCatalog.DocumentRelations] = (db, cancellationToken) =>
                db.DocumentRelations.CountAsync(cancellationToken),
            [InitialStateCatalog.DocumentRelationEvents] = (db, cancellationToken) =>
                db.DocumentRelationEvents.CountAsync(cancellationToken),
            [InitialStateCatalog.Notifications] = (db, cancellationToken) =>
                db.Notifications.CountAsync(cancellationToken),
            [InitialStateCatalog.NotificationRecipients] = (db, cancellationToken) =>
                db.NotificationRecipients.CountAsync(cancellationToken),
            [InitialStateCatalog.NotificationOutboxes] = (db, cancellationToken) =>
                db.NotificationOutboxes.CountAsync(cancellationToken),
            [InitialStateCatalog.DriveSpaces] = (db, cancellationToken) =>
                db.DriveSpaces.CountAsync(cancellationToken),
            [InitialStateCatalog.DriveItems] = (db, cancellationToken) =>
                db.DriveItems.CountAsync(cancellationToken),
            [InitialStateCatalog.DriveFileVersions] = (db, cancellationToken) =>
                db.DriveFileVersions.CountAsync(cancellationToken),
            [InitialStateCatalog.DrivePermissions] = (db, cancellationToken) =>
                db.DrivePermissions.CountAsync(cancellationToken),
            [InitialStateCatalog.DriveDeletionRequests] = (db, cancellationToken) =>
                db.DriveDeletionRequests.CountAsync(cancellationToken),
            [InitialStateCatalog.DriveEditSessions] = (db, cancellationToken) =>
                db.DriveEditSessions.CountAsync(cancellationToken),
            [InitialStateCatalog.DriveStars] = (db, cancellationToken) =>
                db.DriveStars.CountAsync(cancellationToken),
        };

    private readonly DiwanDbContext _context;

    public InstallationStateReader(DiwanDbContext context) => _context = context;

    /// <summary>The blocking tables this reader can count; the classification test pins it.</summary>
    public static IReadOnlyCollection<string> CountedTables => Counters.Keys.ToList();

    public async Task<InstallationStateSnapshot> ReadAsync(CancellationToken cancellationToken = default)
    {
        var counts = new List<InstallationStateCount>(Counters.Count);
        foreach (var table in InitialStateCatalog.BusinessTables.Keys)
        {
            if (!Counters.TryGetValue(table, out var counter))
            {
                throw new InvalidOperationException(
                    $"The initial-state catalog names the table '{table}' but no counter reads it.");
            }

            counts.Add(new InstallationStateCount(table, await counter(_context, cancellationToken)));
        }

        return new InstallationStateSnapshot(counts);
    }
}
