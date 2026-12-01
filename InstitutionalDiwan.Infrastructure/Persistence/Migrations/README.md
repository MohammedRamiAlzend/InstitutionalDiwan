# Infrastructure / Persistence / Migrations

> **Status:** Implemented — the consolidated `InitialCreate` migration holds the full SQL Server
> schema for the .NET 11 target, followed by incremental migrations (currently
> `AddUiLabelOverrides`, `Add_Drive_Module`, `Add_Require_Central_Diwan_Routing` and
> `Add_Employee_Lookups`). Startup applies
> them in Development through
> `Server/Extensions/DatabaseExtensions.cs` (`Database.MigrateAsync`).

## Purpose

Holds the EF Core SQL Server migrations for the InstitutionalDiwan schema. The incremental
migration history was squashed into a single `InitialCreate` during the .NET 11 upgrade, so a
fresh database is created by applying exactly one migration.

## Migration

| Migration | What it does |
| --- | --- |
| `20261115073415_InitialCreate` | Creates the full schema: 84 tables, `UX_*`/`IX_*` indexes, foreign keys and constraints, as declared by the entity configurations in `Configurations/`. |
| `20261117093850_AddUiLabelOverrides` | Creates `UI_LABEL_OVERRIDES` (LabelId PK, unique `UX_UI_LABEL_OVERRIDES_KEY` on `Key`, Value ≤ 200, UpdatedAt, UpdatedByUserId) for the editable UI terminology (plan `plans/ui-labels-edit-mode.md`). |
| `20261125104953_Add_Require_Central_Diwan_Routing` | Adds `INSTITUTION_SETTINGS.RequireCentralDiwanRouting` (`bit`, not null, default `1`) so existing institutions keep the mandatory Central Diwan hub; turning it off allows direct movements between ordinary departments. |
| `20261130072801_Add_Employee_Transfers` | Creates `EMPLOYEE_TRANSFERS` (append-only department history with a null `FromDepartmentId` for the appointment), its `(EmployeeId, EffectiveDate)` index and the restrict FK to `EMPLOYEES`; SQL inserts one appointment line per existing employee dated at `HireDate`. |
| `20261130070810_Add_Employee_Hr_Fields` | Adds `HireDate`, `ContractTypeId`, `NationalId` and `JobTitleId` to `EMPLOYEES`, their indexes (a filtered unique one on `NationalId`) and the two catalog FKs; SQL backfills `HireDate = CreatedAt`, promotes every distinct legacy `JobTitleAr` into `EMPLOYEE_JOB_TITLES` and links the rows. |
| `20261130063752_Add_Employee_Lookups` | Creates `EMPLOYEE_JOB_TITLES` and `EMPLOYEE_CONTRACT_TYPES` (Id PK, Desc/DescAr ≤ 150, IsActive, IsDefault, CreatedAt) — the Phase 1 HR reference catalogs of `plans/employee-hr-basics.md`. Rows are seeded at startup, not by the migration. |
| `20261119091628_Add_Drive_Module` | Creates the seven Module 11 Drive tables (`DRIVE_SPACES`, `DRIVE_ITEMS`, `DRIVE_FILE_VERSIONS`, `DRIVE_PERMISSIONS`, `DRIVE_DELETION_REQUESTS`, `DRIVE_EDIT_SESSIONS`, `DRIVE_STARS`) with row-version concurrency, filtered unique indexes, and FK cascade/restrict choices; adds `DriveDefaultQuotaBytes`/`DriveMaxFileSizeBytes`/`DriveAllowedExtensionsCsv` to `INSTITUTION_SETTINGS` (plan `plans/module-11-drive-backend.md`). |

> Existing databases that predate the squash have an `__EFMigrationsHistory` that no longer
> matches the code. Drop them (or the history) before the next startup, otherwise
> `MigrateAsync` tries to apply `InitialCreate` on top of existing objects and fails.

## Generating a migration

The repo pins `dotnet-ef` 11.0.0 in [`.config/dotnet-tools.json`](../../../../.config/dotnet-tools.json) —
use it through the local tool manifest:

```bash
dotnet tool run dotnet-ef migrations add <MigrationName> \
  --project InstitutionalDiwan.Infrastructure \
  --startup-project InstitutionalDiwan.Server \
  --output-dir Persistence/Migrations
```

Always build first (or omit `--no-build`): scaffolding from a stale assembly silently produces an
empty migration when the model changed.

## Custom (hand-written) migration steps

| Step | Purpose |
| --- | --- |
| `AUDIT_LOGS` immutability | SQL Server `TRIGGER` (or `DENY UPDATE, DELETE` grants) so audit records cannot be altered even by the standard application connection. Complements the domain-level SHA-256 hash chain. |
| Full-Text Search | `CONTAINS` / `FREETEXT` catalog and indexes on `DOCUMENTS.Title` and `DOCUMENTS.SubjectSummary` (Module 07). |
| Unique/referential guards | The unique indexes (`UX_*`) and restricted/cascading foreign keys are already declared in `Configurations/`, so they arrive with the generated migration; verify deletes still respect a `Restrict` on self-referencing `DEPARTMENTS.ParentDepartmentId` and `DEPARTMENT_TYPES`. |

## Notes

- Filtered unique indexes (`HasFilter`) require `SET QUOTED_IDENTIFIER ON` on the session that writes
  the table — EF Core migrations set it themselves, but ad-hoc `sqlcmd` sessions must too, otherwise
  inserts fail with error 1934 ("SET options have incorrect settings").

## Change Log

| Date | Author | Change |
| --- | --- | --- |
| 2026-11-30 | Buffy | Added `Drop_Employee_Legacy_JobTitle` (drops `EMPLOYEES.JobTitleAr`; `Up` first runs a guard that throws when a row still holds free text without `JobTitleId`, `Down` re-adds the nullable column) generated with `dotnet-ef` 11.0.0. |
| 2026-11-30 | Buffy | Added `Add_Employee_Leaves` (`EMPLOYEE_LEAVE_TYPES`, `EMPLOYEE_LEAVES` with its employee/start index, `EMPLOYEES.PaidLeaveOverride`, `INSTITUTION_SETTINGS.DefaultAnnualPaidLeaveDays` defaulting to 15) generated with `dotnet-ef` 11.0.0. |
| 2026-11-30 | Buffy | Added `Add_Employee_Transfers` (the history table, index, FK and the appointment backfill) generated with `dotnet-ef` 11.0.0. |
| 2026-11-30 | Buffy | Added `Add_Employee_Hr_Fields` (the four employee columns, the filtered unique national-id index, the catalog FKs, and the T-SQL backfill of `HireDate` and the legacy job titles) generated with `dotnet-ef` 11.0.0. |
| 2026-11-30 | Buffy | Added `Add_Employee_Lookups` (the two HR lookup tables) generated with the local `dotnet-ef` 11.0.0 tool after a clean build; it touches nothing else. |
| 2026-11-25 | Buffy | Added `Add_Require_Central_Diwan_Routing` (`INSTITUTION_SETTINGS.RequireCentralDiwanRouting`, default true) generated with the local `dotnet-ef` tool. |
| 2026-11-19 | Qoder | Drive Phase 1 (`plans/module-11-drive-backend.md`): added `Add_Drive_Module` — the seven Drive tables (row-version concurrency, filtered unique indexes, cycle-safe FK cascade/restrict) plus the three Drive settings columns on `INSTITUTION_SETTINGS`. Generated with the local `dotnet-ef` 11.0.0 tool. |
| 2026-11-17 | Qoder | Added `AddUiLabelOverrides` (the `UI_LABEL_OVERRIDES` table with a unique key index) — the first incremental migration after the squash. |
| 2026-11-15 | Qoder | Squashed the incremental migration history into a single consolidated `InitialCreate` (84 tables) regenerated with the local `dotnet-ef` 11.0.0 tool; existing development databases must be dropped or recreated. |
