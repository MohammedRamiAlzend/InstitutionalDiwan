# InstitutionalDiwan.Infrastructure — Infrastructure & Persistence Layer

> **Status:** Partially implemented — `Persistence/` (`DiwanDbContext` + 10 EF configuration files +
> 19 of 21 repositories + the settings-import state reader + migrations + ordered seeders), `Authentication/` (PBKDF2 hasher, JWT provider,
> `UserContext`), `Authorization/` (department scope + document access evaluators), `Storage/` (local
> file storage + magic-byte validation), `Persistence/Interceptors/` (tamper-evident audit chain),
> `Time/` (`IDateTimeProvider`), and the two audit `BackgroundJobs/` are live; the transactional outbox
> and notification jobs are still to come.

## Purpose

Implements all external concerns defined by interfaces in the Domain and Application layers:
database persistence (EF Core SQL Server), authentication, authorization, outbox processing,
background jobs, and the clock.

All code uses the `InstitutionalDiwan.*` namespaces — the legacy `NewDiwan.*` prefix and the old
`NewDiwanDbContext` name are gone; the context is `InstitutionalDiwan.Infrastructure.Persistence.DiwanDbContext`.

## Subfolders

| Folder | Responsibility | Code status |
| --- | --- | --- |
| [`Persistence/`](Persistence/README.md) | `DiwanDbContext`, `Configurations/`, `Repositories/`, `Interceptors/`, `Migrations/`, `Seed/` | ⚠️ `DbContext` + 11 configuration files + 20 repositories + 2 migrations + ordered seeders |
| [`Authentication/`](Authentication/README.md) | JWT token generation, password hashing, HTTP `UserContext` | ✅ `PasswordHasher` + `JwtProvider` + `UserContext` implemented |
| [`Context/`](Context/README.md) | Ambient request metadata (`IRequestContext`) | ✅ `HttpRequestContext` implemented |
| [`Authorization/`](Authorization/README.md) | Permission-based RBAC + organizational scope and document-access evaluators | ✅ `DepartmentScopeEvaluator` + `DocumentAccessEvaluator` implemented |
| [`Exports/`](Exports/README.md) | Excel files of displayed tables | ✅ `TableExcelWriter` implemented |
| [`Storage/`](Storage/README.md) | Local binary file storage, streamed SHA-256, magic-byte validation, and Module 11 S3 object storage | ✅ `LocalFileStorageService` + `FileSignatureValidator` + `S3DriveStorageService` (SeaweedFS) + `DrivePurgeService` |
| [`OnlyOffice/`](OnlyOffice/README.md) | Module 11 in-site editing: HS256 editor-config/callback tokens + save-callback downloader | ✅ `OnlyOfficeTokenService` + `DriveCallbackDownloader` + `DriveOnlyOfficeOptions` (needs `Drive:OnlyOffice` config to run live); Windows install, secret location and deployment checklist in the folder README |
| [`Outbox/`](Outbox/README.md) | Transactional outbox processor and domain-event dispatcher | ❌ Empty |
| [`BackgroundJobs/`](BackgroundJobs/README.md) | Scheduled integrity checks, audit checkpoints, SLA escalations | 🟡 `AuditChainIntegrityVerificationJob` + `DailyAuditCheckpointJob` implemented; outbox/SLA jobs pending |
| [`Time/`](Time/README.md) | System clock implementation | ✅ `DateTimeProvider` (UTC storage + `Asia/Damascus` conversion) |

## Persistence at a glance

`DiwanDbContext : DbContext, IUnitOfWork` exposes **66 `DbSet`s** grouped by module (including the
reference/lookup tables) and applies all `IEntityTypeConfiguration<T>` classes via
`ApplyConfigurationsFromAssembly`. Each aggregate's `Id` alias and `DomainEvents` are ignored, tables
use `SCREAMING_SNAKE_CASE` names, and timestamps use `datetime2(3)`. `RowVersion`
optimistic-concurrency columns are configured on `DOCUMENTS`, `NUMBERING_COUNTERS`, and
`DOCUMENT_MOVEMENTS`.

The configuration files that currently exist:

```
Persistence/Configurations/
  OrganizationConfigurations.cs   DEPARTMENTS, DEPARTMENT_TYPES, INSTITUTION_SETTINGS, NUMBERING_MODES
  IdentityConfigurations.cs       USERS, ROLES, PERMISSIONS, USER_ROLES, ROLE_PERMISSIONS,
                                  EMPLOYEES, USER_DEPARTMENT_ASSIGNMENTS, DOCUMENT_ACCESS_GRANTS,
                                  USER_SCOPE_TYPES, ASSIGNMENT_TYPES, ACCESS_LEVELS
  CorrespondenceConfigurations.cs DOCUMENTS, DOCUMENT_TYPES, DOCUMENT_STATUS_TYPES, DOCUMENT_DIRECTIONS,
                                  DOCUMENT_CONFIDENTIALITY_LEVELS, DOCUMENT_PRIORITY_LEVELS,
                                  DOCUMENT_PARTICIPANTS, DOCUMENT_STATUS_HISTORY, EXTERNAL_ORGANIZATIONS,
                                  PARTICIPANT_ROLES, PARTICIPANT_TARGET_TYPES, ORGANIZATION_TYPES
  DocumentFieldsConfigurations.cs DOCUMENT_FIELDS, DOCUMENT_TYPE_SCHEMA_VERSIONS,
                                  DOCUMENT_TYPE_SCHEMA_VERSION_FIELDS, DOCUMENT_FIELD_VALUES
  NumberingConfigurations.cs      DOCUMENT_NUMBERS (central + department rows), NUMBERING_REGISTRIES,
                                  NUMBERING_COUNTERS, DOCUMENT_NUMBER_HISTORY, DOCUMENT_NUMBER_STATUSES,
                                  DOCUMENT_NUMBER_EVENT_TYPES, DOCUMENT_NUMBER_SCOPES,
                                  NUMBERING_RESET_POLICIES
  MovementsConfigurations.cs      DOCUMENT_MOVEMENTS, DOCUMENT_MOVEMENT_STEPS, DOCUMENT_MOVEMENT_EVENTS,
                                  MOVEMENT_TYPES, MOVEMENT_STATUSES, MOVEMENT_STEP_STATUSES,
                                  MOVEMENT_EVENT_TYPES
  AttachmentsConfigurations.cs    DOCUMENT_FILES, DOCUMENT_FILE_VERSIONS, DOCUMENT_FILE_TYPES,
                                  FILE_STORAGE_PROVIDERS, STORAGE_PROVIDER_TYPES
  ArchivingConfigurations.cs      DOCUMENT_ARCHIVE_EVENTS, SAVED_SEARCHES, ARCHIVE_EVENT_TYPES,
                                  ARCHIVE_LOCATIONS
  RelationsConfigurations.cs      DOCUMENT_RELATIONS, DOCUMENT_RELATION_TYPES, DOCUMENT_RELATION_EVENTS,
                                  RELATION_ACTION_TYPES
  AuditConfigurations.cs          AUDIT_LOGS (identity + hash chain), AUDIT_CHECKPOINTS,
                                  AUDIT_INTEGRITY_CHECKS, AUDIT_ACTION_TYPES, AUDIT_ENTITY_TYPES
  NotificationsConfigurations.cs  NOTIFICATIONS, NOTIFICATION_RECIPIENTS, NOTIFICATION_OUTBOX,
                                  NOTIFICATION_TYPES, NOTIFICATION_PRIORITIES, NOTIFICATION_CHANNELS,
                                  NOTIFICATION_OUTBOX_STATUSES
```

## Implementation status

| Area | State |
| --- | --- |
| EF Core provider package (`SqlServer`) | ✅ Referenced |
| `DiwanDbContext` | ✅ Written and compiling |
| Entity configurations | ✅ Written for all 68 entities (11 configuration files, incl. `UiConfigurations.cs`) |
| Repositories | 🟡 19 of 21 implemented — `UserRepository`, `RoleRepository`, `PermissionRepository`, `DepartmentRepository`, `DepartmentTypeRepository`, `DocumentRepository`, `DocumentTypeRepository`, `NumberingRegistryRepository`, `DocumentNumberRepository`, `EmployeeRepository`, `DocumentAccessGrantRepository`, `LookupRepository`, `InstitutionSettingRepository`, `ExternalOrganizationRepository`, `DocumentMovementRepository`, `DocumentFileRepository`, `DocumentFileTypeRepository`, `FileStorageProviderRepository`, `AuditLogRepository`, `UiLabelOverrideRepository`; relation and notification repositories pending |
| Seed | ✅ Ordered, environment-aware seeders (36 lookup seeders, `InstitutionSettingSeeder`, `DepartmentSeeder` demo tree, `EmployeeSeeder` demo personnel, `PermissionSeeder`, `RoleSeeder`, `UserSeeder`) |
| Authentication | ✅ `PasswordHasher` (PBKDF2) + `JwtProvider` + `UserContext` (reads `sub`/`dept_id`/`scope_type`/`permission` claims) |
| Migrations | ✅ 2 written (consolidated `InitialCreate` — the full SQL Server schema, regenerated for .NET 11; `AddUiLabelOverrides` — the `UI_LABEL_OVERRIDES` table) |
| Interceptors | ✅ `TamperEvidentAuditInterceptor` (domain events incl. `UserLoggedIn`, generic old/new snapshots, SHA-256 chain, sensitive-field redaction, no writes outside an HTTP request) |
| Authorization | ✅ `DepartmentScopeEvaluator` + `DocumentAccessEvaluator` implementing the Application contracts |
| Storage | ✅ `LocalFileStorageService` + `FileSignatureValidator` |
| BackgroundJobs | 🟡 `AuditChainIntegrityVerificationJob` + `DailyAuditCheckpointJob` (configurable, idempotent) |
| Outbox | ❌ Empty |

## Change Log

| Date | Author | Change |
| --- | --- | --- |
| 2026-11-29 | Buffy | Phase 3 of `plans/institution-settings-transfer.md`: `Persistence/InstallationStateReader` implements `IInstallationStateReader`, counting the classified business tables for the import guard; registered in `DependencyInjection`. |
| 2026-11-22 | Buffy | Documented the native Windows OnlyOffice install in [`OnlyOffice/README.md`](OnlyOffice/README.md) (Nginx on port 80, secret in `config/local.json`, 8080 is SeaweedFS) with an 11-row checklist, and exposed `IDriveStorageService.IsConfigured` so the new secret-free readiness probe can report whether `Drive:Storage` is complete. |
| 2026-11-19 | Qoder | Drive Phase 4 (`plans/module-11-drive-backend.md`): added the `OnlyOffice/` folder — `DriveOnlyOfficeOptions` (`Drive:OnlyOffice`, implements `IDriveOnlyOfficeSettings`), `OnlyOfficeTokenService` (HS256 sign/verify), `DriveCallbackDownloader` — registered in DI; added `S3DriveStorageService.WriteAsync` for the server-side save. Deployment doc in [`OnlyOffice/README.md`](OnlyOffice/README.md). |
| 2026-11-19 | Qoder | Drive Phase 1 (`plans/module-11-drive-backend.md`): registered `S3DriveStorageService` (singleton, `Drive:Storage`), the seven Drive repositories + `DriveAccessEvaluator` (scoped), and `DriveMaintenanceJob` (hosted, `Drive:Jobs`) in `DependencyInjection.cs`; added the `AWSSDK.S3` 4.1.2 package; added the seven Drive `DbSet`s and `DriveConfigurations.cs`. |
| 2026-11-17 | Qoder | UI labels (plan `plans/ui-labels-edit-mode.md`, Phase 0): `UiLabelOverrideConfiguration` (`UI_LABEL_OVERRIDES`, unique key index), `UiLabelOverrideRepository` + DI registration, `UiLabelOverrides` DbSet, `AddUiLabelOverrides` migration, audit mapping (`ORGANIZATION` / entity type 19) and its `AuditEntityTypeSeeder` row. |
| 2026-11-15 | Qoder | Squashed the entire migration history into a single consolidated `InitialCreate` (84 tables, SQL Server) regenerated with the local `dotnet-ef` 11.0.0 tool; existing development databases must be dropped or recreated. |
| 2026-11-13 | Claude | Targets `net11.0` with EF Core 11.0.0. Dropped the `Microsoft.Extensions.Options.ConfigurationExtensions` and `System.Security.Cryptography.Pkcs` references, which .NET 11 already provides (NU1510). |
| 2026-11-11 | Claude | Archive diwan: `INSTITUTION_SETTINGS.ArchiveDiwanDepartmentId` (mapping and migration `Add_Archive_Diwan`), the seeded movement type 5 «للحفظ», and reading access for the archive diwan over the documents it holds in `DocumentAccessEvaluator` and `DocumentViewAccessQuery`. |
| 2026-11-09 | Claude | Added `Exports/` with `TableExcelWriter`. |
| 2026-11-08 | Claude | Added `Diagnostics/` (error queue, background writer, repository, Excel writer with ClosedXML). |
| 2026-11-04 | Claude | Registered `StandardDepartmentSeeder`, `SuperAdminSeeder` and `StandardAccountSeeder`; seeders gained a `Modes` filter (see `Persistence/Seed/README.md`). |
| 2026-11-04 | Claude | `NotificationRepository` applies the inbox search (LIKE with escaped wildcards) and sort keys, and gained `CountUnreadByTypeAsync`. No schema change. |
| 2026-11-02 | Claude | Dynamic document fields, Phase 1: persistence for per-document-type field schemas with versions (configurations, DbSets, `DocumentFieldRepository`, `DocumentTypeSchemaVersionRepository`, `Add_Document_Dynamic_Fields` migration). See the Persistence README for detail. |
| 2026-10-28 | Qoder | Added `Seed/EmployeeSeeder` (Order 97, Development/Staging) seeding 28 demo employees across the department tree, and extended `EmployeeRepository.ListPagedAsync` with an optional department-id set so `/api/employees` can list one department's roster (optionally including its descendants). |
| 2026-10-28 | Qoder | Added `Seed/DepartmentSeeder` (Order 96, Development/Staging) that builds a 15-department demo tree under the seeded Central Diwan root — 4 directorates, 7 departments, 3 sections — inserting level by level because EF cannot infer the insert order of the self-referencing parent FK; registered it in `DependencyInjection` after `InstitutionSettingSeeder`. |
| 2026-10-26 | Qoder | Mapped the new `UserLoggedInEvent` to a `Login` audit row and seeded the `Execute` action type / `Operation` entity type used by the new action-level audit trail; the interceptor continues to own all entity-level rows. |
| 2026-10-25 | Buffy | Serialized audit-chain appends with a transaction-scoped SQL Server application lock and a locking head read, after concurrent audit reads and the two scheduled jobs collided on `UX_AUDIT_LOGS_PREVIOUS_HASH`; explicit job rows now share the same path. |
| 2026-10-25 | opencode | Implemented Module 09 infrastructure: `AuditLogRepository` (paged search, range reads, checkpoints, integrity reports), `TamperEvidentAuditInterceptor` (hash chain, domain-event projection, sensitive-field redaction), `DateTimeProvider`, `HttpRequestContext`, `EfTransactionManager`, the `Add_Audit_Chain_Uniqueness` migration, and the scheduled `AuditChainIntegrityVerificationJob` / `DailyAuditCheckpointJob` (configurable via the `AuditJobs` section, actor resolved from `ActorUserId` or the first active user). |
| 2026-10-25 | opencode | Implemented Module 06 persistence and storage: `DocumentFileRepository` (file + versions), `DocumentFileTypeRepository`, `FileStorageProviderRepository`, `LocalFileStorageService` (streamed SHA-256, safe path resolution), and `FileSignatureValidator`; all registered in `DependencyInjection`. |
| 2026-10-20 | Buffy | Added department register numbering to persistence: `DOCUMENT_NUMBER_SCOPES` (entity, configuration, seeder), `ScopeId`/`DepartmentId`/`RegistryDate` + scoped indexes, `DOCUMENT_NUMBER_HISTORY.EffectiveDate`, `DOCUMENT_MOVEMENT_STEPS.RegistryNumberId`, the `Add_Department_Register_Numbers` migration (applied to a throwaway LocalDB database as verification), and scope-aware number queries. |
| 2026-10-19 | Buffy | Added `Authentication/UserContext`, `Authorization/DepartmentScopeEvaluator`, `Authorization/DocumentAccessEvaluator`, the `InstitutionSettingRepository`/`ExternalOrganizationRepository`/`DocumentMovementRepository` implementations, and `Seed/InstitutionSettingSeeder`; `DependencyInjection` now registers `AddHttpContextAccessor` + the evaluators, and the csproj references the ASP.NET Core shared framework for `IHttpContextAccessor`. |
| 2026-11-30 | Buffy | Phase 4 of `plans/employee-hr-basics.md`: `LeaveTypeConfiguration` (`EMPLOYEE_LEAVE_TYPES`, `IsPaid`) and `EmployeeLeaveConfiguration` (`EMPLOYEE_LEAVES`, `(EmployeeId, StartDate)` index, restrict FKs), `EmployeeLeaveRepository`, `LeaveTypeSeeder` (order 46) and its DI registration, the `leave-types` catalog, the `EmployeeLeaves` initial-state counter, the `DefaultAnnualPaidLeaveDays` column, and the `Add_Employee_Leaves` migration. |
| 2026-11-30 | Buffy | Phase 3 of `plans/employee-hr-basics.md`: `EmployeeTransferConfiguration` (`EMPLOYEE_TRANSFERS`, `(EmployeeId, EffectiveDate)` index, restrict FK to `EMPLOYEES`), `EmployeeTransferRepository`, the `Add_Employee_Transfers` migration, appointment lines in `EmployeeSeeder`/`StandardAccountSeeder`, and the `EmployeeTransfers` initial-state count. |
| 2026-11-30 | Buffy | Phase 2 of `plans/employee-hr-basics.md`: `EmployeeConfiguration` maps `HireDate` (datetime2(3), required), `JobTitleId`/`ContractTypeId` (restrict FKs to the phase-1 catalogs) and `NationalId` (30 chars) with the filtered unique `UX_EMPLOYEES_NATIONAL_ID`; `EmployeeRepository.ExistsByNationalIdAsync`; the `Add_Employee_Hr_Fields` migration. |
| 2026-11-30 | Buffy | Phase 1 of `plans/employee-hr-basics.md`: `JobTitle` and `ContractType` lookup entities (catalog slugs `employee-job-titles` and `employee-contract-types`), their EF configurations (`EMPLOYEE_JOB_TITLES`, `EMPLOYEE_CONTRACT_TYPES`), two `LookupSeederBase<T>` seeders (orders 44–45), and the `Add_Employee_Lookups` migration. Catalog count 37 → 39. |
| 2026-10-19 | opencode | Added `Persistence/Repositories/LookupRepository.cs` (generic slug-addressed access to all 33 reference catalogs, incl. metadata-driven reference-in-use checks) and registered it in `DependencyInjection.cs`; documented the actual `DiwanDbContext`/66-entity/12-of-17-repository state, removing the stale `NewDiwan.*` drift notes. |
| 2026-10-18 | opencode | Registered `IDocumentNumberRepository` + `INumberingRegistryRepository` in `DependencyInjection.cs`; added unique official-number migration — supports number+year conflict check at document creation. |
