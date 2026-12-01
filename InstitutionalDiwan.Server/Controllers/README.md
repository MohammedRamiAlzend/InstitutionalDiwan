# Presentation / Controllers

> **Status:** Implemented — forty-one thin controllers, one per module plus the generic lookups controller and the administrative picker reads.

## Purpose

Translate HTTP into Application use cases: read the request (and the caller's identity from the
token), send a Command/Query through MediatR `ISender`, and hand the returned `Result` / `Result<T>`
to `ResultExtensions.ToActionResult()` for RFC 7807 responses. No business rules and no `DbContext`
access live here.

## Contents

| File | Route | Authorization | Responsibility |
| --- | --- | --- | --- |
| 2026-11-11 | Claude | `GET .../register/entries` takes repeated `fieldFilters=key:operator:value` (needs `schemaVersionId`; 400 on a malformed filter). |
| 2026-11-04 | Claude | `IdentityOptionsController`: added `GET api/identity-options/users/by-ids` (batch username lookup for «name + id» labels; `USER_MANAGE`/`ACCESS_GRANT_MANAGE`/`DOCUMENT_EDIT`/`DOCUMENT_VIEW`/`AUDIT_VIEW`). |
| `AuthController.cs` | `api/auth` | `[AllowAnonymous]` login/register, `[Authorize]` me/change-password | Login, registration, caller profile (`me` → `GetUserProfileQuery`), password change. |
| `DocumentsController.cs` | `api/documents` | `DOCUMENT_VIEW` reads; `DOCUMENT_CREATE` create/register; `DOCUMENT_EDIT` update/participants/cancel | Full lifecycle: immediate create, paged/searchable/filterable list, a department's register view (`GET /api/departments/{departmentId}/documents`), get, details, timeline, `POST drafts`, `PUT {id}`, `POST {id}/register`, `POST {id}/participants`, `POST {id}/cancel`. |
| `DocumentNumbersController.cs` | `api/documents/{documentId}/numbers` | `NUMBERING_VIEW` reads; `NUMBERING_MANAGE` writes | Central number lifecycle (`issue`, `{numberId}/cancel`, `{numberId}/replace`, `history`), the department register write (`department-registration`: typed number + date), and `registry-entries` (central number + every department line). |
| `DepartmentRegistersController.cs` | `api/departments/{departmentId}/register` | `NUMBERING_VIEW` | The department's register book, optionally filtered by numbering year. `GET .../register/entries` returns one server-narrowed, searchable, sortable page (with `fieldFilters` on the form's fields) (optionally with the values of a record-form version) and `GET .../register/forms` lists the department's issued record forms. |
| `MovementsController.cs` | `api/movements` (plus planned document/department/step aliases) | `DOCUMENT_VIEW` reads; `DOCUMENT_EDIT` writes | The routing workflow: open a movement (Central Diwan hub enforced), send, receive (refuses custody until the destination department recorded its register number), complete, reject (routed back to the Central Diwan), return, redirect, close, cancel; plus the movement read endpoints, the department inbox/outbox, and the planned step-scoped route aliases. |
| `DocumentFilesController.cs` | `api/document-files` (plus planned `/api/documents/{documentId}/files` aliases) | `DOCUMENT_VIEW` reads; `DOCUMENT_EDIT` writes | Module 06 attachments: create a file's version chain (metadata-only or atomic first-version upload), upload the next version (multipart; extension/size/magic-byte validation), archive, list by document, download a version, and verify its SHA-256. |
| `DocumentFileOnlyOfficeController.cs` | `api/document-files` | `DOCUMENT_VIEW` for editor config; signed anonymous callbacks | Builds the signed OnlyOffice configuration, streams a token-protected attachment version to the editor, and accepts save callbacks that append a new version. |
| `ExternalOrganizationsController.cs` | `api/external-organizations` | `DOCUMENT_VIEW` reads; `DOCUMENT_EDIT` writes | External correspondent CRUD: paged/searchable list (incl. `includeInactive`), get, create, update, deactivate, activate. |
| `PersonsController.cs` | `api/persons` | `PERSON_VIEW` reads; `PERSON_MANAGE` update; suggestions need `DOCUMENT_CREATE` or `DOCUMENT_EDIT` | People named on documents: suggestions, access-filtered list, full record, documents, merged timeline. |
| `DocumentPersonsController.cs` | `api/documents/{documentId}/persons` | `DOCUMENT_VIEW` reads; `DOCUMENT_EDIT` writes | Lists, adds, re-roles and removes the people named on one document. |
| `ExportsController.cs` | `api/exports` | Any signed-in user; reads no stored data | `POST table` returns an Excel workbook of the headers and rows sent. |
| `DocumentFieldsController.cs` | `api` (`document-types/{id}/fields`, `document-types/{id}/schema`, `document-types/{id}/schema-versions`, `schema-versions/{id}[/fields[/{fieldId}]|/publish]`, `documents/{id}/fields`) | `LOOKUP_MANAGE` for schema administration; `DOCUMENT_VIEW` for the published schema and a document's values; `DOCUMENT_EDIT` to set draft values | Dynamic document fields: define fields, run the schema draft/publish lifecycle, read the published schema, read and replace a draft document's values. |
| `DepartmentRecordsController.cs` | `api` (`documents/{id}/department-records`, `registry-visits/{visitId}/fields[/correct]`) | `DOCUMENT_VIEW` read; `DOCUMENT_EDIT` edit (own department, open record); `DEPARTMENT_RECORD_CORRECT` correction | The record each department keeps on its visits of a document: read (filtered to the caller's departments or `DEPARTMENT_RECORD_VIEW_ALL`), edit while open, correct a locked record with a reason. |
| `DocumentArchiveController.cs` | `api` (`archive/documents`, `documents/{id}/archive-events`, `documents/{id}/archive`, `documents/{id}/unarchive`) | `DOCUMENT_VIEW` reads; `DOCUMENT_ARCHIVE` writes; per-document access in the handlers | Module 07: archive and restore documents, a document's archive history, and the access-filtered archive search. |
| `DecisionTypesController.cs` | `api/decision-types` | `DOCUMENT_VIEW` reads; `LOOKUP_MANAGE` writes | Decision types: list, create, update, activate, deactivate. A referral without a destination is stored inactive. |
| `DecisionsController.cs` | `api/decisions`, `api/documents/{id}/decisions`, `api/documents/{id}/join-candidates` and `api/documents/{id}/next-action` | `DOCUMENT_VIEW` reads; `DECISION_MANAGE` issue, attach, cancel, record an appeal and record its outcome | The decision register, a document's decisions (including the principal file's decisions and appeals), join suggestions, the suggested next action (including an ordinary move), issuing a decision with an optional principal file, attaching the decision file, canceling a mistaken entry (a join cancel removes the link), recording an appeal and recording its outcome. |
| `SavedSearchesController.cs` | `api/saved-searches` | `DOCUMENT_VIEW`; owner only in the handlers | Module 07: the caller's personal saved archive searches (list, create, replace, delete). |
| `DocumentRelationsController.cs` | `api/documents/{id}/relations` (`graph`, `events`, `{relationId}`) | `DOCUMENT_VIEW` reads; `DOCUMENT_EDIT` create and remove; per-document access in the handlers | Module 08: a document's links, the relations graph, the permanent relation history, and creating or removing a link. |
| `InstitutionSettingsController.cs` | `api/institution-settings` | `DEPARTMENT_MANAGE` | Reads and replaces the singleton institution settings (Central Diwan guards); `PUT`/`DELETE /logo` upload (multipart, PNG/JPEG/WebP/SVG up to 1 MB) and remove the institution logo. |
| `SystemTransferController.cs` | `api/system-transfer` | `SYSTEM_TRANSFER_MANAGE` | Phase 2 of the settings-transfer plan: `GET export?sections=...` returns the version-1 JSON package (`institution-settings-YYYYMMDD-HHmm.json`) of settings + Drive defaults, every lookup catalog, the department tree, employees, roles, accounts with temporal scopes and — for the seeded `superadmin` only — UI labels. Preview/import follow in Phase 4. |
| `BrandingController.cs` | `api/branding` | anonymous | The public identity for the sign-in page, shell and browser tab: `GET` returns the institution name and logo version; `GET /logo` streams the uploaded logo with an ETag and a sandboxing CSP. |
| `UiLabelsController.cs` | `api/ui-labels` | any signed-in user reads; `UI_LABELS_MANAGE` policy (the seeded `superadmin` account only) writes | Editable UI terminology: `GET` returns all label replacements + cache version; `PUT {key}` upserts one replacement; `DELETE {key}` restores the built-in default (unknown key = no-op). Writes return the full set. |
| `UsersController.cs` | `api/users` | `USER_MANAGE` | User CRUD (paged/searchable list), activate/deactivate, assign/revoke roles, `POST {id}/reset-password` (forced change at next sign-in), `POST {id}/department-assignments`, `DELETE {id}/department-assignments/{assignmentId}`, `GET {id}/effective-permissions`. |
| `RolesController.cs` | `api/roles` | `ROLE_MANAGE` | Role CRUD, activate, grant/revoke permissions. |
| `PermissionsController.cs` | `api/permissions` | `ROLE_MANAGE` | The permission catalog. |
| `DepartmentsController.cs` | `api/departments` | `DEPARTMENT_MANAGE` | Department CRUD, tree, reparent, soft delete (`DELETE /{id}`), guarded permanent delete (`DELETE /{id}/permanent`) + activate. |
| `EmployeesController.cs` | `api/employees` | `EMPLOYEE_MANAGE` | Employee CRUD (paged/searchable/sortable list, optional `departmentId` + `includeSubDepartments` filter), deactivate/activate. |
| `IdentityOptionsController.cs` | `api/identity-options` | OR of exact policies: departments (`USER_MANAGE`/`EMPLOYEE_MANAGE`/`DEPARTMENT_MANAGE`/`DOCUMENT_VIEW`/`DOCUMENT_CREATE`/`DOCUMENT_EDIT`), roles (`USER_MANAGE`/`ROLE_MANAGE`), employees (`USER_MANAGE`/`DEPARTMENT_MANAGE`/`EMPLOYEE_MANAGE`), users (`USER_MANAGE`/`ACCESS_GRANT_MANAGE`/`DOCUMENT_EDIT`) | Minimal picker reads for administrative and document forms: ids, Arabic labels/usernames, and active flags only — no contact data, roles, or management rights. |
| `DocumentAccessGrantsController.cs` | `api/documents/{documentId}/access-grants` | `ACCESS_GRANT_MANAGE` | Per-document access grants: list/grant/revoke. |
| `NumberingRegistriesController.cs` | `api/numbering/registries` | `NUMBERING_VIEW` reads; `NUMBERING_MANAGE` writes | Numbering registry list/by-id + create, update, deactivate, activate. |
| `LookupsController.cs` | `api/lookups/{lookup}` | `[Authorize]` reads; `LOOKUP_MANAGE` writes | Generic reference-catalog API over all 39 seeded lookups. |
| `AuditLogsController.cs` | `api/audit-logs` | `AUDIT_VIEW` reads; `AUDIT_MANAGE` checkpoints/integrity checks | Module 09 audit trail: filtered self-auditing search, checkpoint creation, integrity verification, and integrity-report listing. |
| `NotificationsController.cs` | `api/notifications` | `[Authorize]` (no permission code; every route is scoped to the caller) | Module 10 inbox: paged list (`unreadOnly`, `typeId`, `search`, `sortBy`, `sortDescending`), `unread-count` with per-type counts (not audited), `{recipientId}/read`, `read-all`, `{recipientId}/dismiss`. Another user's row answers 404 `Notifications.RecipientNotFound`. |
| `DriveSpacesController.cs` | `api/drive/spaces` | `DRIVE_USE`; quota override `DRIVE_MANAGE` | Module 11 Drive spaces: overview (personal + shared), ensure-personal, create shared, get, rename, and set a per-space quota override. |
| `DriveItemsController.cs` | `api/drive/items` | `DRIVE_USE` + per-item access in the handlers | Module 11 Drive tree: paged/searchable/filterable browse, get, breadcrumb, children, create folder, rename, move, star/unstar. |
| `DriveFilesController.cs` | `api/drive/files` | `DRIVE_USE` + per-item access in the handlers | Module 11 Drive binaries: presigned direct upload (initiate/complete/abandon), streaming content with HTTP Range (206), presigned download URL, version list, per-version content, and copy-restore of an old version. |
| `DrivePermissionsController.cs` | `api/drive/items/{id}/permissions` (+ `effective`, `inheritance`) | `DRIVE_USE`; Manager Drive role in the handlers | Module 11 Drive grants: list, grant/update a user or department role, revoke, the caller's effective role, and break/restore inheritance. |
| `DriveDeletionController.cs` | `api/drive` (`items/{id}/deletion-requests`, `deletion-requests`, `items/{id}`) | `DRIVE_USE` + review authority in the handlers | Module 11 approval-gated deletion: request, list, approve/reject (owner's department head or ADMIN), cancel (requester), and direct delete where privileged. |
| `DriveTrashController.cs` | `api/drive/trash` | `DRIVE_USE` + restore/purge authority in the handlers | Module 11 30-day trash: list reachable trashed items, restore, and permanent purge (releases quota, deletes objects). |
| `DriveSettingsController.cs` | `api/drive/settings` | `DRIVE_MANAGE` | Module 11 institution-wide Drive defaults: read and update the default quota, max file size, and allowed-extension allow-list. |
| `DriveOnlyOfficeController.cs` | `api/drive` (`files/{id}/edit-config`, `onlyoffice/readiness`, `onlyoffice/callback`) | `DRIVE_USE` for edit-config and readiness; `[AllowAnonymous]` + JWT verification for the callback | Module 11 OnlyOffice editing: the signed editor config (edit/view by role), a secret-free readiness probe (presence flags + non-secret URLs for OnlyOffice and storage), and the save callback (always HTTP 200 with `error=0/1`; save → new version, conflict rejection, dedup). |

## Lookups endpoints

| Method | Route | Behavior |
| --- | --- | --- |
| `GET` | `/api/lookups/{lookup}?includeInactive=false` | List a catalog, ordered by id. |
| `GET` | `/api/lookups/{lookup}/{id}` | Fetch one entry (active or inactive). |
| `POST` | `/api/lookups/{lookup}` | Create an entry (`Id`, `Desc`, `DescAr`). |
| `PUT` | `/api/lookups/{lookup}/{id}` | Relabel an entry. |
| `PATCH` | `/api/lookups/{lookup}/{id}/deactivate` | Soft-delete an entry (409 when still referenced). |
| `PATCH` | `/api/lookups/{lookup}/{id}/activate` | Reactivate an entry. |

## Movements endpoints

| Method | Route | Permission | Behavior |
| --- | --- | --- | --- |
| `POST` | `/api/movements` | `DOCUMENT_EDIT` | Route a document to another department by opening a movement. The source department is the caller's own primary department. |
| `GET` | `/api/movements/{movementId}` | `DOCUMENT_VIEW` | One movement with its steps and audit trail. |
| `GET` | `/api/movements/by-document/{documentId}` | `DOCUMENT_VIEW` | Every movement of a document, newest first. |
| `GET` | `/api/documents/{documentId}/movements` | `DOCUMENT_VIEW` | Planned alias of the document movement history. |
| `GET` | `/api/movements/inbox?departmentId=` | `DOCUMENT_VIEW` | The documents waiting in a department's inbox. Defaults to the caller's own primary department. |
| `GET` | `/api/departments/{departmentId}/inbox` | `DOCUMENT_VIEW` | Planned alias of the department inbox. |
| `GET` | `/api/movements/outbox?departmentId=` | `DOCUMENT_VIEW` | The documents a department sent out and that are still elsewhere. Defaults to the caller's own primary department. |
| `GET` | `/api/departments/{departmentId}/outbox` | `DOCUMENT_VIEW` | Planned alias of the department outbox. |
| `POST` | `/api/movements/{movementId}/send` | `DOCUMENT_EDIT` | Send the current step to the destination department. |
| `POST` | `/api/movements/{movementId}/receive` | `DOCUMENT_EDIT` | Receive the current step; refused until the destination department recorded its register number. |
| `POST` | `/api/movements/{movementId}/complete` | `DOCUMENT_EDIT` | Complete the current step. |
| `POST` | `/api/movements/{movementId}/reject` | `DOCUMENT_EDIT` | Reject the current step with a required reason; the rejection is routed back to the Central Diwan for administrative resolution. |
| `POST` | `/api/movements/{movementId}/return` | `DOCUMENT_EDIT` | Return the document to the sending department with a required reason. |
| `POST` | `/api/movements/{movementId}/steps/{stepId}/receive` | `DOCUMENT_EDIT` | Planned step-scoped alias for receive; the named step must be current. |
| `POST` | `/api/movements/{movementId}/steps/{stepId}/complete` | `DOCUMENT_EDIT` | Planned step-scoped alias for complete; the named step must be current. |
| `POST` | `/api/movements/{movementId}/steps/{stepId}/reject` | `DOCUMENT_EDIT` | Planned step-scoped alias for reject; the named step must be current. |
| `POST` | `/api/movements/{movementId}/steps/{stepId}/return` | `DOCUMENT_EDIT` | Planned step-scoped alias for return; the named step must be current. |
| `POST` | `/api/movements/{movementId}/redirect` | `DOCUMENT_EDIT` | Redirect the document to another department without closing the movement. |
| `POST` | `/api/movements/{movementId}/close` | `DOCUMENT_EDIT` | Close the movement and release the document. |
| `POST` | `/api/movements/{movementId}/cancel` | `DOCUMENT_EDIT` | Cancel the movement with a required reason and release the document. |

## Document file endpoints (Module 06)

| Method | Route | Permission | Behavior |
| --- | --- | --- | --- |
| `POST` | `/api/document-files` | `DOCUMENT_EDIT` | Open a file's version chain (`documentId`, `fileTypeId`, `title`, `isPrimaryScan`). Requires MANAGE access to the document. |
| `POST` | `/api/documents/{documentId}/files` | `DOCUMENT_EDIT` | Planned atomic initial upload (multipart `file`, `fileTypeId`, `title`, optional `isPrimaryScan`/`changeNotes`); creates the file and version 1 in one save. |
| `POST` | `/api/document-files/{fileId}/versions` | `DOCUMENT_EDIT` | Upload the next immutable version (multipart `file` + optional `changeNotes`). Validates extension, size, and magic bytes; stores the bytes with a streamed SHA-256 checksum. |
| `POST` | `/api/document-files/{fileId}/archive` | `DOCUMENT_EDIT` | Close the chain; existing versions stay readable. |
| `GET` | `/api/document-files/by-document/{documentId}` | `DOCUMENT_VIEW` | The document's files with their full version history. |
| `GET` | `/api/documents/{documentId}/files` | `DOCUMENT_VIEW` | Planned alias of the document file list. |
| `GET` | `/api/document-files/{fileId}/download?versionId=` | `DOCUMENT_VIEW` | Stream one version (current by default) under its original name/MIME type; requires DOWNLOAD access. |
| `GET` | `/api/document-files/{fileId}/verify?versionId=` | `DOCUMENT_VIEW` | Recompute the stored SHA-256 and return both checksums plus `isMatch`. |

## Notification endpoints (Module 10)

| Method | Route | Behavior |
| --- | --- | --- |
| `GET` | `/api/notifications` | The caller's own inbox, newest first by default, dismissed rows hidden; `unreadOnly`, `typeId`, `search` (Arabic title/body), `sortBy` (`deliveredAt`, `priority`, `type`, `isRead`), `sortDescending`, `page`, `pageSize` (max 100). |
| `GET` | `/api/notifications/unread-count` | `{ count, byType: [{ typeId, count }] }` for the bell badge; excluded from the action audit trail. |
| `POST` | `/api/notifications/{recipientId}/read` | Idempotent; 404 when the row is not the caller's. |
| `POST` | `/api/notifications/read-all` | `{ count }` rows changed. |
| `POST` | `/api/notifications/{recipientId}/dismiss` | Idempotent; hides the row. |

The SignalR hub `/hubs/notifications` (see `Hubs/`) pushes `notificationReceived`.

## Audit endpoints (Module 09)

| Method | Route | Permission | Behavior |
| --- | --- | --- | --- |
| `GET` | `/api/audit-logs` | `AUDIT_VIEW` | Paged/filtered search by module, action, entity, actor, department, document, correlation id, IP, time window, and free text; appends a self-audit entry. |
| `POST` | `/api/audit-logs/checkpoints` | `AUDIT_MANAGE` | Verify and seal every entry since the previous checkpoint (optional `toAuditLogId`). |
| `POST` | `/api/audit-logs/integrity-checks` | `AUDIT_MANAGE` | Verify a range (default whole chain) and persist the report; a broken chain returns 200 with `isValid = false`. |
| `GET` | `/api/audit-logs/integrity-checks` | `AUDIT_VIEW` | Paged list of persisted reports, newest first. |

## Drive endpoints (Module 11)

Drive is independent of document archiving (Module 07). Every route is guarded by `DRIVE_USE`
(settings and the per-space quota override by `DRIVE_MANAGE`); the Viewer/Editor/Manager Drive role
and the approval/review authority are enforced inside the handlers via the recursive access evaluator.

| Group | Routes |
| --- | --- |
| Spaces | `GET/POST /api/drive/spaces`, `POST /api/drive/spaces/personal`, `GET/PUT /api/drive/spaces/{id}`, `PUT /api/drive/spaces/{id}/quota` (`DRIVE_MANAGE`) |
| Browse / items | `GET /api/drive/items?spaceId&parentId&search&kind&ownerUserId&trashed&starred&modifiedFrom&modifiedTo&sortBy&sortDescending&page&pageSize`, `GET /api/drive/items/{id}`, `GET .../breadcrumb`, `GET /api/drive/items/children?spaceId&parentId`, `POST /api/drive/items/folders`, `PUT .../rename`, `PUT .../move`, `POST/DELETE .../star` |
| Upload | `POST /api/drive/files/initiate`, `POST /api/drive/files/{versionId}/complete`, `DELETE /api/drive/files/{versionId}/abandon` |
| Download / preview | `GET /api/drive/files/{itemId}/content?versionId&disposition` (HTTP Range → 206 + `Content-Range`), `GET .../download-url` (short-lived presigned) |
| Versions | `GET /api/drive/files/{itemId}/versions`, `GET .../versions/{versionId}/content`, `POST .../versions/{versionId}/restore` |
| Permissions | `GET/POST /api/drive/items/{id}/permissions`, `DELETE .../permissions/{permissionId}`, `GET .../effective`, `PUT .../inheritance` |
| Deletion | `POST /api/drive/items/{id}/deletion-requests`, `GET /api/drive/deletion-requests?statusId&mineOnly`, `POST /api/drive/deletion-requests/{reqId}/approve\|reject\|cancel`, `DELETE /api/drive/items/{id}` (direct where privileged) |
| Trash | `GET /api/drive/trash`, `POST /api/drive/trash/{itemId}/restore`, `DELETE /api/drive/trash/{itemId}` (permanent) |
| Settings | `GET/PUT /api/drive/settings` (`DRIVE_MANAGE`) |
| Editing (OnlyOffice) | `GET /api/drive/files/{itemId}/edit-config` (signed editor config), `GET /api/drive/onlyoffice/readiness` (configuration flags + non-secret URLs, never the secret), `POST /api/drive/onlyoffice/callback` (`[AllowAnonymous]`, JWT-verified; always HTTP 200 `{error:0\|1}`) |

The content endpoints handle the `Range` header manually (parse `bytes`, pass the bounds to the query,
return 206 with `Content-Range` and `Accept-Ranges: bytes`) rather than relying on stream seekability;
`disposition=attachment` forces a download. The OnlyOffice callback has no ambient user session — it is
authenticated by the HS256 callback token in the handler, and per the OnlyOffice protocol it always
answers HTTP 200 with `error=0` (acknowledged) or `error=1` (rejected). Editing needs `Drive:OnlyOffice`
(server URL, callback base URL, JWT secret); without it edit-config answers 500
`Drive.OnlyOfficeNotConfigured`. Upload/download/restore/editing need SeaweedFS (`Drive:Storage`);
without keys they answer 500 `Drive.StorageNotConfigured`. `GET /api/drive/onlyoffice/readiness` is the
diagnostic for both: it reports presence flags and the resolved callback URL (never the JWT secret or
the storage credentials), with `isReady` true only when OnlyOffice and storage are both configured.

## Paged list endpoints

`GET /api/documents`, `/api/users`, `/api/employees`, `/api/external-organizations`, and
`GET /api/audit-logs` accept `page` (1-based, default 1), `pageSize` (default 20, clamped to 1–100),
and return:

```json
{ "items": [ ... ], "page": 1, "pageSize": 20, "totalCount": 42, "totalPages": 3,
  "hasPrevious": false, "hasNext": true }
```

`/api/documents` additionally accepts `sortBy` (`createdAt` default, `title`, `registrationDate`,
`officialNumber`), `sortDescending`, `statusId`, `owningDepartmentId`, `directionId`, and
`documentTypeId`. `/api/external-organizations` accepts `includeInactive`. `GET /api/departments/{departmentId}/documents`
is the same document page narrowed to one department's register and is authorized against the
caller's organizational scope (403 `Correspondence.DepartmentOutOfScope`). Bounded reference data
(lookups, permissions, roles, departments, registries, per-document grants/movements) still returns a
plain JSON array.

## Conventions / Notes

- `{lookup}` is a kebab-case slug registered in the Infrastructure `LookupCatalog` (33 slugs, e.g.
  `department-types`, `movement-statuses`, `audit-action-types`); an unknown slug is a 404.
- Class-level `[Authorize]` guards every route; write actions add a policy attribute, and the more
  restrictive policy wins because ASP.NET Core ANDs multiple `[Authorize]` attributes.
- `MediatR` handlers are `internal`; MediatR discovers them by assembly scan, so controllers only
  depend on the public command/query records.
- Every endpoint carries an `[EndpointSummary]`, an `[EndpointDescription]`, and a `<param>` block
  with a concrete example for each route/query parameter — `OpenApiDocumentationTests` fails the
  build otherwise. `add-endpoint-docs.mjs` at the repo root (run with Node) fills those in for a new
  endpoint and is idempotent: it skips anything already documented.

## Change Log

| Date | Author | Change |
| --- | --- | --- |
| 2026-12-01 | Buffy | `GET /api/employees/leaves` (`ListAllLeaves`) lists every employee's leaves under `EMPLOYEE_VIEW`, with full OpenAPI documentation for each query parameter and the paged response type. |
| 2026-11-29 | Buffy | Added `DELETE /api/departments/{departmentId}/permanent` to `DepartmentsController` (200/404/409 with summary, description and a parameter example). It deletes a department only when nothing is linked; `DELETE /{id}` keeps meaning deactivation. |
| 2026-11-30 | Buffy | Phase 6 of `plans/employee-hr-basics.md`: the employee create/update bodies and their OpenAPI tables no longer list `jobTitleAr`; the job title is `jobTitleId` only. |
| 2026-11-30 | Buffy | Phase 5 of `plans/employee-hr-basics.md`: `EmployeesController` now requires authentication at class level, the five read actions (`List`, `GetById`, `ListTransfers`, `ListLeaves`, `GetLeaveSummary`) carry `EMPLOYEE_VIEW`, every write keeps `EMPLOYEE_MANAGE`, and `IdentityOptionsController` also accepts `EMPLOYEE_VIEW` for its department and employee pickers. |
| 2026-11-30 | Buffy | Phase 4 of `plans/employee-hr-basics.md`: `EmployeesController` gained `GET/POST /api/employees/{id}/leaves`, `GET /api/employees/{id}/leaves/summary?year=`, `DELETE /api/employees/{id}/leaves/{leaveId}` and the `paidLeaveOverride` update field; `InstitutionSettingsController` accepts `defaultAnnualPaidLeaveDays` — all documented for OpenAPI. |
| 2026-11-30 | Buffy | Phase 3 of `plans/employee-hr-basics.md`: `EmployeesController` gained `GET /api/employees/{id}/transfers` and `POST /api/employees/{id}/transfer` (body `departmentId`, `effectiveDate`, `reason`) with full OpenAPI documentation, both under `EMPLOYEE_MANAGE`. |
| 2026-11-30 | Buffy | Phase 2 of `plans/employee-hr-basics.md`: `CreateEmployeeRequest`/`UpdateEmployeeRequest` and the create/update endpoints document `hireDate`, `contractTypeId`, `nationalId` and `jobTitleId` (with examples) for the OpenAPI test. |
| 2026-11-29 | Buffy | Added `SystemTransferController` (Phase 2 of `plans/institution-settings-transfer.md`): `GET /api/system-transfer/export?sections=...` under `SYSTEM_TRANSFER_MANAGE`, returning the versioned JSON settings package as an attachment; every parameter and response is documented for the OpenAPI test. Controller count is now forty-one. |
| 2026-11-22 | Buffy | `DriveOnlyOfficeController` gained `GET /api/drive/onlyoffice/readiness` (`DRIVE_USE`): a secret-free readiness probe returning OnlyOffice/storage presence flags and the non-secret URLs (`callbackUrl` included). |
| 2026-11-19 | Qoder | Added `DriveOnlyOfficeController` (plan `plans/module-11-drive-backend.md` Phase 4): `GET /api/drive/files/{itemId}/edit-config` (`DRIVE_USE`, signed editor config) and `POST /api/drive/onlyoffice/callback` (`[AllowAnonymous]`, HS256 JWT verified in the handler; always HTTP 200 with `error=0/1`). Added the `DriveOnlyOfficeCallbackRequest` contract. Controller count is now forty. |
| 2026-11-19 | Qoder | Added the seven Module 11 Drive controllers (`DriveSpacesController`, `DriveItemsController`, `DriveFilesController`, `DrivePermissionsController`, `DriveDeletionController`, `DriveTrashController`, `DriveSettingsController`) for plan `plans/module-11-drive-backend.md` Phase 3, with the `Contracts/Drive` request records. `DRIVE_USE` guards the surface; `DRIVE_MANAGE` guards settings and the quota override; Drive roles and review authority stay in the handlers. The file content endpoints serve HTTP Range manually (206 + `Content-Range`). Live-verified on the dev API (port 5028): all metadata routes 200, auth gate 401, validation 400; file binaries await SeaweedFS keys. OnlyOffice routes deferred to Phase 4. |
| 2026-11-17 | Qoder | Added `UiLabelsController` (`GET/PUT/DELETE /api/ui-labels`, plan `plans/ui-labels-edit-mode.md` Phase 0). Writes require the `UI_LABELS_MANAGE` policy — the `SUPER_ADMIN` role **and** the `superadmin` account name, so the right cannot be delegated through role management. |
| 2026-11-12 | Claude | Added `BrandingController` (anonymous `GET /api/branding` and `GET /api/branding/logo`) and the `PUT`/`DELETE /api/institution-settings/logo` endpoints. |
| 2026-11-11 | Claude | `DepartmentRegistersController`: added `GET .../register/entries` and `GET .../register/forms` (`NUMBERING_VIEW`). |
| 2026-11-11 | Claude |  |
| 2026-11-11 | Claude | `GET api/documents/{id}/join-candidates` lists same-type files the caller may view. Issuing a decision accepts `joinTargetDocumentId`. Canceling a unification removes the join link in the same save. |
| 2026-11-11 | Claude | `POST /api/decisions/{id}/appeals` and `PUT /api/decisions/{id}/appeals/{appealId}/outcome` on `DECISION_MANAGE`. A document's decision list now includes appeals. |
| 2026-11-11 | Claude | Added `DecisionTypesController` (`LOOKUP_MANAGE` writes, `DOCUMENT_VIEW` reads) and `DecisionsController` (register and per-document reads on `DOCUMENT_VIEW`, issue/attach/cancel on `DECISION_MANAGE`). |
| 2026-11-11 | Claude | `PUT /api/institution-settings` accepts `archiveDiwanDepartmentId`, and `POST /api/movements/{id}/redirect` accepts `movementTypeId`; both documented with examples. |
| 2026-11-10 | Claude | Both receive endpoints (`POST /api/movements/{id}/receive` and `/steps/{stepId}/receive`) document and forward `issueNewNumber`. |
| 2026-11-10 | Claude | Added `DepartmentRecordsController`; schema routes take `departmentId`; receive routes accept `fieldValues`. |
| 2026-11-09 | Claude | Added `ExportsController` (`POST api/exports/table`). |
| 2026-11-09 | Claude | `GET /api/documents` accepts `registerNumber`. |
| 2026-11-09 | Claude | `POST /api/documents/drafts` no longer accepts the document date or external reference. |
| 2026-11-09 | Claude | Document create endpoints no longer require `title`; `title` in responses is the system-written document name. |
| 2026-11-09 | Claude | Added `PersonsController` and `DocumentPersonsController`; document create endpoints accept `persons`. |
| 2026-11-08 | Claude | Added `SystemErrorsController`: list, details, Excel export, status and notes, manual purge, and browser reports. |
| 2026-11-08 | Claude | `GET /api/departments/{id}/documents` and `GET /api/archive/documents` accept `fieldFilters`. |
| 2026-11-08 | Claude | Create, register and receive accept the chosen department register. |
| 2026-11-08 | Claude | Movement receive endpoints accept `registryDate` and `registryNumberText`. |
| 2026-11-04 | Claude | Registry filtering by dynamic field values (plan `plans/document-registry-field-filters.md`): `GET /api/documents` accepts repeated `fieldFilters=key:operator:value` and documents the new 400 responses. |
| 2026-11-04 | Claude | `GET /api/notifications` gained `search`, `sortBy` and `sortDescending`; `GET /api/notifications/unread-count` now also returns `byType`. |
| 2026-11-03 | Claude | Added `DocumentRelationsController` for Module 08 (Phase 3). |
| 2026-11-03 | Claude | Documented `accessibleDepartmentIds` on `GET /api/auth/me`. |
| 2026-11-03 | Claude | Documented the custody rules on the movement writes and the document access and scope rules on the number writes, with their 403 responses. |
| 2026-11-03 | Claude | Documented `VIEW` access on the movement and number reads, hidden content in the inbox, outbox and register rows, and the scope check on the department register. |
| 2026-11-03 | Claude | Documented document-level access on the document writes: 403 with `DOWNLOAD` required on update, register, participants and field values, and `MANAGE` on cancel. |
| 2026-11-03 | Claude | Documented document-level `VIEW` access on the document reads of `DocumentsController` and `DocumentFieldsController`: the 403 response on get, details, timeline and fields, and that lists return and count only viewable documents. |
| 2026-11-03 | Claude | Added `DocumentArchiveController` and `SavedSearchesController` for Module 07 (Phase 3), and corrected the controller count. |
| 2026-11-02 | Claude | Added `DocumentFieldsController` (dynamic document fields, Phase 3); `POST /api/documents` and `POST /api/documents/drafts` accept optional `fieldValues`. |
| 2026-10-28 | Qoder | Module 03 Phase 2: department options now also accept `DOCUMENT_VIEW`, so read-only document registry users can resolve owning-department names and drive the department filter. |
| 2026-10-28 | Qoder | Module 03 Phase 0: `GET /api/identity-options/users` (paged username search; `USER_MANAGE`, `ACCESS_GRANT_MANAGE`, or `DOCUMENT_EDIT`) and department options opened to `DOCUMENT_CREATE`/`DOCUMENT_EDIT` so document, participant, grant, and movement forms can pick parties without broader administration rights. |
| 2026-10-28 | agent | Added `IdentityOptionsController` (`api/identity-options/{departments,roles,employees}`) for minimal, OR-of-exact-permissions picker reads; documented user/employee `sortBy`/`sortDescending` and the document-scoped grant revoke route. |
| 2026-10-28 | agent | `GET /api/employees` gained `departmentId` (GUID) and `includeSubDepartments` (bool, default false) so the department card can list the people of one unit and, optionally, its descendants. |

| 2026-10-28 | agent | Added `POST /api/users/{userId}/reset-password` so an administrator holding `USER_MANAGE` can reset a forgotten password; the account is flagged to change it at the next sign-in and the caller is recorded for auditing. |
| 2026-10-25 | opencode | Added `AuditLogsController` for Module 09 (`AUDIT_VIEW` search/reports, `AUDIT_MANAGE` checkpoint/integrity check); reading the log appends a self-audit entry. |
| 2026-10-25 | opencode | Added the planned route aliases: document-scoped movement history, department-scoped inbox/outbox, step-scoped receive/complete/reject/return, and atomic `POST /api/documents/{documentId}/files`. Rejections now route to the Central Diwan and ordinary → ordinary movements are refused. |
| 2026-10-25 | opencode | Added `DocumentFilesController` for Module 06: create, upload version (multipart), archive, list by document, download, and checksum verification. |
| 2026-10-22 | Buffy | `AuthController.Me` now sends `GetUserProfileQuery` instead of reading claims inline, and `DocumentsController` gained `GET /api/departments/{departmentId}/documents` (one department's paged register, scope-checked). |
| 2026-10-22 | opencode | Turned the four unbounded list endpoints into paged queries: `GET /api/documents` (paging, search, sort, and status/department/direction/type filters), `GET /api/users` and `GET /api/employees` (paging + search), and `GET /api/external-organizations` (paging + search + `includeInactive`). All four now return `PagedResult<T>`. |
| 2026-10-21 | opencode | Rewrote `MovementsController` into the full routing workflow: open/send/receive/complete/reject/return/redirect/close/cancel, the movement read endpoints (`GET {movementId}`, `GET by-document/{documentId}`), and the department inbox and outbox (`GET inbox`, `GET outbox`). |
| 2026-10-20 | Buffy | Added the department register routes: `POST /api/documents/{id}/numbers/department-registration` and `GET .../registry-entries` on `DocumentNumbersController`, `DepartmentRegistersController`, and `MovementsController` (`{id}/receive`, gated on a recorded register entry). |
| 2026-10-19 | Buffy | Added `InstitutionSettingsController` (`GET`/`PUT /api/institution-settings`), `ExternalOrganizationsController` (CRUD), `DocumentNumbersController` (issue/cancel/replace/history), the document lifecycle endpoints on `DocumentsController` (drafts, update, register, participants, cancel, details, timeline), department-scope + effective-permissions endpoints on `UsersController`, and registry write endpoints on `NumberingRegistriesController`. |
| 2026-10-19 | opencode | Added `LookupsController` and documented the folder's ten controllers, their routes and their permission policies (this README did not exist before). |
