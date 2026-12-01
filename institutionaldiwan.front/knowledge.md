# Institutional Diwan React Front End — Agent Knowledge

> **Status:** Current as of **2026-10-30**. Backend Modules **01–06** and **09** plus Lookups are
> implemented. Canonical numbering is **01 Organization / 02 Identity / 03 Correspondence**;
> older references to “Identity Module 01” mean the initial auth slice, not the domain module number.
> Module 01 frontend now includes department create/edit/reparent/manager/notes/external policy,
> activate/deactivate, tree/Mermaid/chart/grid views, optional lazy employee branches, paged searchable
> rosters/details/menus, and `/institution-settings` through new settings entity/feature/page slices.
> Module 02 auth/admin code is implemented and verified, including permission-scoped
> `identity-options` reads, temporal department assignments, live session invalidation, and the
> server-enforced forced-password-change gate. Module 03 Correspondence has started: Phase 0 added
> document-facing picker reads on the API, Phase 1 implemented `entities/document` reads plus the Arabic
> Correspondence/Numbering/Movements error catalog, Phase 2 shipped the `/documents` registry with
> document/draft creation and nav activation, verified in-browser (search/filter/sort, empty state,
> draft and registered creation, the Arabic `Numbering.OfficialNumberTaken` field error, and immediate
> registry refresh), and Phase 3 added `features/document-manage` plus the `/documents/:documentId`
> details page (participants, status history, audit timeline, and the draft-edit / register /
> add-participant / cancel transitions gated on status and permission), and Phase 4 added
> `features/document-access-grant` plus the `grants` tab (grant a user an access level with optional
> future expiry, revoke while keeping the record as history, both behind `ACCESS_GRANT_MANAGE`),
> verified in-browser (Arabic required-field/past-expiry validation, immediate grant row with
> grantor/expiry and counts, revoked rows kept as «ملغى» with timestamp + revoker, and a `USER`-role
> caller seeing no tab with the endpoint returning 403). Phase 5 added `entities/numbering-registry`,
> `features/numbering-manage`, `widgets/numbering-registry-table`, the `/numbering` page, and the
> document-details numbers tab (issue, department registration, replace/cancel with reasons, full
> history), verified in-browser with a `USER`-role check (no numbering UI; direct writes 403). Phase 6
> added `entities/movement`, `features/movement-routing`, `widgets/movement-inbox`, the `/movements`
> inbox/outbox page, and the document-details movements tab (open plus the nine routing commands,
> movement step chain, Arabic event log), verified in-browser with a full two-department cycle
> (send → receive → reject with automatic reroute → receive → close) whose queues and timeline
> refreshed at every step. Phase 7 added `features/external-organization-manage` plus
> `widgets/external-organizations-table` as the «الجهات الخارجية» tab inside `/documents` (no new
> route or nav entry), verified in-browser (create with the Arabic success toast, a duplicate code
> keeping the dialog open with «توجد جهة خارجية أخرى بنفس الرمز.», edit with the code read-only, the
> participant picker offering the updated correspondent, and deactivation/activation switching
> between «موقوف»/«نشط» while toggling the correspondent's presence in that picker). Phase 8 closed
> the module with a role-matrix pass (`DOC-MGR` / `NUM-MGR` / `GRANT-MGR` roles, one user each):
> navigation, detail chips, and write actions matched each role's permissions in the browser, direct
> calls to missing routes returned 403, and the draft / canceled / replaced-number / movement states
> were re-checked; no code changed in that phase. Attachment slices remain pending. Module 04
> Numbering is complete: Phase 1 added the pure template model (`renderNumberPattern`) and the scope
> helpers plus `DOCUMENT_NUMBER_STATUS`/`DOCUMENT_NUMBER_EVENT_TYPE` constants, Phase 2 added
> `/numbering` tabs (`?tab=registries|register`) with URL-backed status/policy/scope filters,
> duplicate-scope warnings, and a live template preview with token validation, Phase 3 moved the
> department register book onto the shared data grid (inactive departments keep their history), Phase
> 4 moved the document numbers history grid onto it and removed the hardcoded status/event numbers,
> and Phase 5 verified the manager and read-only flows against the live API (a `NUM-VIEW` user sees
> no write UI and gets 403 on direct writes) while fixing the registry form so a deactivated
> department stays visible, disabled, and labelled «(موقوف)»; all four gates pass. Module 09 Audit
> is implemented: `entities/audit-log` (paged logs + integrity reports, Arabic module labels, hash and
> verdict badges), `features/audit-manage` (checkpoint + integrity check), `widgets/audit-log-table`
> (log grid + report list), and `/audit` (`?panel=logs\|integrity`) behind `AUDIT_VIEW` with
> checkpoint/check behind `AUDIT_MANAGE`; verified in-browser for both a manager and a view-only role.
> Module 06 Attachments is complete: `entities/document-file` (list, blob download, checksum verify),
> `features/attachment-upload` (zod pre-flight limits, atomic upload, new version, versions dialog,
> archive dialog, verify dialog with local SHA-256), `widgets/document-attachments-panel` (client-mode
> grid with row menu, filters, column chooser) and the `files` tab on `/documents/:documentId` — with
> no backend change and the per-type limits mirrored in `shared/config/attachmentLimits.ts`. Phase 5
> verified it in-browser in three roles and proved the access-level rule live: a VIEW-only grant lists
> and verifies (200) but is refused download and upload with «لا تملك صلاحية الوصول إلى هذه الوثيقة.»
> (403), while a MANAGE grant on another document makes the same calls succeed; `FileTypeNotFound`,
> `VersionNotFound` and `ChangeNotesTooLong` were reached by direct API calls because the UI prevents
> them, and a permanent fixture document (two-version scan, archived signature, Office attachment)
> stays in the dev database.
> `npm run build`/`npm run lint` pass and the API was exercised live (login, stale-token rejection,
> department edit, settings, pickers, registry creation).
>
> **Standalone boundary:** this project is not part of the API solution. Server paths below refer to
> the external `InstitutionalDiwan.Server` repository; the front end talks to it only over `/api`
> and (later) `/hubs`.

## As-is vs to-be (read this first)

| Area | As-is (today) | To-be (before feature work) |
| --- | --- | --- |
| Application code | Module 01 department management/hierarchy/settings; Module 02 auth/admin pages; Module 03 document entity reads, Arabic errors, `/documents` registry, create draft/registered, the `/documents/:documentId` details page with participants/status history/timeline plus draft-edit/register/participant/cancel, the permission-gated access-grants tab (grant/revoke), the numbers tab (issue/cancel/replace/department registration/history), `/numbering` (tabbed registry grid + department register book, both shared grids with URL-backed filters), the `/movements` inbox/outbox page with the document-details movements tab (open/send/receive/complete/reject/return/redirect/close/cancel behind `DOCUMENT_EDIT`), the `/documents?tab=organizations` external-correspondent admin tab (create/edit/deactivate/activate behind `DOCUMENT_EDIT`), and the Module 04 numbering model/template/scope work, and the Module 06 attachments `files` tab (list, download, atomic upload, versions, archive, checksum verify); shared/app foundation, employee picker, and lookup catalogs (incl. the document, participant, organization, and movement catalogs) | Other module pages pending |
| `package.json` | React/shared/auth stack (router, query, zustand, axios, RHF, zod, sonner, Tailwind v4) plus shared UI/Mermaid dependencies | Remaining packages per slice (see [`README.md`](README.md)) |
| `vite.config.ts` proxy | ✅ `@` alias + env-driven `/api` and `/hubs` proxies (`DEV_PROXY_TARGET` → `ASPNETCORE_HTTPS_PORT` → `https://localhost:7126`) | Optional local HTTPS certificate; production uses the reverse proxy ([`DEPLOYMENT.md`](DEPLOYMENT.md)) |
| Dev configuration | ✅ `.env.example` committed; `.env` is git-ignored | — |
| Backend | External API Modules 01–06 and 09 implemented, including `identity-options` picker reads and live JWT session validation | Frontend consumes relative `/api/...` URLs; refresh endpoint counts when Module 03 work starts |
| Implemented | 07 Archiving | `/archive` search + saved searches, archive/unarchive and history on `/documents/:id` |
| Implemented | 08 Relations | «الروابط» tab on `/documents/:id`: links grid, Mermaid/tree graph, history, add/remove |
| Implemented | 10 Notifications | Header bell, `/notifications` inbox grid and a lazy SignalR client (see "Notifications" below) |

## Commands

- Install deps: `npm install` (run inside `institutionaldiwan.front/`)
- Install planned feature stack: see [`README.md`](README.md) “Required Packages”
- Dev server: `npm run dev` (stock Vite, normally `http://localhost:5173`; the HTTPS/port convention
  is to-be once the proxy and certificate are configured)
- Typecheck & build: `npm run build` (`tsc -b && vite build`)
- Lint: `npm run lint` (`eslint .` + `scripts/check-guide-ids.mjs` + `scripts/check-label-keys.mjs`)

## Architecture: Feature-Sliced Design (FSD v2.1)

- Layers inside `src/` (strict top-to-bottom import rule):
  `app` → `pages` → `widgets` → `features` → `entities` → `shared`.
- Never import upward or across sibling slices on the same layer.
- Every slice and `shared` segment must export only via its root `index.ts` barrel.
- Reads (`GET`) go in `src/entities/<slice>/` (`api/`, `model/` with query key factory & `useQuery`,
  `ui/` badges/cards).
- Writes (`POST`/`PUT`/`DELETE`) go in `src/features/<slice>/` (`api/`, `model/` with Zod schema &
  `useMutation`, `ui/` forms/dialogs).
- Arabic-first UI: `dir="rtl"` on the document root, `dir="ltr"` on codes, ids, and official numbers.

## Canonical permissions (26)

Must match the external API's `InstitutionalDiwan.Domain/Common/Permissions.cs` exactly. Front-end
source of truth: `src/shared/config/permissions.ts`.

| Code | Typical use |
| --- | --- |
| `DOCUMENT_VIEW` | Read documents, movements inbox/outbox, file list/download/verify, most lookups |
| `DOCUMENT_CREATE` | Create / draft / register documents |
| `DOCUMENT_EDIT` | Update/cancel documents, participants, movements actions, attachment writes |
| `DOCUMENT_DELETE` | Reserved |
| `DOCUMENT_APPROVE` | Reserved |
| `DOCUMENT_ARCHIVE` | Archive and unarchive documents (seeded for admin only) |
| `NUMBERING_VIEW` / `NUMBERING_MANAGE` | Registries, official numbers, department register |
| `DEPARTMENT_MANAGE` | Departments + institution settings |
| `ROLE_MANAGE` | Roles + permission catalog |
| `USER_MANAGE` | Users, roles on users, department assignments |
| `EMPLOYEE_VIEW` | Employee records, transfer history and leave ledger (employee grid and department rosters) |
| `EMPLOYEE_MANAGE` | Create/update/deactivate employees, transfers, leave writes, and employee pickers |
| `ACCESS_GRANT_MANAGE` | Per-document access grants |
| `REPORT_VIEW` | Reserved |
| `LOOKUP_MANAGE` | Mutating reference catalogs |
| `AUDIT_VIEW` | Search audit log + list integrity reports |
| `AUDIT_MANAGE` | Create checkpoints + run integrity checks |
| `SYSTEM_ERRORS_VIEW` | The developer's error log: browse, export, set status and notes, purge |
| `PERSON_VIEW` | The persons screens; documents shown stay limited to what the caller may view |
| `PERSON_MANAGE` | Update a person's recorded details |
| `DEPARTMENT_RECORD_VIEW_ALL` | Read other departments' records on a document (seeded for admin) |
| `DEPARTMENT_RECORD_CORRECT` | Correct a locked department record with a reason (seeded for admin) |
| `DECISION_MANAGE` | Issue a decision, attach its copy, and cancel a mistaken entry (seeded for admin and the standard diwan operator) |
| `DRIVE_USE` | Drive file module (Module 11 «الملفات», backend live; front-end Phases 0–6): personal/shared spaces, folders, files, versions, sharing, trash, and OnlyOffice edit/view config (seeded for admin and user) |
| `DRIVE_MANAGE` | Drive administration: default quotas and file-size limits, any space, permanent trash deletion (seeded for admin only) |
| `SYSTEM_TRANSFER_MANAGE` | Export the institution settings package and provision a new installation from it; import is allowed only into an unused installation and needs a system-scope caller (seeded for the superadmin account) |

## Live Backend Endpoints (external `InstitutionalDiwan.Server`)

**Table export** (any signed-in user): `POST /api/exports/table` with `{ title, headers[], rows[][] }` (at most 100 columns and 5000 rows, one value per header) returns an `.xlsx`. It reads no stored data. Errors: `Exports.Invalid`, `Exports.TooManyRows`.

**Persons** (`PERSON_VIEW`, limited to documents the caller may view): `GET /api/persons` (paged; `search`, `sortBy`: `name`, `documentCount`, `lastActivity`), `GET /api/persons/{id}`, `GET /api/persons/{id}/documents` (`roleId`, `statusId`, `search`, `sortBy`: `title`, `status`, `linkedAt`), `GET /api/persons/{id}/timeline`. `PUT /api/persons/{id}` needs `PERSON_MANAGE`. `GET /api/persons/suggestions?q=` needs `DOCUMENT_CREATE` or `DOCUMENT_EDIT`, searches everyone, and returns only name, birth year, last four national-number digits and date added. Per document: `GET /api/documents/{id}/persons` (`DOCUMENT_VIEW`), `POST`, `PUT /{documentPersonId}`, `DELETE /{documentPersonId}` (`DOCUMENT_EDIT`; 409 when archived or canceled). `POST /api/documents` and `/drafts` accept `persons: [{ personId? | fullName?, roleId? }]`.

**Document names:** `title` in document responses is written by the system (type and owning department register number, or type and creation date for a draft). The interface neither asks for nor shows a title or summary; `title` and `subjectSummary` stay optional on create. Documents have no document date or external reference; define those as dynamic fields when needed.

**Department records** (each department's record on its visits of a document; plan `plans/department-records.md`): when a department has a published record form for the document type (`GET /api/document-types/{id}/schema?departmentId=`, `DOCUMENT_VIEW`), `POST /api/movements/{id}/receive` (and the `steps/{stepId}/receive` alias) accepts `fieldValues: [{ fieldKey, value }]` and opens the record on the visit; a missing required field fails the whole receipt (400 `DocumentFields.ValueRequired`). `GET /api/documents/{id}/department-records` (`DOCUMENT_VIEW`) returns each register line with its visits (`isLocked`, `versionNumber`, `canEdit`, `canCorrect`, `fields[{ field, value }]`), only for departments in the caller's scope or with `DEPARTMENT_RECORD_VIEW_ALL` + VIEW access. `PUT /api/registry-visits/{visitId}/fields` (`DOCUMENT_EDIT`, own department, open record) replaces the values; `PUT /api/registry-visits/{visitId}/fields/correct` (`DEPARTMENT_RECORD_CORRECT`) corrects a locked one with `{ values, reason }`. A record locks when the document leaves the department (send, redirect, reject, return), when another department receives it, and on archive or cancel. A return to sender gives the sender a new visit. Errors: `DepartmentRecords.VisitLocked`, `VisitNotLocked`, `NotOwnerDepartment`, `SchemaNotFound`, `VisitNotFound`, `CorrectionReasonRequired`, `CorrectionReasonTooLong`.

**Decisions** (plan `plans/case-decisions.md`, slice B). Types: `GET /api/decision-types` (`DOCUMENT_VIEW`; optional `documentTypeId`, `isActive`), `POST /api/decision-types`, `PUT /api/decision-types/{id}`, `POST .../activate` and `.../deactivate` (`LOOKUP_MANAGE`). A referral without a destination is stored inactive; activating it then returns 409 `Decisions.TypeDestinationRequired`. A destination on any other effect is 409 `Decisions.TypeDestinationNotAllowed`. A type has one Arabic name. Editing a type does not change decisions already issued.

On a document (`DOCUMENT_VIEW`, and view access): `GET /api/documents/{id}/decisions` (newest decision first; each decision includes its appeals, newest appeal date first; a joined file also includes the principal file's decisions when the caller may view that file), `GET /api/documents/{id}/next-action`, and `GET /api/documents/{id}/join-candidates`. `kind` is `refer`, `move`, `send-for-archive`, `archive`, or null. `move` is an ordinary referral toward the department that holds the principal file, and only when those departments differ and the caller may view the principal file. The step is a suggestion: the existing movement and archive commands still perform it. A referral wins over the archive route. Nothing is suggested while the file is in transit, archived, or canceled. An appeal does not block movement and does not create one. Join candidates are other unarchived, uncanceled documents of the same type that share a person and that the caller may view. The list is a suggestion, not a join.

`POST /api/documents/{id}/decisions` and `PUT /api/decisions/{id}/file` need `DECISION_MANAGE` and an unlocked department-register visit in the caller's scope (`Decisions.NotHoldingDepartment` otherwise). A non-appealable decision is born final (status 3); an appealable one is born issued (status 1). One decision in force per document (`Decisions.ActiveDecisionExists`). The number is unique per issuing department and year, including revoked and canceled rows (`Decisions.DecisionNumberTaken`). Effect 3 (join) requires `joinTargetDocumentId`. The decision is stored on the joined file and creates one asymmetric `JoinedInto` relation (type 5, «موحَّد مع») from that file to the principal file. It does not change the joined file's number, status, or place, and it is not the principal file's in-force decision. A missing, unseen, archived, canceled, self, already-joined, or cyclic principal file is 409 `Decisions.JoinTargetInvalid`, as is a join target on a decision whose effect is not join. A later separating decision on the joined file is 409 `Decisions.DocumentJoined`. Canceling the join decision removes the relation in the same save. An optional file must be an unarchived decision-type file on the same document.

`POST /api/decisions/{id}/cancel` needs `DECISION_MANAGE` and a system-scoped administrator (`Decisions.NotSystemAdmin` otherwise) plus a reason. `GET /api/decisions` is paged (`search`, `sortBy`: `decisionDate`, `decisionNumber`, `status`, `type`, filters `decisionTypeId`, `statusId`, `issuingDepartmentId`, `year`) and hides decisions on documents the caller cannot view.

`POST /api/decisions/{id}/appeals` and `PUT /api/decisions/{id}/appeals/{appealId}/outcome` need `DECISION_MANAGE` only (no new permission). Either department is enough: the caller's scope covers the issuing department or the appellant department. The document does not have to be held, and no open register visit is required. Both calls are allowed on an archived document; only the decision changes. There is no deadline. An appeal is allowed only when the snapshot `isAppealable` is true and the status is issued (1); otherwise 409 `Decisions.NotAppealable`. A second appeal while one is pending is 409 `Decisions.AppealAlreadyPending`. Recording the appeal sets the status to appealed (2) and the outcome to pending (1). A rejected outcome (3) sets the decision to final (3), still in force. An accepted outcome (2) sets it to revoked (4, «مفسوخ»), which is not in force, so a new decision can be issued. Any other outcome, or an outcome on an appeal that is not pending, is 400 `Decisions.AppealOutcomeInvalid`. A missing appeal is 404 `Decisions.AppealNotFound`. A caller whose scope covers neither department gets 403 `Decisions.AppealOutOfScope`. The appellant defaults to the document's owning department; an explicit department that does not exist is 404 `Department.NotFound`. Appeal outcomes are code constants, not a lookup table: 1 pending, 2 accepted, 3 rejected. No notification is sent for an appeal.

Reopening a document revokes an in-force send-to-archive decision (status 4) with the reopen reason. Other effects stay. Statuses: 1 issued, 2 appealed, 3 final, 4 revoked, 5 canceled. The seeded types, all linked to document type 1, are التخلي and الاتهام (referral, inactive), الظن (referral, appealable, active with destination ديوان الفرد only in Standard mode), منع المحاكمة (send to archive, not appealable, active), التوحيد (join, active). Issuing one notifies the owning department (`NotificationType` 12) and not the actor. Recording an appeal does not.

The «القرار» tab on `/documents/:id` appears when the document type has an active decision type. Unification is one of the types that can be issued. Decisions that belong to the principal file are marked «من الملف الرئيسي» and have no write actions. `/decisions` has the register (`?tab=register`) and, for `LOOKUP_MANAGE`, the types (`?tab=types`). The manual relation dialog does not offer type «موحَّد مع».

**Closing belongs to the creating department:** archive, unarchive and cancel answer 403 `Correspondence.OnlyOwningDepartmentCanClose` unless the caller's department scope covers the document's `owningDepartmentId` (institution-wide scope passes). The details page hides those buttons otherwise.

**Register number filter:** `GET /api/documents?registerNumber=` keeps documents with a line in any department register whose number contains the value.

**Suspended in the interface** (flags in `shared/config/features.ts`): external organizations and external correspondence on departments (`externalOrganizations`), person participants (`personParticipants`), the whole participants tab (`participants`) and saving new drafts (`drafts`). The API and stored rows are unchanged.

**System errors** (`SYSTEM_ERRORS_VIEW`): `GET /api/system-errors` (paged; `search`, `sortBy` lastSeenAt/firstSeenAt/occurrenceCount/title/status, `status`, `source`, `kind`, `lastSeenFromUtc`, `lastSeenToUtc`), `GET /api/system-errors/export` (same filters, `.xlsx`, 10000 rows), `GET`/`PUT /api/system-errors/{id}` (`status` 1 new, 2 in progress, 3 resolved; `notes`), `POST /api/system-errors/purge` (`olderThanDays` 1-3650, returns the count). `POST /api/system-errors/client-reports` is open to any signed-in user (`kind` 3 render, 4 script, 5 network).

The catalog below records the module APIs, including the `identity-options` picker reads. Every route
except `POST /api/auth/login`, `POST /api/auth/register`, and lookup reads marked public by the server
requires a bearer token. Bearer tokens are also bound to the account and its effective active
role/permission set: deactivation, password change, and role or permission changes invalidate an
already-issued token. The permission column describes the route policy.

Demo credentials: `admin` / `12345678` (system scope), `user` / `12345678` (department scope).

### Paged list responses

These endpoints return the shared `PagedResult<T>` envelope:

`GET /api/documents`, `/api/users`, `/api/employees`, `/api/external-organizations`,
`GET /api/identity-options/users`, `GET /api/audit-logs`, `GET /api/audit-logs/integrity-checks`.

```json
{
  "items": [ ... ],
  "page": 1,
  "pageSize": 20,
  "totalCount": 42,
  "totalPages": 3,
  "hasPrevious": false,
  "hasNext": true
}
```

Query parameters (common): `page` (1-based, default 1), `pageSize` (default 20, clamped 1–100),
`search`. Bounded lists (lookups, permissions, roles, departments, registries, per-document grants,
movements, document files) return a plain JSON array, so they accept no server paging params; the
shared data grid still paginates them **client-side** with the same pager and page-size control
required for every table.

### Auth — `/api/auth`

| Method | Route | Permission | Notes |
| --- | --- | --- | --- |
| `POST` | `/api/auth/login` | — (public) | Returns a JWT access token. |
| `POST` | `/api/auth/register` | — (public) | Self-registration. |
| `GET` | `/api/auth/me` | `DOCUMENT_VIEW` | Caller profile, including `canCreateDocuments` (false when the settings reserve creation to the Central Diwan and the caller is elsewhere) and `accessibleDepartmentIds` (the departments the caller's live scope reaches, `null` for an institution-wide scope) and `primaryDepartmentId` (the caller's own department). |
| `POST` | `/api/auth/change-password` | `DOCUMENT_VIEW` | Payload `{ oldPassword, newPassword }`; returns a fresh `LoginResponse` (JWT + identity). New password 8–200 chars and different from the old one (`Identity.CurrentPasswordIncorrect`, `Identity.NewPasswordSameAsOld`). |

### Documents — `/api/documents`

| Method | Route | Permission |
| --- | --- | --- |
| `GET` | `/api/documents` | `DOCUMENT_VIEW` | Paged; also `sortBy`, `sortDescending`, `statusId`, `owningDepartmentId`, `directionId`, `documentTypeId`, repeated `fieldFilters` (see Dynamic document fields). Returns and counts only documents with `VIEW` access. |
| `GET` | `/api/documents/{documentId}` | `DOCUMENT_VIEW` | + `VIEW` access; otherwise 403 `Correspondence.DocumentAccessDenied`. |
| `GET` | `/api/documents/{documentId}/details` | `DOCUMENT_VIEW` | + `VIEW` access. |
| `GET` | `/api/documents/{documentId}/timeline` | `DOCUMENT_VIEW` | + `VIEW` access. |
| `POST` | `/api/documents` | `DOCUMENT_CREATE` |
| `POST` | `/api/documents/drafts` | `DOCUMENT_CREATE` |
| `PUT` | `/api/documents/{documentId}` | `DOCUMENT_EDIT` | + `DOWNLOAD` access; otherwise 403 `Correspondence.DocumentAccessDenied`. |
| `POST` | `/api/documents/{documentId}/register` | `DOCUMENT_CREATE` | + `DOWNLOAD` access. |
| `POST` | `/api/documents/{documentId}/participants` | `DOCUMENT_EDIT` | + `DOWNLOAD` access. |
| `POST` | `/api/documents/{documentId}/cancel` | `DOCUMENT_EDIT` | + `MANAGE` access: the author, a `MANAGE` grant, or an institution-wide scope. |

`POST /api/documents` requires `title`, `documentTypeId`, `officialNumberText`, and
`numberingYear`; `409` with `Numbering.OfficialNumberTaken` when the pair already exists. `directionId`, `confidentialityLevelId` and `priorityLevelId` are suspended: optional on both create endpoints, stored as null and returned as null (null confidentiality counts as normal; stored SECRET/TOP_SECRET values still restrict access).

### Document access grants — `/api/documents/{documentId}/access-grants`

`GET` (list), `POST` (grant), `DELETE /{grantId}` (revoke) — all `ACCESS_GRANT_MANAGE`.

### Attachments (Module 06) — `/api/document-files` and document-scoped aliases

Access is permission **plus** document access level: writes need **MANAGE**, list/verify need
**VIEW**, download needs **DOWNLOAD**. Prefer the document-scoped routes for the UI.

| Method | Route | Permission | Notes |
| --- | --- | --- | --- |
| `POST` | `/api/documents/{documentId}/files` | `DOCUMENT_EDIT` | **Preferred** atomic create: multipart metadata + first version. |
| `GET` | `/api/documents/{documentId}/files` | `DOCUMENT_VIEW` | List files + version history for one document. |
| `POST` | `/api/document-files` | `DOCUMENT_EDIT` | Metadata-only open; still needs a first version upload. |
| `POST` | `/api/document-files/{fileId}/versions` | `DOCUMENT_EDIT` | Multipart `File` (+ optional `ChangeNotes`). |
| `POST` | `/api/document-files/{fileId}/archive` | `DOCUMENT_EDIT` | Soft-archive; versions stay readable. |
| `GET` | `/api/document-files/by-document/{documentId}` | `DOCUMENT_VIEW` | Alias of document-scoped list. |
| `GET` | `/api/document-files/{fileId}/download` | `DOCUMENT_VIEW` | Streams current (or selected) version bytes. |
| `GET` | `/api/document-files/{fileId}/verify` | `DOCUMENT_VIEW` | Recomputes SHA-256; returns recorded vs actual + `isMatch`. |
| `GET` | `/api/document-files/{fileId}/edit-config` | `DOCUMENT_VIEW` | Returns a signed OnlyOffice configuration; MANAGE access enables edit mode, other viewers receive read-only mode. |
| `GET` | `/api/document-files/{fileId}/onlyoffice-content?versionId=&token=` | signed token | Streams the selected attachment version to OnlyOffice; the token is short-lived and scoped to the file/version. |
| `POST` | `/api/document-files/onlyoffice-callback` | signed callback token | Validates and stores an OnlyOffice save as a new immutable version; stale or duplicate saves are rejected/ignored. |

Upload validation: extension allow-list, size limit, and magic bytes (PDF/PNG/JPEG/TIFF/Office/SVG).
Each version stores a **64-char hex SHA-256**. Max upload ~50 MB (+ multipart overhead).

### Numbering — `/api/documents/{documentId}/numbers`

| Method | Route | Permission |
| --- | --- | --- |
| `GET` | `.../numbers/history` | `NUMBERING_VIEW` | + `VIEW` access. |
| `GET` | `.../numbers/registry-entries` | `NUMBERING_VIEW` | + `VIEW` access. |
| `POST` | `.../numbers/issue` | `NUMBERING_MANAGE` | + `DOWNLOAD` access. |
| `POST` | `.../numbers/{documentNumberId}/cancel` | `NUMBERING_MANAGE` | + `DOWNLOAD` access. |
| `POST` | `.../numbers/{documentNumberId}/replace` | `NUMBERING_MANAGE` | + `DOWNLOAD` access. |
| `POST` | `.../numbers/department-registration` | `NUMBERING_MANAGE` | Body `{ departmentId, registryNumberText, registryDate, notes?, registryId? }`. `departmentId` must be the caller's own primary department (else 403 `Numbering.DepartmentRegistrationOwnDepartmentOnly`); `registryId` picks one of that department's active registers (404 `Numbering.RegistryNotFound`, 409 `Numbering.DepartmentRegistryMismatch`), omitted = best match. |

A department has one number in use per document per year (`DepartmentNumberLocked` if a different one is sent); each arrival adds a dated entry in `visits[]` on `registry-entries`, and a repeated date returns 409 `Numbering.VisitDateDuplicate`. `receive` writes the visit itself, so `department-registration` is only needed to register without receiving.

**Renumbering on return**: `receive` with `issueNewNumber: true` and a new `registryNumberText` writes the returning document under a new department number. The earlier line stays with `statusId` 3 (replaced) and the two are linked: on `registry-entries` each department line has `replacedByNumberId`/`replacedByNumberText` (old → new) and `replacesNumberId`/`replacesNumberText` (new → old); `GET /api/departments/{id}/register` lines have `replacedByNumberText`/`replacesNumberText`; the receipt returns `replacedNumberId`/`replacedNumberText`. It can be repeated (a chain), needs no reason and no extra permission, and the replaced number cannot be reused in that register and year (409 `Numbering.RegistryNumberTaken`). The documents register-number filter matches replaced numbers too.

### Numbering registries — `/api/numbering/registries`

`GET` (list), `GET /{registryId}` — `NUMBERING_VIEW`;
`POST`, `PUT /{registryId}`, `DELETE /{registryId}`, `POST /{registryId}/activate` —
`NUMBERING_MANAGE`.

### Department register — `/api/departments/{departmentId}/register`

`GET` — `NUMBERING_VIEW`. Optional numbering-year filter. Each line carries `registryId`, the department register it was written in. The SPA's `/my-registers` page («سجلاتي») lists that department's registers from `GET /api/numbering/registries` and shows one register at a time from `GET .../register/entries` (all search, filters, sort and paging on the server, kept in the URL).

`GET /api/departments/{departmentId}/register/entries` — `NUMBERING_VIEW`, department in the caller's scope. Query: `registryId`, `numberingYear`, `statusId`, `dateFrom`/`dateTo` (inclusive days), `schemaVersionId`, `page`, `pageSize`, `search`, `sortBy` (`registryNumber`, `registryDate`, `document`, `centralNumber`, `numberingYear`, `status`, `registrationCount`, or `field:{key}` of the chosen version), `sortDescending`, repeated `fieldFilters=key:operator:value` (same syntax and operators as the documents registry, up to 5, AND; need `schemaVersionId`, else 400 `DocumentFields.FilterRequiresDocumentType`; judged on each line's latest visit on that version). Returns a `PagedResult` of lines with `registryId`, `visitId`, `recordLocked` and `values` (field key → stored text of the latest visit on that version). With `schemaVersionId` only lines that have a visit on that version are returned; a version of another department or a draft is 404 `DepartmentRecords.FormNotFound`. A line whose document the caller cannot view has an empty title and does not match a title search.

`GET /api/departments/{departmentId}/register/forms` — `NUMBERING_VIEW`. Returns `{ forms: [{ documentTypeId, versions[] }] }`, the department's published and retired record forms with versions newest first and their fields.

### Movements — `/api/movements`

| Method | Route | Permission |
| --- | --- | --- |
| `GET` | `/api/movements/inbox` | `DOCUMENT_VIEW` | Rows without `VIEW` access have an empty title and no number or instructions. |
| `GET` | `/api/movements/outbox` | `DOCUMENT_VIEW` | Same as the inbox. |
| `GET` | `/api/movements/{movementId}` | `DOCUMENT_VIEW` | + `VIEW` access to the document. |
| `GET` | `/api/movements/by-document/{documentId}` | `DOCUMENT_VIEW` | + `VIEW` access. |
| `POST` | `/api/movements` | `DOCUMENT_EDIT` | + `DOWNLOAD` access. |
| `POST` | `/api/movements/{movementId}/send` | `DOCUMENT_EDIT` | Custody: scope covers the current step's sender; otherwise 403 `Movements.DepartmentOutOfScope`. |
| `POST` | `/api/movements/{movementId}/receive` | `DOCUMENT_EDIT` | Custody: the current step's receiver. Body `{ notes?, registryDate?, registryNumberText?, registryId?, issueNewNumber? }`; `registryId` picks the register for a new number; the number is required only when the department has none for the document in that year (409 `Numbering.DepartmentRegistrationRequired`). `issueNewNumber` replaces the department's number for that year with `registryNumberText` and links the two. |
| `POST` | `/api/movements/{movementId}/complete` | `DOCUMENT_EDIT` | Custody: the receiver. |
| `POST` | `/api/movements/{movementId}/reject` | `DOCUMENT_EDIT` | Custody: the receiver. |
| `POST` | `/api/movements/{movementId}/return` | `DOCUMENT_EDIT` | Custody: the receiver. |
| `POST` | `/api/movements/{movementId}/redirect` | `DOCUMENT_EDIT` | Custody: the receiver, or the sender while the movement is still a draft. Body also takes optional `movementTypeId`: the type the movement carries from this hop on (`5` = to archive); omitted keeps the current type. |
| `POST` | `/api/movements/{movementId}/close` | `DOCUMENT_EDIT` | Custody: either side. |
| `POST` | `/api/movements/{movementId}/cancel` | `DOCUMENT_EDIT` | Custody: the sender. |

Inbox/outbox default to the caller's primary department; `?departmentId=` only inside scope
(otherwise `403` / `Movements.DepartmentOutOfScope`).

### Audit (Module 09) — `/api/audit-logs`

| Method | Route | Permission | Notes |
| --- | --- | --- | --- |
| `GET` | `/api/audit-logs` | `AUDIT_VIEW` | Paged search; **each call appends a self-audit View row**. |
| `POST` | `/api/audit-logs/checkpoints` | `AUDIT_MANAGE` | Body: `{ "toAuditLogId": number \| null }`. Verifies chain before sealing. |
| `POST` | `/api/audit-logs/integrity-checks` | `AUDIT_MANAGE` | Body: `{ "startAuditLogId", "endAuditLogId" }` optional. **HTTP 200 even when `isValid: false`.** |
| `GET` | `/api/audit-logs/integrity-checks` | `AUDIT_VIEW` | Newest-first paged integrity reports. |

List filters: `moduleName`, `actionTypeId`, `entityTypeId`, `entityId`, `actorUserId`,
`actorDepartmentId`, `relatedDocumentId`, `correlationId`, `ipAddress`, `fromUtc`, `toUtc`,
`search`, `sortBy` (`occurredAt` \| `module` \| `action` \| `entity`), `sortDescending`.

Wire shapes (camelCase JSON):

```ts
type AuditLogResponse = {
  auditLogId: number;
  occurredAtUtc: string;
  actorUserId: string | null;
  actorDepartmentId: string | null;
  moduleName: string;
  actionTypeId: number;
  entityTypeId: number;
  entityId: string;
  relatedDocumentId: string | null;
  oldValuesJson: string | null;
  newValuesJson: string | null;
  ipAddress: string | null;
  correlationId: string | null;
  previousHash: string; // 64 hex
  eventHash: string;    // 64 hex
};

type AuditIntegrityCheckResponse = {
  checkId: string;
  startAuditLogId: number;
  endAuditLogId: number;
  isValid: boolean;
  firstCorruptedLogId: number | null;
  failureDetails: string | null;
  executedByUserId: string;
  executedAtUtc: string;
};
```

### Departments — `/api/departments`

`GET` (list), `GET /tree`, `GET /{departmentId}` — `DEPARTMENT_MANAGE`;
`POST`, `PUT /{departmentId}`, `PUT /{departmentId}/parent`,
`DELETE /{departmentId}`, `POST /{departmentId}/activate` — `DEPARTMENT_MANAGE`.

`DELETE /api/departments/{departmentId}` deactivates (a soft delete; active children block it with
`Department.HasActiveChildren`). `DELETE /api/departments/{departmentId}/permanent` removes the row
for good and is accepted only when nothing is linked: not the Central Diwan or archive diwan
(`Department.CentralDiwanProtected` / `Department.ArchiveDiwanProtected`), no child department of
any state (`Department.HasChildren`), and no employee, document, register line, record form/value,
movement, decision, notification or user scope pointing at it (`Department.InUse`) — all 409.

Notable codes: `Department.CyclicHierarchy`, `Department.HasActiveChildren`, `Department.HasChildren`,
`Department.InUse`.

### Institution settings — `/api/institution-settings`

`GET` and `PUT` — `DEPARTMENT_MANAGE`. Both carry `otherDiwansMayCreateDocuments` (boolean, default
`true`; omitted on `PUT` means `true`). When `false`, only the Central Diwan creates documents:
`POST /api/documents` and `/api/documents/drafts` from any other department fail with 403
`Correspondence.DocumentCreationRestricted`. Both also carry `archiveDiwanDepartmentId` (GUID or `null`): the
archive diwan, an active department other than the Central Diwan. `PUT` replaces the settings, so
omitting the field or sending `null` clears it. Errors: `InstitutionSetting.ArchiveDiwanNotFound`
(400), `ArchiveDiwanInactive` and `ArchiveDiwanSameAsCentral` (409). A designated archive diwan
cannot be deactivated (`Department.ArchiveDiwanProtected`, 409).

**Institution name and logo.** Settings responses carry `logoUpdatedAt` (ISO time, or `null` without a logo; it
doubles as the cache version). `PUT /api/institution-settings/logo` (`DEPARTMENT_MANAGE`, `multipart/form-data`
field `file`) stores or replaces the logo and returns the settings; `DELETE /api/institution-settings/logo` removes it.
Only PNG, JPEG, WebP and plain SVG up to 1 MB are accepted, judged from the bytes, not the file name or
`Content-Type`. Errors (400): `InstitutionSetting.LogoEmpty`, `LogoTooLarge`, `LogoTypeNotAllowed`.

### System transfer — `/api/system-transfer`

`GET /api/system-transfer/export?sections=...` — `SYSTEM_TRANSFER_MANAGE`. Downloads the
installation's configuration as a JSON attachment (`institution-settings-YYYYMMDD-HHmm.json`) with
`format: "institutionaldiwan.settings"` and `version: 1`. Sections: `settings` (incl. Drive defaults),
`lookups` (every supported catalog with ids, labels, active/default), `departments` (by `code`),
`employees`, `roles` (+permission codes), `users` (+role codes and temporal department scopes) and
`uiLabels`. `sections` is optional and comma-separated; the default is every section the caller may
read, while `uiLabels` is available only to the seeded `superadmin` account (403
`SystemTransfer.UiLabelsNotPermitted` otherwise). An unknown name is 400
`SystemTransfer.SectionUnknown`, and a missing settings row is 409
`SystemTransfer.InstitutionSettingMissing`. The file never carries the logo, a password or hash, a
session token or a local path. `preview` and `import` are not implemented yet — the front end must not
call them.

### Branding — `/api/branding` (anonymous)

`GET /api/branding` → `{ institutionNameAr, institutionNameEn, logoUpdatedAt }`, readable before sign-in (404
`InstitutionSetting.NotFound` when nothing was seeded). `GET /api/branding/logo` streams the uploaded image with an
`ETag` (304 on revalidation) and a sandboxing `Content-Security-Policy`; 404 `InstitutionSetting.LogoNotFound` without a
logo. The SPA addresses it as `/api/branding/logo?v=<logoUpdatedAt>`.

### UI labels — `/api/ui-labels` (editable terminology, plan `plans/ui-labels-edit-mode.md`)

`GET /api/ui-labels` (any signed-in user) → `{ version, overrides }` where `overrides` is a key→value map of
superadmin replacements for built-in UI labels (`nav.documents`, `common.save`, …) and `version` is the tick
count of the newest write (0 when nothing is overridden) — cache it and revalidate. `PUT /api/ui-labels/{key}`
body `{ value }` (≤200 chars) upserts one replacement; `DELETE /api/ui-labels/{key}` restores the built-in
default (unknown key = successful no-op). Both writes return the full `{ version, overrides }` set.
Writes require the `UI_LABELS_MANAGE` policy: the `SUPER_ADMIN` role **and** the `superadmin` account name —
not a grantable permission code, so the SPA must gate the edit mode on the username/role, not on a permission.
Errors (400): `UiLabel.KeyInvalid` (lowercase letter/digit segments separated by single dots or dashes, ≤150),
`UiLabel.ValueEmpty`, `UiLabel.ValueTooLong`. Keys are normalized to lowercase server-side. Placeholder parity
(`{name}`) is the front end's responsibility. Phase 1 consumes the read: `entities/ui-label`
(`useUiLabelsQuery`) feeds `app/providers/LabelsBootGate`, which caches the snapshot in
`diwan.uiLabels.v1`, reveals the app cache-first (branded loading screen only on a browser's first
visit), revalidates in the background, and falls back to the built-in defaults on failure. The
sidebar (`widgets/app-shell`) resolves its labels from `shared/lib/labels` (`t`/`useLabel`/`<Label>`).
Phase 2 adds the inline edit mode: `shared/lib/labelEdit` (`diwan.labelEdit` → `html[data-label-edit]`,
resolved early in `index.html`) plus `features/ui-label-manage` — `useSetUiLabelMutation`/
`useResetUiLabelMutation` (optimistic apply → confirm from the response → rollback, then invalidate
`uiLabelKeys.overrides()`), `uiLabelValueSchema(defaultText)` (non-empty, ≤200, no HTML, placeholder
parity), and `LabelEditor` (in-place input, Enter saves / Esc cancels, trapped focus). The editor reaches
the shared `<Label>` through `LabelEditContext` (`shared/ui/label-edit-context`), provided by
`UiLabelEditProvider` in `AppProviders`, so no upward import is needed. The shell toggle and active-mode
banner render only for `user.username === 'superadmin'`, and `LabelsBootGate` forces the mode off for any
other session; the server policy is the final guard (403). Capability-only key props were added —
`data-table` column `headerKey`, `form-field` `labelKey`, `page-header` `titleKey`/`descriptionKey` — with
the actual text migration in Phases 3–4.
Phase 3 migrates the shared chrome and structure into the catalog: `common.ts` grew to cover generic
actions, the unified `data-table` tools (search/columns/sort/pagination/export), `confirm-dialog` defaults,
the shell menu + label-edit banner, the account menu, the settings dialog, and the `common.error.*`
fallbacks; `pages.ts` holds the static page titles/descriptions (`page.<slug>.title`/`.description`, consumed
by `PageHeader` on 18 pages — dynamic titles and feature-flag descriptions stay in code); and `errors.ts`
holds the full backend error catalog (~358 codes, `error.<code-lowercased>`). `shared/api/errorMessages.ts`
no longer contains Arabic text: `CODE_MESSAGES` maps each code to a `LabelKey` and `toArabicErrorMessage`
resolves it through `t()` (status/generic/network fallbacks use `common.error.*`), so error messages are
renamable like any other label. Pagination keeps its `dir="ltr"` number spans; only the surrounding words
became `<Label>`s. Per-domain area catalogs remain for Phase 4.
Phase 4 migrates one sidebar area per reviewable batch. The first unit (the correspondence list screen)
added `documents.ts` (`DOCUMENT_LABELS`, `documents.*`): `DocumentsPage` tabs render via `<Label>`,
`DocumentRegistryTable` column headers use `headerKey` (the `DataTableColumn.header` prop is now optional,
so a column can be key-only; `headerOf` falls back to `header ?? ''`), the three «الكل» filter options use
`useLabel` for live repaint, buttons/empty actions use `<Label>`, and menus/toasts/aria/placeholders/caption/
empty states use `t()`. `RegisterNumberFilter` placeholder/aria use `t()`. `features/document-create`'s
`FormSection`/`ChoiceCard` now take `titleKey`/`hintKey` (rendered via `<Label>`), `FormField`s use `labelKey`,
the feature-flag-composed dialog description is composed from `t()` parts, and Zod messages resolve through
`t('documents.create.validation.*')`. Data-driven text (document titles, type/department names, schema field
labels) and the feature-flag-composed `DocumentsPage` description stay out of the catalog. No endpoint or
permission change.
The second unit (the routing area) added `movements.ts` (`MOVEMENT_LABELS`, `movements.*`): `MovementsPage`
inbox/outbox tabs render via `<Label>`; `MovementQueueTable` column headers use `headerKey`, the two «الكل»
filter options use `useLabel`, the step/route/overdue cells and buttons/empty actions use `<Label>`, and
menus/toasts/aria/caption/search/empty states use `t()`. `features/movement-routing`'s `MOVEMENT_ACTION_LABELS`
became `MOVEMENT_ACTION_LABEL_KEYS` (`Record<MovementAction, LabelKey>` → `movements.action.*`), resolved via
`t()` in the queue row menu and dialog titles and via `<Label>` in `MovementActionButtons`; every action dialog
(open/send/receive/complete/close/reject/return/redirect/cancel) renders titles/descriptions/hints/toasts through
`t()`, fields through `FormField labelKey`, and buttons through `<Label>`; Zod messages resolve through
`t('movements.validation.*')`; the assignee «بدون إسناد» option uses `useLabel`. `entities/movement`'s
`translateMovementNote` resolves its two templates through `t('movements.note.*', { detail })`. Data-driven text
(document titles, department/type/status names, schema field labels) and the `FIN-001/2026` example placeholder
stay out. No endpoint or permission change.
The third unit (the decisions read surface) added `decisions.ts` (`DECISION_LABELS`, `decisions.*`):
`DecisionsPage` register/types tabs render via `<Label>` (tablist aria via `t()`); `DecisionRegisterTable`
column headers use `headerKey`, the three «الكل» filter placeholders use `useLabel`, the clear-filters button
uses `<Label>`, and menus/aria/caption/search/empty states use `t()`; `DecisionTypesTable` column headers use
`headerKey`, the appealable/active cells and the new-type button use `<Label>`, the status filter options and
placeholder use `useLabel`, and toasts/menus/aria/caption/search/empty states use `t()`. The shared resolvers in
`shared/config/decisionLabels.ts` (`decisionEffectLabel`/`decisionStatusLabel`/`appealOutcomeLabel`) now map the
seeded IDs to `decisions.effect.*`/`decisions.status.*`/`decisions.appeal-outcome.*` keys and resolve through `t()`
(with `{id}` fallbacks); their signatures are unchanged, so `DecisionStatusBadge`, the document decisions panel and
the issue/type dialogs keep working and inherit the renames. `isDecisionInForce` stays a pure ID check. Data-driven
text (document titles, decision-type/department names) stays out. The decisions write dialogs
(`features/decision-manage` six dialogs + `JoinTargetPicker`, `features/decision-type-manage` form) and
`widgets/document-decisions-panel` are also done (sub-unit ب): titles/descriptions/toasts/placeholders/aria/Zod
resolve through `t('decisions.issue/cancel/appeal/outcome/attach/join/type.*')`, fields through `FormField labelKey`,
buttons through `<Label>` (cancel/save reuse `common.action.*`); the outcome options reuse `decisions.appeal-outcome.*`
via `useLabel`; the panel's `NEXT_ACTION_LABEL` became `NEXT_ACTION_LABEL_KEYS` (`Record<string, LabelKey>` →
`decisions.next.*`) and its card/join/candidate text, buttons and `headerKey` columns render from `decisions.panel.*`.
The decisions area is now fully catalogued. No endpoint or permission change.
The fourth unit (my-registers) added `my-registers.ts` (`MY_REGISTERS_LABELS`, `my-registers.*`):
`widgets/my-registers-table` renders caption/search/aria/placeholders/row menus/copy toasts/empty states via
`t('my-registers.*')`, column headers via `headerKey`, the status filter options + the «موقوف» register suffix +
«بلا بيانات نموذج» via `useLabel`, the version label composed through `t('my-registers.version.*')`, the
linked-number prefix and clear buttons via `<Label>`; the refresh menu reuses `table.refresh`. The dynamic
form-field columns keep `field.labelAr`; `FieldFilterBar` belongs to the document-schema area. Data-driven text
(register/document/type names) stays out. No endpoint or permission change.
The fifth unit (persons) added `persons.ts` (`PERSONS_LABELS`, `persons.*`): `widgets/persons-table`,
`widgets/person-documents-table` and `widgets/person-timeline` render caption/search/aria/row menus/empty states
via `t()`, column headers via `headerKey`, filter «الكل» options via `useLabel`, and buttons/badges/connectors via
`<Label>`/`t()`; `PersonDetailsPage` tabs use `<Label>` (`persons.details.tab.*`) and back links/aria resolve from
`persons.details.*`; `features/document-person-manage` (add-persons + change-role dialogs and their Zod schemas)
renders from `persons.add.*`/`persons.change-role.*` with a shared `persons.field-role`/`persons.role-*`; and the
shared `entities/person` `PersonNamesInput` renders from `persons.names.*` (placeholder, suggestion details,
new-option, duplicate alert, chips aria, «جديد» badge, remove aria). «تغيير الحالة» is shared as
`persons.status-change`; retry/refresh/save/cancel reuse `common.action.*`/`table.refresh`. Data-driven text
(person/document names, lookup `descAr`) stays out; `normalizeName.ts` keeps its Arabic folding regexes (functional
data). No endpoint or permission change.
The sixth unit (archive) added `archive.ts` (`ARCHIVE_LABELS`, `archive.*`): `widgets/archive-search-table`
(`ArchiveSearchTable` + `SavedSearchesBar`) renders caption/search/aria/row menus/copy toasts/empty states via
`t()`, column headers via `headerKey`, the «كل الأنواع/المواقع/الأقسام» filter options via `useLabel`, and the
date-range labels, reload/clear/save-search buttons and saved-search chips aria via `<Label>`/`t()`;
`features/archive-manage` (archive/unarchive/save-search/delete-search dialogs and their Zod schemas) renders from
`archive.archive/unarchive/save/delete.*` with `FormField labelKey`, `<Label>` buttons (save reuses
`common.action.save`) and `t()` Zod messages. «تراجع»/«إعادة التحميل» share `archive.dismiss`/`archive.reload`;
refresh reuses `table.refresh`. Data-driven text (document titles, lookup `descAr`, department/saved-search names)
stays out; `FieldFilterBar` belongs to the document-schema area; `entities/archive` criteria/badge are logic/data
(unchanged). No endpoint or permission change. **ب1 (المراسلات) اكتمل** — documents, movements, decisions,
my-registers, persons, archive.
The remaining Phase 4 batches landed the same way (catalog area file + `headerKey`/`labelKey`/`useLabel`/
`resolveLabel`/`<Label>`/`t()`, data-driven text excluded): ب2 organization (`departments.ts`,
`institution-settings.ts`, `external-organizations.ts`), ب3 access (`access.ts` — users/roles/employees),
ب4 governance (`numbering.ts`, `document-schemas.ts`, `lookups.ts`, `audit.ts`, `system-errors.ts`) plus the
document-details page and the `document-manage`/`access-grant`, attachments (`attachments.ts`) and relations
(`relations.ts`) dialogs/panels, and ب5 the remainder (`auth.ts`, `dashboard.ts`, `notifications.ts`,
`print.ts`, the audit page tabs) and the misc shared chrome/entities (`common.ts` extensions, `guides.ts`
tutorial chrome, `label-editor.ts`, `access.ts` scope/module/picker keys, `UserScopeBadge`, `EmployeePicker`,
`RoleBadge`, `moduleLabels`, `BrandingEffects` tab title, `shared/ui` primitives, `shared/lib` format/crypto/
formDraft, `shared/api/problemDetails`, `LabelsBootGate`, `DocumentsRegisterNav`). **المرحلة 4 اكتملت** —
every static UI string resolves from the catalog; only data (entity names/codes, lookup `descAr`, document
titles, schema field labels, server reasons/notes, guide content, branding default name) and doc comments stay
in code. No endpoint or permission change in any Phase 4 batch.
Phase 5 adds the consistency guard `scripts/check-label-keys.mjs`, wired into `npm run lint` (and
`npm run check:labels`): it parses every `labels/*.ts` key/default, fails on duplicate keys, on unknown keys
passed to explicit label calls (`t`/`useLabel`/`resolveLabel`, `<Label k>`, `labelKey`/`headerKey`/`hintKey`),
and on malformed `{token}` placeholders — whitelisting the literal pattern tokens `{YEAR}`/`{SEQ}`/`{SEQ:D6}`
and driver.js `{{current}}`/`{{total}}` — and warns on catalog keys never referenced in source (orphans).
Typed-key existence is also enforced by `tsc -b`. The catalog holds ~3006 keys with zero orphans; the unused
`common.action.delete` default was removed. The optional ESLint rule against new Arabic literals was deferred
(the guard plus a per-batch `[؀-ۿ]` grep cover it). No endpoint or permission change.

### Users — `/api/users`

`GET` (paged list), `GET /{userId}`, `POST`, `PUT /{userId}`, `DELETE /{userId}`,
`POST /{userId}/activate`, `POST /{userId}/reset-password` (payload `{ newPassword }`, 8–200 chars;
sets a temporary password and flags `MustChangePassword`, the caller is recorded as the resetting
administrator), `POST /{userId}/roles`, `DELETE /{userId}/roles/{roleId}`,
`POST /{userId}/department-assignments`,
`DELETE /{userId}/department-assignments/{assignmentId}`,
`GET /{userId}/effective-permissions` — all `USER_MANAGE`. The list accepts `page`, `pageSize`,
`search`, `sortBy` (`username` default, `createdAt`, `lastLoginAt`, `isActive`), and
`sortDescending`; every user response includes its `departmentAssignments` history.

### Identity options — `/api/identity-options`

Minimal picker reads; each requires **one** of the listed exact permission policies and never
exposes full contact data, role permissions, or management rights:

- `GET /api/identity-options/departments` → `{ departmentId, code, nameAr, isActive }`;
  `USER_MANAGE` **or** `EMPLOYEE_VIEW` **or** `EMPLOYEE_MANAGE` **or** `DEPARTMENT_MANAGE`
  **or** `DOCUMENT_CREATE` **or** `DOCUMENT_EDIT`.
- `GET /api/identity-options/roles` → `{ roleId, code, nameAr, isActive }` (inactive included);
  `USER_MANAGE` **or** `ROLE_MANAGE`.
- `GET /api/identity-options/employees?page&pageSize&search` and
  `GET /api/identity-options/employees/{employeeId}` → `{ employeeId, fullNameAr, employeeNumber, isActive }`;
  `USER_MANAGE` **or** `DEPARTMENT_MANAGE` **or** `EMPLOYEE_VIEW` **or** `EMPLOYEE_MANAGE`.
- `GET /api/identity-options/users?page&pageSize&search` →
  `{ userId, username, isActive }` (paged envelope; inactive included for labelling);
  `USER_MANAGE` **or** `ACCESS_GRANT_MANAGE` **or** `DOCUMENT_EDIT`. It is the picker for document
  access grants and movement assignees and returns no contact data, roles, or department history.
- `GET /api/identity-options/users/by-ids?ids=…&ids=…` → `{ userId, username, isActive }[]` (at most 100 ids, unknown ids omitted); `USER_MANAGE` **or** `ACCESS_GRANT_MANAGE` **or** `DOCUMENT_EDIT` **or** `DOCUMENT_VIEW` **or** `AUDIT_VIEW`. The front end batches every user label on a page into one call (`UserLabel`).

### Roles & permissions — `/api/roles`, `/api/permissions`

`GET /api/permissions` — `ROLE_MANAGE`. Returns the flat 26-code catalog with `code`, `nameAr`,
`nameEn`, `moduleName`, and `description`; the SPA groups it by `moduleName` through
`permissionModuleLabel`.
Roles: `GET /api/roles` (plain array), `GET /api/roles/{id}`, `POST /api/roles`
(`code`/`nameAr`/`nameEn`/`description`), `PUT /api/roles/{id}` (name/description only — `code` is
immutable), `DELETE /api/roles/{id}` (deactivate), `POST /api/roles/{id}/activate`,
`POST /api/roles/{id}/permissions` (`{ permissionCode }`), and
`DELETE /api/roles/{id}/permissions/{permissionCode}` — all `ROLE_MANAGE`. The matrix dialog sends
sequential grants then revokes and invalidates the role queries in `onSettled`. System roles cannot
be deactivated (`Identity.SystemRoleProtected`); EF limits are code 100, names 150, description 500.

### Employees — `/api/employees`

Reading (`GET` list, `{id}`, `transfers`, `leaves`, `leaves/summary`) requires `EMPLOYEE_VIEW`; every
write (`POST`, `PUT`, `DELETE`, the transfer and leave writes, activate) requires `EMPLOYEE_MANAGE`.

- `GET /api/employees?page&pageSize&search&departmentId&includeSubDepartments&sortBy&sortDescending`
  — paged result; `search` matches the Arabic name, English name, and employee number;
  `departmentId` restricts the page to that department's employees, and
  `includeSubDepartments=true` widens it to every descendant department (unknown department → empty
  page, not 404). `sortBy` accepts `fullNameAr` (default), `employeeNumber`, `createdAt`, `isActive`.
- `GET /api/employees/{id}` — single employee.
- `POST /api/employees` / `PUT /api/employees/{id}` — body
  `{ fullNameAr, departmentId, employeeNumber?, fullNameEn?, email?, phone?, hireDate,
  jobTitleId?, contractTypeId?, nationalId? }`; `departmentId` must be an existing department (the
  SPA loads it from `GET /api/departments`, which itself needs `DEPARTMENT_MANAGE`). EF limits:
  names 200, employee number 50, email 150, phone 50, national id 30.
  `hireDate` is required on create and cannot be in the future (it defaults to the creation day for
  seeded/pre-HR rows); on update, omitting it keeps the stored date. `jobTitleId`/`contractTypeId`
  are ids from the `employee-job-titles`/`employee-contract-types` catalogs, must exist and be
  active, and the response adds `jobTitleNameAr`/`contractTypeNameAr` (the legacy free-text
  `jobTitleAr` column was dropped in plan phase 6). `nationalId` is normalized to 5–30 Latin digits (Arabic-Indic/Persian digits are
  converted, spaces and dashes dropped) and is unique through `UX_EMPLOYEES_NATIONAL_ID`.
- `DELETE /api/employees/{id}` — deactivate; `POST /api/employees/{id}/activate` — reactivate.
- `GET /api/employees/{id}/transfers` — the append-only department history, newest effective date
  first; the first line has `fromDepartmentId: null` and records the appointment. 404 for an
  unknown employee.
- `POST /api/employees/{id}/transfer` — body `{ departmentId, effectiveDate, reason? }`; moves the
  employee and appends one history line in the same transaction (`reason` ≤ 500). The current
  department answers `Identity.EmployeeTransferSameDepartment` (409); a future date or one before
  the hire date answers `Identity.EmployeeTransferDateInvalid`. `PUT /api/employees/{id}` also
  appends a line whenever the department changes, so no transfer is ever silent.
- `GET /api/employees/{id}/leaves?year=` — the employee's leaves, newest start first (optional
  calendar-year filter in the institution timezone); each row carries `leaveTypeNameAr` and `isPaid`.
- `POST /api/employees/{id}/leaves` — body `{ leaveTypeId, startDate, endDate, note? }`;
  `leaveTypeId` comes from the `leave-types` catalog. Days are inclusive of both dates, the leave
  must stay inside one calendar year, and it may not overlap another leave of the same employee
  (`Identity.LeaveDateRangeInvalid`, `Identity.LeaveOverlaps` 409). Paid days may not push the year
  past the entitlement (`Identity.PaidLeaveExceeded` 409).
- `GET /api/employees/{id}/leaves/summary?year=` — `{ year, entitledDays, usedPaidDays,
  remainingPaidDays, unpaidDays, leaves[] }`; `year` defaults to the current year in
  `defaultTimezone`; the entitlement is `paidLeaveOverride ?? institution default ?? 15`.
- `GET /api/employees/leaves?page&pageSize&year&departmentId&includeSubDepartments&leaveTypeId&isPaid&search&sortBy&sortDescending`
  — the institution-wide grid behind `/leaves`: every employee's leaves, newest start first, each
  row carrying `employeeNameAr`, `employeeNumber`, `departmentId`/`departmentNameAr`,
  `leaveTypeNameAr` and `isPaid` so no per-row request is needed. `year` keeps the leaves whose
  start date falls inside that calendar year, `includeSubDepartments` defaults to true, and
  `search` covers the Arabic name, the employee number and the note. `sortBy` accepts `startDate`
  (default), `days` and `createdAt`. `EMPLOYEE_VIEW` only — the page is read-only.
- `DELETE /api/employees/{id}/leaves/{leaveId}` — deletes one leave of that employee (404 otherwise).
- `PUT /api/employees/{id}` accepts `paidLeaveOverride?` (≥ 15, `null` clears it, 400
  `Identity.PaidLeaveBelowMinimum`). `PUT /api/institution-settings` carries
  `defaultAnnualPaidLeaveDays` (15–365, default 15, `Identity.PaidLeaveMinimumInvalid` below 15).
  The SPA exposes the institution default in `/institution-settings` and the ledger in the employee
  details dialog; the per-employee override is API-only for now.

Error codes: `Identity.EmployeeNameEmpty`, `Identity.EmployeeDepartmentEmpty`,
`Identity.EmployeeEmailInvalid`, `Identity.EmployeeHireDateInvalid`,
`Identity.EmployeeNationalIdInvalid`, `Identity.EmployeeNationalIdTaken`,
`Identity.EmployeeJobTitleInvalid`, `Identity.EmployeeContractTypeInvalid`,
`Identity.EmployeeTransferSameDepartment`, `Identity.EmployeeTransferDateInvalid`,
`Identity.EmployeeTransferReasonTooLong`, `Identity.EmployeeNotFound`, `Identity.LeaveTypeInvalid`,
`Identity.LeaveDateRangeInvalid`, `Identity.LeaveOverlaps`, `Identity.LeaveNoteTooLong`,
`Identity.LeaveNotFound`, `Identity.PaidLeaveExceeded`, `Identity.PaidLeaveBelowMinimum`,
`Identity.PaidLeaveMinimumInvalid`, `Department.NotFound` — all mapped in
`shared/api/errorMessages.ts`.

### External organizations — `/api/external-organizations`

Paged list (`page`, `pageSize`, `search`, `?includeInactive=`), get — `DOCUMENT_VIEW`;
`POST`, `PUT /{id}`, `DELETE /{id}` (deactivate), `POST /{id}/activate` — `DOCUMENT_EDIT`.

The list accepts no sort parameters, so the SPA grid keeps the server's code ordering and its
headers are not sortable. The code is immutable after creation; `organizationTypeId` uses the
`organization-types` lookup (Government 1 / Private 2 / International 3 / Individual 4). A duplicate
code answers `Correspondence.ExternalOrgCodeAlreadyExists` (Arabic
«توجد جهة خارجية أخرى بنفس الرمز.») and the create dialog stays open. Deactivation is soft: the row
remains in the catalog (visible with `includeInactive`) but leaves the active-only participant
picker in `features/document-manage`. The UI is the `/documents?tab=organizations` tab
(`features/external-organization-manage` + `widgets/external-organizations-table`); there is no
dedicated route or sidebar entry.

### Dynamic document fields — implemented in the SPA (`/document-schemas`, create dialog, «الحقول» tab)

> **Department record forms.** Every schema route above (`fields`, `schema-versions`, `schema`)
> takes an optional `?departmentId=` (and `POST …/fields` an optional `departmentId` in the body):
> it selects that department's **record form** for the type instead of the creation form. Versions,
> drafts and publishing are per form; publishing a department form never retires the creation form.
> See «Department records» below.

Administrators define extra fields per document type and publish them in immutable schema versions
(draft → published → retired). A document is pinned to the version published when it was created
and never moves to a newer one; its values are editable only while it is a draft.

> **Layout export/import (SPA-only, no endpoint).** «تصدير JSON» writes the selected version as a
> portable `diwan.document-schema` v1 file (keys, data types and every setting — never field ids or
> document values). «استيراد JSON» replays such a file into the draft of **another** record type or
> form through the existing writes: an existing key is reused, a missing identity is created with
> `POST /document-types/{id}/fields`, then the settings are added or replaced in the draft. A key
> already defined with a different data type is skipped. Code: `features/document-schema-manage`
> (`model/transfer.ts`, `api/schemaTransfer.ts`, `ui/SchemaTransfer.tsx`).

Schema administration — `LOOKUP_MANAGE`:
- `GET`/`POST /api/document-types/{documentTypeId}/fields` — list / define a field
  (`key` lowercase letters, digits, `_`; `dataType` integer 1 Text, 2 LongText, 3 Number, 4 Date,
  5 Boolean, 6 Select — immutable).
- `GET`/`POST /api/document-types/{documentTypeId}/schema-versions` — history (newest first) /
  start the single draft (copied from the published version).
- `GET /api/schema-versions/{id}`, `DELETE /api/schema-versions/{id}` (draft only).
- `POST /api/schema-versions/{id}/fields` (`documentFieldId`, `settings`),
  `PUT`/`DELETE /api/schema-versions/{id}/fields/{documentFieldId}` — edit the draft.
- `POST /api/schema-versions/{id}/publish` — freezes the draft and retires the previous version.

Settings: `labelAr`, `isRequired`, `displayOrder`, `regexPattern` + `regexErrorMessageAr`
(text), `minNumber`/`maxNumber` (number), `maxLength` (text), `options[{key,labelAr}]` (select).

Document side:
- `GET /api/document-types/{documentTypeId}/schema` — `DOCUMENT_VIEW`; the published schema that
  renders the create form (empty when the type has none).
- `GET /api/documents/{id}/fields` — `DOCUMENT_VIEW` + `VIEW` access; the pinned schema with the stored values.
- `PUT /api/documents/{id}/fields` — `DOCUMENT_EDIT` + `DOWNLOAD` access; replaces a draft's values
  (`values[{fieldKey,value}]`, value as text: numbers invariant, dates ISO 8601, booleans
  `true`/`false`, selects the option key; blank clears).
- `POST /api/documents` and `POST /api/documents/drafts` accept optional `fieldValues` (same shape).
- Registering (or `POST /api/documents`) with a required field missing answers
  `DocumentFields.ValueRequired` before any number is consumed.

Error codes:
`DocumentFields.*` — see `InstitutionalDiwan.Domain/Errors/DomainErrors.cs`; all 65 have Arabic entries in
`shared/api/errorMessages.ts`. Error bodies carry no structured field key, so the SPA validates values locally
first. Registry filtering: `GET /api/documents?documentTypeId=N&fieldFilters=key:op:value` (repeat up to 5, AND; requires `documentTypeId`). Operators: text/long text `eq`, `contains`; number and date `eq`, `gt`, `gte`, `lt`, `lte` (dates compare by calendar day, UTC); boolean and select `eq`. Documents without a value for the field never match. Errors: `DocumentFields.FilterRequiresDocumentType`, `FilterMalformed`, `FilterFieldNotFound`, `FilterOperatorNotSupported`, `FilterValueInvalid`, `TooManyFilters` (all with Arabic entries). The SPA keeps the filters in the repeated `f` URL parameter on `/documents`. The department register does not accept them yet.

**Field behavior** (`settings.behavior`, `DocumentFieldBehavior`, stored as JSON on the schema-version field): `defaultValue` (`@today` on dates), `isReadOnly` (needs a default; the server writes it and answers `DocumentFields.FieldReadOnly` for another value), `isFilterable`, `showInTable`, `placeholderAr`, `helpTextAr`, `minLength`, `minDate`/`maxDate` (ISO or `@today`), `visibleWhenFieldKey`/`visibleWhenValue` (boolean, select or multi-select controller; a hidden field is neither required nor stored), `isHalfWidth`, `sectionTitleAr`, `optionSource` (0 static, 1 departments, 2 external organizations, 3 lookup with `lookupCatalog`; the schema reads return the resolved `options`, inactive entries flagged `isActive: false`). Data type 7 `MultiSelect` exchanges option keys joined by commas; its `eq` filter means "among the choices". `fieldFilters` also works on `GET /api/departments/{id}/documents` and `GET /api/archive/documents`. With `documentTypeId`, `GET /api/documents` accepts `sortBy=field:<key>` (text, number, date, boolean) and returns `fieldValues` for the columns marked `showInTable`.

### Archiving (Module 07) — implemented in the SPA (`/archive`, document details)

- `POST /api/documents/{id}/archive` — `DOCUMENT_ARCHIVE` + `MANAGE` access. Body `archiveLocationId`
  (from `/api/lookups/archive-locations`), optional `reason` (max 500). Only `REGISTERED` documents.
- `POST /api/documents/{id}/unarchive` — `DOCUMENT_ARCHIVE` + `MANAGE` access. Body `reason` (required, max 500).
- `GET /api/documents/{id}/archive-events` — `DOCUMENT_VIEW` + `VIEW` access; newest first.
- `GET /api/archive/documents` — `DOCUMENT_VIEW`; paged; `search`, `sortBy` (`archivedAt`, `title`,
  `officialNumber`), `sortDescending`, `owningDepartmentId`, `documentTypeId`, `directionId`,
  `archiveLocationId`, `archivedFromUtc`, `archivedToUtc`. Rows are `{ document, archivedAt,
  archivedByUserId, archiveLocationId }`. Results and counters include only documents the caller may view.
- `GET`/`POST /api/saved-searches`, `PUT`/`DELETE /api/saved-searches/{id}` — `DOCUMENT_VIEW`, owner
  only (another user's search answers 404). Body `name` (max 150), `criteriaJson` (a JSON object string
  with the search parameters above, max 4000), `isDefault`. The server stores the criteria but does not
  run them: read them back and call the archive search. Limit 50 per user, one default.

**Archive diwan (route to the archive).** When `archiveDiwanDepartmentId` is set in the institution
settings, archiving moves to that department and the rules above change:

- A document is sent for archiving in a movement of type `5` («للحفظ»), opened with
  `POST /api/movements` or set on a hop with `redirect`'s `movementTypeId`. A hop that is not the last
  one goes to the creating department or to the Central Diwan: 409 `Archiving.ArchiveRouteViaOwningDepartment`.
  The last hop, to the archive diwan, is sent by the creating department, or by the Central Diwan once
  the movement has already visited the creating department: 409 `Archiving.OnlyOwningDepartmentSendsToArchive`.
  The archive diwan receives
  no other movement type: 409 `Archiving.ArchiveDiwanAcceptsArchiveMovementsOnly`. Type `5` with no
  archive diwan: 409 `Archiving.ArchiveDiwanNotConfigured`.
- `archive` needs the document received at the archive diwan (409 `Archiving.DocumentNotAtArchiveDiwan`)
  and a caller whose scope covers it (403 `Archiving.OnlyArchiveDiwanCanArchive`); `MANAGE` access and
  the owning-department rule do not apply. It closes the movement that brought the document, so an
  `IN_MOVEMENT` document held there can be archived directly.
- `unarchive` of a document the archive diwan holds belongs to the archive diwan (same 403); documents
  archived where they were created keep the owning-department rule. The same reason revokes an in-force
  decision whose effect is send-to-archive.
- The archive diwan may view and download what it holds, also after the movement is closed.
- `GET /api/documents/{id}/details` adds `archiveDiwanDepartmentId` and `isHeldByArchiveDiwan`, which
  the details page uses to offer the two actions.

An archived document rejects participant, attachment, and number writes with 409
`Correspondence.DocumentArchived` until it is unarchived; reads, downloads, checksum verification, and
access grants still work. Any write that loses a concurrent race can now answer 409
`Common.ConcurrencyConflict`: reload and retry.

Error codes (Arabic entries exist in `shared/api/errorMessages.ts`):
`Archiving.*`, `Correspondence.OnlyRegisteredArchivable`, `Correspondence.DocumentArchived`,
`Common.ConcurrencyConflict`.

### Relations (Module 08)

- `GET /api/documents/{id}/relations` — `DOCUMENT_VIEW` + `VIEW` access. `{ items, hiddenRelationCount }`; each item
  has `direction` (`Outgoing`, `Incoming`, `Symmetric`), `type` (`isSymmetric`, `preventCycles`) and a
  `relatedDocument` summary. Links to documents the caller cannot view are only counted.
- `GET /api/documents/{id}/relations/graph?depth=` — same access; depth 1–3 (default 2), at most 100 documents,
  `{ rootDocumentId, nodes, edges, types, hiddenRelationCount, truncated }`. Never passes through a hidden document.
- `GET /api/documents/{id}/relations/events?page=&pageSize=` — paged history, newest first, including removed links.
- `POST /api/documents/{id}/relations` — `DOCUMENT_EDIT` + `DOWNLOAD` on this document and `VIEW` on the target. Body
  `targetDocumentId`, `relationTypeId` (from `/api/lookups/document-relation-types`: 1 reply to, 2 related, 3 supersedes,
  4 duplicate of), optional `notes` (max 500). The first document may not be archived; neither may be cancelled.
- `DELETE /api/documents/{id}/relations/{relationId}` — same permissions. JSON body `{ "reason": "..." }`
  (required, max 500). The removal stays in the history.

Error codes: `Relations.*` (`SelfRelation`, `RelationTypeNotFound`, `RelationTypeInactive`, `DuplicateRelation`,
`CycleDetected`, `DocumentCancelled`, `RelationNotFound`, `ReasonRequired`, `ReasonTooLong`, `NotesTooLong`,
`GraphDepthInvalid`), plus `Correspondence.DocumentArchived`. All twelve `Relations.*` codes have Arabic entries in `errorMessages.ts` (Module 08 section).

### Create and register a document (system number)

`POST /api/documents` body: `title`, `documentTypeId`, `departmentRegistryNumberText`, `departmentRegistryDate` (required,
written into the caller's department register; `409 Numbering.DepartmentRegistryNotConfigured` if none), optional `movement`
(`destinationDepartmentId`, `movementTypeId`, `instructions`) which opens and sends the movement at once. The central number is a
server-issued GUID (`officialNumberText`); no number or year is accepted. `POST /api/documents/{id}/register` takes the same
optional register line and movement.

### Lookups — `/api/lookups/{lookup}`

`GET` (list, `?includeInactive=`), `GET /{lookup}/{id}` — `DOCUMENT_VIEW`;
`POST`, `PUT /{lookup}/{id}`, `PATCH /{lookup}/{id}/deactivate`, `PATCH /{lookup}/{id}/activate` —
`PATCH /{lookup}/{id}/set-default`, `PATCH /{lookup}/{id}/clear-default` —
`LOOKUP_MANAGE`. Unknown slug → 404. Entries carry `isDefault` (at most one per catalog; the SPA preselects it in
create-form selects; an inactive entry cannot be default → `409 Lookup.DefaultMustBeActive`; deactivating clears it).

39 lookup slugs (`GET /api/lookups`; `file-storage-providers` and `notification-types` reject `POST` with `400 Lookup.CatalogReadOnly`):

`access-levels`, `archive-event-types`, `archive-locations`, `assignment-types`,
`audit-action-types`, `audit-entity-types`, `department-types`,
`employee-contract-types`, `employee-job-titles`,
`document-confidentiality-levels`, `document-directions`, `document-file-types`,
`document-number-event-types`, `document-number-scopes`, `document-number-statuses`,
`document-priority-levels`, `document-relation-types`, `document-status-types`, `document-types`,
`file-storage-providers`, `movement-event-types`, `movement-step-statuses`, `movement-statuses`,
`movement-types`, `notification-channels`, `notification-outbox-statuses`,
`notification-priorities`, `notification-types`, `numbering-modes`, `numbering-reset-policies`,
`organization-types`, `document-person-roles`, `genders`, `nationalities`, `participant-roles`, `participant-target-types`, `relation-action-types`,
`storage-provider-types`, `user-scope-types`.

## Error Shape (RFC 7807)

Every failure returns `{ type, title, status, detail }` where `title` is the domain error code
(e.g. `Numbering.OfficialNumberTaken`, `Department.CyclicHierarchy`, `Audit.NothingToCheckpoint`)
and `detail` is the human message. `shared/api/httpClient.ts` normalizes this into an
`ApiError` exposing `.code` (= `title`), `.detail`, and `.status`.

**The UI is Arabic-only:** the server's `detail` is English, so surfaces render
`toArabicErrorMessage(error)` from `shared/api/errorMessages.ts`, which maps the domain code to an
Arabic message (full Identity set today) with Arabic HTTP-status fallbacks. Extend the catalog per
module as slices land; never render the raw `detail` to the user.

Branch UI on `.code`, never on HTTP status alone. Exception: audit integrity **command** returns
**200** with `isValid: false` — treat as a successful RPC whose payload reports failure.

## Notifications (Module 10) — `/api/notifications` and `/hubs/notifications` (implemented in the SPA: bell, `/notifications`, `features/notification-live`)

Every route only needs a valid token (no permission code) and is scoped to the caller. Another user's
row answers **404** `Notifications.RecipientNotFound`, exactly like a missing one.

| Method | Route | Notes |
| --- | --- | --- |
| `GET` | `/api/notifications` | Query `unreadOnly`, `typeId`, `search` (Arabic title/body), `sortBy` (`deliveredAt` default, `priority`, `type`, `isRead`), `sortDescending` (default `false`; with no `sortBy` the order is always newest first), `page`, `pageSize` (≤100). Paged `{ items, page, pageSize, totalCount, … }`, dismissed rows hidden. Item: `recipientId, notificationId, typeId, titleAr, bodyAr, priorityId, relatedDocumentId, relatedMovementId, actionUrl, isRead, readAt, createdAt`. |
| `GET` | `/api/notifications/unread-count` | `{ count, byType: [{ typeId, count }] }` (types with none omitted). Not recorded in the audit trail, so it is safe to poll. |
| `POST` | `/api/notifications/{recipientId}/read` | Idempotent. Use `recipientId`, not `notificationId`. |
| `POST` | `/api/notifications/read-all` | `{ count }` rows changed. |
| `POST` | `/api/notifications/{recipientId}/dismiss` | Idempotent; the row leaves the list and the count. |

`actionUrl` is a relative app path (`/documents/{id}`), validated on the server (starts with one `/`, no scheme or host).

Notification types: 1 document created, 2 registered, 3 movement sent, 4 received, 5 completed, 6 archived,
7 rejected, 8 returned, 9 redirected, 10 closed, 11 movement cancelled. Priorities 1 normal, 2 high, 3 urgent. IN_APP only.

**Who is told:** a sent or redirected movement goes to its assignee, else to the users of the destination
department; every other movement event goes to the source department and the movement creator; registration and
archive go to the document creator. The actor is never notified, and a SECRET or TOP_SECRET document is only
announced to its creator and grant holders.

**Hub** `/hubs/notifications` (SignalR, JSON): connect with the token as the `access_token` query string (the Vite
proxy already forwards `/hubs`). The server pushes `notificationReceived` with
`{ recipientId, notificationId, typeId, titleAr, bodyAr, priorityId, actionUrl, createdAt }` to the user's sessions
and closes the connection when the token expires. The push is only an alert: the database is the source of truth, so
reload the inbox and the count on every alert and on every reconnect. Delivery goes through an outbox (about 5 s
latency, retried with backoff, dead-lettered after 5 failures).

## Not yet implemented on the backend (front end must not call)

| Module | What exists | What is missing |
| --- | --- | --- |
| CORS | — | Not configured (development will rely on the Vite proxy once it is added) |

## UI acceptance (minimum per interactive screen)

Every page/widget that loads server data must define:

1. **Loading** — skeleton or spinner in the content region (not a blank page).
2. **Empty** — Arabic-first empty copy + optional primary CTA when the list is empty by design.
3. **Error** — toast or inline alert showing `toArabicErrorMessage(error)` (never the raw English
   `detail`); retry when safe.
4. **Forbidden** — when the caller lacks the route permission, show a dedicated state (do not loop
   redirect forever).
5. **URL state** — filters, search, sorting, pagination, and tabs live in `useSearchParams`.
6. **Context menus** — every row, header, empty area, tree node, card, and shell region exposes its
   actions on right-click through `shared/ui/context-menu`; items are permission-filtered and the
   same actions open from the keyboard (`Shift+F10` / `ContextMenu`).
7. **Table contract** — all tables (paged endpoints and plain arrays alike) have filters, search,
   sorting, pagination, and a column chooser. Column visibility is saved per table per browser in
   `localStorage` under `diwan.table.<tableId>.columns.v1`, with reset-to-default; it is never sent
   to the server or put in the URL.
8. **Visualization** — Mermaid source renders through the lazy-loaded `shared/ui/mermaid-view`
   (strict security, token-derived `themeVariables`, Arabic-first error state). Hierarchy trees are
   built from API data (`GET /api/departments/tree`; the department's employees are listed in the
   detail dialog via `GET /api/employees?departmentId=&includeSubDepartments=`, while employee
   *nodes* inside the tree remain pending) with the pure
   builder in `entities/department/model/toMermaid.ts` (`flowchart TD`). Flowchart nodes are
   activatable and open the same detail dialog (the builder returns the node-id → department-id
   map; activation goes through `onNodeClick`, never Mermaid `click` directives, which strict
   security strips). The
   `widgets/department-hierarchy-tree` slice owns the tree / Mermaid / table switcher today; the
   cross-module `widgets/visualization-panel` remains planned.
   Invalid Mermaid shows an Arabic-first error state with the parser message.
9. **Arabic/RTL and theme** — every screen is built for Arabic `dir="rtl"` first and verified in
   LTR as well, and in both light and dark themes. Colors come only from
   `src/app/styles/tokens.css`; the user's light/dark/system choice persists in `diwan.theme`.
   Directional icons mirror in RTL; codes, numbers, hashes, and ISO dates stay `dir="ltr"`.

See [`README.md`](README.md) “UI / design contract” and [`src/app/styles/README.md`](src/app/styles/README.md).

## Recommended build order (first vertical slices)

1. `shared/` (`api`, `config/permissions`, `types`, `ui/context-menu`, `ui/data-table`,
   `ui/mermaid-view`, `lib/columnPreferences`) + `vite` proxy + Tailwind entry — ✅ done
2. `features/auth` + `entities/user` + `app/router` + `pages/login` — ✅ done
3. `widgets/app-shell` + `pages/dashboard` — ✅ done (Phase 1)
4. `entities/{department,role,employee,lookup}` + user admin reads — ✅ done (Phase 2)
5. Module 02 admin pages/features: users ✅ (Phase 3) → roles ✅ (Phase 4) → employees ✅ (Phase 5)
   → change-password ✅ (Phase 6) — Identity admin front end complete
6. Module 01 Phase 1: department hierarchy read-only (tree / Mermaid / table) — ✅ done
   (`shared/ui/mermaid-view`, `entities/department` `toMermaid`, `widgets/department-hierarchy-tree`,
   `pages/departments`), plus the detail dialog's employee roster
   (`GET /api/employees?departmentId=&includeSubDepartments=`); write actions and employee nodes
   inside the tree pending
7. `entities/document` — ✅ done (Phase 1); `pages/documents` registry + `document-create` — ✅ done
   (Phase 2; the dialog also takes an optional recipient — external organization, internal department,
   or person — posted as a primary RECEIVER participant right after creation); `features/document-manage` + `pages/documents` details (participants, status history,
   timeline, draft-edit/register/participant/cancel) — ✅ done (Phase 3); `features/document-access-grant`
   + the `grants` tab — ✅ done (Phase 4); `entities/numbering-registry` + `features/numbering-manage`
   + `pages/numbering` + the document numbers tab — ✅ done (Phase 5); `entities/movement` +
   `features/movement-routing` + `widgets/movement-inbox` + `pages/movements` + the document movements
   tab — ✅ done (Phase 6); Module 06 attachments — ✅ done (`entities/document-file` +
   `features/attachment-upload` + `widgets/document-attachments-panel` + the `files` tab, Phases 0–5)
8. `features/external-organization-manage` + `widgets/external-organizations-table` + the
   `/documents?tab=organizations` tab (Module 03 Phase 7) — ✅ done
9. `entities/audit-log` + `features/audit-manage` + `widgets/audit-log-table` + `pages/audit`
   (search + integrity; respect self-audit side effect) — ✅ done (Module 09)
10. `widgets/visualization-panel` (cross-module Mermaid/chart switcher) + department/employee tree extras
11. Module 04 Numbering: pure template/scope model + status/event constants ✅ (Phase 1); `/numbering`
    tabs, URL-backed filters, duplicate-scope warnings, template preview/validation ✅ (Phase 2);
    department register book on the shared grid ✅ (Phase 3); document numbers grid + constants ✅
    (Phase 4); manager and read-only verification + registry inactive-department fix ✅ (Phase 5)

## Mandatory Documentation Rule (`AGENTS.md`)

Whenever you add, rename, delete, or modify files in any folder, you MUST update that folder's
`README.md` (`Contents`, `Implementation status`, and `Change Log` tables) in the same turn.
