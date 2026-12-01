using InstitutionalDiwan.Domain.Common;
using InstitutionalDiwan.Domain.Entities.Archiving;
using InstitutionalDiwan.Domain.Entities.Attachments;
using InstitutionalDiwan.Domain.Entities.Audit;
using InstitutionalDiwan.Domain.Entities.Correspondence;
using InstitutionalDiwan.Domain.Entities.Decisions;
using InstitutionalDiwan.Domain.Entities.Identity;
using InstitutionalDiwan.Domain.Entities.Movements;
using InstitutionalDiwan.Domain.Entities.Notifications;
using InstitutionalDiwan.Domain.Entities.Numbering;
using InstitutionalDiwan.Domain.Entities.Organization;
using InstitutionalDiwan.Domain.Entities.Relations;
using Microsoft.EntityFrameworkCore;

namespace InstitutionalDiwan.Infrastructure.Persistence;

public sealed class DiwanDbContext : DbContext, IUnitOfWork
{
    private readonly IClock? _clock;

    public DiwanDbContext(DbContextOptions<DiwanDbContext> options, IClock? clock = null)
        : base(options) => _clock = clock;

    /// <inheritdoc />
    public DateTime UtcNow => _clock?.UtcNow ?? DateTime.UtcNow;

    // Module 01: Organization
    public DbSet<Department> Departments => Set<Department>();
    public DbSet<DepartmentType> DepartmentTypes => Set<DepartmentType>();
    public DbSet<NumberingMode> NumberingModes => Set<NumberingMode>();
    public DbSet<InstitutionSetting> InstitutionSettings => Set<InstitutionSetting>();
    public DbSet<InstitutionLogo> InstitutionLogos => Set<InstitutionLogo>();

    // Module 02: Identity & Access
    public DbSet<User> Users => Set<User>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<EmployeeTransfer> EmployeeTransfers => Set<EmployeeTransfer>();
    public DbSet<EmployeeLeave> EmployeeLeaves => Set<EmployeeLeave>();
    public DbSet<UserDepartmentAssignment> UserDepartmentAssignments => Set<UserDepartmentAssignment>();
    public DbSet<DocumentAccessGrant> DocumentAccessGrants => Set<DocumentAccessGrant>();
    public DbSet<UserScopeType> UserScopeTypes => Set<UserScopeType>();
    public DbSet<AssignmentType> AssignmentTypes => Set<AssignmentType>();
    public DbSet<AccessLevel> AccessLevels => Set<AccessLevel>();
    public DbSet<LeaveType> LeaveTypes => Set<LeaveType>();
    public DbSet<JobTitle> JobTitles => Set<JobTitle>();
    public DbSet<ContractType> ContractTypes => Set<ContractType>();

    // Module 03: Correspondence
    public DbSet<Document> Documents => Set<Document>();
    public DbSet<DocumentType> DocumentTypes => Set<DocumentType>();
    public DbSet<DocumentStatusType> DocumentStatusTypes => Set<DocumentStatusType>();
    public DbSet<DocumentDirection> DocumentDirections => Set<DocumentDirection>();
    public DbSet<DocumentConfidentialityLevel> DocumentConfidentialityLevels => Set<DocumentConfidentialityLevel>();
    public DbSet<DocumentPriorityLevel> DocumentPriorityLevels => Set<DocumentPriorityLevel>();
    public DbSet<DocumentParticipant> DocumentParticipants => Set<DocumentParticipant>();
    public DbSet<DocumentStatusHistory> DocumentStatusHistories => Set<DocumentStatusHistory>();
    public DbSet<DocumentField> DocumentFields => Set<DocumentField>();
    public DbSet<DocumentTypeSchemaVersion> DocumentTypeSchemaVersions => Set<DocumentTypeSchemaVersion>();
    public DbSet<DocumentTypeSchemaVersionField> DocumentTypeSchemaVersionFields => Set<DocumentTypeSchemaVersionField>();
    public DbSet<InstitutionalDiwan.Domain.Entities.Diagnostics.SystemError> SystemErrors => Set<InstitutionalDiwan.Domain.Entities.Diagnostics.SystemError>();
    public DbSet<InstitutionalDiwan.Domain.Entities.Ui.UiLabelOverride> UiLabelOverrides => Set<InstitutionalDiwan.Domain.Entities.Ui.UiLabelOverride>();
    public DbSet<DocumentFieldValue> DocumentFieldValues => Set<DocumentFieldValue>();
    public DbSet<ExternalOrganization> ExternalOrganizations => Set<ExternalOrganization>();
    public DbSet<ParticipantRole> ParticipantRoles => Set<ParticipantRole>();
    public DbSet<ParticipantTargetType> ParticipantTargetTypes => Set<ParticipantTargetType>();
    public DbSet<OrganizationType> OrganizationTypes => Set<OrganizationType>();

    // People named on documents
    public DbSet<InstitutionalDiwan.Domain.Entities.Persons.Person> Persons => Set<InstitutionalDiwan.Domain.Entities.Persons.Person>();
    public DbSet<DocumentPerson> DocumentPersons => Set<DocumentPerson>();
    public DbSet<InstitutionalDiwan.Domain.Entities.Persons.DocumentPersonRole> DocumentPersonRoles => Set<InstitutionalDiwan.Domain.Entities.Persons.DocumentPersonRole>();
    public DbSet<InstitutionalDiwan.Domain.Entities.Persons.Gender> Genders => Set<InstitutionalDiwan.Domain.Entities.Persons.Gender>();
    public DbSet<InstitutionalDiwan.Domain.Entities.Persons.Nationality> Nationalities => Set<InstitutionalDiwan.Domain.Entities.Persons.Nationality>();

    // Module 04: Official Numbering
    public DbSet<DocumentNumber> DocumentNumbers => Set<DocumentNumber>();
    public DbSet<NumberingRegistry> NumberingRegistries => Set<NumberingRegistry>();
    public DbSet<NumberingCounter> NumberingCounters => Set<NumberingCounter>();
    public DbSet<DocumentNumberHistory> DocumentNumberHistories => Set<DocumentNumberHistory>();
    public DbSet<DocumentRegistryVisit> DocumentRegistryVisits => Set<DocumentRegistryVisit>();
    public DbSet<DepartmentRecordValue> DepartmentRecordValues => Set<DepartmentRecordValue>();
    public DbSet<DocumentNumberStatus> DocumentNumberStatuses => Set<DocumentNumberStatus>();
    public DbSet<DocumentNumberEventType> DocumentNumberEventTypes => Set<DocumentNumberEventType>();
    public DbSet<DocumentNumberScope> DocumentNumberScopes => Set<DocumentNumberScope>();
    public DbSet<NumberingResetPolicy> NumberingResetPolicies => Set<NumberingResetPolicy>();

    // Module 05: Movements
    public DbSet<DocumentMovement> DocumentMovements => Set<DocumentMovement>();
    public DbSet<DocumentMovementStep> DocumentMovementSteps => Set<DocumentMovementStep>();
    public DbSet<DocumentMovementEvent> DocumentMovementEvents => Set<DocumentMovementEvent>();
    public DbSet<MovementType> MovementTypes => Set<MovementType>();
    public DbSet<MovementStatus> MovementStatuses => Set<MovementStatus>();
    public DbSet<MovementStepStatus> MovementStepStatuses => Set<MovementStepStatus>();
    public DbSet<MovementEventType> MovementEventTypes => Set<MovementEventType>();

    // Module 06: Attachments
    public DbSet<DocumentFile> DocumentFiles => Set<DocumentFile>();
    public DbSet<DocumentFileVersion> DocumentFileVersions => Set<DocumentFileVersion>();
    public DbSet<DocumentFileType> DocumentFileTypes => Set<DocumentFileType>();
    public DbSet<FileStorageProvider> FileStorageProviders => Set<FileStorageProvider>();
    public DbSet<StorageProviderType> StorageProviderTypes => Set<StorageProviderType>();

    // Module 07: Archiving
    public DbSet<DocumentArchiveEvent> DocumentArchiveEvents => Set<DocumentArchiveEvent>();
    public DbSet<SavedSearch> SavedSearches => Set<SavedSearch>();
    public DbSet<ArchiveEventType> ArchiveEventTypes => Set<ArchiveEventType>();
    public DbSet<ArchiveLocation> ArchiveLocations => Set<ArchiveLocation>();

    // Decisions
    public DbSet<DecisionType> DecisionTypes => Set<DecisionType>();
    public DbSet<DecisionTypeDocumentType> DecisionTypeDocumentTypes => Set<DecisionTypeDocumentType>();
    public DbSet<DocumentDecision> DocumentDecisions => Set<DocumentDecision>();
    public DbSet<DecisionAppeal> DecisionAppeals => Set<DecisionAppeal>();

    // Module 08: Relations
    public DbSet<DocumentRelation> DocumentRelations => Set<DocumentRelation>();
    public DbSet<DocumentRelationType> DocumentRelationTypes => Set<DocumentRelationType>();
    public DbSet<RelationActionType> RelationActionTypes => Set<RelationActionType>();
    public DbSet<DocumentRelationEvent> DocumentRelationEvents => Set<DocumentRelationEvent>();

    // Module 09: Audit
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<AuditActionType> AuditActionTypes => Set<AuditActionType>();
    public DbSet<AuditEntityType> AuditEntityTypes => Set<AuditEntityType>();
    public DbSet<AuditCheckpoint> AuditCheckpoints => Set<AuditCheckpoint>();
    public DbSet<AuditIntegrityCheck> AuditIntegrityChecks => Set<AuditIntegrityCheck>();

    // Module 10: Notifications
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<NotificationRecipient> NotificationRecipients => Set<NotificationRecipient>();
    public DbSet<NotificationOutbox> NotificationOutboxes => Set<NotificationOutbox>();
    public DbSet<NotificationType> NotificationTypes => Set<NotificationType>();
    public DbSet<NotificationPriority> NotificationPriorities => Set<NotificationPriority>();
    public DbSet<NotificationChannel> NotificationChannels => Set<NotificationChannel>();
    public DbSet<NotificationOutboxStatus> NotificationOutboxStatuses => Set<NotificationOutboxStatus>();

    // Module 11: Drive
    public DbSet<InstitutionalDiwan.Domain.Entities.Drive.DriveSpace> DriveSpaces => Set<InstitutionalDiwan.Domain.Entities.Drive.DriveSpace>();
    public DbSet<InstitutionalDiwan.Domain.Entities.Drive.DriveItem> DriveItems => Set<InstitutionalDiwan.Domain.Entities.Drive.DriveItem>();
    public DbSet<InstitutionalDiwan.Domain.Entities.Drive.DriveFileVersion> DriveFileVersions => Set<InstitutionalDiwan.Domain.Entities.Drive.DriveFileVersion>();
    public DbSet<InstitutionalDiwan.Domain.Entities.Drive.DrivePermission> DrivePermissions => Set<InstitutionalDiwan.Domain.Entities.Drive.DrivePermission>();
    public DbSet<InstitutionalDiwan.Domain.Entities.Drive.DriveDeletionRequest> DriveDeletionRequests => Set<InstitutionalDiwan.Domain.Entities.Drive.DriveDeletionRequest>();
    public DbSet<InstitutionalDiwan.Domain.Entities.Drive.DriveEditSession> DriveEditSessions => Set<InstitutionalDiwan.Domain.Entities.Drive.DriveEditSession>();
    public DbSet<InstitutionalDiwan.Domain.Entities.Drive.DriveStar> DriveStars => Set<InstitutionalDiwan.Domain.Entities.Drive.DriveStar>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(DiwanDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        // Design-time fallback for EF CLI tools that construct the context without configured
        // options, so migrations target SQL Server. Skipped when options are already configured
        // (dependency injection at runtime, or alternative providers such as SQLite in tests).
        if (!optionsBuilder.IsConfigured)
        {
            optionsBuilder.UseSqlServer("Server=(localdb)\\MSSQLLocalDB;Database=InstitutionalDiwan;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True");
        }

        base.OnConfiguring(optionsBuilder);
    }

}
