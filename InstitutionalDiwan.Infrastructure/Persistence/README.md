# Infrastructure / Persistence

> **Status:** Implemented (partially) — `DiwanDbContext` and eleven configuration files exist, plus 20
> of 22 repositories, the consolidated `InitialCreate` migration followed by `AddUiLabelOverrides`,
> the ordered seeder pipeline, and the tamper-evident audit interceptor. The outbox interceptor remains empty.

## Purpose

Implements the EF Core (SQL Server) persistence concern. The `DbContext` doubles as the
`IUnitOfWork` the Application layer depends on, so a command handler can call `SaveChangesAsync`
without knowing which provider is underneath.

## Contents

| Path | State | Notes |
| --- | --- | --- |
| `DiwanDbContext.cs` | ✅ Written | `DbContext, IUnitOfWork`; 68 `DbSet`s (incl. `UiLabelOverrides`); applies configurations by assembly scan. |
| `InstallationStateReader.cs` | ✅ Written | Counts the blocking tables of `InitialStateCatalog` for the settings-import guard, discounting the seeded `superadmin` account and the seeded `CENTRAL_DIWAN` department; a test pins its counter list to the classification. |
| `Configurations/` | ✅ Written (11 files) | `IEntityTypeConfiguration<T>` for all 68 entities (incl. `UiConfigurations.cs`). |
| `Repositories/` | 🟡 Partial (24 of 26) | `UserRepository`, `RoleRepository`, `PermissionRepository`, `EmployeeRepository`, `DepartmentRepository`, `DepartmentTypeRepository`, `DocumentRepository`, `DocumentTypeRepository`, `NumberingRegistryRepository`, `DocumentNumberRepository`, `DocumentAccessGrantRepository`, `LookupRepository`, `InstitutionSettingRepository`, `ExternalOrganizationRepository`, `DocumentMovementRepository`, `DocumentFileRepository`, `DocumentFileTypeRepository`, `FileStorageProviderRepository`, `AuditLogRepository`, `UiLabelOverrideRepository`; relation and notification repositories pending. |
| `Interceptors/` | 🟡 Partial | `TamperEvidentAuditInterceptor` is registered; domain-event/outbox dispatch is pending. |
| `Transactions/` | ✅ Written | `EfTransactionManager` / `EfTransactionScope` — commit on success, rollback on dispose. |
| `Migrations/` | ✅ Written (4) | Consolidated `InitialCreate` — the full SQL Server schema (84 tables, `UX_*`/`IX_*` indexes, FKs), regenerated for .NET 11 — plus `AddUiLabelOverrides` (`UI_LABEL_OVERRIDES`), `Add_Drive_Module`, and `Add_Require_Central_Diwan_Routing` (`INSTITUTION_SETTINGS.RequireCentralDiwanRouting`, default true). |
| `Seed/` | ✅ Written | `ISeeder` + `SeederRunner` (ordering + environment gating); 36 `LookupSeederBase<T>` seeders, `InstitutionSettingSeeder` (95), `DepartmentSeeder` (96, demo tree), `EmployeeSeeder` (97, demo personnel), `PermissionSeeder` (100), `RoleSeeder` (200), `UserSeeder` (300). |

## `DiwanDbContext` design

- Implements `IUnitOfWork` (`Task<int> SaveChangesAsync(CancellationToken)`).
- Exposes `DbSet`s grouped by module with comments (Organization, Identity, Correspondence, Numbering,
  Movements, Attachments, Archiving, Relations, Audit, Notifications), including the reference/lookup
  tables introduced by the lookup refactor.
- `OnModelCreating` calls `modelBuilder.ApplyConfigurationsFromAssembly(typeof(DiwanDbContext).Assembly)`
  — so dropping a new configuration class into `Configurations/` is enough to register it.
- `OnConfiguring` supplies a LocalDB SQL Server fallback only when no options were configured (design
  time); runtime DI and the SQLite test factory override it.

## Configuration conventions

| Concern | Convention |
| --- | --- |
| Table naming | `SCREAMING_SNAKE_CASE`, plural (e.g. `DOCUMENT_MOVEMENT_STEPS`). |
| Key columns | Explicitly named (`DepartmentId`, `Guid` keys are `ValueGeneratedNever`; `AuditLog.AuditLogId` is an identity column). |
| Lookup tables | Integer keys (`Id`) with `ValueGeneratedNever`, stable ids declared as `const` on the entity, and `Desc`/`DescAr`/`IsActive`/`CreatedAt` columns. |
| Business codes | Non-lookup identifiers (`Role.Code`, `Department.Code`, `NumberingRegistry.Code`, `ExternalOrganization.Code`) remain strings and keep their `UX_` unique indexes. |
| Timestamps | `datetime2(3)`, `IsRequired` for creation times. |
| Concurrency | `RowVersion` via `.IsRowVersion()` on `DOCUMENTS`, `NUMBERING_COUNTERS`, `DOCUMENT_MOVEMENTS`. |
| Owned collections | Configured with `HasMany(...).WithOne().HasForeignKey(...)`, cascade delete, and `PropertyAccessMode.Field` (backing fields). |
| Indexes | Named with `UX_` (unique) / `IX_` (non-unique) prefixes. |
| Lookup FKs | `HasOne<TLookup>().WithMany().HasForeignKey(x => x.XId).OnDelete(DeleteBehavior.Restrict)` — deactivation is the soft delete, the FK keeps history intact. |
| `Id` alias + `DomainEvents` | Ignored so only the typed id and persisted fields map to columns. |

## Implementation status

| Item | State |
| --- | --- |
| `DbContext` | ✅ Written |
| All 66 entity configurations | ✅ Written |
| Repository implementations | 🟡 23 of 25 (files, audit, lookups, institution settings, external organizations, movements, document fields, archiving included; relations/notifications pending) |
| Interceptors | 🟡 `TamperEvidentAuditInterceptor` implemented; outbox interceptor pending |
| Migrations | ✅ 1 written (consolidated `InitialCreate`, regenerated for .NET 11) |
| Seed data | ✅ 39 reference catalogs + institution settings + a 15-department demo tree + 28 demo employees + permissions + system roles + demo users (`Seed/` — ordered + environment-gated) |

## Change Log

| Date | Author | Change |
| --- | --- | --- |
| 2026-11-30 | Buffy | Phase 4 of `plans/employee-hr-basics.md`: added `EMPLOYEE_LEAVE_TYPES` and `EMPLOYEE_LEAVES` (with `IX_EMPLOYEE_LEAVES_EMPLOYEE_START`), the `PaidLeaveOverride` column, the `DefaultAnnualPaidLeaveDays` column (default 15), `EmployeeLeaveRepository`, the `leave-types` catalog definition and `LeaveTypeSeeder`. |
| 2026-11-30 | Buffy | Phase 3 of `plans/employee-hr-basics.md`: `EMPLOYEE_TRANSFERS` (append-only history, restrict FK to `EMPLOYEES`), `EmployeeTransferRepository`, the appointment line written by both seeders, and the `EmployeeTransfers` classification/counter. |
| 2026-11-30 | Buffy | Phase 2 of `plans/employee-hr-basics.md`: `EMPLOYEES` gained `HireDate`, `JobTitleId`, `ContractTypeId` and `NationalId` with the filtered unique `UX_EMPLOYEES_NATIONAL_ID` and the two catalog FKs; `EmployeeRepository.ExistsByNationalIdAsync` backs the duplicate check. |
| 2026-11-29 | Buffy | Phase 3 of `plans/institution-settings-transfer.md`: added `InstallationStateReader` (one EF count per classified business table, the superadmin account and `CENTRAL_DIWAN` discounted) and registered it as `IInstallationStateReader` in `DependencyInjection`. |
| 2026-11-25 | Buffy | `InstitutionSettingConfiguration` maps `RequireCentralDiwanRouting` (`bit`, default true); migration `Add_Require_Central_Diwan_Routing` adds the column so existing institutions keep the mandatory hub. |
| 2026-11-19 | Qoder | Drive Phase 1 (`plans/module-11-drive-backend.md`): added the seven Drive `DbSet`s to `DiwanDbContext` and `Configurations/DriveConfigurations.cs` (7 tables, row-version concurrency, filtered unique indexes for personal space / live sibling name / pending deletion / open session key / star, and FK cascade/restrict choices that avoid cycles); `InstitutionSettingConfiguration` maps the three Drive settings columns with defaults. |
| 2026-11-17 | Qoder | UI labels, Phase 0: `UiConfigurations.cs` (`UI_LABEL_OVERRIDES` with unique `UX_UI_LABEL_OVERRIDES_KEY`), the `UiLabelOverrides` DbSet, `UiLabelOverrideRepository`, migration `AddUiLabelOverrides`, and the audit entity-type 19 mapping + seed row. |
| 2026-11-15 | Qoder | Squashed the migration history into a single consolidated `InitialCreate` (84 tables, SQL Server) regenerated with the local `dotnet-ef` 11.0.0 tool; existing development databases must be dropped or recreated. |
| 2026-11-11 | Claude | Relation type 5 is seed data only. `DocumentRelationRepository.ListOutgoingAsync` and `PersonRepository.ListJoinCandidatesAsync` need no migration. |
| 2026-11-11 | Claude | Mapped `DecisionAppeal` | (`DECISION_APPEALS`, date columns, one pending appeal per decision). Migration `20261111110728_Add_Decision_Appeals`. Document decision reads include appeals. |
| 2026-11-11 | Claude | Mapped decision types, their document-type links and document decisions (`Configurations/DecisionsConfigurations.cs`), and registered the two repositories plus `DecisionTypeSeeder`. Migration `Add_Decisions`. |
| 2026-11-10 | Claude | Mapped `DEPARTMENT_RECORD_VALUES`, department columns on fields and schema versions, and record columns on register visits. |
| 2026-11-03 | Claude | Module 07 Archiving, Phase 1: repositories, configuration constraints and the `Add_Archiving_Constraints` migration; see the subfolder READMEs. |
| 2026-11-02 | Claude | Dynamic document fields, Phase 1: `Configurations/DocumentFieldsConfigurations.cs` (DOCUMENT_FIELDS, DOCUMENT_TYPE_SCHEMA_VERSIONS, DOCUMENT_TYPE_SCHEMA_VERSION_FIELDS with a JSON `Options` column, DOCUMENT_FIELD_VALUES), four `DiwanDbContext` DbSets, `Document.SchemaVersionId` + `FieldValues` mapping, the two new repositories and the `Add_Document_Dynamic_Fields` migration. |
| 2026-10-28 | agent | Added `Seed/EmployeeSeeder.cs` (Order 97, Development/Staging) — 28 demo employees attached to the seeded department tree, idempotent by employee number; `EmployeeRepository.ListPagedAsync` now accepts an optional department-id set so the roster can be filtered by department and descendants. |
| 2026-10-25 | opencode | Added `AuditLogRepository` and registered `TamperEvidentAuditInterceptor`; refreshed repository/interceptor/migration counts. |
| 2026-10-20 | Buffy | Added `DOCUMENT_NUMBER_SCOPES` (`DiwanDbContext`, configuration, migration) and the department-register columns/indexes; `DocumentNumberRepository` queries are now scope-aware and the repository gained `ExistsInScopeAsync`, `GetDepartmentEntryAsync`, and `ListByDepartmentAsync`, while `DocumentRepository` gained `GetWithNumbersAsync` + `GetByIdsAsync`. |
| 2026-10-19 | Buffy | Added `Repositories/InstitutionSettingRepository.cs`, `Repositories/ExternalOrganizationRepository.cs`, `Repositories/DocumentMovementRepository.cs`, and `Seed/InstitutionSettingSeeder.cs` (singleton settings + its Central Diwan department); repository count 12 → 14 of 17. |
| 2026-10-19 | opencode | Added `Repositories/LookupRepository.cs` (generic access to every reference catalog via one slug registry) to `Contents`/status; corrected the stale README (it still called the context `NewDiwanDbContext`, counted 5 repositories and 2 migrations, and claimed the project could not build). |
| 2026-10-18 | opencode | Added `DocumentNumberRepository` + `NumberingRegistryRepository`, the unique `UX_DOC_NUMBERS_TEXT_YEAR` index (`NumberingConfigurations.cs`), and the `AddUniqueOfficialNumber` migration — official numbers are now uniqueness-checked at document creation. |
