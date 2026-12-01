using InstitutionalDiwan.Domain.Common;
using InstitutionalDiwan.Domain.Errors;

namespace InstitutionalDiwan.Application.Features.SystemTransfer;

/// <summary>
/// Every table of the persistence model, classified once: a table is either seeded/derived data that
/// never blocks an import, or business data that must still be empty for the import to run. The
/// classification is the single source of truth for the initial-state guard — the reader counts this
/// list and a test fails when a new <c>DbSet</c> appears here unclassified.
/// </summary>
public static class InitialStateCatalog
{
    // Organization
    public const string Departments = "Departments";
    public const string DepartmentTypes = "DepartmentTypes";
    public const string NumberingModes = "NumberingModes";
    public const string InstitutionSettings = "InstitutionSettings";
    public const string InstitutionLogos = "InstitutionLogos";

    // Identity
    public const string Users = "Users";
    public const string Roles = "Roles";
    public const string PermissionsTable = "Permissions";
    public const string UserRoles = "UserRoles";
    public const string RolePermissions = "RolePermissions";
    public const string Employees = "Employees";
    public const string EmployeeTransfers = "EmployeeTransfers";
    public const string EmployeeLeaves = "EmployeeLeaves";
    public const string UserDepartmentAssignments = "UserDepartmentAssignments";
    public const string DocumentAccessGrants = "DocumentAccessGrants";
    public const string UserScopeTypes = "UserScopeTypes";
    public const string AssignmentTypes = "AssignmentTypes";
    public const string AccessLevels = "AccessLevels";
    public const string JobTitles = "JobTitles";
    public const string ContractTypes = "ContractTypes";
    public const string LeaveTypes = "LeaveTypes";

    // Correspondence
    public const string Documents = "Documents";
    public const string DocumentTypes = "DocumentTypes";
    public const string DocumentStatusTypes = "DocumentStatusTypes";
    public const string DocumentDirections = "DocumentDirections";
    public const string DocumentConfidentialityLevels = "DocumentConfidentialityLevels";
    public const string DocumentPriorityLevels = "DocumentPriorityLevels";
    public const string DocumentParticipants = "DocumentParticipants";
    public const string DocumentStatusHistories = "DocumentStatusHistories";
    public const string DocumentFields = "DocumentFields";
    public const string DocumentTypeSchemaVersions = "DocumentTypeSchemaVersions";
    public const string DocumentTypeSchemaVersionFields = "DocumentTypeSchemaVersionFields";
    public const string SystemErrors = "SystemErrors";
    public const string UiLabelOverrides = "UiLabelOverrides";
    public const string DocumentFieldValues = "DocumentFieldValues";
    public const string ExternalOrganizations = "ExternalOrganizations";
    public const string ParticipantRoles = "ParticipantRoles";
    public const string ParticipantTargetTypes = "ParticipantTargetTypes";
    public const string OrganizationTypes = "OrganizationTypes";

    // Persons
    public const string Persons = "Persons";
    public const string DocumentPersons = "DocumentPersons";
    public const string DocumentPersonRoles = "DocumentPersonRoles";
    public const string Genders = "Genders";
    public const string Nationalities = "Nationalities";

    // Numbering
    public const string DocumentNumbers = "DocumentNumbers";
    public const string NumberingRegistries = "NumberingRegistries";
    public const string NumberingCounters = "NumberingCounters";
    public const string DocumentNumberHistories = "DocumentNumberHistories";
    public const string DocumentRegistryVisits = "DocumentRegistryVisits";
    public const string DepartmentRecordValues = "DepartmentRecordValues";
    public const string DocumentNumberStatuses = "DocumentNumberStatuses";
    public const string DocumentNumberEventTypes = "DocumentNumberEventTypes";
    public const string DocumentNumberScopes = "DocumentNumberScopes";
    public const string NumberingResetPolicies = "NumberingResetPolicies";

    // Movements
    public const string DocumentMovements = "DocumentMovements";
    public const string DocumentMovementSteps = "DocumentMovementSteps";
    public const string DocumentMovementEvents = "DocumentMovementEvents";
    public const string MovementTypes = "MovementTypes";
    public const string MovementStatuses = "MovementStatuses";
    public const string MovementStepStatuses = "MovementStepStatuses";
    public const string MovementEventTypes = "MovementEventTypes";

    // Attachments
    public const string DocumentFiles = "DocumentFiles";
    public const string DocumentFileVersions = "DocumentFileVersions";
    public const string DocumentFileTypes = "DocumentFileTypes";
    public const string FileStorageProviders = "FileStorageProviders";
    public const string StorageProviderTypes = "StorageProviderTypes";

    // Archiving
    public const string DocumentArchiveEvents = "DocumentArchiveEvents";
    public const string SavedSearches = "SavedSearches";
    public const string ArchiveEventTypes = "ArchiveEventTypes";
    public const string ArchiveLocations = "ArchiveLocations";

    // Decisions
    public const string DecisionTypes = "DecisionTypes";
    public const string DecisionTypeDocumentTypes = "DecisionTypeDocumentTypes";
    public const string DocumentDecisions = "DocumentDecisions";
    public const string DecisionAppeals = "DecisionAppeals";

    // Relations
    public const string DocumentRelations = "DocumentRelations";
    public const string DocumentRelationTypes = "DocumentRelationTypes";
    public const string RelationActionTypes = "RelationActionTypes";
    public const string DocumentRelationEvents = "DocumentRelationEvents";

    // Audit
    public const string AuditLogs = "AuditLogs";
    public const string AuditActionTypes = "AuditActionTypes";
    public const string AuditEntityTypes = "AuditEntityTypes";
    public const string AuditCheckpoints = "AuditCheckpoints";
    public const string AuditIntegrityChecks = "AuditIntegrityChecks";

    // Notifications
    public const string Notifications = "Notifications";
    public const string NotificationRecipients = "NotificationRecipients";
    public const string NotificationOutboxes = "NotificationOutboxes";
    public const string NotificationTypes = "NotificationTypes";
    public const string NotificationPriorities = "NotificationPriorities";
    public const string NotificationChannels = "NotificationChannels";
    public const string NotificationOutboxStatuses = "NotificationOutboxStatuses";

    // Drive
    public const string DriveSpaces = "DriveSpaces";
    public const string DriveItems = "DriveItems";
    public const string DriveFileVersions = "DriveFileVersions";
    public const string DrivePermissions = "DrivePermissions";
    public const string DriveDeletionRequests = "DriveDeletionRequests";
    public const string DriveEditSessions = "DriveEditSessions";
    public const string DriveStars = "DriveStars";

    /// <summary>
    /// Tables holding rows a used installation owns: one row of any of them means the installation
    /// was already operated and must not receive a package. The value is the English reason a
    /// blocker shows in the preview.
    /// </summary>
    public static readonly IReadOnlyDictionary<string, string> BusinessTables =
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            [Users] = "Accounts other than the seeded superadmin exist.",
            [Employees] = "Employees exist.",
            [EmployeeTransfers] = "Employee department transfers exist.",
            [EmployeeLeaves] = "Employee leaves exist.",
            [Departments] = "Departments other than the seeded CENTRAL_DIWAN exist.",
            [DocumentAccessGrants] = "Document access grants exist.",
            [Documents] = "Documents exist.",
            [DocumentParticipants] = "Documents have participants.",
            [DocumentStatusHistories] = "Documents have a status history.",
            [DocumentFields] = "Dynamic document-field forms exist.",
            [DocumentTypeSchemaVersions] = "Dynamic field-form versions exist.",
            [DocumentTypeSchemaVersionFields] = "Dynamic field-form versions have fields.",
            [DocumentFieldValues] = "Values are stored in dynamic fields.",
            [SystemErrors] = "The installation has captured system errors.",
            [UiLabelOverrides] = "UI labels were replaced.",
            [ExternalOrganizations] = "External organizations exist.",
            [Persons] = "Persons are registered.",
            [DocumentPersons] = "Documents name persons.",
            [DocumentNumbers] = "Official or department numbers exist.",
            [NumberingRegistries] = "Numbering registers exist.",
            [NumberingCounters] = "Numbering counters exist.",
            [DocumentNumberHistories] = "Number history exists.",
            [DocumentRegistryVisits] = "Department record visits exist.",
            [DepartmentRecordValues] = "Department record values exist.",
            [DocumentMovements] = "Document movements exist.",
            [DocumentMovementSteps] = "Movements have steps.",
            [DocumentMovementEvents] = "Movements have events.",
            [DocumentFiles] = "Attachments exist.",
            [DocumentFileVersions] = "Attachments have versions.",
            [DocumentArchiveEvents] = "Archive events exist.",
            [SavedSearches] = "Saved searches exist.",
            [DocumentDecisions] = "Decisions exist.",
            [DecisionAppeals] = "Appeals exist.",
            [DocumentRelations] = "Document relations exist.",
            [DocumentRelationEvents] = "Document relation events exist.",
            [Notifications] = "Notifications exist.",
            [NotificationRecipients] = "Notifications have recipients.",
            [NotificationOutboxes] = "The notification outbox has rows.",
            [DriveSpaces] = "Drive spaces exist.",
            [DriveItems] = "Drive folders or files exist.",
            [DriveFileVersions] = "Drive files have versions.",
            [DrivePermissions] = "Drive permissions were granted.",
            [DriveDeletionRequests] = "Drive deletion requests exist.",
            [DriveEditSessions] = "Drive edit sessions exist.",
            [DriveStars] = "Drive stars exist.",
        };

    /// <summary>
    /// Seeded, reference or derived rows. They are present in every installation (or are children of
    /// things that are counted) and therefore never prevent an import; the audit chain is deliberately
    /// here because the import request itself writes audit rows.
    /// </summary>
    public static readonly IReadOnlyCollection<string> SeedTables = new[]
    {
        DepartmentTypes, NumberingModes, InstitutionSettings, InstitutionLogos,
        Roles, PermissionsTable, UserRoles, RolePermissions, UserDepartmentAssignments,
        UserScopeTypes, AssignmentTypes, AccessLevels, JobTitles, ContractTypes, LeaveTypes,
        DocumentTypes, DocumentStatusTypes, DocumentDirections, DocumentConfidentialityLevels,
        DocumentPriorityLevels, ParticipantRoles, ParticipantTargetTypes, OrganizationTypes,
        DocumentPersonRoles, Genders, Nationalities,
        DocumentNumberStatuses, DocumentNumberEventTypes, DocumentNumberScopes, NumberingResetPolicies,
        MovementTypes, MovementStatuses, MovementStepStatuses, MovementEventTypes,
        DocumentFileTypes, FileStorageProviders, StorageProviderTypes,
        ArchiveEventTypes, ArchiveLocations,
        DecisionTypes, DecisionTypeDocumentTypes,
        DocumentRelationTypes, RelationActionTypes,
        AuditLogs, AuditActionTypes, AuditEntityTypes, AuditCheckpoints, AuditIntegrityChecks,
        NotificationTypes, NotificationPriorities, NotificationChannels, NotificationOutboxStatuses,
    };

    /// <summary>Every table the guard knows, seeded and blocking together.</summary>
    public static IEnumerable<string> AllTables => BusinessTables.Keys.Concat(SeedTables);

    /// <summary>True when the table is counted and blocks an import while it holds rows.</summary>
    public static bool IsBlocking(string table) => BusinessTables.ContainsKey(table);

    /// <summary>True when the table belongs to either side of the classification.</summary>
    public static bool IsClassified(string table) =>
        BusinessTables.ContainsKey(table) ||
        SeedTables.Contains(table, StringComparer.Ordinal);

    /// <summary>The English reason shown beside a blocking table; empty for a seeded table.</summary>
    public static string Describe(string table) =>
        BusinessTables.TryGetValue(table, out var description) ? description : string.Empty;
}

/// <summary>How many offending rows one classified table holds.</summary>
public sealed record InstallationStateCount(string Table, int Count);

/// <summary>The counts a target installation reports, as read by <c>IInstallationStateReader</c>.</summary>
public sealed record InstallationStateSnapshot(IReadOnlyList<InstallationStateCount> Counts)
{
    public static InstallationStateSnapshot Empty { get; } = new(Array.Empty<InstallationStateCount>());

    /// <summary>A snapshot built from explicit pairs, for callers that already know the counts.</summary>
    public static InstallationStateSnapshot From(params (string Table, int Count)[] counts) =>
        new(counts.Select(count => new InstallationStateCount(count.Table, count.Count)).ToList());
}

/// <summary>One reason the target cannot receive a package, with its offending row count.</summary>
public sealed record InitialStateBlocker(string Table, string Description, int Count);

/// <summary>Whether the target is still in its initial state, and what prevents it if not.</summary>
public sealed record InitialStateAssessment(bool IsInitial, IReadOnlyList<InitialStateBlocker> Blockers)
{
    /// <summary>True when an import may proceed; the preview reports it instead of failing.</summary>
    public bool CanApply => IsInitial;

    /// <summary>The import's own refusal, with the one code the API answers when applying without a preview.</summary>
    public Result EnsureInitial() =>
        IsInitial ? Result.Success() : Result.Failure(DomainErrors.SystemTransfer.TargetNotEmpty);
}

/// <summary>Turns the target's row counts into the background list an operator reads before importing.</summary>
public static class InitialStateInspector
{
    /// <summary>
    /// Reports every blocking table that holds rows. Seeded tables and an unmapped table never block;
    /// a table that is not classified at all is a programming error caught by the classification test.
    /// </summary>
    public static InitialStateAssessment Inspect(InstallationStateSnapshot snapshot)
    {
        var blockers = snapshot.Counts
            .Where(count => count.Count > 0 && InitialStateCatalog.IsBlocking(count.Table))
            .OrderBy(count => count.Table, StringComparer.Ordinal)
            .Select(count => new InitialStateBlocker(
                count.Table,
                InitialStateCatalog.Describe(count.Table),
                count.Count))
            .ToList();

        return new InitialStateAssessment(blockers.Count == 0, blockers);
    }
}
