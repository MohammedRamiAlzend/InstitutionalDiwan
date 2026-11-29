# Institutional Diwan — نظام الديوان المؤسساتي الموحد

> **Status:** Backend implemented for Modules 01–07 and 09 plus reference catalogs; `dotnet build`
> succeeds and 637 tests pass. Frontend Module 01 Organization includes department management,
> tree/Mermaid/chart/grid views, lazy employee branches, paged rosters, and `/institution-settings`.
> Module 02 Identity has auth and administration screens with live-server-enforced session/forced
> password-change rules. Module 03 Correspondence is complete (Phases 0–8: document reads and Arabic
> errors, `/documents` registry and creation, details/lifecycle, access grants, numbering surfaces,
> the `/movements` inbox/outbox, the external-correspondent tab, and a role-matrix pass). Module 04
> Numbering is complete (Phases 1–5: template model, `/numbering` tabs with URL-backed filters and
> duplicate-scope warnings, shared-grid department register and document numbers, template
> preview/lock, and manager plus read-only verification). Module 09 Audit has `/audit` logs and
> integrity reports, and Module 05 Movements has its inbox/outbox page. Module 06 Attachments is
> complete in the front end (Phases 0–5: the document `files` tab with list, download, atomic upload
> with pre-flight limits and local SHA-256, new versions, archive, checksum verification, and
> manager-only Word/Excel editing through OnlyOffice where each save creates a new version, plus the
> three-role matrix and the minimum-access-level sample). `npm run build` and `npm run lint` pass,
> and the SPA was exercised against the live API
> throughout (login, session invalidation, departments, settings, documents, movements, numbering,
> audit, attachments).

The unified institutional correspondence system: a clean-architecture ASP.NET Core 11 API that
registers documents, allocates official numbers, routes them between departments, and keeps an
auditable trail — with an Arabic-first React 19 front end developed separately on top.

## Repository layout

| Folder | Layer | Responsibility |
| --- | --- | --- |
| `InstitutionalDiwan.Domain/` | Domain | Entities, value objects, domain errors, domain events, repository contracts. No external packages. |
| `InstitutionalDiwan.Application/` | Application | CQRS commands/queries, validators, pipeline behaviors, abstractions. No EF Core, no ASP.NET. |
| `InstitutionalDiwan.Infrastructure/` | Infrastructure | EF Core persistence and migrations, JWT auth, authorization evaluators, seeding, storage, outbox, background jobs, clock. |
| `InstitutionalDiwan.Server/` | Server | ASP.NET Core presentation — controllers, HTTP contracts, middleware, DI/OpenAPI extensions. |
| `InstitutionalDiwan.Tests/` | Tests | xUnit unit and integration tests for every layer. |
| `institutionaldiwan.front/` | Front end | Standalone React 19 + TypeScript + Vite SPA on Feature-Sliced Design; not part of the solution. |
| `plans/` | Docs | Implementation plans that are not yet executed. |

Dependency direction is one-way: **Domain → nothing**, **Application → Domain**,
**Infrastructure → Domain + Application**, **Server → Application + Infrastructure**.

Every layer has a `README.md` that lists the files it contains, the conventions that apply there,
and a change log. `AGENT.md` prescribes that structure for *every* folder that holds code; the
Server's `Controllers/`, `Contracts/`, `Middleware/`, and `Extensions/`, the Application's
`Features/` slices, and every front-end slice already follow it. The Domain and Infrastructure
layers are currently documented folder-by-folder inside their layer-level `README.md` rather than
in a `README.md` per subfolder — see the "Known gap" note below.

## Prerequisites

| Tool | Version | Needed for |
| --- | --- | --- |
| 2026-11-09 | Claude | Documents no longer have a title or summary in the interface: the system names each one from its type and department register number. |
| 2026-11-09 | Claude | People named on documents (plan `plans/document-persons.md`): a shared persons register with a lookup of roles, names captured when a document is created, and a person screen showing their documents, where each one is now, and a merged timeline, behind `PERSON_VIEW` and `PERSON_MANAGE`. |
| .NET SDK | 11.0 (pinned in `global.json`) | Building and running the API and the tests |
| SQL Server | 2019+ / LocalDB | The `InstitutionalDiwan` database (`Server=.;Trusted_Connection=True`) |
| Node.js | 20+ (24 recommended) | The standalone front end and the `add-endpoint-docs.mjs` script; not needed to build or run the API |

## Working with the code

```bash
# Build the solution (the five .NET projects)
dotnet build InstitutionalDiwan.slnx
# or, on Windows
build.cmd

# Run the tests
dotnet test InstitutionalDiwan.slnx

# Run the API (migrates + seeds the database in Development)
dotnet run --project InstitutionalDiwan.Server
```

The API listens on `http://localhost:5028` and `https://localhost:7126`. In Development it
exposes the OpenAPI document and the Scalar API reference (`/scalar/v1`); every route is
documented with a summary, a description, and a concrete example for each parameter, and
`OpenApiDocumentationTests` fails the build if one is missing.

The database is migrated and seeded on startup in the Development environment. Seeded demo
accounts: `admin` / `12345678` (system scope) and `user` / `12345678` (department scope). `Seeding:Mode` in `appsettings.json` chooses the data: `Everything` (default, these demo accounts), `Standard` (three diwans, `superadmin` with all permissions and two Arabic-named accounts per diwan, password `12345678`) or `None` (reference data and `superadmin` only); see `InstitutionalDiwan.Infrastructure/Persistence/Seed/README.md`.

```bash
# Front end — standalone Vite project, not part of the solution
cd institutionaldiwan.front
npm install
npm run dev     # Vite dev server on http://localhost:5173 (proxies /api via DEV_PROXY_TARGET)
npm run build   # tsc -b && vite build
npm run lint
```

> The front end's architecture, implemented slices, 26 permissions, UI/design contract, and live
> endpoint catalog are documented in
> [`institutionaldiwan.front/README.md`](institutionaldiwan.front/README.md),
> [`AGENTS.md`](institutionaldiwan.front/AGENTS.md), and
> [`knowledge.md`](institutionaldiwan.front/knowledge.md) (current as of 2026-11-29). The API is an
> external service from that project's point of view.

## Module status

| Module | Slice | Backend state | Frontend state |
| --- | --- | --- | --- |
| 01 — Organization | Departments, institution settings, reference catalogs | Implemented, including configured central-hub protection and inactive-parent activation guard. | Department management, tree/Mermaid/chart/grid, lazy employee branches, paged rosters/details/menus, and institution settings implemented and verified. Reference-catalog administration (`/lookups`: picker, client-mode grid, add/relabel/activate/deactivate) is implemented (plan `plans/module-01-lookups-frontend.md`). |
| 02 — Identity | Auth, users, roles, permissions, employees, access grants, department scope | Implemented, including live session-stamp validation, inactive-role guards, and server-enforced forced password change. | Auth and users/roles/employees administration implemented and verified, including temporal department assignments and permission-scoped pickers. The document access-grant UI is implemented with Module 03 Phase 4. |
| 03 — Correspondence | Documents (create/draft/update/register/participants/cancel/details/timeline), external organizations, access grants | Implemented. | Phases 0–8 done and browser-verified: picker access, document reads, Arabic errors, the `/documents` registry with document/draft creation, the details page (participants, status history, timeline, draft-edit/register/add-participant/cancel), the `grants` tab, the numbers tab (issue/cancel/replace/department registration/history), the `/movements` inbox/outbox page with the nine routing commands, the external-correspondent admin tab, and a role-matrix pass. The attachments (`files`) tab inside `/documents/:id` is implemented under Module 06 (see that row). |
| 04 — Numbering | Registries, central official numbers, department register books | Implemented. | Phases 1–5 done and browser-verified: template preview/validation constants, `/numbering` tabs (`?tab`) with URL-backed status/policy/scope filters and duplicate-scope warnings, the shared-grid department register book that keeps inactive departments and their history, the document numbers grid, and manager plus read-only (403) verification. |
| 05 — Movements | Routing workflow and department inbox/outbox | Implemented. | Implemented and verified with Module 03 Phase 6: `/movements` inbox/outbox plus the document-details movements tab with the nine routing commands. |
| 06 — Attachments | Metadata, versions, upload/download, checksum verification, OnlyOffice editing | Implemented. | Phases 0–5 done and browser-verified: the `files` tab on `/documents/:id` lists every file with its current version, size, original name and checksum (client-side search, filters, sorting, column chooser, both empty states), downloads current and replaced versions under their original Arabic names, uploads a new file atomically with pre-flight extension/size/empty checks and a local SHA-256, uploads a new version, archives, verifies the stored checksum against a recomputed one, and lets managers edit supported Word/Excel files through OnlyOffice. Each accepted editor save is stored as a new immutable version; write actions remain gated by `DOCUMENT_EDIT` and per-document access server-side. |
| 07 — Archiving | Archive and unarchive with a recorded location, archive history, access-filtered search, personal saved searches, and archived documents frozen against changes | Implemented and verified against the live API. Retention periods are out of scope. | `/archive` search grid with filters and personal saved searches, archive/unarchive actions and a history tab on `/documents/:id`; build and lint pass, verified against the live API. |
| 08 — Relations | Link a document to another (reply to, related, supersedes, duplicate of), the links of a document, a relations graph that never passes through documents the caller cannot view, and a permanent link history | Implemented in the backend (cycle and duplicate checks, access rules, audit). Accepted as verified by the project owner (2026-11-03). | Implemented: the «الروابط» tab on `/documents/:id` (grid, Mermaid/tree graph, history, add/remove); build and lint pass; accepted as verified by the project owner (2026-11-03). |
| 09 — Audit | Entity/action audit chain, search, checkpoints, integrity reports, scheduled maintenance | Implemented. | Implemented and verified: `/audit` logs and integrity reports behind `AUDIT_VIEW`, checkpoint/integrity actions behind `AUDIT_MANAGE`. |
| 10 — Notifications | In-app notifications: movement and document events announced to the right department users, a personal inbox (list, unread count, read, read-all, dismiss), a SignalR alert hub and an outbox with retry, dead letters and retention | Implemented in the backend (plan `plans/module-10-notifications-backend.md`): verified against the live API (REST, hub push, ownership 404, outbox SENT). IN_APP only; EMAIL/SMS are out of scope. | Implemented (plan `plans/module-10-notifications-frontend.md`): the header bell with an unread badge and live-connection line, the `/notifications` inbox grid (server search, sort, paging, unread/type filters), and a lazy-loaded SignalR client with reconnect and de-duplicated toasts. `npm run build` and `npm run lint` pass; exercised against the live API. |
| 11 — Drive | Personal «ملفاتي» + freely created shared spaces, folders/files, hierarchical Viewer/Editor/Manager permissions (user/department grants, break-inheritance, no external links), unlimited immutable versions, creating empty Word/Excel/text/Markdown files, in-site Word/Excel editing via self-hosted OnlyOffice (every save a new version), in-app `.txt`/`.md` editing (every save a new version), in-app PNG/JPEG image editing (rotate/flip/crop, every save a new version), approval-gated deletion (owner's department head; ADMIN fallback; applies even to personal files), 30-day trash, per-space quotas (5 GB default / 200 MB max file), HTTP-Range video, and SeaweedFS object storage via the S3 API with presigned direct browser uploads. Independent of document archiving (Module 07) | Implemented in the backend (plan `plans/module-11-drive-backend.md`, Phases 0–5) and front end (plan `plans/module-11-drive-frontend.md`, Phases 0–6): metadata, upload/preview, sharing, deletion/trash, settings, and lazy OnlyOffice editor. `dotnet build`/tests remain green; live binary/editor verification awaits SeaweedFS and OnlyOffice deployment settings. |
| — Department records | Each department's own record on its visits of a document: a record form per (document type, department), opened at receipt with its required fields, editable while the document stays, locked when it leaves, corrected only by an administrator with a reason; closing (archive, unarchive, cancel) limited to the creating department | Implemented (plan `plans/department-records.md`): `dotnet test` passes (906 tests). | Implemented: department form selector in `/document-schemas`, the record form in the receive dialog, and the «سجل الديوان» tab on `/documents/:id`; `npm run build` and `npm run lint` pass. Not yet exercised against the live API. |
| — Case decisions | Administrator-managed decision types and one in-force decision per document, with a suggested next step (referral, send for archive, or archive). An appeal on an issued appealable decision, and its outcome. Joining two files is a later slice | Implemented for slices A, B and C (plan `plans/case-decisions.md`): archive-diwan route, decision types, issue/attach/cancel, suggested next action, reopening revoking a send-to-archive decision, and recording an appeal and its outcome. `dotnet test` passes (946 tests). Issuing a join decision is refused. Slices A and B are committed in `f54c903`. | `/decisions` (register, and types for `LOOKUP_MANAGE`) and a «القرار» tab on `/documents/:id` when the document type has an active decision type, including appeal and outcome dialogs. `npm run build` and `npm run lint` pass. In the browser, an appeal on «الظن» `C-VERIFY-1` was recorded and accepted, which revoked the decision and brought the issue button back. |

“Implemented and verified” means the code is present and was exercised against the live API;
`dotnet test` (743 tests), `npm run build`, and `npm run lint` pass. Module 01 settings loads the
existing singleton: read errors, including missing settings, show Arabic feedback and retry rather
than creating or overwriting a record. Frontend Modules 03, 04, 06, and 09 are implemented and
browser-verified; Module 07 is implemented (build and lint pass, verified against the live API); Module 08 is implemented in the backend and the front end (accepted as verified by the project owner); Module 10 is implemented in the backend (in-app notifications, SignalR hub, outbox, inbox search/sort and per-type unread counts) and in the front end.

## Conventions

- **Code and docs change together.** When a folder's contents change, that folder's `README.md`
  is updated in the same turn — `Contents`, `Implementation status`, and a `Change Log` row. See
  [`AGENT.md`](AGENT.md) for the exact required structure; it is the contract for every agent and
  contributor working here.
- **Namespaces** are `InstitutionalDiwan.*`. The legacy `NewDiwan.*` names are being phased out —
  do not introduce new ones.
- **Permissions** have a single source of truth in
  `InstitutionalDiwan.Domain/Common/Permissions.cs`; the seeded catalog, the JWT claims, and the
  ASP.NET Core policies must all use the identical strings.
- **Errors** are RFC 7807 `ProblemDetails` whose `title` is the domain error code (for example
  `Numbering.OfficialNumberTaken`) and whose `detail` is the human-readable message.

## Contents

| File | Purpose |
| --- | --- |
| `AGENT.md` | The repository rules every agent and contributor must follow, including the mandatory README structure. |
| `InstitutionalDiwan.slnx` | The solution file: the five .NET projects (the React front end is not part of it). |
| `global.json` | Pins the .NET SDK to 11.0.100, rolling forward to newer feature bands. |
| `build.cmd` | Windows convenience wrapper around `dotnet build`. |
| `start-drive-services.ps1` | PowerShell helper for Module 11: takes the SeaweedFS and OnlyOffice paths, checks every port first, reuses whatever already answers and starts only what is missing, so no port is taken by force and no second instance is spawned. |
| `add-endpoint-docs.mjs` | Node script that fills in the OpenAPI summary, description, and parameter examples of a new endpoint; idempotent, run it with Node. |
| `plans/` | Implementation plans that have not been executed yet. |
| `examples/` | Standalone explainers; `examples/workflow/` is an interactive HTML/CSS/JS page that walks a document through its whole lifecycle, and `examples/settings-package.sample.json` is the version-1 sample of the institution settings transfer package (plan `plans/institution-settings-transfer.md`). |
| `opencode.json` | OpenCode workspace configuration. |
| `.freebuff/` | Freebuff project identifier. |

## Known gap

`AGENT.md` requires a `README.md` in every folder that holds code. The following backend folders
have no `README.md` of their own yet — their content is documented in the enclosing layer's
`README.md` instead:

- `InstitutionalDiwan.Domain/` — `Common/`, `Entities/` (and its 10 module folders),
  `Errors/`, `Events/`, `Repositories/`, `ValueObjects/`
- `InstitutionalDiwan.Application/` — `Features/Correspondence/`, `Features/Identity/` (6 subfolders;
  `Login/` has its own README), `Features/Organization/` (2 subfolders)
- `InstitutionalDiwan.Infrastructure/` — `Persistence/Configurations/`
- `InstitutionalDiwan.Server/` — `Authorization/`, `Contracts/` (8 subfolders)
- `InstitutionalDiwan.Tests/` — `Application/`, `Authorization/`, `Persistence/`, `Seed/`,
  `Server/`, `Support/`

## Change Log

| Date | Author | Change |
| --- | --- | --- |
| 2026-11-29 | Buffy | Phase 3 of `plans/institution-settings-transfer.md`: added the initial-state guard (`InitialStateCatalog` classifying every `DbSet`, `InitialStateInspector`, `IInstallationStateReader` + its EF implementation) and the pure `SettingsImportPlanner` (natural-key matching, parents-first departments, `update`/`skip`, and the anchor/protected-department/system-role/superadmin/unknown-reference/temporary-password/UI-label/last-administrator guards). No endpoint or screen yet; the full suite passes 1376/1376 (74 new tests). |
| 2026-11-29 | Buffy | Phase 2 of `plans/institution-settings-transfer.md`: added the version-1 `SettingsPackage` contract and `SettingsPackageSerializer` (format/version, 5 MB, 20,000 rows, JSON depth limits), the `ExportSettingsPackageQuery` that reads settings + Drive defaults, all lookup catalogs, departments, employees, roles, accounts with temporal scopes and superadmin-only UI labels by natural key, and `GET /api/system-transfer/export` behind `SYSTEM_TRANSFER_MANAGE` with full OpenAPI documentation. The sample's reference ids are now pinned to the seeders in `SettingsPackageSampleTests`; the full suite passed 1276/1276 before the phase and the 33 tests in the export/OpenAPI scope pass after it. Import remains Phase 3–4. |
| 2026-11-29 | Buffy | Phases 0–1 of `plans/institution-settings-transfer.md`: added the version-1 sample package `examples/settings-package.sample.json` (guarded by `SettingsPackageSampleTests`), the `SYSTEM_TRANSFER_MANAGE` permission (26 codes, seeded to the catalog and to `SUPER_ADMIN` only, mirrored in `permissions.ts` and the docs), and the 21 `SystemTransfer.*` domain errors with their Arabic messages in `errors.ts`/`errorMessages.ts`. `dotnet build`/tests and front lint/build green; no endpoint or screen yet. |
| 2026-11-29 | Buffy | Added the plan `plans/institution-settings-transfer.md` (draft, awaiting approval; no code): exporting the institution's configuration as one versioned JSON package — settings (with Drive defaults), the 33 lookup catalogs, departments, employees, roles, users and their temporal department scopes — and importing it **only into an initial-state installation** (`Seeding:Mode=None`), matched by natural keys, previewed before applying, written in one transaction, guarded by a new `SYSTEM_TRANSFER_MANAGE` permission and a pristine-target check, and never carrying the logo, business content, dynamic field values or password hashes. |
| 2026-11-23 | Buffy | Added image editing to Module 11 Drive: opening a `.png`/`.jpg`/`.jpeg` in the preview mounts a canvas editor (rotate, flip, drag-crop, reset) that saves the re-encoded image as a new immutable version through the existing presigned initiate → PUT → complete flow; Viewers keep a read-only image and GIF/WebP/SVG stay preview-only. Front `lint`/`build` green. |
| 2026-11-23 | Buffy | Added in-app authoring to Module 11 Drive: `POST /api/drive/files` creates an empty Word/Excel/text/Markdown file (server-built template, version 1 committed), `PUT /api/drive/files/{id}/text` saves a `.txt`/`.md` document as a new immutable version (checksum-deduped), the browser gains «ملف جديد» plus an item-keyed text editor, and closing an edited Office document forces a save so its version still commits. `dotnet build`/`dotnet test` and front `lint`/`build` green. |
| 2026-11-22 | Buffy | Added `start-drive-services.ps1`, a PowerShell helper that brings up the two Drive dependencies: it accepts the SeaweedFS and OnlyOffice Document Server paths plus their ports (defaults match `Drive:SeaweedFs` and the Windows install), reuses an instance that already answers on the S3 port or `/healthcheck`, refuses to start when any needed port belongs to another process, starts SeaweedFS with the same arguments as `SeaweedFsHostedService` (detached, log in `%TEMP%\diwan-seaweedfs.log`), and starts `DsProxySvc`/`DsDocServiceSvc`/`DsConverterSvc` when OnlyOffice is down (elevated shell). It never prints a secret. |
| 2026-11-20 | Qoder | Closed Module 11 Drive in the backend (plan `plans/module-11-drive-backend.md`, Phases 0–5): a Google-Drive-like file module independent of archiving — personal/shared spaces, folders/files, hierarchical Viewer/Editor/Manager permissions with break-inheritance, unlimited immutable versions, OnlyOffice Word/Excel editing, approval-gated deletion (department head; ADMIN fallback), 30-day trash, per-space quotas, HTTP-Range video and SeaweedFS presigned uploads. Phase 5 added a full-lifecycle integration test, concurrent quota/version load tests and a security pass (14 new tests; `dotnet test` now 1264, `dotnet build` 0 errors), and fixed a real `DrivePurgeService` bug (tracked edit-session removal before version purge). Seeded a foundational `drive.*` UI-labels catalog (`drive.ts`, 56 keys) ahead of the separate front-end plan; front lint + build pass. Metadata routes live-verified on port 5028; file-binary and full editing routes await SeaweedFS keys + the OnlyOffice address/JWT secret (user-secrets). No secrets in code; no commits. |
| 2026-11-13 | Claude | Upgraded the backend to .NET 11: every project targets `net11.0`, the Microsoft packages are on 11.0.0 and `Scalar.AspNetCore` on 2.21.0. A new `global.json` pins SDK 11.0.100 (latest feature band). EF Core 11 sees no model change, so there is no new migration. All 1000 tests pass. |
| 2026-11-11 | Claude |  |
| 2026-11-11 | Claude | Implemented slice D of `plans/case-decisions.md`: issuing «التوحيد» links the file to a principal file with relation type «موحَّد مع» (id 5) in the same save. The joined file keeps its number, status and place. Canceling that decision removes the link. No new permission and no migration. |
| 2026-11-11 | Claude | Implemented slice C of `plans/case-decisions.md`: an appeal on an issued appealable decision, and an outcome that either makes the decision final or revokes it. `POST /api/decisions/{id}/appeals` and `PUT /api/decisions/{id}/appeals/{appealId}/outcome` use the existing `DECISION_MANAGE` permission. Migration `20261111110728_Add_Decision_Appeals`. 946 tests pass. Joining two files stays refused. |
| 2026-11-11 | Claude | Implemented slice B of `plans/case-decisions.md`: decision types, decisions and their suggested effect, `DECISION_MANAGE` (23 codes), and the `/decisions` page plus the document «القرار» tab. Migration `Add_Decisions` applied on startup. 940 tests pass; front build and lint pass. In the browser, a stay-of-proceedings decision was issued and then canceled. Issuing a unification decision is refused until slice D. |
| 2026-11-11 | Claude | Added `plans/case-decisions-progress.md`, which tracks what is done and what remains of `plans/case-decisions.md`. |
| 2026-11-11 | Claude | Implemented slice A of `plans/case-decisions.md`, the route to the archive diwan: an archive diwan in the institution settings, movement type 5 «للحفظ» that goes through the department that created the document, archiving and reopening at the archive diwan, and its reading access to what it holds. Migration `Add_Archive_Diwan`; 926 tests pass, front build and lint pass. Only the settings field was exercised against the live API. |
| 2026-11-11 | Claude | Added the plan `plans/case-decisions.md` (draft, awaiting approval; no code): a judge's decision on a file with administrator-defined decision types, the prosecution's appeal, joining two files, and an archive diwan reached only through the department that created the file. |
| 2026-11-10 | Claude | Added department records: per-department record forms, records opened at receipt and locked on exit, corrections with a reason, two new permissions (22), and closing limited to the creating department. |
| 2026-11-08 | Claude | Added the developer's error log: captured server and browser errors, grouped with status and notes, Excel export and manual purge, behind `SYSTEM_ERRORS_VIEW`. |
| 2026-11-08 | Claude | Dynamic field behavior (plan `plans/document-field-behavior.md`): default values, read-only fields enforced on the server, filterable fields and table columns, placeholder and help text, minimum length and date limits, conditional visibility, form layout, multi-select fields and options fed by departments, organizations or lookups; field filters on the archive and department queries. |
| 2026-11-04 | Claude | Fixed scrambled dates everywhere in the SPA: `formatDate` / `formatDateTime` used the `ar-SY` locale, whose output carries right-to-left marks and an Arabic comma, so in an RTL page the time jumped before the date and the year lost its slashes. They now read the numeric parts through `en-US`, assemble `2026/11/04` and `2026/11/04 09:12` (Damascus time, 24-hour) and wrap the result in a left-to-right isolate, so every call site renders correctly with or without `dir="ltr"`. Front build and lint pass. |
| 2026-11-04 | Claude | Fixed a returned or rejected movement showing in the sender's inbox as a locked «وثيقة مقيّدة» row: movement-based reading access (`DocumentAccessEvaluator` and the list predicate `DocumentViewAccessQuery`) now also covers the sending department of a step whose status is returned or rejected, matching what `ListInboxAsync` already shows; the receiving side loses access as before. Parity test and evaluator tests extended. 791 tests pass. |
| 2026-11-04 | Claude | Department register numbers can only be recorded for the caller's own primary department (new `IDepartmentScopeEvaluator.IsPrimaryDepartmentAsync`, error `Numbering.DepartmentRegistrationOwnDepartmentOnly`, 403, whatever the caller's scope), and `RecordDepartmentRegistrationCommand` / the request body take an optional `registryId` to choose one of the department's registers (`Numbering.RegistryNotFound`, `Numbering.DepartmentRegistryMismatch`); without it the best matching active register is used as before. `GET /api/auth/me` now also returns `primaryDepartmentId`. The numbers dialog fixes the department to the caller's own and offers a register select when the department has several; 789 tests pass, front build and lint pass. |
| 2026-11-04 | Claude | Standard-mode diwan accounts now get a new `DIWAN_OPERATOR` role (document view/create/edit plus `NUMBERING_VIEW` and `NUMBERING_MANAGE`) instead of `USER`: a department must write its own register number (numbers tab, `POST /api/document-numbers/department-registration`) before it can receive a document, and `USER` could neither see the tab nor register. `StandardAccountSeeder` also moves already-seeded accounts to the new role on the next startup (users must log in again for the new permissions). 785 tests pass. |
| 2026-11-04 | Claude | Added seeding modes: `Seeding:Mode` in appsettings picks `Everything` (the former demo data, default), `Standard` (three diwans — الديوان المركزي, ديوان الفرد, ديوان التحقيق — with a `superadmin` account holding all 17 permissions plus two accounts per diwan, all with password `12345678`) or `None` (reference data and only `superadmin`). New seeders `StandardDepartmentSeeder` (98), `SuperAdminSeeder` (305), `StandardAccountSeeder` (310); the demo seeders now run only in `Everything`. 783 tests pass. |
| 2026-11-04 | Claude | Implemented registry filtering by dynamic field values (plan `plans/document-registry-field-filters.md`): `fieldFilters` on `GET /api/documents`, six new `DocumentFields.Filter*` errors with Arabic messages, the «تصفية بالحقول» dialog and chips on `/documents`; 776 tests pass. |
| 2026-11-04 | Claude | Added the Module 01 lookups-administration front-end plan `plans/module-01-lookups-frontend.md` (draft, awaiting approval; no code, no backend change required). |
| 2026-11-04 | Claude | Added the Module 10 front-end plan `plans/module-10-notifications-frontend.md` (draft, awaiting approval; no code), including two small additive backend changes (inbox `search`/`sortBy`, unread count by type) scheduled before the front end. |
| 2026-11-04 | Claude | Added `examples/workflow/`, a standalone interactive page (HTML, CSS, JavaScript) explaining the document lifecycle and how the system works. No backend or front-end code changed. |
| 2026-11-03 | Claude | Implemented the Module 10 notifications backend per `plans/module-10-notifications-backend.md`: publisher called from the movement, registration and archive handlers in the same transaction, recipient directory with a confidentiality filter, inbox API (`/api/notifications`), SignalR hub `/hubs/notifications`, `OutboxProcessorJob` with exponential backoff and dead letters, retention job, additive migration `Add_Notifications_Constraints`, five new notification types (7–11), and 22 new tests (740 pass). Verified live: hub push, ownership 404, actor never notified, outbox SENT. |
| 2026-11-03 | Claude | Added the Module 10 backend plan `plans/module-10-notifications-backend.md` (draft, awaiting approval; no code). |
| 2026-11-03 | Claude | Dynamic document fields front end (plan `plans/document-dynamic-fields-frontend.md`, Phases 0-5): `/document-schemas`, dynamic inputs in document creation and the «الحقول» tab; build and lint pass and the flows were exercised against the live API. Registry filtering by field values stays deferred. |
| 2026-11-03 | Claude | Closed the dynamic document fields backend (all 11 migrations confirmed applied to the development database), accepted Module 08 as verified per the project owner, and added the front-end plan `plans/document-dynamic-fields-frontend.md`. |
| 2026-11-03 | Claude | Module 08 Relations front end (plan `plans/module-08-relations-frontend.md`): `entities/document-relation`, `features/document-relation-manage`, `widgets/document-relations-panel` and the «الروابط» tab. |
| 2026-11-03 | Claude | Module 08 Relations backend, Phases 0-5 (plan `plans/module-08-relations-backend.md`): link create/remove, list, graph and history endpoints under `/api/documents/{id}/relations`, the `Add_Relations_Constraints` migration and `DocumentRelationRepository`; `dotnet test` now 718. Front end not started; not yet exercised against the live API. |
| 2026-11-03 | Claude | Module 07 Archiving front end: `entities/archive`, `features/archive-manage`, `widgets/archive-search-table`, the `/archive` page, the archive/unarchive actions and «سجل الأرشفة» tab on document details, Arabic `Archiving.*` errors and the `archive` tutorial guide. `npm run build` and `npm run lint` pass; exercised against the live API (admin: archive, history tab, grid filter, saved-search create/default-apply/duplicate/delete, unarchive). Backend unchanged.
| 2026-11-03 | Claude | Module 07 Archiving backend, Phases 3-5: `DocumentArchiveController`, `SavedSearchesController` and the `DOCUMENT_ARCHIVE`-protected transitions; concurrency conflicts answer 409 for every endpoint. Verified against the live API on a scratch database, including parallel requests; `dotnet test` now 637. Front end not started. |
| 2026-11-03 | Claude | Module 07 Archiving backend, Phase 2 (Application): archive and unarchive commands, archive history and search queries, saved search use cases, and archived documents frozen in every remaining write path; `dotnet test` now 616. No endpoint yet. |
| 2026-11-03 | Claude | Module 07 Archiving backend, Phase 1 (Infrastructure): archive and saved-search repositories, access-filtered archive search, corrected archive audit rows and the additive `Add_Archiving_Constraints` migration (verified on a scratch SQL Server database, not yet applied to the development database); `dotnet test` now 562. No endpoint yet. |
| 2026-11-03 | Claude | Module 07 Archiving backend, Phase 0 (plan `plans/module-07-archiving-backend.md`): archive rules tightened in Domain, archived documents frozen for participants and number replacement, new `DOCUMENT_ARCHIVE` permission (17 codes, admin only), repository contracts added; `dotnet test` now 542. No endpoint, repository implementation or migration yet. |
| 2026-11-02 | Claude | Dynamic document fields, Phases 4-5: two more critical-case tests (`dotnet test` now 524) and the new endpoints documented in `institutionaldiwan.front/knowledge.md` as backend only. |
| 2026-11-02 | Claude | Dynamic document fields, Phase 3 (Server): `DocumentFieldsController` (schema administration, publish, published schema, document values), `fieldValues` on document creation, 3 tests added, `dotnet test` now 522. Front end not changed. |
| 2026-11-02 | Claude | Dynamic document fields, Phase 2 (Application): schema administration and document value use cases, create/register integration with schema pinning, schema audit rows; 11 tests added, `dotnet test` now 519. No HTTP endpoint or front-end change yet. |
| 2026-11-02 | Claude | Dynamic document fields, Phase 1 (Infrastructure): EF mapping, repositories and the additive `Add_Document_Dynamic_Fields` migration (not yet applied to a database); 6 persistence tests added, `dotnet test` now 508. No API or front-end change yet. |
| 2026-11-02 | Claude | Dynamic document fields (backend plan `plans/document-dynamic-fields-backend.md`), Phase 0: Domain entities, value objects, errors, event and repository contracts for per-document-type field schemas with versions; `Document` is pinned to its schema version at creation. 15 new tests; `dotnet test` now 502. No persistence, API or front-end change yet. |
| 2026-11-01 | agent | Front-end grid paging follow-up, no backend change: tables now default to 10 rows per page and the page size is a typed number field («صفوف في الصفحة») clamped to 1..100 — the ceiling `useTableState` shares with the API's `PageRequest.MaxPageSize` — instead of a fixed option list. Keystrokes stay local and commit to the URL on blur or `Enter`. `npm run lint` and `npm run build` pass. |
| 2026-11-01 | agent | Front-end motion follow-up, no backend change: popups now animate closed as well as open (dialog overlay/content, select, dropdown and context menus animate out through Radix's `data-state="closed"`, which `Presence` waits for), and the departments view body (شجرة / مخطط / إحصاء / جدول) fades up on every switch. Both stay covered by the shell's «حركات التنقل: متوقفة» setting. `npm run lint`, `npm run build`, `dotnet build` and `dotnet test` (487) pass. |
| 2026-11-01 | agent | Front-end shell polish, no backend change: page navigation now eases in (`animate-page-in` on the route-keyed page container in `widgets/app-shell`), and the user can stop all such motion from «إعدادات العرض» («حركات التنقل») or the shell menu — the choice persists as `diwan.motion`, is applied as `<html data-motion>` before first paint, and defaults to the system `prefers-reduced-motion` request. Loading spinners keep animating so work in progress stays visible. `npm run lint` and `npm run build` pass. |
| 2026-11-01 | agent | Module 06 front end closed (Phases 0–5, no backend change): `entities/document-file`, `features/attachment-upload` and `widgets/document-attachments-panel` went from documentation-only to implemented, the `files` tab on `/documents/:id` was activated, and the HTTP layer learned multipart uploads, blob downloads with `Content-Disposition` filename parsing and blob-encoded `ProblemDetails` normalization. Added the `Attachments.*` Arabic catalog, per-type limits mirrored in `shared/config/attachmentLimits.ts`, and SHA-256 in `shared/lib/crypto.ts` for local-vs-stored checksum comparison. Phase 5 verified all of it in-browser in three roles (manager, plain `USER`, read-only), proved the minimum-access-level case (a VIEW-only grant reads and verifies but gets `Correspondence.DocumentAccessDenied` on download and upload, while a MANAGE grant succeeds), reached the UI-unreachable errors (`FileTypeNotFound`, `VersionNotFound`, `ChangeNotesTooLong`) through direct API calls, and left a permanent fixture document with a two-version scan, an archived signature and an Office attachment in the dev database. `npm run lint`, `npm run build`, `dotnet build` and `dotnet test` (487) pass. |
| 2026-10-30 | agent | The front-end create-document dialog gained an optional recipient field: users with `DOCUMENT_EDIT` can pick an external organization, an internal department, or a person, and the dialog attaches them as a primary RECEIVER participant right after creation (a participant failure keeps the document and reports only the recipient error). Verified in-browser; front build and lint pass. |
| 2026-10-30 | agent | Closed Modules 03 and 04 in the front end: Module 03 Phases 6–8 (movements inbox/outbox plus the document movements tab, the external-correspondent admin tab, and a role-matrix pass) and Module 04 Phases 1–5 (template preview/validation, `/numbering` tabs with URL-backed filters and duplicate-scope warnings, the department register book and document numbers grids on the shared table, and manager plus read-only 403 verification). Fixed the registry form so a deactivated department stays visible, disabled, and labelled «(موقوف)» instead of blanking the scope select. Recorded Module 05 and Module 09 front-end status and refreshed the top status; 487 tests pass and the front build/lint pass. |
| 2026-10-29 | Qoder | Module 03 Phase 5 (numbering): added `entities/numbering-registry` (registries/counters/department register), document number history/registry reads with `NumberStatusBadge`, `features/numbering-manage` (registry CRUD/activate; issue/cancel/replace/department registration), `widgets/numbering-registry-table`, the `/numbering` page, and the document-details numbers tab; activated the «الترقيم» nav item. Verified in-browser (registry lifecycle/counters, department register, issue `2026/000005`, department registration `DEP-2026-001`, duplicate `2026/000007` rejected in Arabic, replace `2026/000008`→`2026/000009`, cancel with reason, `USER`-role denial with 403 on direct writes). 487 tests pass and the front build/lint pass. |
| 2026-10-28 | Qoder | Module 03 Phase 4: added the `identity-options/users` option read to `entities/user`, the `features/document-access-grant` slice (grant a user an access level with optional future expiry and reason; revoke while keeping the record), and the document-details `grants` tab, shown only to `ACCESS_GRANT_MANAGE` holders. Verified in-browser (required-field and past-expiry Arabic validation, immediate grant row with grantor/expiry, revoked grant kept as «ملغى» with timestamp + revoker, tab hidden and endpoint 403 for a `USER`-role caller). The API takes no revocation reason, so the revoke dialog confirms without one; 487 tests pass and the front build/lint pass. |
| 2026-10-28 | Qoder | Module 03 Phase 3: added `entities/external-organization` reads, `features/document-manage` (draft edit, register into the numbering registry, add participant by organization/department/person, cancel with a reason), and the `/documents/:documentId` details page (participants, status history, Arabic audit timeline) with every transition gated on status + permission; registry rows now open the details page. Verified in-browser (draft actions, participants, edit, registration `2026/000004`, cancel with reason, timeline, canceled-document gating); 487 tests pass and the front build/lint pass. |
| 2026-10-28 | Qoder | Module 03 Phase 2 verified in-browser against the live API: registry search/filter/sort/empty state, draft and registered (`999/2026`) creation with immediate refresh, and the Arabic `Numbering.OfficialNumberTaken` field error; suppressed the duplicate form-level alert for that code. Front build and lint pass. |
| 2026-10-28 | Qoder | Module 03 Phase 2 (registry): added `features/document-create` (registered vs draft, lookup-driven selects, Arabic validation, `Numbering.OfficialNumberTaken` field error) and `widgets/document-registry-table`, mounted `/documents` behind `DOCUMENT_VIEW`, registered the route, activated the sidebar item, and opened `identity-options/departments` to `DOCUMENT_VIEW`; 487 tests pass and the front build/lint pass. |
| 2026-10-28 | Qoder | Module 03 Phase 1 (foundation): implemented `entities/document` (typed DTOs, query keys, list/by-id/details/timeline/grants hooks, status/direction badges, LTR official-number tag) and added the full Arabic catalog for `Correspondence.*`, `Numbering.*`, and `Movements.*`. No page or route yet; nav items stay disabled until their phases. Front build and lint pass. |
| 2026-10-28 | Qoder | Module 03 Phase 0 (picker access): `GET /api/identity-options/users` returns a paged, username-searchable `{ userId, username, isActive }` list behind `USER_MANAGE`, `ACCESS_GRANT_MANAGE`, or `DOCUMENT_EDIT`, and department options now also accept `DOCUMENT_CREATE`/`DOCUMENT_EDIT`. No document frontend code yet; 487 tests pass. |
| 2026-10-28 | agent | Closed the Module 01/02 audit: live session-stamp validation (deactivation, password, role and permission changes invalidate issued tokens), server-enforced forced password change, inactive-role guard and scope-type validation, document-scoped grant revocation, temporal assignment overlap rules, permission-scoped `identity-options` picker reads, user/employee sorting, department update manager/notes, `/institution-settings` UI, and the full Arabic error catalog. `dotnet build`/480 tests, `npm run build`/`npm run lint` pass; Module 03 frontend remains planned. |
| 2026-10-28 | agent | Refresh Module 01 department/settings/hierarchy coverage and split backend implementation from frontend status; use canonical 01 Organization / 02 Identity numbering, keep Module 02 audit fixes open and Module 03 frontend planned, and defer final verification results/counts. |
| 2026-10-28 | agent | Clicking a department in the Mermaid hierarchy view now opens its details: `shared/ui/mermaid-view` accepts an optional `onNodeClick` that turns flowchart nodes into focusable, activatable targets, and `departmentTreeToMermaid` returns the node-id → department-id map. View-only change; front build and lint pass. |
| 2026-10-28 | agent | Clicking a department now shows its employees: `GET /api/employees` accepts `departmentId` and `includeSubDepartments` (resolved through `IDepartmentRepository.GetDescendantIdsAsync`), the hierarchy detail dialog renders the roster with a sub-departments toggle, and `EmployeeSeeder` (Order 97, Development/Staging) seeds 28 demo employees across the 15-department tree. 406 tests pass; front build and lint pass. |
| 2026-10-28 | agent | Added `DepartmentSeeder` (Order 96, Development/Staging) so the organization hierarchy is demonstrable: 15 departments in four levels (Central Diwan → 4 directorates → 7 departments → 3 sections) seeded idempotently by code under the existing root, with unit/pipeline tests. |
| 2026-10-28 | agent | Front-end Module 01 Phase 1 (read-only): `/departments` now renders the organizational hierarchy as a native tree, a Mermaid diagram, or a table with search and a detail dialog (`shared/ui/mermaid-view`, `entities/department/model/toMermaid`, `widgets/department-hierarchy-tree`). Department write actions and employee nodes inside the tree remain pending. |
| 2026-10-28 | agent | Added administrator password reset end to end: `User.ResetPassword` + `UserPasswordResetEvent`, the `ResetUserPasswordCommand` handler/validator, `POST /api/users/{userId}/reset-password` (USER_MANAGE; forces `MustChangePassword`, records the resetting admin in the audit chain), unit tests, and the front-end `ResetPasswordDialog` reachable from the users grid row menu. Docs and both builds updated. |
| 2026-10-28 | agent | Refreshed the root status: the SPA now implements Identity Module 01 plus the complete Module 02 Identity admin front end (Phases 0–6: shared admin foundation, app shell, supporting reads, users, roles + permission matrix, employees, and change-password), uses the configured `/api` dev proxy, and is no longer the Vite template. |
| 2026-10-26 | Qoder | Removed the old `institutionaldiwan.client` project from the solution and deleted it: the server csproj no longer carries `SpaRoot`/`SpaProxy` or a client project reference, launch profiles no longer start the SPA proxy, and the API no longer serves static files or the SPA fallback. The React front end now lives in the standalone `institutionaldiwan.front` project, which is documented but holds only the Vite template. |
| 2026-10-26 | Qoder | Extended Module 09 beyond entity changes: a middleware now records every authenticated `/api` action (reads and failures included) as an `Operation` row, and logins produce a `Login` row; documented the two audit layers and the new integration tests. |
| 2026-10-25 | Cursor | Noted that client docs now track Modules 01–06 + 09 (endpoints, permissions, UI contract) while SPA code remains the Vite template. |
| 2026-10-25 | Buffy | Serialized audit-chain appends so concurrent reads, writes, and scheduled audit jobs cannot collide on the chain head; the suite now has 375 tests. |
| 2026-10-25 | opencode | Marked Modules 06 (Attachments) and 09 (Audit) implemented; documented the audit chain, scheduled checkpoint/integrity jobs, and the current 374-test suite. |
| 2026-10-22 | Buffy | Documented `Features/Identity/Login/` with its own README (the caller-profile query now lives there) and updated the known-gap list; the backend now passes one deterministic instant per transaction through every domain write. |
| 2026-10-22 | opencode | Added the missing root `README.md`: the repository layout, prerequisites, build/run/test commands, the per-module status table, and the conventions that govern work in this repository. |
