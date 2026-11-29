# Application / Features

> **Status:** Partially implemented — `Lookups` (generic reference-catalog CRUD), Identity (`Login`,
> `Register`, `ChangePassword`, `Users`, `Roles`, `Permissions`, `Employees`, `AccessGrants`),
> Correspondence/`Documents` (full Module 03 lifecycle) and `ExternalOrganizations`, Organization
> (`Departments`, `InstitutionSettings`), Numbering (`Registries`, `Numbers`), the whole
> Movements slice (routing workflow + inbox/outbox), Attachments (Module 06), and Audit (Module 09)
> are live; Archiving (Module 07) and Relations (Module 08) are live; SystemTransfer ships the
> institution-settings package export plus the initial-state guard and the pure import planner;
> Notifications is target design. The unbounded list queries are
> server-paged, searchable, sortable, and — for documents — addressable as one department's register.

## Purpose

Organizes all use cases (Commands, Queries, Validators, DTOs, and Domain Event Handlers) by the 10
InstitutionalDiwan modules using **vertical feature slices**. Each module folder is self-contained:

```
Features/<Module>/
  Commands/      <Command> + <CommandHandler> + <CommandValidator>
  Queries/       <Query>  + <QueryHandler>  + optional <QueryValidator>
  Dtos/          Request/response DTOs specific to the slice
  EventHandlers/ IDomainEventHandler<TDomainEvent> implementations
```

One folder per use case (`Features/Correspondence/Commands/CreateDraftDocument/`) is preferred over
grouping by technical type, so a slice can be read top-to-bottom.

## Planned use cases per module

### Lookups (cross-module)

### Persons (cross-module)

People named on documents who are not system users. See [`Persons/README.md`](Persons/README.md).

### Exports (cross-module)

Excel workbook of a table the caller has on screen. See [`Exports/README.md`](Exports/README.md).

### System transfer (cross-module)

Portable institution-settings package: settings + Drive defaults, every reference catalog, the
organization tree, employees, roles, accounts with temporal scopes, and UI labels. See
[`SystemTransfer/README.md`](SystemTransfer/README.md).

- **Queries:** `ExportSettingsPackageQuery` ✅ (Phase 2 of `plans/institution-settings-transfer.md`);
  the preview and import use cases are Phase 4.
- **Import planning (Phase 3):** `InitialStateInspector` + `IInstallationStateReader` report the
  target's blockers, and `SettingsImportPlanner` turns a package and a target snapshot into a
  per-row plan with every guard — no endpoint writes yet.

- **Implemented:** `ListLookupEntriesQuery` ✅, `GetLookupEntryByIdQuery` ✅, `CreateLookupEntryCommand` ✅,
  `RelabelLookupEntryCommand` ✅, `DeactivateLookupEntryCommand` ✅ (rejects an entry that is still
  referenced by another table with `Lookup.EntryInUse`), `ActivateLookupEntryCommand` ✅; see
  [`Lookups/README.md`](Lookups/README.md)

### Organization (Module 01)
- **Commands:** `CreateDepartmentCommand` ✅ (creates under an optional active parent; validates the department type exists and is active; rejects duplicate codes with `Department.CodeAlreadyExists`), `UpdateDepartmentCommand` ✅ (renames, moves parent with self/cycle/inactive guards, updates the external-correspondence policy), `MoveDepartmentCommand` ✅ (dedicated reparent with full-subtree cycle validation → `Department.CyclicHierarchy`), `DeleteDepartmentCommand` ✅ (soft delete via `Deactivate`, blocked by `Department.HasActiveChildren`), `PermanentlyDeleteDepartmentCommand` ✅ (removes a department only when nothing points at it — no child department, no employee or record, and not a designated diwan; 409 `Department.HasChildren` / `Department.InUse`), `ActivateDepartmentCommand` ✅, `UpdateInstitutionSettingsCommand` ✅ (validates the Central Diwan department is an active root of type `CENTRAL_DIWAN`; moving it requires a transfer reason; numbering mode/reset policy checked against their lookups — see [`Organization/InstitutionSettings/README.md`](Organization/InstitutionSettings/README.md))
- **Queries:** `GetDepartmentTreeQuery` ✅ (root nodes with nested children), `GetDepartmentByIdQuery` ✅, `ListDepartmentsQuery` ✅; `GetInstitutionSettingsQuery` ✅

Department writes protect the department currently designated by institution settings, not every
`CENTRAL_DIWAN`-typed department. Transfer the designation through settings before reparenting or
deactivating the current hub; otherwise the handlers return `Department.CentralDiwanProtected` (409).

| Department write handler | Purpose |
| --- | --- |
| `Organization/Departments/UpdateDepartmentCommandHandler.cs` | Updates names, manager, notes, and external policy; validates hierarchy changes and prevents assigning the designated hub a non-null parent while allowing root-preserving edits. |
| `Organization/Departments/MoveDepartmentCommandHandler.cs` | Reparents with parent/activity/cycle checks and designated-hub protection; an unchanged root is a no-op. |
| `Organization/Departments/DeleteDepartmentCommandHandler.cs` | Deactivates only non-designated departments without active children. |
| `Organization/Departments/PermanentlyDeleteDepartmentCommandHandler.cs` | Removes the row only when it is not a designated diwan, has no child department, and no row in the model references it; every other case is a 409 with nothing written. |
| `Organization/Departments/ActivateDepartmentCommandHandler.cs` | Requires an existing active parent before reactivating an inactive child; returns `Department.ParentNotFound` or `Department.InactiveParent` otherwise. |

### Identity (Module 02)
- **Commands:** `LoginCommand` ✅, `RegisterCommand` ✅, `ChangePasswordCommand` ✅, `CreateRoleCommand` ✅ (rejects duplicate codes with `Identity.RoleCodeAlreadyExists`), `UpdateRoleCommand` ✅ (names + description; the code is immutable), `DeleteRoleCommand` ✅ (soft delete via `Deactivate`, system roles rejected with `Identity.SystemRoleProtected`), `ActivateRoleCommand` ✅, `GrantRolePermissionCommand` ✅ (validates the code against the permission catalog, 409 `Identity.PermissionAlreadyGranted`), `RevokeRolePermissionCommand` ✅ (idempotent), `CreateEmployeeCommand` ✅, `UpdateEmployeeCommand` ✅, `DeactivateEmployeeCommand` ✅, `ActivateEmployeeCommand` ✅, `GrantDocumentAccessCommand` ✅, `RevokeDocumentAccessCommand` ✅, `CreateUserCommand` ✅ (hashes the raw password, rejects duplicate usernames with `Identity.UsernameTaken`, validates the primary department and optional employee), `UpdateUserCommand` ✅, `DeactivateUserCommand` ✅, `ActivateUserCommand` ✅, `AssignUserRoleCommand` ✅ (records the grantor; 409 `Identity.RoleAlreadyAssigned`), `RevokeUserRoleCommand` ✅, `AssignUserDepartmentScopeCommand` ✅ (starts a temporal assignment; 409 when the department is already assigned), `EndUserDepartmentScopeCommand` ✅ (keeps the row with its end date)
- **Queries:** `ListUsersQuery` ✅ (paged + username search + sorting), `GetUserByIdQuery` ✅, `ListRolesQuery` ✅, `GetRoleByIdQuery` ✅, `ListPermissionsQuery` ✅ (permission catalog), `ListEmployeesQuery` ✅ (paged + name/number search + sorting), `GetEmployeeByIdQuery` ✅, `ListDocumentAccessGrantsQuery` ✅, `GetUserEffectivePermissionsQuery` ✅ (role codes + permission claims + active assignments, mirroring the token), `GetUserProfileQuery` ✅ (the caller's own profile behind `GET /api/auth/me`, projected from the ambient `IUserContext` — see [`Identity/Login/README.md`](Identity/Login/README.md)), and `Identity/IdentityOptionsQueries.cs` ✅ (minimal department/role/employee/user picker reads used by administrative and document forms)

| Shared Identity file | Purpose |
| --- | --- |
| `Identity/IdentityTokenIssuer.cs` | Resolves only active assigned roles and their permission union for both login and password-change responses, then delegates signed token issuance to `IJwtProvider`. |
| `Identity/IdentityOptionsQueries.cs` | `DepartmentOptionResponse`, `RoleOptionResponse`, `EmployeeOptionResponse`, `UserOptionResponse` and their handlers; expose labels/ids/isActive only (no contact data, roles, or role permissions) behind the OR-of-exact-permissions controller policy. The user lookup is paged and username-searchable. |

Inactive roles never appear in fresh tokens, and `AssignUserRoleCommand` rejects them with
`Identity.RoleInactive` (409) before modifying the user. The host validates each token's session
stamp against live identity/role/permission state and restricts forced-change sessions server-side.

### Correspondence (Module 03)
- **Commands:** `CreateDocumentCommand` ✅ (single-step create with an explicit official number: validates the number + numbering year, rejects with `Numbering.OfficialNumberTaken` (409) when the pair is taken, issues a `DocumentNumber`, saves as `REGISTERED`), `CreateDraftDocumentCommand` ✅ (DRAFT, no number consumed), `UpdateDraftMetadataCommand` ✅ (only DRAFT editable → `Correspondence.OnlyDraftEditable`), `RegisterDocumentCommand` ✅ (DRAFT → REGISTERED with a registry-allocated number), `AddDocumentParticipantCommand` ✅ (exactly-one target; one external organization max), `CancelDocumentCommand` ✅ (reason required; blocked by active movements), `CreateExternalOrganizationCommand` ✅, `UpdateExternalOrganizationCommand` ✅, `DeactivateExternalOrganizationCommand` ✅, `ActivateExternalOrganizationCommand` ✅ (see [`Correspondence/ExternalOrganizations/README.md`](Correspondence/ExternalOrganizations/README.md))
- **Queries:** `GetDocumentByIdQuery` ✅, `GetDocumentDetailsQuery` ✅, `GetDocumentTimelineQuery` ✅ (status + participant + number events), `ListDocumentsQuery` ✅ (paged, searchable, sortable, filterable by status/department/direction/type), `ListExternalOrganizationsQuery` ✅ (paged + code/name search), `GetExternalOrganizationByIdQuery` ✅, `ListDepartmentDocumentsQuery` ✅ (one department's documents, paged/searchable/sortable and authorized against the caller's scope)

### Numbering (Module 04)
- **Commands:** `IssueOfficialNumberCommand` ✅, `CancelOfficialNumberCommand` ✅ (reason required; sequence never reused), `ReplaceOfficialNumberCommand` ✅ (links the replacement and re-points the document), `RecordDepartmentRegistrationCommand` ✅ (clerk-typed number + date in a department register; a second arrival keeps the number and adds a date), `CreateNumberingRegistryCommand` ✅, `UpdateNumberingRegistryCommand` ✅ (format locked once central numbers exist), `DeactivateNumberingRegistryCommand` ✅, `ActivateNumberingRegistryCommand` ✅
- **Queries:** `GetDocumentNumberHistoryQuery` ✅, `GetDocumentRegistryNumbersQuery` ✅ (central + per-department lines), `ListDepartmentRegisterQuery` ✅ (register book), `ListRegistriesQuery` ✅, `GetRegistryByIdQuery` ✅

### Movements (Module 05)
- **Commands:** `ReceiveDocumentCommand` ✅ (blocked until the destination department recorded its register number), `CreateMovementCommand` ✅ (only a REGISTERED document can be routed; one active movement per document; ordinary → ordinary hops must go through the Central Diwan), `SendMovementCommand` ✅, `CompleteMovementStepCommand` ✅, `RejectMovementStepCommand` ✅ (records the rejection and routes a new sent step back to the Central Diwan), `ReturnMovementToSenderCommand` ✅, `RedirectMovementCommand` ✅ (also Central Diwan checked), `CloseMovementCommand` ✅, `CancelMovementCommand` ✅ — see [`Movements/README.md`](Movements/README.md)
- **Queries:** `GetMovementByIdQuery` ✅, `ListDocumentMovementsQuery` ✅, `GetDepartmentInboxQuery` ✅, `GetDepartmentOutboxQuery` ✅ (both read the caller's primary department by default, or any department inside the caller's scope)

### Attachments (Module 06)
- **Commands:** `CreateDocumentFileCommand` ✅ (metadata + empty version chain, kept for compatibility), `CreateDocumentFileWithVersionCommand` ✅ (atomic initial upload: file + version 1 in one save), `UploadDocumentFileVersionCommand` ✅ (validates extension/size/magic bytes, streams to storage with SHA-256, appends an immutable version), `ArchiveDocumentFileCommand` ✅ (closes the chain; versions stay readable)
- **Queries:** `DownloadDocumentFileVersionQuery` ✅ (current or named version, DOWNLOAD access), `VerifyAttachmentChecksumQuery` ✅ (recomputes and compares), `ListDocumentFilesQuery` ✅ — see [`Attachments/README.md`](Attachments/README.md)

### Decisions (case decisions, slices B, C and D)
- **Commands:** `CreateDecisionTypeCommand` ✅, `UpdateDecisionTypeCommand` ✅, `ActivateDecisionTypeCommand` ✅, `DeactivateDecisionTypeCommand` ✅, `IssueDocumentDecisionCommand` ✅ (a join effect links the file to a principal file), `AttachDecisionFileCommand` ✅, `CancelDecisionCommand` ✅ (system scope only; canceling a join removes the link), `RecordDecisionAppealCommand` ✅, `RecordAppealOutcomeCommand` ✅
- **Queries:** `ListDecisionTypesQuery` ✅, `ListDocumentDecisionsQuery` ✅ (includes the principal file's decisions when the caller may view it), `GetDocumentNextActionQuery` ✅, `ListDecisionsQuery` ✅, `ListJoinCandidatesQuery` ✅; see [`Decisions/README.md`](Decisions/README.md)

### Archiving (Module 07)
- **Commands:** `ArchiveDocumentCommand` ✅, `UnarchiveDocumentCommand` ✅, `CreateSavedSearchCommand` ✅, `UpdateSavedSearchCommand` ✅, `DeleteSavedSearchCommand` ✅
- **Queries:** `SearchArchivedDocumentsQuery` ✅, `ListSavedSearchesQuery` ✅, `ListDocumentArchiveEventsQuery` ✅; see [`Archiving/README.md`](Archiving/README.md)

### Relations (Module 08)
- **Commands:** `CreateDocumentRelationCommand` ✅ (DOWNLOAD on the first document, VIEW on the second; rejects an archived first document, a cancelled document, an unknown or inactive type, a duplicate and a cycle), `RemoveDocumentRelationCommand` ✅ (reason required; the row is deleted and the removal stays in the history)
- **Queries:** `ListDocumentRelationsQuery` ✅ (direct links with direction; links to documents the caller cannot view are only counted), `GetDocumentRelationsGraphQuery` ✅ (1–3 hops, 100 documents at most, never through a hidden document), `ListDocumentRelationEventsQuery` ✅ (permanent history, including removed links); see [`Relations/README.md`](Relations/README.md)

### Audit (Module 09)
- **Commands:** `CreateAuditCheckpointCommand` ✅ (seals every entry since the previous checkpoint after re-verifying the range; rejects an empty range), `RunAuditIntegrityCheckCommand` ✅ (recomputes the SHA-256 chain; a broken chain is a successful report with `isValid = false` and the first corrupted id)
- **Queries:** `GetAuditLogsQuery` ✅ (paged/filterable search by module, action, entity type/id, actor, department, related document, correlation id, IP, and time window; every call appends a self-audit entry), `GetAuditIntegrityReportsQuery` ✅ (newest-first paged reports) — see [`Audit/README.md`](Audit/README.md)

### Notifications (Module 10)
- **Commands:** `MarkNotificationReadCommand`, `DismissNotificationCommand`
- **Queries:** `GetUserNotificationsQuery`, `GetUnreadNotificationCountQuery`
- **Event handlers:** `SendNotificationOnMovementSentHandler`, `SendNotificationOnDocumentAccessGrantedHandler`

### Drive (Module 11)
- **Commands:** spaces (create/rename/quota/ensure-personal), items (folder/rename/move/star/unstar), uploads (initiate/complete/abandon), version restore, permissions (grant/revoke/inheritance), deletion (request/approve/reject/cancel/direct), trash (restore/purge), settings (update)
- **Queries:** space get/list, item browse/get/breadcrumb/children, file content (Range)/download-url/versions, permission list/effective-role, deletion-request list, trash list, settings get — see [`Drive/README.md`](Drive/README.md)
- **Status:** application core ✅ (Phase 2); HTTP controllers ⏳ (Phase 3), OnlyOffice editing ⏳ (Phase 4). Independent of archiving (Module 07).

## Mapping to the domain

Each command/query maps to behavior that already exists on the aggregates — for example
`MoveDepartmentCommand → Department.MoveToParent(...)`, `RegisterDocumentCommand → Document.Register(...)`,
`RedirectMovementCommand → DocumentMovement.RedirectTo(...)`, `IssueOfficialNumberCommand →
NumberingRegistry.AllocateNextSequence(...) + DocumentNumber.Issue(...)`. The handlers add the
persistence and authorization concerns; the invariants live in the domain.

## Paged list convention

Every list query that can grow without bound returns `PagedResult<T>` from
`InstitutionalDiwan.Application/Common/PagedResult.cs` instead of a bare collection:

```json
{ "items": [ ... ], "page": 1, "pageSize": 20, "totalCount": 42, "totalPages": 3,
  "hasPrevious": false, "hasNext": true }
```

The query record carries `Page`, `PageSize`, `Search`, and (where useful) `SortBy` / `SortDescending`
plus entity-specific filters. The handler wraps them in a `PageRequest`
(`InstitutionalDiwan.Domain/Common/PageRequest.cs`), which clamps the page to ≥1 and the page size to
1–100, and passes it to a repository `ListPagedAsync` that applies the filter and returns a
`PagedList<T>(Items, TotalCount)`. Filtering, sorting, and `Skip`/`Take` therefore run in SQL; the
application layer never loads a whole table to page it in memory.

Currently paged: `ListDocumentsQuery`, `ListDepartmentDocumentsQuery`, `ListUsersQuery`,
`ListEmployeesQuery`, `ListExternalOrganizationsQuery`, `GetAuditLogsQuery`, and
`GetAuditIntegrityReportsQuery`. Bounded reference data (lookups, permissions, roles, departments,
registries, per-document grants/movements) still returns a plain collection on purpose.

## Implementation status

| Module slice | State |
| --- | --- |
| Identity token/role security | Implemented; login/password-change tokens exclude inactive roles and new inactive-role assignments are rejected. |
| Identity (`Login`, `Register`, `ChangePassword`) | ✅ Implemented |
| Identity/`Users` (list, get by id, create, update, deactivate/activate, assign/revoke role) | ✅ Implemented |
| Identity/`Roles` (create, update, soft delete, activate, get by id, list, grant/revoke permission) + Identity/`Permissions` catalog | ✅ Implemented |
| Identity/`Employees` (create, update, deactivate/activate, get by id, list) | ✅ Implemented |
| Identity/`AccessGrants` (grant, revoke, list by document) | ✅ Implemented |
| Identity/`Users` department scope (assign, end, effective permissions) | ✅ Implemented |
| Correspondence/`Documents` (immediate create, draft, update, register, participants, cancel, details, timeline, list) | ✅ Implemented |
| Correspondence/`ExternalOrganizations` (create, update, list, get, deactivate, activate) | ✅ Implemented |
| Correspondence/`DocumentFields` (dynamic fields: schema versions, field values, queries) | ✅ Implemented (HTTP endpoints in Phase 3) |
| `Lookups` (list, get by id, create, relabel, deactivate, activate over all 33 catalogs) | ✅ Implemented |
| Organization/`Departments` (create, update, soft delete, activate, get by id, list, tree) | Implemented; designated-hub protection and parent-first reactivation |
| Organization/`InstitutionSettings` (get, update incl. Central Diwan guards) | Implemented; `LogoPath` limited to 500 characters |
| Numbering/`Registries` + `Numbers` (registry CRUD, issue/cancel/replace, history, department register entries, register book) | ✅ Implemented |
| Movements (routing workflow + inbox/outbox + Central Diwan hub) | ✅ Implemented |
| Attachments (Module 06: create/upload/archive, list/download/verify) | ✅ Implemented |
| Audit (Module 09: search, checkpoints, integrity checks/reports, action recorder) | ✅ Implemented |
| Decisions (types, issue, next action, file, cancel, appeal, outcome, join) | ✅ Implemented |
| Archiving (Module 07: archive/unarchive, history, access-filtered search, saved searches) | 🟡 Use cases implemented; endpoints pending |
| Relations (Module 08: create/remove link, list, graph, history) | ✅ Implemented |
| Ui/`UiLabels` (get/set/reset superadmin UI label replacements, cache version) | ✅ Implemented ([Ui/UiLabels/README.md](Ui/UiLabels/README.md)) |
| Notifications | ❌ Not implemented |
| Drive (Module 11: spaces, items, uploads, versions, permissions, deletion, trash, settings) | 🟡 Application core implemented (Phase 2); controllers + OnlyOffice pending ([Drive/README.md](Drive/README.md)) |

## Change Log

| Date | Author | Change |
| --- | --- | --- |
| 2026-11-29 | Buffy | Added `PermanentlyDeleteDepartmentCommand`: a department leaves the database only when it is not the Central Diwan or the archive diwan, has no child department (active or not), and no other row references it (`Department.HasChildren` / `Department.InUse`, 409). The existing `DeleteDepartmentCommand` stays the soft delete. |
| 2026-11-29 | Buffy | Phase 3 of `plans/institution-settings-transfer.md`: `InitialStateInspector` (classified tables, snapshot, blockers) and the pure `SettingsImportPlanner` (matching, parents-first order, `update`/`skip`, all guards) live in `SystemTransfer/`; no new query or command yet. |
| 2026-11-29 | Buffy | Added the `SystemTransfer/` slice (Phase 2 of `plans/institution-settings-transfer.md`): the version-1 `SettingsPackage` contract, `SettingsPackageSerializer` (format/version/size/depth/row guards) and `ExportSettingsPackageQuery`, which reads settings + Drive defaults, all supported lookup catalogs, departments, employees, roles, users with their scopes, and superadmin-only UI labels. |
| 2026-11-19 | Qoder | Added the `Drive/` slice (Module 11, Phase 2): the full application core for the Google-Drive-like file module — spaces, folders/files, stars, presigned uploads, download/Range, immutable versions + copy-restore, hierarchical permissions, approval-gated deletion, trash/restore/purge, name search, and Drive settings. |
| 2026-11-17 | Qoder | Added the `Ui/UiLabels` slice (plan `plans/ui-labels-edit-mode.md`, Phase 0): get/set/reset UI label replacements with a cache version; writes are superadmin-only at the host. |
| 2026-11-11 | Claude | Slice D: a join decision creates a `JoinedInto` link in the same save, and canceling it removes that link. `ListJoinCandidatesQuery` suggests other files; it does not join them. |
| 2026-11-11 | Claude | Appeal commands on the `Decisions` slice. The document decision list returns appeals. Scope may cover the issuing department or the appellant department, including when the document is archived. |
| 2026-11-11 | Claude | Added the `Decisions` slice: decision types, issuing, the suggested next action, attaching a file, and canceling a mistaken entry. Join issuance is refused. |
| 2026-11-10 | Claude | Added the `DepartmentRecords` slice. |
| 2026-11-09 | Claude | Added `Exports/`: Excel workbook of a displayed table. |
| 2026-11-09 | Claude | Numbering handlers take the fallback year from `Document.CreatedAt` and no longer depend on `IClock`. |
| 2026-11-09 | Claude | Added `Persons/`: people named on documents, their suggestions, list, file, documents and merged timeline, and the shared `DocumentPersonLinker`. |
| 2026-11-08 | Claude | Added `Diagnostics/SystemErrors` for the developer's error log. |
| 2026-11-03 | Claude | Added `Notifications/`: `NotificationPublisher` (recipient rules per event type), list/unread-count queries and mark-read/dismiss/read-all commands; the movement, registration and archive handlers now call the publisher before saving. |
| 2026-11-03 | Claude | Added the `Relations/` slice (Module 08, Phase 2). |
| 2026-11-03 | Claude | Added the `Archiving/` slice and its `SavedSearches/` subfolder (Module 07, Phase 2). |
| 2026-11-02 | Claude | Added `Correspondence/DocumentFields` (dynamic document fields, Phase 2) and wired schema pinning into the document create/register handlers. |
| 2026-10-28 | Qoder | Added the paged `ListUserOptionsQuery` (`userId`, `username`, `isActive`) for document access-grant and movement-assignment pickers; department options now also serve `DOCUMENT_CREATE`/`DOCUMENT_EDIT` holders. |
| 2026-10-28 | Qoder | Added `Identity/IdentityOptionsQueries.cs` for permission-scoped, minimal department/role/employee picker reads, plus user/employee list sorting. |
| 2026-10-28 | Qoder | Filter inactive roles from shared login/password-change issuance and reject new inactive-role grants; document host-side session revocation and forced-password enforcement. |
| 2026-10-28 | Qoder | Protect the designated Central Diwan from reparenting/deactivation until settings transfer, require an active existing parent for child reactivation, and bound settings `LogoPath` to 500 characters. |
| 2026-10-26 | Qoder | Added `Audit/AuditActionRecorder` (implementing `IAuditActionRecorder`) so the web host can record every authenticated action as an `Operation` audit row through an isolated scope. |
| 2026-10-25 | opencode | Implemented the Module 09 Audit slice: `GetAuditLogsQuery` (self-auditing filtered search), `CreateAuditCheckpointCommand` (verify-then-seal), `RunAuditIntegrityCheckCommand`, and `GetAuditIntegrityReportsQuery`; added `AuditLogAppender` for explicit chain appends. |
| 2026-10-25 | opencode | Closed the Module 05 gaps (mandatory Central Diwan hub, rejection routing to the hub, step-scoped route support) and added the atomic Module 06 initial upload (`CreateDocumentFileWithVersionCommand`). |
| 2026-10-25 | opencode | Completed the Module 06 Attachments slice: create file, upload version (extension/size/magic-byte validation + streamed SHA-256), archive, list, download, and checksum verification, all guarded by `IDocumentAccessEvaluator`. |
| 2026-10-22 | Buffy | Added `Identity/Login/GetUserProfileQuery` (moves `GET /api/auth/me` out of the controller and into the CQRS pipeline, reading the ambient identity instead of the database) and `Correspondence/Documents/ListDepartmentDocumentsQuery` (one department's register: paged/searchable/sortable, scope-checked). Handlers now pass `IUnitOfWork.UtcNow` into every time-stamping domain method, so one transaction writes one instant. |
| 2026-10-22 | opencode | Added server-side paging, search, sorting, and filtering to the four unbounded list queries (`ListDocumentsQuery`, `ListUsersQuery`, `ListEmployeesQuery`, `ListExternalOrganizationsQuery`). They now return `PagedResult<T>`; the repositories gained `ListPagedAsync` so filtering and `Skip`/`Take` run in SQL. |
| 2026-10-21 | opencode | Completed the Movements slice: the routing workflow (`CreateMovementCommand`, `SendMovementCommand`, `CompleteMovementStepCommand`, `RejectMovementStepCommand`, `ReturnMovementToSenderCommand`, `RedirectMovementCommand`, `CloseMovementCommand`, `CancelMovementCommand`) plus the read side (`GetMovementByIdQuery`, `ListDocumentMovementsQuery`, `GetDepartmentInboxQuery`, `GetDepartmentOutboxQuery`). |
| 2026-10-20 | Buffy | Added department register numbering (`RecordDepartmentRegistrationCommand`, `GetDocumentRegistryNumbersQuery`, `ListDepartmentRegisterQuery`) and the first Movements use case, `ReceiveDocumentCommand`, which refuses custody until that register entry exists. |
| 2026-10-19 | Buffy | Completed Modules 01–04: added `Organization/InstitutionSettings`, `Correspondence/ExternalOrganizations`, the rest of the `Documents` lifecycle (draft/update/register/participants/cancel/details/timeline), `Identity/Users` department-scope commands, and the whole `Numbering` (`Registries`, `Numbers`) slice. |
| 2026-10-19 | opencode | Added the cross-module `Lookups` slice exposing every seeded reference catalog through generic list/get/create/relabel/deactivate/activate use cases (see `Lookups/README.md`); documented it as the first entry of the per-module use-case list. |
| 2026-10-18 | opencode | Completed the Identity/`Users` slice (`GetUserByIdQuery`, `CreateUserCommand`, `UpdateUserCommand`, `DeactivateUserCommand`, `ActivateUserCommand`, `AssignUserRoleCommand`, `RevokeUserRoleCommand`); moved `ListUsersQuery`/`UserResponse` into `Features/Identity/Users/` alongside a `UserResponseFactory` (resolves role codes, sorts them); added `User.UpdateProfile`/`Activate` and enriched `UserResponse` with employee, department, scope, and timestamp fields. |
| 2026-10-18 | opencode | Added the Identity/`Employees` slice (`CreateEmployeeCommand`, `UpdateEmployeeCommand`, `DeactivateEmployeeCommand`, `ActivateEmployeeCommand`, `ListEmployeesQuery`, `GetEmployeeByIdQuery`) and the Identity/`AccessGrants` slice (`GrantDocumentAccessCommand`, `RevokeDocumentAccessCommand`, `ListDocumentAccessGrantsQuery`); added `Employee.Update`/`Activate`, the `IEmployeeRepository`/`IDocumentAccessGrantRepository` contracts, the `EMPLOYEE_MANAGE`/`ACCESS_GRANT_MANAGE` permissions, and the `Identity.EmployeeNotFound`/`Identity.AccessGrantNotFound` errors. |
| 2026-10-18 | opencode | Added the Identity/`Roles` slice (`CreateRoleCommand`, `UpdateRoleCommand`, `DeleteRoleCommand`, `ActivateRoleCommand`, `GrantRolePermissionCommand`, `RevokeRolePermissionCommand`, `ListRolesQuery`, `GetRoleByIdQuery`) and the Identity/`Permissions` catalog (`ListPermissionsQuery`); added `Role.UpdateDetails`/`Activate` and the `Identity.RoleCodeAlreadyExists`/`Identity.PermissionNotFound` errors. |
| 2026-10-18 | opencode | Added `MoveDepartmentCommand` (`PUT /api/departments/{id}/parent`) with full-subtree cycle validation, plus `MoveDepartmentRequest`. |
| 2026-10-18 | opencode | Added the Organization/`Departments` slice: `CreateDepartmentCommand`, `UpdateDepartmentCommand` (rename + move + external policy), `DeleteDepartmentCommand` (soft delete), `ActivateDepartmentCommand`, `GetDepartmentByIdQuery`, `ListDepartmentsQuery`, and `GetDepartmentTreeQuery`. |
| 2026-10-18 | opencode | `CreateDocumentCommand` now carries `OfficialNumberText` + `NumberingYear`; the handler checks the pair for duplicates (Conflict → 409), resolves/auto-creates a numbering registry, issues a `DocumentNumber`, and saves the document as REGISTERED instead of DRAFT. |
