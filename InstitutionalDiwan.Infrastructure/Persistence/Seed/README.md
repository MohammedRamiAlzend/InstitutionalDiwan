# Seed/

Ordered, environment-aware database seeding.

> **Status:** Implemented — three seeding modes (`Everything`, `Standard`, `None`), 39 reference-catalog seeders, the institution-settings singleton, a
> 15-department demo organization tree (Development/Staging), 28 demo employees attached to that
> tree (Development/Staging), 27 permissions, system roles with 29 grants, and demo users.

## How it works

| Piece | Role |
| --- | --- |
| `ISeeder` | Contract: `Order` (execution position, lower first), `Environments` (host environments it may run in), `Modes` (seeding modes it runs in; default every mode), `SeedAsync` (idempotent work). |
| `SeedingEnvironments` | Well-known environment names: `All` (wildcard), `Development`, `Staging`, `Production`. |
| `SeederContext` | Shared services per run: `Db`, `PasswordHasher`, `EnvironmentName`, `Options` (`SeedingOptions`: mode and default password). |
| `SeedingModes` / `SeedingOptions` | The mode names (`Everything`, `Standard`, `None`, plus the `Any` wildcard) and the options parsed from `Seeding:Mode` / `Seeding:DefaultPassword` (empty mode = `Everything`; unknown mode throws at startup). |
| `SeederRunner` | Sorts registered seeders by `Order` (ties broken by type name), filters by environment and mode, executes, returns the count. |
| `LookupSeederBase<TEntity>` | Base for reference-catalog seeders: supplies the fixed `Catalog` of stable ids + English/Arabic labels and inserts only the missing ids, so seeding is idempotent and never overwrites an edited label. |

Seeders are registered in DI (`AddInfrastructure`) and executed once at startup by
`DatabaseExtensions.InitializeDatabaseAsync`, which passes the host's current environment name
(`app.Environment.EnvironmentName`), so each seeder decides on its own whether it runs in
Development, Production, etc.

## Registered seeders

| Order | Seeder | Environments | Data |
| --- | --- | --- | --- |
| 2026-11-05 | Claude | `DocumentTypeSeeder` now seeds a single type, `سجل أساس` (Base record, id 1, all directions, marked default); the five legacy types are no longer seeded. |
| 41–90 | 36 `LookupSeederBase<T>` subclasses (`IdentityLookupSeeders.cs`, `ParticipantLookupSeeders.cs`, `MovementsLookupSeeders.cs`, `AttachmentsLookupSeeders.cs`, `RelationsLookupSeeders.cs`, `ArchivingLookupSeeders.cs`, `CorrespondenceLookupSeeders.cs`, `AuditLookupSeeders.cs`, `NotificationsLookupSeeders.cs`, `NumberingLookupSeeders.cs`, `OrganizationLookupSeeders.cs`, `DepartmentTypeSeeder.cs`) | All | Every reference catalog: scope/assignment/access levels, participant roles + target types, movement types/statuses/step statuses/event types, storage provider types + file types + the default local provider, relation types + action types, archive event types + locations, document directions/types/statuses/confidentiality/priority, audit action types (8, including `Execute`) + audit entity types (19, including `Operation` and `UI label`), notification types/priorities/channels/outbox statuses, numbering modes/statuses/event types/scopes (central vs department register)/reset policies, department types, and the HR catalogs employee job titles (10) + contract types (5). |
| 95 | `InstitutionSettingSeeder` | All | The singleton `InstitutionSetting` row (named «الديوان المؤسسي», automatic numbering, yearly reset) plus the `CENTRAL_DIWAN` root department it designates; runs after the numbering lookups and department types it references. |
| 96 | `DepartmentSeeder` | Development, Staging; mode `Everything` | A demo organization tree of 15 departments across four levels: the `CENTRAL_DIWAN` root (reused from Order 95), four directorates, seven departments, and three sections (e.g. `DIR-ADMIN` → `DEP-HR` → `SEC-PAYROLL`), so the departments screen has a realistic hierarchy to display. Idempotent by `Code`. |
| 97 | `EmployeeSeeder` | Development, Staging; mode `Everything` | 28 demo employees attached by department code — the Central Diwan office, every directorate, department, and section — so a department card can list the people who belong to it. Includes Arabic/English names, employee numbers (`EMP-0001`…), job titles, and a few contact details. Idempotent by `EmployeeNumber`. |
| 98 | `StandardDepartmentSeeder` | All; mode `Standard` | `INDIVIDUAL_DIWAN` (ديوان الفرد) and `INVESTIGATION_DIWAN` (ديوان التحقيق), directorates under `CENTRAL_DIWAN`. Idempotent by `Code`. |
| 100 | `PermissionSeeder` | All | Permission catalog — the 27 codes in `Permissions.All`, including `DOCUMENT_ARCHIVE`, `LOOKUP_MANAGE`, `NUMBERING_MANAGE`, `AUDIT_VIEW`, `AUDIT_MANAGE`, `DECISION_MANAGE`, the Module 11 `DRIVE_USE`/`DRIVE_MANAGE`, and `SYSTEM_TRANSFER_MANAGE` (granted to the superadmin role only). |
| 200 | `RoleSeeder` | All | `ADMIN` / `USER` roles plus their permission grants (ADMIN receives 24 incl. `DRIVE_USE`+`DRIVE_MANAGE`, USER the three document permissions + `DRIVE_USE`; 28 grants total). |
| 300 | `UserSeeder` | Development, Staging; mode `Everything` | Demo accounts `admin` / `user` (password `12345678`) with role assignments. `admin` belongs to the Central Diwan and `user` to `DEP-HR`. Idempotent by username; existing accounts are never changed. |
| 305 | `SuperAdminSeeder` | All; modes `Standard`, `None` | Role `SUPER_ADMIN` with every code in `Permissions.All` (re-synced each startup) and the `superadmin` account (system scope, Central Diwan, password from `Seeding:DefaultPassword`). An existing account is never changed. |
| 310 | `StandardAccountSeeder` | All; mode `Standard` | Six accounts with the `DIWAN_OPERATOR` role (created here: document view/create/edit, `NUMBERING_VIEW`/`NUMBERING_MANAGE`, and `DECISION_MANAGE`) and a linked employee (`STD-0001`…`STD-0006`): «الديوان المركزي» and «احمد ديوان مركزي» (institution scope, Central Diwan), «ديوان الفرد» and «احمد ديوان الفرد» (department scope), «ديوان التحقيق» and «احمد ديوان التحقيق» (department scope). The username is the Arabic name itself. |
| 320 | `DecisionTypeSeeder` | All; every mode | Five decision types on document type 1. Suspicion is active, with destination `INDIVIDUAL_DIWAN`, only when that department exists. |

## Seeding modes

Set `Seeding:Mode` in appsettings (or the `Seeding__Mode` environment variable):

| Mode | Result |
| --- | --- |
| `Everything` (default) | The previous behaviour: reference data, demo tree, demo employees and the `admin` / `user` accounts (Development/Staging). |
| `Standard` | Reference data, the three diwans, `superadmin` and the six diwan accounts — every password `Seeding:DefaultPassword` (default `12345678`). Environment-independent. |
| `None` | Reference data and only `superadmin`. |

> **Security:** seeding is skipped in Production unless `Seeding:AllowInProduction` is explicitly set to `true`, so the shared default password can never create a production account by accident (schema management there stays with the deployment tooling). Every seeded account — superadmin, the standard diwan accounts, and the demo users — is created with `mustChangePassword: true` and must set its own password at first login. Set the mode and password per environment. Switching mode never removes rows a previous mode created.

Order matters: the lookup catalogs are seeded before permissions/roles so business tables can
reference them, roles grant permission codes that the catalog defines first, and demo users are
assigned roles and primary departments that must already exist. The demo department tree reuses the Central Diwan root that
`InstitutionSettingSeeder` creates, so it runs immediately after it and before permissions/roles;
`EmployeeSeeder` runs right after the tree because every demo employee is attached by department
code.

All seeders are idempotent — they only insert what is missing and are safe to run on every
startup. Demo credentials are deliberately gated to Development/Staging; seeding users in
Production requires opting in by adding `SeedingEnvironments.Production` to
`UserSeeder.Environments` and supplying credentials from configuration.

## Change Log

| Date | Author | Change |
| --- | --- | --- |
| 2026-11-30 | Buffy | Phase 4 of `plans/employee-hr-basics.md`: added `LeaveTypeSeeder` (order 46, every environment) seeding the paid (1), unpaid (2) and sick (3) leave types with their `IsPaid` flag; 46 seeders run in Development. |
| 2026-11-30 | Buffy | Phase 3 of `plans/employee-hr-basics.md`: `EmployeeSeeder` and `StandardAccountSeeder` now add the appointment line (`EmployeeTransfer`, null `FromDepartmentId`, effective at the hire date) for every employee they create, so a freshly seeded installation never has an empty history. |
| 2026-11-30 | Buffy | Phase 1 of `plans/employee-hr-basics.md`: `JobTitleSeeder` (44) and `ContractTypeSeeder` (45) seed `EMPLOYEE_JOB_TITLES` (10 stable ids from `JobTitle.DirectorGeneralId` to `ArchiveClerkId`) and `EMPLOYEE_CONTRACT_TYPES` (5, `PermanentId`…`TraineeId`), both registered in `DependencyInjection.cs` before the settings/permission seeders. Catalog count 37 → 39. |
| 2026-11-30 | Buffy | `JobTitleSeeder` grows from 10 to 38 rows: the institution's judicial/administrative titles (قاضي، كاتب قوس، آذن، رئيس الديوان، معاون رئيس النيابة، قاضي التحقيق والتنفيذ، مأمور التنفيذ، الحرس، السائق، مدخل البيانات، المراسل…) seeded with stable ids 1001–1028, chosen above the ids the HR migration may assign, so insert-only seeding never collides with promoted legacy titles. |
| 2026-11-30 | Buffy | Phase 6 of `plans/employee-hr-basics.md`: `EmployeeSeeder` no longer writes free-text job titles — each demo title resolves through an explicit map to a `JobTitle` catalog id, so the seed rows satisfy `JobTitleId` now that the legacy column is gone. |
| 2026-11-30 | Buffy | `PermissionSeeder` catalog 26 → 27 codes: added `EMPLOYEE_VIEW` (module `IDENTITY`) and granted it to `ADMIN` (24 → 25 grants; 29 total), so reading employee records no longer needs `EMPLOYEE_MANAGE`; `SUPER_ADMIN` inherits it through `Permissions.All`. |
| 2026-11-29 | Buffy | `PermissionSeeder` catalog 25 → 26 codes: added `SYSTEM_TRANSFER_MANAGE` (module `ORGANIZATION`); it reaches the `SUPER_ADMIN` role automatically through `Permissions.All`, and `ADMIN` is deliberately left without it (bulk import is a system-scope act). |
| 2026-11-19 | Qoder | Drive Phase 1 (`plans/module-11-drive-backend.md`): `FileStorageProviderSeeder` adds id 2 `SeaweedFS (Drive)` (S3 type, bucket `drive`; endpoint/keys stay in config); `AuditEntityTypeSeeder` adds rows 20–24 (Drive space/item/version/permission/deletion-request); `NotificationTypeSeeder` adds rows 13–17 with Arabic title/body templates (Drive deletion requested/approved/rejected, permission granted, edit-save failed). |
| 2026-11-19 | Qoder | Drive Phase 0 (`plans/module-11-drive-backend.md`): `PermissionSeeder` catalog 23 → 25 codes (`DRIVE_USE`, `DRIVE_MANAGE`, module `DRIVE`); `RoleSeeder` grants ADMIN both and USER `DRIVE_USE` (28 grants total). |
| 2026-11-17 | Qoder | Audit entity types gained `UI label` / «تسمية واجهة» (id 19) for the editable UI terminology (`AuditEntityTypeSeeder`). |
| 2026-11-15 | Qoder | Security hardening: seeding is skipped in Production unless `Seeding:AllowInProduction=true`; `SuperAdminSeeder`, `StandardAccountSeeder` and `UserSeeder` now create accounts with `mustChangePassword: true` so the shared default password is replaced at first login. |
| 2026-11-12 | Claude | `InstitutionSettingSeeder` names the institution «الديوان المؤسسي» instead of the placeholder «المؤسسة», since the shell now prints the stored name. |
| 2026-11-11 | Claude | `DocumentRelationTypeSeeder` inserts type 5 `JoinedInto` / «موحَّد مع» (asymmetric, cycles prevented). Existing rows are not overwritten, so a running database gains the type on the next startup. No migration. |
| 2026-11-11 | Claude | Audit entity types gained `Decision appeal` / «اعتراض على قرار» (id 18). | Appeal outcomes are code constants, not a seeded lookup table. |
| 2026-11-11 | Claude | `DecisionTypeSeeder` (order 320, every mode) seeds the five decision types on the base-record document type. Suspicion is activated with destination `INDIVIDUAL_DIWAN` only when that department exists. Also seeds `DECISION_MANAGE` (23 codes, granted to `ADMIN` and `DIWAN_OPERATOR`), file type «قرار», notification «صدر قرار», and audit entity types for decisions and decision types. |
| 2026-11-11 | Claude | `MovementTypeSeeder` seeds a fifth movement type, `MovementType.ToArchiveId` «للحفظ». |
| 2026-11-10 | Claude | Seeds `DEPARTMENT_RECORD_VIEW_ALL` and `DEPARTMENT_RECORD_CORRECT` and grants both to `ADMIN` (22 permissions). |
| 2026-11-09 | Claude | Added `PersonsLookupSeeders.cs` (orders 91-92: `DocumentPersonRoleSeeder` with Defendant as default, `GenderSeeder`); permission catalog 20 codes; `ADMIN` granted `PERSON_VIEW` and `PERSON_MANAGE`; audit entity type `Person`. |
| 2026-11-08 | Claude | Permission catalog gained `SYSTEM_ERRORS_VIEW` (18 codes). |
| 2026-11-04 | Claude | Standard-mode diwan accounts now get a new `DIWAN_OPERATOR` role (document view/create/edit plus `NUMBERING_VIEW` and `NUMBERING_MANAGE`) instead of `USER`: a department must write its own register number (numbers tab, `POST /api/document-numbers/department-registration`) before it can receive a document, and `USER` could neither see the tab nor register. `StandardAccountSeeder` also moves already-seeded accounts to the new role on the next startup (users must log in again for the new permissions). |
| 2026-11-04 | Claude | Added seeding modes: `Seeding:Mode` in appsettings picks `Everything` (the former demo data, default), `Standard` (three diwans — الديوان المركزي, ديوان الفرد, ديوان التحقيق — with a `superadmin` account holding all 17 permissions plus two accounts per diwan, all with password `12345678`) or `None` (reference data and only `superadmin`). New seeders `StandardDepartmentSeeder` (98), `SuperAdminSeeder` (305), `StandardAccountSeeder` (310); the demo seeders now run only in `Everything`. |
| 2026-11-03 | Claude | `UserSeeder` now places `admin` in the Central Diwan and `user` in `DEP-HR` instead of a fixed department id with no row, so documents they create have a real owning department. Existing accounts and documents are not changed. |
| 2026-11-03 | Claude | Added `DOCUMENT_ARCHIVE` to the catalog (16 → 17) and granted it to `ADMIN` only (19 → 20 grants), because `USER` already holds `DOCUMENT_EDIT` and archiving must stay restricted. Both seeders are idempotent, so existing databases receive it on the next startup. |
| 2026-11-02 | Claude | The audit entity-type seed gained a 14th row, `DocumentSchemaVersion` (مخطط حقول الوثيقة), used by the dynamic-fields audit rows. |
| 2026-10-28 | agent | Added `EmployeeSeeder` (Order 97, Development/Staging): 28 demo employees spread across the seeded tree (including the Central Diwan office), idempotent by `EmployeeNumber`, so the department detail card can list real people. |
| 2026-10-28 | agent | Added `DepartmentSeeder` (Order 96, Development/Staging): a 15-department demo organization tree across four levels (Central Diwan → 4 directorates → 7 departments → 3 sections) so the departments screen has a realistic hierarchy; reuses the Central Diwan root, idempotent by `Code`, gated away from Production. |
| 2026-10-26 | Qoder | Extended the audit lookups to 8 action types (`Execute` = 8) and 13 entity types (`Operation` = 13) so action-level audit rows can reference them; startup seeding inserts the new ids idempotently in every environment. |
| 2026-10-25 | opencode | Added `AUDIT_VIEW` and `AUDIT_MANAGE` to the catalog (14 → 16) and granted both to `ADMIN` (17 → 19 grants); extended the audit entity-type lookup to 12 types. |
| 2026-10-20 | Buffy | Added `DocumentNumberScopeSeeder` (Order 88, `DOCUMENT_NUMBER_SCOPES`: central register / department register) and two department event types (`RegisteredInDepartment`, `ReRegisteredInDepartment`) to `DocumentNumberEventTypeSeeder`; registered the new seeder in `Infrastructure/DependencyInjection.cs` (34 lookup seeders). |
| 2026-10-19 | Buffy | Added `InstitutionSettingSeeder` (Order 95) seeding the settings singleton and its `CENTRAL_DIWAN` root department; `PermissionSeeder` now seeds `NUMBERING_MANAGE` and `RoleSeeder` grants it to `ADMIN` (catalog 13 → 14 codes, ADMIN grants 16 → 17). |
| 2026-10-19 | opencode | `PermissionSeeder` now seeds `LOOKUP_MANAGE` and `RoleSeeder` grants it to `ADMIN` (catalog 12 → 13 codes, ADMIN grants 12 → 13); documented the 33 lookup seeders that this README previously omitted, including `LookupSeederBase<T>` and the 41–90 order range. |
| 2026-10-18 | opencode | Lookup seeders added for every reference catalog during the code-string → lookup-table refactor. |
