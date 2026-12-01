# Application / Features / SystemTransfer

> **Status:** Partially implemented — **Phases 2–3** are live: the version-1 package contract, the
> serializer, `ExportSettingsPackageQuery` behind `GET /api/system-transfer/export`, the initial-state
> guard (`InitialStateInspector` + `IInstallationStateReader`) and the pure `SettingsImportPlanner`
> with its conflict policy and every guard. Preview/import (one `Serializable` transaction, report,
> audit summary) are Phase 4 and not written yet.

## Purpose

Moves an institution's configuration between installations as one portable JSON package, without
carrying business content, dynamic field values or the logo. The package is the only supported way to
provision a new installation: import is meant for an installation still in its initial state
(`Seeding:Mode=None`), never for merging into a used one.

## Contents

| File | Responsibility |
| --- | --- |
| `SettingsPackage.cs` | The wire contract: format marker, version, limits (`5 MB`, `20,000` rows, `2,000`-char text, JSON depth `16`), section names and every section record. Departments, employees, roles and users travel by natural key (`code`, `employeeNumber`, `code`, `username`); lookup entries by `catalog + id`. |
| `SettingsPackageSerializer.cs` | Reads and writes the package. Rejects an empty or oversized file, invalid JSON, excessive nesting, a foreign format, a newer version, an unknown section and too many rows with the matching `SystemTransfer.*` error; writes indented camel-case JSON that keeps Arabic readable. It never decides what a row means. |
| `ExportSettingsPackageQuery.cs` | `ExportSettingsPackageQueryHandler` assembles every requested section from the existing repositories (settings + Drive defaults, all supported lookup catalogs including inactive entries, the department tree, employees, roles with their permission codes, users with role codes and temporal department scopes, and — for the seeded superadmin only — UI labels) and returns the serialized file with its download name and row count. |
| `InitialStateInspector.cs` | Classifies every persistence table exactly once — seeded/reference/audit/derived rows never block, business rows do — and turns the counts into the `blockers` list an import shows. `InitialStateAssessment.EnsureInitial()` is the import's own `TargetNotEmpty` (409) refusal. |
| `SettingsImportOptions.cs` | The conflict policy (`update` default, `skip` advanced), whether the operator supplied the one temporary password new accounts share, whether the caller is the seeded superadmin (UI labels), and the optional section filter. |
| `SettingsImportPlanner.cs` | The pure planner: matches by natural key against a `SettingsImportTarget` snapshot, orders departments parents-first, decides `Create`/`Update`/`Skip`/`Ignore` per row, and reports every `ImportIssue` and `ImportWarning` — identity anchor, protected departments, system roles, superadmin, unknown references, the temporary password, UI-label permission and the last system administrator. It never reads or writes the database. |

## Rules this slice keeps

- **No secrets, ever:** no `PasswordHash`, temporary password, session token, connection string or
  local file path is mapped into the package. Only `sourceId`-free natural keys are exported.
- **One section at a time:** a section that was not requested is `null` and therefore absent from the
  JSON; the importer must leave an absent section untouched.
- **`uiLabels` stays superadmin-only:** a non-superadmin caller gets the section left out by default
  and `SystemTransfer.UiLabelsNotPermitted` (403) when asking for it explicitly.
- **No partial files:** the handler refuses to write a package above the row limit instead of
  truncating it.
- **One classification for the guard:** `InitialStateCatalog` is the only list of "business" tables;
  the reader counts it and a test fails when a new `DbSet` appears unclassified. Audit rows and the
  seeds (permissions, roles, lookups, decision types, the settings row) never block an import.
- **Planning is side-effect free:** the planner reads a target snapshot and returns a plan; preview
  and import both re-run it, so a target that changed between them cannot be applied against a stale
  plan. Nothing in the plan carries a password or a hash.
- The logo and the dynamic document-field schema/values are out of scope by design.

## Change Log

| Date | Author | Change |
| --- | --- | --- |
| 2026-11-30 | Buffy | Phase 4 of `plans/employee-hr-basics.md`: `SettingsPackageSettings` (and the export mapping) carries `DefaultAnnualPaidLeaveDays`; `InitialStateCatalog` classifies `EmployeeLeaves` as business data and `LeaveTypes` as seeded, and the reader counts the leaves. |
| 2026-11-30 | Buffy | Phase 3 of `plans/employee-hr-basics.md`: `InitialStateCatalog` classifies `EmployeeTransfers` as business data and `IInstallationStateReader` counts it. |
| 2026-11-30 | Buffy | Phase 2 of `plans/employee-hr-basics.md`: `SettingsPackageEmployee` (and the export mapping) carries `HireDate`, `ContractTypeId`, `NationalId` and `JobTitleId`; the shipped sample lists them too. |
| 2026-11-29 | Buffy | Review of Phase 3: `SettingsImportPlanner` now keeps only the indexes it matches with (no whole `SettingsImportTarget` or package field, lookup catalogs as id sets, UI labels indexed once) and resolves each account's scopes from the already-normalized username. Behaviour unchanged; all 1376 tests pass. |
| 2026-11-29 | Buffy | Phase 3 of `plans/institution-settings-transfer.md`: added `InitialStateInspector` (one classified table list, `InstallationStateCount`/`Snapshot`/`Blocker`, the `TargetNotEmpty` refusal and `IInstallationStateReader`) and the pure `SettingsImportPlanner` (natural-key matching, parents-first departments, `update`/`skip`, `Create`/`Update`/`Skip`/`Ignore`, and the guards for the `CENTRAL_DIWAN` anchor, protected departments, system roles, superadmin, unknown references, the temporary password, UI-label permission and the last system administrator). No endpoint yet. |
| 2026-11-29 | Buffy | Phase 2 of `plans/institution-settings-transfer.md`: added the version-1 `SettingsPackage` contract, `SettingsPackageSerializer` (envelope, size, depth, version, section and row limits) and `ExportSettingsPackageQuery(+Handler)` covering settings + Drive, every lookup catalog, departments, employees, roles, users with scopes, and superadmin-only UI labels. |
