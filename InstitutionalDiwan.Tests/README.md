# InstitutionalDiwan.Tests — xUnit test suite

> **Status:** Implemented — tests covering domain handlers, department register numbering, the
> receipt gate, the movement routing workflow (including the Central Diwan hub and rejection routing),
> the department inbox/outbox, attachments (atomic first upload, versions, SHA-256 streaming, magic
> bytes), movement participation, the tamper-evident audit chain (hashing, projections, checkpoints,
> integrity reports, redaction, composition-root wiring, real document create/update auditing,
> action-level recording and middleware), seeding, authorization, paging/search/filtering, the caller
> profile, deterministic time, and the generic lookups API.

## Purpose

Unit and integration tests for all layers. Handler tests use hand-written fakes (`Support/`) so a use
case can run without a database; anything that depends on EF behaviour (queries, foreign keys, unique
indexes) runs against a private SQLite in-memory database through `Support/TestContextFactory`.

## Layout

| Folder | Contents |
| --- | --- |
| `Application/` | Handler/validator tests per slice — Identity (users, roles, permissions, employees, access grants, login/register/change password, admin password reset, `GetUserProfileQueryHandlerTests`), Organization/Departments + `InstitutionSettingsHandlerTests`, Correspondence/`Documents` (`DocumentLifecycleHandlerTests`, `ListDepartmentDocumentsQueryHandlerTests`) + `ExternalOrganizationsHandlerTests`, Numbering (`OfficialNumberLifecycleHandlerTests`, `DepartmentRegisterNumberingTests`), Movements (`MovementWorkflowHandlerTests`), Attachments (`AttachmentHandlerTests`), Audit (`AuditDomainTests`, `AuditHandlerTests`), `UnitOfWorkClockTests` (handler-stamped times come from `IUnitOfWork.UtcNow`), `LookupHandlerTests.cs`, and `UiLabelOverrideTests` (domain key/value invariants, get/set/reset handlers incl. the cache version, and the set validator), and `DriveDomainTests` (Module 11 Phase 0: space quota/trash rules, item name/depth/cycle guards, version pending→committed lifecycle, permission grants, deletion-request approval states, edit-session lifecycle, stars, and Phase 1 `InstitutionSetting.UpdateDriveSettings` quota/max-file/extension guards), `DriveHandlerTests`/`DriveDeletionHandlerTests`/`DriveOnlyOfficeHandlerTests` (Phases 2/4 handler suites over `DriveHandlerWorld`), `DriveReadinessTests` (secret-free OnlyOffice + storage readiness flags, `isReady` requires both, blank URLs reported as null), `SettingsPackageSampleTests`/`SettingsPackageSerializerTests`/`ExportSettingsPackageQueryTests` (the version-1 package, its envelope limits and the export handler), `InitialStateInspectorTests` (every `DbSet` classified once, each business table blocking alone, seeds/audit never blocking) and `SettingsImportPlannerTests` (update/skip per entity, parents-first order, and every import guard), and the Phase 5 suites `DriveLifecycleIntegrationTests` (one continuous space→folders→upload→inherited/broken permissions→edit→versions→deletion request→approval→trash→restore→permanent purge→quota scenario), `DriveConcurrencyTests` (quota re-check at commit prevents over-allocation, a burst of editor saves yields unique sequential versions and exact usage, and the unique version-number index rejects a concurrent duplicate) and `DriveSecurityTests` (name/path-traversal rejection, stranger reads get no bytes/URL/versions, cross-file and pending-version isolation, viewer reads but cannot edit). |
| `Storage/` | `LocalFileStorageServiceTests` (layout, streamed checksum, read-back, root-escape guard), `FileSignatureValidatorTests` (PDF/PNG/JPEG/TIFF/ZIP/OLE/SVG magic bytes, extension allow-list, size limit), and `S3DriveStorageServiceTests` (Module 11: offline presigned PUT/GET URL shape, key validation, unconfigured guard, SHA-256 known vectors). |
| `Authorization/` | `PermissionAuthorizationHandlerTests` (policy handler + `Permissions.All` integrity), `DepartmentScopeEvaluatorTests` (primary department, institution/dept-tree scope, temporal assignments incl. `IncludeSubtree` and ended assignments), `DocumentAccessEvaluatorTests` (authorship, grants incl. revoked, scope, confidentiality, movement participation, anonymous). |
| `Persistence/` | `InstallationStateReaderTests` — the guard's EF counts on a fresh and on a lightly used SQLite installation (seeded identity discounted); `DocumentMovementRepositoryTests` — the inbox/outbox queries against a real SQLite database; `AuditLogRepositoryTests` — filtered search, range reads, checkpoint/integrity persistence; `TamperEvidentAuditInterceptorTests` — domain-event projection (including login), sensitive-field redaction, and request-only writes against SQLite; `AuditActionRecorderTests` — the isolated-scope recorder writes one valid chain row without flushing the caller's pending changes; `CorrespondenceAuditIntegrationTests` — real `CreateDocumentCommand`/`UpdateDraftMetadataCommand` handlers through repositories + DbContext + interceptor produce entity audit rows with old/new values; `DocumentViewAccessQueryTests` — the document list SQL returns and counts exactly what `DocumentAccessEvaluator` allows at `VIEW`; `DriveRepositoryTests` — Module 11 tree walks, access-filtered browse (owner/grant/department/break-inheritance/trash), filters/sort/paging, shared-space listing, job expiry lists, and the filtered unique indexes; `DriveAccessEvaluatorTests` — effective role, trash visibility, deletion-approver derivation, and evaluator↔browse-predicate parity for every caller. |
| `Server/` | `OpenApiDocumentationTests` — every controller endpoint must carry an `[EndpointSummary]`, an `[EndpointDescription]`, and a `<param>` description with an example. `Module09DependencyInjectionTests` — the audit repository, appender, action recorder, EF interceptor, hosted jobs, permission policies, and MediatR handlers resolve from the real `AddApplication` + `AddInfrastructure` + `AddInstitutionalAuthentication` composition root. `AuditActionMiddlewareTests` — action-level rows for authenticated calls (create/view), skipping anonymous and non-`/api` requests, and failure recording + rethrow. `UiLabelPolicyTests` — the `UI_LABELS_MANAGE` policy over the real composition root: superadmin role + account name only. |
| `Seed/` | Seeder and pipeline tests — `PermissionSeederTests`, `RoleSeederTests`, `UserSeederTests`, `DepartmentTypeSeederTests`, `DepartmentSeederTests`, `EmployeeSeederTests`, `EmployeeLookupSeederTests` (job-title and contract-type catalogs: stable ids, labels, idempotence, never overwriting an edited label), `SeederRunnerTests`, `SeedingPipelineTests`. |
| `Support/` | Shared test doubles: `TestContextFactory` (SQLite in-memory `DiwanDbContext`), fake repositories/unit-of-work, fake hasher and JWT provider, `DriveTestWorld` (a Module 11 organization: department + head, five users, three spaces, a three-level tree, with repository/evaluator helpers), and `DriveHandlerWorld` (the Phase 2/4/5 handler harness: real SQLite repositories + real access evaluator, an in-memory S3 stand-in, a fake OnlyOffice downloader + HS256 token service, capturing notifications, and per-use-case handler factories). |

### Module 01 regression files

| File | Purpose |
| --- | --- |
| `Application/UpdateDepartmentCommandHandlerTests.cs` | Tests department updates, manager/notes behavior, root-preserving edits of the designated hub, and nullable/empty/500/501-character notes validation. |
| `Application/MoveDepartmentCommandHandlerTests.cs` | Tests hierarchy guards and no-op root moves of the designated hub; supplies the settings repository dependency. |
| `Application/DeleteDepartmentCommandHandlerTests.cs` | Tests deactivation and active-child guards with the settings repository dependency. |
| `Application/PermanentlyDeleteDepartmentCommandHandlerTests.cs` | Tests the permanent delete: an unreferenced department is removed and saved, while a missing row, the Central Diwan, the archive diwan, any child (even inactive) and a row still referencing the department each answer their conflict with nothing written. |
| `Persistence/DepartmentRepositoryTests.cs` | Over SQLite: an unreferenced department reports no children and no links and can be removed; an employee (which has no configured foreign key) and an inactive child are both found by the model-driven `IsInUseAsync` / `HasChildrenAsync`. |
| `Application/ActivateDepartmentCommandHandlerTests.cs` | Tests missing/inactive parents without mutation or saving, parent-first activation, root activation, and already-active behavior. |
| `Application/InstitutionSettingsHandlerTests.cs` | Tests hub update/move/delete protection before and after a real settings transfer, inactive/null hub and invalid lookup/employee branches, and logo-length/required-hub validation. |
| `Application/InstitutionLogoTests.cs` | The institution logo: the image kind is read from the bytes (PNG, JPEG, WebP, plain SVG); empty, oversized, non-image and script-bearing SVG files are refused; set, replace, remove and read, the setting's `LogoUpdatedAt` version, and the public branding. |

### Module 02 security regression files

| File | Purpose |
| --- | --- |
| `Server/JwtSecurityPipelineTests.cs` | Runs real JWT bearer authentication, MVC auth/lookup/identity-options endpoints, identity handlers, and scoped repositories over private SQLite + loopback Kestrel; covers stale-session revocation, forced-change recovery, inactive-role filtering, mandatory stamps, credential non-disclosure, concurrent-login compatibility, and the exact picker-permission matrix for department and user options. |
| `Authorization/DepartmentScopeEvaluatorTests.cs` | Verifies live account/scope checks before primary/global grants and half-open temporal assignment windows. |
| `Application/UserRoleCommandHandlerTests.cs` | Verifies inactive role assignment fails without mutation or save, alongside existing grant/revoke behavior. |
| `Application/IdentityAdminCorrectnessTests.cs` | Covers department-assignment overlap rejection (including shared inclusive endpoints and open-ended intervals), ended rows retained as history, admin history vs. effective-permission semantics (inclusive dates, active roles only), and scope-type validation/handler rejection before saving. |
| `Application/RevokeDocumentAccessCommandHandlerTests.cs` | Grant revocation, missing/revoked conflicts, and rejection without mutation when the route document does not own the grant. |
| `Application/IdentityOptionQueryHandlerTests.cs` | Username search/paging for the user picker, inactive rows retained for labelling, and minimal `userId`/`username`/`isActive` projection. |

## Conventions

- One test class per use case (handler + validator), named `...Tests`; assertions use xUnit's built-in
  `Assert` with `Assert.True(result.IsSuccess)` / `result.Error.Code` checks.
- Handler tests construct the handler directly (`internal` handlers are visible via
  `InternalsVisibleTo("InstitutionalDiwan.Tests")` on the Application and Infrastructure projects).
- Database-backed tests use `TestContextFactory.Create()`, which returns a context over an open SQLite
  `:memory:` connection that is disposed with the test.
- Seeding assertions count rows (lookup totals, `Permissions.All` length, role grants) so a new
  permission or lookup must be reflected in the tests — keeping the seed catalog and the tests in sync.

## Notable coverage

- `LookupHandlerTests` exercises the slug registry (all 33 catalogs), active/inactive listing, unknown
  slug → 404, missing entry → 404, duplicate id → 409, read-only catalog → 400, relabel, and the
  reference-in-use guard → 409 (including a reference held through a nullable FK), all against SQLite.
- `DepartmentRegisterNumberingTests` covers the per-department register: typed number + date stored
  without touching the central number, a second arrival that keeps the number and appends a date, a
  conflicting second number → 409, the same number allowed in two departments, a missing department
  registry → 409, a draft without a central number → 409, a taken number → 409, `Cancel` still finding
  the central row when department entries exist, and the receipt gate (blocked, then allowed and
  stamped with the register number).
- `MovementWorkflowHandlerTests` covers the routing workflow end to end: opening a movement (only a
  REGISTERED document, one active movement per document, the source department taken from the caller),
  the Central Diwan hub (ordinary → ordinary refused, ordinary → hub allowed, redirect re-checked),
  send, receive, complete, reject (routed back to the hub as a new sent step; a hub rejection stays
  rejected), return, redirect, close, and cancel, plus a stale step id → 409 — plus the movement
  queries and the department inbox/outbox (the document waiting for the destination, the document
  still out, and a department outside the caller's scope → 403).
- `DocumentMovementRepositoryTests` runs the inbox/outbox queries against SQLite: a sent movement lands
  in the destination's inbox and the sender's outbox, a draft lands in neither, a closed movement lands
  in neither, a rejected document comes back to the sender's inbox, and a redirect moves the custody —
  the new destination gets the inbox, the redirecting department keeps the outbox.
- `AttachmentHandlerTests` covers Module 06: creating a file (MANAGE required), the atomic first upload
  (file + version 1 in one save), uploading a version (checksum recorded, current version flipped,
  invalid signature and archived file refused), downloading (DOWNLOAD required), verifying checksums,
  and listing a document's files.
- `DocumentAccessEvaluatorTests` covers movement participation: the current step's sender/receiver
  gets VIEW/DOWNLOAD outside the owning department, a draft step grants nothing, and a confidential
  document still requires an explicit grant.
- `DocumentViewAccessQueryTests` runs a matrix over every scope type, confidentiality level, grant state
  (valid, expired, revoked, someone else's), authorship, and movement state (sent, sent by the caller,
  not dispatched, closed, redirected away, secret) against SQLite, and asserts the list and its count
  equal the evaluator's answers. `DocumentReadAccessHandlerTests` covers the 403/404 order of every
  single-document read. `DocumentWriteAccessHandlerTests` covers the write levels (`DOWNLOAD` for edits,
  `MANAGE` for cancel), that a denied write changes nothing, and who those levels admit under the real
  evaluator.
- `LocalFileStorageServiceTests` writes real temp files to prove the `{Year}/{Month}/{DocumentId}`
  layout, one-pass SHA-256, read-back, missing-file behaviour, and refusal of a `../` path escape.
- `AuditDomainTests` covers the SHA-256 chain: the first row links to genesis, a valid chain verifies,
  tampering with a stored field breaks the recomputed hash, a wrong previous hash breaks the link,
  UTC/millisecond normalization survives a round-trip, and `Reseal` re-chains onto a new predecessor.
- `AuditHandlerTests` covers the audit use cases: search appends a self-audit entry, a checkpoint
  verifies before sealing and refuses an empty range, integrity checks record pass or fail, and both
  commands no-op with `Audit.NoAuditLogs` when the chain is empty.
- `AuditLogRepositoryTests` covers SQL-side filtering and paging, ordered range reads, the unique
  previous-hash guard that prevents a chain fork, and checkpoint / integrity-report persistence
  against SQLite.
- `TamperEvidentAuditInterceptorTests` proves domain events become audit rows with request metadata,
  multiple entries chain in order, password/secret fields never reach `OldValuesJson`/`NewValuesJson`,
  writes outside an HTTP request produce no automatic audit row, audit rows are not re-audited, and a
  login produces a `Login` row attributed to the user.
- `CorrespondenceAuditIntegrationTests` is the end-to-end proof that ordinary writes are audited: the
  real create-document handler (document Created + Update + official-number Create rows) and the real
  update-draft handler (an Update row with parseable old/new Title) run through the actual
  repositories, `DiwanDbContext`, and `TamperEvidentAuditInterceptor`, stamped with actor, department,
  IP, and correlation id, over an intact chain.
- `AuditActionRecorderTests` builds the recorder over a real SQLite context and proves it commits from
  an isolated scope: a pending unsaved `Role` in the request scope is not persisted, and exactly one
  valid chain row is written with actor/department/IP/correlation.
- `AuditActionMiddlewareTests` covers action-level auditing: an authenticated POST maps to
  `CORRESPONDENCE`/`Create`/`Operation` with actor, department, and request metadata; a GET maps to
  `View`; anonymous `/api/auth/login` and non-`/api` paths are skipped; an exception records status 500
  plus the error type and is rethrown.
- `Module09DependencyInjectionTests` locks the Module 09 composition root: `IAuditLogRepository`,
  `AuditLogAppender`, `IAuditActionRecorder`, `IRequestContext`, `ITransactionManager`,
  `IDateTimeProvider`, and `TamperEvidentAuditInterceptor` resolve; the interceptor is attached to
  `DiwanDbContext`; both audit hosted services are registered; `AUDIT_VIEW` / `AUDIT_MANAGE` policies
  exist; and all four audit MediatR handlers resolve.
- `SeedingPipelineTests` runs the full ordered seeder set per environment and asserts the resulting
  permission/role/lookup counts, including idempotency on repeated runs.

## Implementation status

| Item | State |
| --- | --- |
| Module 01 correctness regressions | 24 cases added; build/test execution deferred while the API is running. |

## Change Log

| Date | Author | Change |
| --- | --- | --- |
| 2026-12-01 | Buffy | `EmployeeLeaveListTests` (6 tests: year and labels, paid filter, department descendants, search by name and note, paging order, out-of-range year) plus `FakeEmployeeRepository.ListByIdsAsync`, `FakeEmployeeLeaveRepository.ListPagedAsync` and the `ListAllLeaves` case in `EmployeesControllerPermissionsTests`. |
| 2026-11-30 | Buffy | `EmployeeLookupSeederTests` and `SeedingPipelineTests` now expect 38 seeded job titles (the generic ten plus the 28 judicial/administrative titles at ids 1001–1028). 1445 tests pass. |
| 2026-11-30 | Buffy | Phase 6 of `plans/employee-hr-basics.md`: `EmployeeSeederTests` and `SeedingModeTests` now seed the job-title/contract-type catalogs before employees and assert `JobTitleId` instead of the dropped `JobTitleAr`; command tests no longer pass a free-text title. 1445 tests pass. |
| 2026-11-30 | Buffy | Phase 5 of `plans/employee-hr-basics.md`: added `Server/EmployeesControllerPermissionsTests` (read actions require `EMPLOYEE_VIEW`, writes `EMPLOYEE_MANAGE`, no anonymous access) and moved the permission counts to 27 codes / 29 grants (`PermissionAuthorizationHandlerTests`, `PermissionSeederTests`, `RoleSeederTests`, `SeedingPipelineTests`). 1445 tests pass. |
| 2026-11-30 | Buffy | Phase 4 of `plans/employee-hr-basics.md`: added `Application/EmployeeLeaveTests` (13 cases: range and day count, overlap, cross-year refusal, paid-entitlement overflow, unpaid ignoring the entitlement, per-employee vs institution entitlement, other-employee delete, the 15-day floors) and `FakeEmployeeLeaveRepository`; `SeedingPipelineTests` now expects `LeaveTypeSeeder` (46 Development / 43 Production), `EmployeeLookupSeederTests` covers the leave types, and the catalog list includes `leave-types`. 1431 tests pass. |
| 2026-11-30 | Buffy | Phase 3 of `plans/employee-hr-basics.md`: `Application/EmployeeTransferTests` (entity validation, transfer success/same department/future date/before hire date/unknown department, history ordering and 404) plus appointment/transfer-line cases in the create and update handler tests. 1403 → 1418. |
| 2026-11-30 | Buffy | Phase 2 of `plans/employee-hr-basics.md`: `Application/EmployeeHrTests` (hire-date window and fallback, national-id normalization/length, catalog-id bounds, both validators, update keeping the stored hire date), new create-handler cases (HR fields with catalog labels, unknown job title, duplicate national id) and an update duplicate-national-id case. 1389 → 1403. |
| 2026-11-29 | Buffy | Added `Application/PermanentlyDeleteDepartmentCommandHandlerTests` (6 cases: success, not found, both designated diwans, any child, any referencing row) and `Persistence/DepartmentRepositoryTests` (3 cases over SQLite, including the employee link that has no configured foreign key). Suite green at 1385. |
| 2026-11-29 | Buffy | Phase 3 of `plans/institution-settings-transfer.md`: added `Application/InitialStateInspectorTests` (every `DbSet` classified exactly once, each business table blocking alone, seeds/audit exempt, the `TargetNotEmpty` refusal) and `Application/SettingsImportPlannerTests` (the shipped sample against a pristine target, update vs skip, parents-first order, and every reference/identity/password/last-administrator guard), plus `Persistence/InstallationStateReaderTests` over SQLite. 74 tests in the new scope pass. |
| 2026-11-29 | Buffy | Phase 2 of `plans/institution-settings-transfer.md`: added `Application/SettingsPackageSerializerTests` (the sample file reads back, a written package round-trips with Arabic intact, and empty/foreign/newer/unknown-section/too-deep/oversized envelopes each fail with their own code), `Application/ExportSettingsPackageQueryTests` (every section mapped by natural key, no password/logo in the output, superadmin-only UI labels, subset export, missing settings row), and seed-id pins to `SettingsPackageSampleTests`; the full suite passed 1276/1276 before this phase. |
| 2026-11-29 | Buffy | Phase 0–1 of `plans/institution-settings-transfer.md`: added `Application/SettingsPackageSampleTests` (the shipped `examples/settings-package.sample.json` declares the format/version, carries the seven documented sections, names no logo/secret, and has only references that resolve inside the file), and moved the permission counts to 26 codes in `PermissionAuthorizationHandlerTests`, `PermissionSeederTests` and `SeedingPipelineTests`. |
| 2026-11-22 | Buffy | Added `Application/DriveReadinessTests` (4 cases) for the new secret-free readiness query: all configured → `isReady` with the resolved callback URL, missing JWT secret or disabled editing → not configured, storage flag propagated, and blank URLs reported as null. `DriveHandlerWorld` gained the `Readiness()` factory and `InMemoryDriveStorage.IsConfigured`. |
| 2026-11-20 | Qoder | Drive Phase 5 (`plans/module-11-drive-backend.md`): added `Application/DriveLifecycleIntegrationTests` (one continuous full-lifecycle scenario over real SQLite repositories + the real evaluator + in-memory S3), `Application/DriveConcurrencyTests` (quota re-check at commit, a 20-save editor burst with unique sequential versions and exact usage, and a second `DiwanDbContext` over the same connection proving the unique version-number index rejects a concurrent duplicate) and `Application/DriveSecurityTests` (name/path traversal, stranger reads, cross-file/pending-version isolation, viewer read-not-edit); extended `Support/DriveHandlerWorld` with file-content/download-url/version-list factories and `DriveDeletionHandlerTests` with `Purge_WithTrackedEditSession_RemovesSessionAndVersions`. The integration test surfaced a real `DrivePurgeService` bug (tracked edit-session removal before the version purge), now fixed. 14 new tests; `dotnet test` now 1264, `dotnet build` 0 errors. |
| 2026-11-19 | Qoder | Drive Phase 2 (`plans/module-11-drive-backend.md`): `Application/DriveHandlerTests` + `Application/DriveDeletionHandlerTests` over the new `Support/DriveHandlerWorld` harness (real SQLite repositories + real access evaluator, in-memory S3 stand-in, capturing notifications) — spaces/quota, folders/move/cycle, access-filtered browse, stars, upload initiate/complete (size/signature/checksum/quota), version restore, permissions + break-inheritance, deletion request/approve/reject/cancel/direct (head + ADMIN fallback), trash restore/purge. Fixed a purge FK-cycle bug (`CurrentVersionId` Restrict vs version Cascade). 1223 tests pass. |
| 2026-11-19 | Qoder | Drive Phase 1 (`plans/module-11-drive-backend.md`): `Persistence/DriveRepositoryTests` + `Persistence/DriveAccessEvaluatorTests` (incl. evaluator↔SQL parity), `Storage/S3DriveStorageServiceTests`, `Support/DriveTestWorld`, and `UpdateDriveSettings` domain tests; seeder counts updated (2 storage providers, 24 audit entity types, 17 notification types). 1182 tests pass. |
| 2026-11-19 | Qoder | Drive Phase 0 (`plans/module-11-drive-backend.md`): `Application/DriveDomainTests.cs` (66 tests over the seven Drive entities); permission-count assertions updated to 25 codes / 28 role grants (`PermissionAuthorizationHandlerTests`, `PermissionSeederTests`, `RoleSeederTests`, `SeedingPipelineTests`). 1130 tests pass. |
| 2026-11-17 | Qoder | UI labels, Phase 0: `Application/UiLabelOverrideTests.cs` (29 tests: domain invariants, get/set/reset handlers, cache version, validator), `Server/UiLabelPolicyTests.cs` (5 tests: the `UI_LABELS_MANAGE` policy accepts only the SUPER_ADMIN role **and** the `superadmin` account name, through the real composition root) + `Support/FakeUiLabelOverrideRepository.cs`; `SeedingPipelineTests` expects 19 audit entity types. 1064 tests pass. |
| 2026-11-15 | Qoder | Security (H1): `UserSeederTests` expects demo accounts to require a password change on first login. |
| 2026-11-15 | Qoder | Security (H3): `Application/RegistryScopeHandlersTests` locks numbering-registry CRUD to the caller's department scope (hidden out-of-scope registries answer `RegistryNotFound`, out-of-scope targets answer `RegistryOutOfScope`), with scope-filter cases added to `ListRegistriesQueryHandlerTests` and `GetRegistryByIdQueryHandlerTests`. |
| 2026-11-15 | Qoder | Security (M2): `Infrastructure/LoginAttemptTrackerTests` (real `MemoryCache`, case-insensitive keys) and `Application/LoginThrottleTests` (lockout after five failures, reset on success, unknown usernames counted); `JwtSecurityPipelineTests` registers the memory cache and login tracker, `UnitOfWorkClockTests` and the fakes gain the new handler dependency. |
| 2026-11-15 | Qoder | Security (M3): `Infrastructure/PasswordHasherTests` (round trip at 600k iterations, legacy-hash rehash detection, dummy hash) and the silent-rehash cases in `LoginThrottleTests` (no `UpdatedAt` change, forced-change accounts keep their hash); `FakePasswordHasher` gains `NeedsRehash`/`DummyHash`. |
| 2026-11-15 | Qoder | Security (M1): `RegisterCommandHandlerTests` now expects an inactive self-registered account pending administrator activation. `dotnet test` now 1030. |
| 2026-11-13 | Claude | Targets `net11.0` with EF Core Sqlite 11.0.0; `RelationsTests` uses `ExecuteSqlAsync`. All 1000 tests pass. |
| 2026-11-12 | Claude | Added `Application/InstitutionLogoTests.cs`; `FakeInstitutionSettingRepository` keeps a logo. `dotnet test` now 1000. |
| 2026-11-11 | Claude | `Persistence/DepartmentRegisterFieldTypeFilterTests`: number, date (calendar day), boolean and select filters, two filters combined with AND, and sorts by number, date and boolean fields on record values. The field sort now breaks ties by register number. 984 tests pass. |
| 2026-11-11 | Claude | `DepartmentRegisterPageTests.FilterSearchAndSortReadOnlyTheLatestVisit` (a line with two visits); the test world seeds the re-registration event. 979 tests pass. |
| 2026-11-11 | Claude | Register page field-value filters: SQLite test (contains, equals, other version, no match) and two handler tests (a version is required; unknown field refused; typed filter handed to the query). 978 tests pass. |
| 2026-11-11 | Claude | Department register page: `Application/DepartmentRegisterEntriesHandlerTests` (scope, form checks, sort mapping, forms list) and `Persistence/DepartmentRegisterPageTests` (SQLite: filters, paging, form-version values, search, field sort, hidden titles). 975 tests pass. |
| 2026-11-11 | Claude | Slice D: a join creates a `JoinedInto` relation, a cycle or a hidden principal file is refused, a separating decision on the joined file is refused, canceling the join removes the relation, and the principal file's decisions stay hidden from a caller who cannot view it. |
| 2026-11-11 | Claude | Appeal slice: status transitions, a non-appealable decision, an accepted appeal that allows a new decision, an appeal on an archived document, scope over the issuer or the appellant, and a SQLite round trip. Audit entity types are now 18. 946 tests pass. |
| 2026-11-11 | Claude | Decision slice: `Application/DecisionTests` (type activation, snapshot, one in-force decision, holding department, document-type link, join refused, number uniqueness) and `Persistence/DecisionPersistenceTests` (the register hides documents the caller cannot view; the database keeps one in-force decision and a canceled number). Permission, role and seed counts moved to 23. 940 tests pass. |
| 2026-11-11 | Claude | Added `Application/ArchiveDiwanRouteTests.cs` (the full route to the archive diwan, archive and reopen custody, the routing rules, the settings checks) and an archive-diwan parity case in `Persistence/DocumentViewAccessQueryTests`; `FakeDocumentMovementRepository.HasActiveMovementsAsync` now follows the movements' status. 926 tests pass. |
| 2026-11-10 | Claude | Department renumbering: four handler tests in `DepartmentRegisterNumberingTests` (link both ways, reuse and repeat, taken number, first arrival) and a SQLite test in `DocumentRegisterNumberFilterTests` for the filtered unique index and search by either number. |
| 2026-11-10 | Claude | Added `DepartmentRecordTests` and `FakeDepartmentRecords`; partial-index persistence tests; permission counts are now 22; a same-day return is a second visit. |
| 2026-11-09 | Claude | Added `TableExcelWriterTests`. |
| 2026-11-09 | Claude | Added `DocumentRegisterNumberFilterTests`. |
| 2026-11-09 | Claude | Added `DocumentDisplayNameTests`. |
| 2026-11-09 | Claude | Added `PersonDomainTests`, `PersonRepositoryTests` (real SQLite: access limits, spelling folding, timeline merge) and `FakePersonRepository`. |
| 2026-11-08 | Claude | Added `SystemErrorStoreTests`; permission counts are now 18. |
| 2026-11-08 | Claude | Added `DocumentFieldBehaviorDomainTests` and `DocumentFieldBehaviorPersistenceTests`; `FakeDocumentFieldOptionResolver` for handlers that resolve sourced options. |
| 2026-11-04 | Claude | `Persistence/NotificationsTests.cs` gained three tests (inbox search with literal wildcards, every sort key with stable paging, per-type unread counts). 743 tests pass. |
| 2026-11-03 | Claude | Added `Persistence/NotificationsTests.cs` (22 tests: aggregate limits and URL rules, publisher recipient rules incl. confidentiality and inactive users, owner-only inbox commands, purge, outbox delivery, backoff and dead letter) plus `Support/FakeNotificationPublisher.cs` and `Support/ThrowingLogger.cs`. Seeding tests now expect 11 notification types. 740 tests pass. |
| 2026-11-03 | Claude | Added `Persistence/RelationsTests.cs` (Module 08 on a real SQLite database with the real repositories: create and remove rules, symmetric and duplicate links, direct and indirect cycles per type, archived and cancelled documents, access checks, list, graph and history reads with hidden documents, foreign keys, unique and CHECK constraints, and the audit rows for create and remove) and `Server/DocumentRelationsControllerTests.cs` (permissions and routes). `dotnet test` now 718. The cycle lock (`sp_getapplock`) only runs on SQL Server, so it is not exercised here. |
| 2026-11-03 | Claude | `Seed/UserSeederTests` now checks that the demo accounts land in the Central Diwan and `DEP-HR`, that a missing department fails with a clear message, and that existing accounts keep their department and need no department rows; 524 to 527 tests. |
| 2026-11-03 | Claude | Added reachable-department cases (department scope, institution-wide scope) to `GetUserProfileQueryHandlerTests`, and registered the evaluator in the `JwtSecurityPipelineTests` host, whose `/api/auth/me` now needs it. `dotnet test` now 681. |
| 2026-11-03 | Claude | Added custody cases to `MovementWorkflowHandlerTests` (each action from the sender, the receiver and an unrelated department, and custody following a rejection) and write cases to `OfficialNumberLifecycleHandlerTests` and `DepartmentRegisterNumberingTests`. `dotnet test` now 679. |
| 2026-11-03 | Claude | Added access cases for the movement and number reads, the inbox row and the department register to `MovementWorkflowHandlerTests`, `OfficialNumberLifecycleHandlerTests` and `DepartmentRegisterNumberingTests`, and held `ListViewableIdsAsync` equal to the evaluator in `DocumentViewAccessQueryTests`. `dotnet test` now 669. |
| 2026-11-03 | Claude | Added `Application/DocumentWriteAccessHandlerTests.cs` for document-level access on writes; `FakeDocumentAccessEvaluator` gained `DownloadableDocuments` and `AllowAll`. `dotnet test` now 664. |
| 2026-11-03 | Claude | Added `Persistence/DocumentViewAccessQueryTests.cs` and `Application/DocumentReadAccessHandlerTests.cs` for document-level `VIEW` access on reads; `FakeDocumentRepository.ListPagedAsync` takes the access and `FakeDepartmentScopeEvaluator` gained `InstitutionWide`. `dotnet test` now 651. |
| 2026-11-03 | Claude | Added `Server/ArchivingControllersTests.cs` (permissions and routes), `Server/GlobalExceptionHandlingMiddlewareTests.cs` (concurrency conflicts answer 409) and archiving cases in `AuditActionMiddlewareTests`. `dotnet test` now 637. |
| 2026-11-03 | Claude | Added `Application/ArchivingHandlerTests.cs` (archive and unarchive paths, history, search scoping, and the freeze across all eight write paths), `Persistence/SavedSearchHandlerTests.cs` (saved search use cases on a real database, including moving the default through the filtered index) and `Support/FakeArchivingRepositories.cs`. `dotnet test` now 616. |
| 2026-11-03 | Claude | Added `Persistence/ArchivingRepositoryTests.cs` (search filters and paging, latest-event selection, foreign keys and unique indexes, archive audit rows, and a matrix proving the search and `DocumentAccessEvaluator` agree for every scope type, confidentiality level and grant state) and scope-set cases in `DepartmentScopeEvaluatorTests`. `dotnet test` now 562. |
| 2026-11-03 | Claude | Added `Application/ArchivingDomainTests.cs` (18 cases: archive and unarchive transitions, location and reason rules, the freeze on archived documents, `SavedSearch` and `DocumentArchiveEvent` limits) and raised the permission and grant counts for `DOCUMENT_ARCHIVE` (17 permissions, 20 grants). `Document.Archive`/`Unarchive` had no coverage before this. |
| 2026-11-02 | Claude | Dynamic fields, Phase 4: `DocumentFieldHandlerTests` gained a test that a new required field in a later version does not block registering a document pinned to the old one, and a validator test; 522 to 524 tests. |
| 2026-11-02 | Claude | Dynamic fields, Phase 3: added `Server/DocumentFieldsControllerTests.cs` (permission policy contract of the new endpoints); the OpenAPI documentation tests now cover the new routes; 519 to 522 tests. |
| 2026-11-02 | Claude | Dynamic fields, Phase 2: added `Application/DocumentFieldHandlerTests.cs` (field/draft/publish/discard lifecycle, settings validation, pinning that survives a new publish, value replacement and lock, required-field gate before numbering, queries), a real-interceptor audit test for schema publishing in `Persistence/CorrespondenceAuditIntegrationTests.cs`, fakes in `Support/FakeDocumentFieldRepositories.cs`; audit entity-type seed count 13 to 14; 508 to 519 tests. |
| 2026-11-02 | Claude | Added `Persistence/DocumentDynamicFieldsRepositoryTests.cs` (SQLite: schema round trip incl. the JSON options column, draft/published/next-number lookups, one-draft-per-type and unique-key indexes, persisting and replacing a draft's values, pinned version cannot be deleted); 502 → 508 tests. |
| 2026-11-02 | Claude | Added `Application/DocumentDynamicFieldsDomainTests.cs` (dynamic-field keys, settings rules, value parsing per data type, regex mismatch and timeout, frozen published versions, `CreateDraftFrom`, document pinning, required-field gate); 487 → 502 tests. |
| 2026-10-28 | Qoder | Module 03 Phase 2: the picker matrix now expects `DOCUMENT_VIEW` to read department options (users stay restricted), matching the server change that lets read-only registry users resolve owning-department labels; 487 tests pass. |
| 2026-10-28 | Qoder | Module 03 Phase 0: added `IdentityOptionQueryHandlerTests` and a real-pipeline picker-permission matrix (departments open to document permissions, users limited to `USER_MANAGE`/`ACCESS_GRANT_MANAGE`/`DOCUMENT_EDIT`); 480 → 487 tests. |
| 2026-10-28 | Qoder | Add designated-hub protection/transfer regressions for update, move, and delete; preserve root edits and no-op moves; cover parent-first activation, logo/notes boundaries, and missing settings-validation branches. Update handler constructor call sites; defer build/test until the running API is stopped. |
| 2026-10-28 | Qoder | Added `Seed/EmployeeSeederTests` (28 demo employees attached to every department, idempotency, existing numbers kept, missing-tree failure, environment gating), extended `ListEmployeesQueryHandlerTests` with the department filter (exact, descendants, unknown department), and wired `EmployeeSeeder` into `SeedingPipelineTests`. 398 → 406 tests. |
| 2026-10-28 | Qoder | Added `Seed/DepartmentSeederTests` (four-level demo tree under the Central Diwan root, depth assertion, environment gating, idempotency, existing rows untouched, missing-root failure) and wired `DepartmentSeeder` into `SeedingPipelineTests`. 393 → 398 tests. |
| 2026-10-28 | agent | Added `Application/ResetUserPasswordCommandHandlerTests` (hash replaced, old password no longer verifies, `MustChangePassword` forced, single save, missing user → `Identity.UserNotFound`) and `ResetUserPasswordCommandValidatorTests` (empty id, blank password, too-short password). 386 → 393 tests. |
| 2026-10-26 | Qoder | Added `Persistence/CorrespondenceAuditIntegrationTests` (real document create/update commands write entity audit rows), `Persistence/AuditActionRecorderTests` (isolated scope), and `Server/AuditActionMiddlewareTests` (create/view/skip/failure rows); extended the interceptor login case, the composition-root test, lookup seeding (8 action / 13 entity types), and the seeding counts. 378 → 386 tests. |
| 2026-10-26 | Qoder | Added `Server/Module09DependencyInjectionTests` to prove Module 09 is injected through the production composition root (audit repository/appender, EF interceptor, hosted jobs, permission policies, MediatR handlers). 375 → 378 tests. |
| 2026-10-25 | Buffy | Added the `AuditDomainTests.Reseal` case after audit appends were serialized under a chain lock. 374 → 375 tests. |
| 2026-10-25 | opencode | Added Module 09 coverage: `AuditDomainTests`, `AuditHandlerTests`, `AuditLogRepositoryTests`, and `TamperEvidentAuditInterceptorTests`, plus audit fakes and lookup seeding. 348 → 374 tests. |
| 2026-10-25 | opencode | Added coverage for the missing Module 02/05/06 gaps: Central Diwan routing, rejection routing to the hub, stale-step refusal, movement participation, and the atomic first upload. 338 → 348 tests. |
| 2026-10-25 | opencode | Added Module 06 coverage: `Application/AttachmentHandlerTests` (create/upload/archive/list/download/verify), `Storage/LocalFileStorageServiceTests`, and `Storage/FileSignatureValidatorTests`, with shared attachment fakes. 312 → 338 tests. |
| 2026-10-22 | Buffy | Added `GetUserProfileQueryHandlerTests` (authenticated projection + unauthenticated 401), `ListDepartmentDocumentsQueryHandlerTests` (department filter, paging, 404, out-of-scope 403), and `UnitOfWorkClockTests` (document, numbering, and login writes all carry the unit of work's instant). 303 → 312 tests. |
| 2026-10-22 | opencode | Extended the list-handler tests for the paged contracts (documents, users, employees, external organizations) with cases for paging, clamping, search, sorting, and filtering; the fakes now implement `ListPagedAsync`. 294 → 303 tests. |
| 2026-10-21 | opencode | Added `Application/MovementWorkflowHandlerTests` (routing workflow + inbox/outbox) and `Persistence/DocumentMovementRepositoryTests` (the queue queries against SQLite); extended `FakeDocumentMovementRepository` with the list/queue members. |
| 2026-10-20 | Buffy | Added `DepartmentRegisterNumberingTests` (11 cases) for department register entries and the register-gated receipt; updated the seeding pipeline expectations for the new `DOCUMENT_NUMBER_SCOPES` lookup and the two department event types, and extended the fakes with the new repository members. |
| 2026-10-19 | Buffy | Added `InstitutionSettingsHandlerTests`, `ExternalOrganizationHandlerTests`, `DocumentLifecycleHandlerTests`, `OfficialNumberLifecycleHandlerTests`, `DepartmentScopeEvaluatorTests`, and `DocumentAccessEvaluatorTests` (60+ new tests) with shared fakes in `Support/FakeServiceRepositories.cs`; updated the permission (13 → 14), role-grant (16 → 17), department-type (4 → 5), and seeder-count expectations for `NUMBERING_MANAGE` and the new `InstitutionSettingSeeder`. |
| 2026-10-19 | opencode | Added `Application/LookupHandlerTests.cs` (13 tests over the generic lookups API) and updated the permission/role/seeding counts for the new `LOOKUP_MANAGE` permission; documented the project layout in this README. |
