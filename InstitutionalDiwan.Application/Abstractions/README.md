# Application / Abstractions

> **Status:** Partially implemented — `Messaging/` (ICommand/IQuery/ICommandHandler/IQueryHandler),
> `Authentication/` (`IJwtProvider`, `IPasswordHasher`, `IUserContext`), `Authorization/`
> (`IDepartmentScopeEvaluator`, `IDocumentAccessEvaluator`, `IDriveAccessEvaluator`), `Storage/`
> (`IFileStorageService`, `IFileSignatureValidator`, `StoredFile`, `IDriveStorageService`), `Time/` (`IDateTimeProvider`), `Context/`
> (`IRequestContext`), `Persistence/` (`ITransactionManager`, `IInstallationStateReader`), and `Audit/`
> (`IAuditActionRecorder`, `AuditActionRecord`) and `Notifications/` (`INotificationPublisher`,
> `INotificationRecipientDirectory`, `IRealtimeNotifier`, `NotificationPush`, `NotificationAudience`) are live; the data/caching contracts are still
> target design.

## Notifications (Module 10, implemented)

| Contract | Purpose |
| --- | --- |
| `INotificationPublisher` | Stages a notification (inbox rows plus one IN_APP outbox row) inside the caller's unit of work; never saves and never throws, so a notification problem cannot undo a movement. |
| `INotificationRecipientDirectory` | Active users of a department (primary department or current assignment) and the confidentiality filter: SECRET/TOP_SECRET documents are only announced to the creator and grant holders. |
| `IRealtimeNotifier` / `NotificationPush` | Delivers the realtime alert to a user's open sessions; implemented by the Server with SignalR. |

## Purpose

This folder defines the interfaces (contracts) the Application layer needs and the Infrastructure
layer implements — an application of the Dependency Inversion Principle. Handlers depend on these
abstractions rather than on concrete infrastructure, which keeps use cases testable and the
technology choices swappable.

## Planned contracts

### `Messaging/`

| Interface | Shape | Notes |
| --- | --- | --- |
| `ICommand` / `ICommand<TResponse>` | `IRequest<Result>` / `IRequest<Result<TResponse>>` | Marker interfaces for write operations. |
| `ICommandHandler<TCommand>` / `ICommandHandler<TCommand, TResponse>` | `IRequestHandler<…, Result>` / `Result<TResponse>` | Handlers always return a `Result`. |
| `IQuery<TResponse>` / `IQueryHandler<TQuery, TResponse>` | `IRequest<Result<TResponse>>` | Read-only; safe to cache. |
| `IDomainEventHandler<TDomainEvent>` | `INotificationHandler<TDomainEvent>` | Reacts to events raised by `AggregateRoot`. |

### `Authentication/`

| Interface | Shape | Notes |
| --- | --- | --- |
| `IUserContext` | `bool IsAuthenticated`, `Guid UserId`, `string Username`, `IReadOnlySet<string> Roles`, `Guid PrimaryDepartmentId`, `int ScopeTypeId`, `IReadOnlySet<string> Permissions` | Ambient current user projected from the JWT claims (`sub`, `unique_name`, `role`, `dept_id`, `scope_type`, one `permission` claim per code). ✅ Implemented (`Infrastructure/Authentication/UserContext.cs`). |
| `IJwtProvider` | `GenerateAccessToken(...)` + permission/role claims | ✅ Implemented; consumed by `LoginCommand` and the auth controller. |
| `IPasswordHasher` | `string Hash(string)`, `bool Verify(string, string)` | ✅ Implemented (PBKDF2 in `Infrastructure/Authentication/PasswordHasher.cs`). |
| `ILoginAttemptTracker` | `Task<bool> IsLockedOutAsync(string)`, `Task<bool> RegisterFailureAsync(string)`, `Task ResetAsync(string)` | Throttles failed logins per username (five failures → 15-minute lockout, counted for unknown usernames too so the lockout cannot enumerate accounts). ✅ Implemented (`Infrastructure/Authentication/LoginAttemptTracker.cs`). |

### `Authorization/`

| Interface | Shape | Notes |
| --- | --- | --- |
| `IDepartmentScopeEvaluator` | `Task<bool> CanAccessDepartmentAsync(Guid departmentId, CancellationToken)`, `Task<IReadOnlySet<Guid>?> GetAccessibleDepartmentIdsAsync(CancellationToken)` (null = institution-wide) | Tier 2 of the access model: is the target department inside the caller's scope (primary department, active assignments incl. subtree, institution-wide)? ✅ Implemented. |
| `IDocumentAccessEvaluator` | `Task<bool> CanAccessDocumentAsync(Guid documentId, int requiredAccessLevelId, CancellationToken)` | Tier 3: combines explicit grants, authorship, department scope, and confidentiality for VIEW/DOWNLOAD/FORWARD/MANAGE. ✅ Implemented. |
| `IDriveAccessEvaluator` | `Task<int> GetEffectiveRoleAsync(Guid itemId, CancellationToken)` (0 = none), `Task<bool> CanAccessItemAsync(Guid itemId, int requiredRoleId, CancellationToken)`, `Task<Guid?> GetDeletionApproverAsync(Guid ownerUserId, CancellationToken)`, `Task<bool> IsDepartmentHeadOfAsync(Guid headUserId, Guid memberUserId, CancellationToken)` | Module 11 effective Drive access (Viewer/Editor/Manager) and deletion-approver derivation. ✅ Implemented (`Infrastructure/Authorization/DriveAccessEvaluator`). |

### `Data/`

| Interface | Shape | Notes |
| --- | --- | --- |
| `ISqlConnectionFactory` | `IDbConnection CreateConnection()` | Backs fast, hand-written read queries (Dapper) where EF Core would be heavy: complex correspondence search, hierarchy trees, inbox counters. |

### `Storage/`

| Interface | Shape | Notes |
| --- | --- | --- |
| `IFileStorageService` | `Task<StoredFile> SaveAsync(Stream, …, int providerId, string basePath)`, `Task<Stream?> OpenReadAsync(string basePath, string relativePath)`, `Task<string> ComputeSha256Async(Stream)` | Abstracts document scans/attachments (Module 06) and returns the SHA-256 checksum recorded by `DocumentFile.AddVersion`. ✅ Implemented by `Infrastructure/Storage/LocalFileStorageService`. |
| `IFileSignatureValidator` | `Result Validate(ReadOnlySpan<byte> header, string fileName, long size, DocumentFileType type)` | Enforces the file type's extension allow-list and size limit, then checks magic bytes so a renamed executable cannot masquerade as a PDF/image. ✅ Implemented by `Infrastructure/Storage/FileSignatureValidator`. |
| `IDriveStorageService` | `bool IsConfigured`, `CreateUploadUrlAsync`, `CreateDownloadUrlAsync`, `HeadAsync`, `OpenReadAsync(objectKey, rangeStart?, rangeEnd?)`, `ComputeSha256Async`, `CopyAsync(source, destination)`, `DeleteAsync` (+ `DrivePresignedUpload`, `DriveStoredObject` records) | Object storage for Drive (Module 11) against the S3-compatible SeaweedFS gateway: presigned direct browser uploads/downloads, range reads for video, metadata, server-side copy (version restore), and deletion. `IsConfigured` is a readiness flag only (endpoint + bucket + keys present), never a credential value. ✅ Implemented by `Infrastructure/Storage/S3DriveStorageService`. |

### `Drive/`

| Interface | Shape | Notes |
| --- | --- | --- |
| `IDrivePurgeService` | `Task PurgeTreeAsync(Guid rootItemId, Guid? actorUserId, string reason, CancellationToken)` | Module 11 permanent tree deletion: S3 objects first, then rows deepest-first, then quota release, one audit row per tree. ✅ Implemented by `Infrastructure/Storage/DrivePurgeService`; shared by the manual purge handler and `DriveMaintenanceJob`. |
| `IDriveOnlyOfficeSettings` | `bool Enabled`, `bool IsConfigured`, `string ServerUrl`, `string CallbackBaseUrl`, `int DocumentUrlLifetimeMinutes`, `int TokenLifetimeMinutes` | Module 11 OnlyOffice connection settings, host-agnostic; the JWT secret is never exposed. ✅ Implemented by `Infrastructure/OnlyOffice/DriveOnlyOfficeOptions`. |
| `IDriveOnlyOfficeTokenService` | `bool IsConfigured`, `Sign(payload)`, `Verify(token)` | HS256 signing/verification of the editor config and the save callback (body = payload JSON). ✅ Implemented by `Infrastructure/OnlyOffice/OnlyOfficeTokenService`. |
| `IDriveCallbackDownloader` | `Task<Stream?> DownloadAsync(string url, CancellationToken)` | Fetches the edited bytes from the temporary URL OnlyOffice supplies; null on a network/IO failure. ✅ Implemented by `Infrastructure/OnlyOffice/DriveCallbackDownloader`. |

### `Caching/`

| Interface | Shape | Notes |
| --- | --- | --- |
| `ICacheService` | `Get/Set/Remove` with TTL | Distributed or in-memory. |
| `ICacheableQuery` | `string CacheKey { get; }`, optional TTL | Marks a query for `QueryCachingPipelineBehavior`. |

### `Clock/`

| Interface | Shape | Notes |
| --- | --- | --- |
| `IDateTimeProvider` | `DateTime UtcNow`, `DateTime ToInstitutionLocal(DateTime utc)`, `int NumberingYear(DateTime utc)` | Lets domain logic and numbering years be tested deterministically. ✅ Implemented by `Infrastructure/Time/DateTimeProvider`. |

### `Context/`

| Interface | Shape | Notes |
| --- | --- | --- |
| `IRequestContext` | `string? CorrelationId { get; }`, `string? IpAddress { get; }` | Ambient request metadata for logging and explicit audit rows; null outside a request. ✅ Implemented by `Infrastructure/Context/HttpRequestContext`. |

### `Persistence/`

| Interface | Shape | Notes |
| --- | --- | --- |
| `ITransactionManager` | `Task<ITransactionScope> BeginTransactionAsync(CancellationToken)` | Opens an explicit database transaction so one command's writes, outbox work, and audit rows commit together. ✅ Implemented by `Infrastructure/Persistence/Transactions/EfTransactionManager`. |
| `ITransactionScope` | `CommitAsync`, `DisposeAsync` | Disposing without commit rolls back. |

### `Audit/`

| Type | Shape | Notes |
| --- | --- | --- |
| `IAuditActionRecorder` | `Task RecordAsync(AuditActionRecord record, CancellationToken)` | Appends one action-level audit row (module, action/entity type, entity id, actor, department, new-values JSON). ✅ Implemented by `Application/Features/Audit/AuditActionRecorder` with an isolated service scope, so it commits independently of the caller's tracked changes and never fails the action it describes. |
| `AuditActionRecord` | `record(ModuleName, ActionTypeId, EntityTypeId, EntityId, ActorUserId, ActorDepartmentId, NewValuesJson)` | Transport shape for the recorder; the entity id is a free-form correlation label such as `Controller.Action`. |

## Contents

| File | Purpose |
| --- | --- |
| `Messaging/ICommand.cs` | `ICommand` / `ICommand<TResponse>` markers over `IRequest<Result>` / `IRequest<Result<TResponse>>`. |
| `Messaging/ICommandHandler.cs` | `ICommandHandler<TCommand>` / `ICommandHandler<TCommand, TResponse>` — handlers always return a `Result`. |
| `Messaging/IQuery.cs` | `IQuery<TResponse>` marker over `IRequest<Result<TResponse>>`. |
| `Messaging/IQueryHandler.cs` | `IQueryHandler<TQuery, TResponse>` for read-only use cases. |
| `Authentication/IJwtProvider.cs` | Issues signed access tokens carrying user id, roles, and permission claims. |
| `Authentication/IPasswordHasher.cs` | `Hash` / `Verify` for user credentials (PBKDF2 implementation in Infrastructure). |
| `Authentication/IUserContext.cs` | Ambient caller identity (authenticated flag, user id, username, role codes, primary department, scope type, permission set) so handlers never touch `HttpContext`; backs `GetUserProfileQuery`. |
| `Authorization/IDepartmentScopeEvaluator.cs` | Answers “may the caller act on this department?”, implemented from the user's scope type, primary department, and active assignments. |
| `Authorization/IDocumentAccessEvaluator.cs` | Answers “may the caller reach this document at this access level?”, implemented from grants, authorship, scope, and confidentiality. |
| `Authorization/IDriveAccessEvaluator.cs` | Module 11: answers “what effective Drive role does the caller hold on this item?” (0/Viewer/Editor/Manager), “may they act at this role?”, and “who approves this owner's deletion request?” (their department head). |
| `Storage/IFileStorageService.cs` | Persists and reads document bytes under a provider root, returning the streamed SHA-256 checksum of an upload. |
| `Storage/IFileSignatureValidator.cs` | Validates an upload's extension, size, and magic bytes before any bytes are stored. |
| `Storage/StoredFile.cs` | Value returned by storage after a save: relative path, original name, MIME type, size, checksum, and provider id. |
| `Storage/IDriveStorageService.cs` | Drive (Module 11) object-storage contract over S3/SeaweedFS: a secret-free `IsConfigured` readiness flag, presigned upload/download URLs, HEAD metadata, range reads, SHA-256, server-side copy, delete; plus `DrivePresignedUpload` and `DriveStoredObject` records. |
| `Drive/IDriveOnlyOfficeSettings.cs` | The non-secret OnlyOffice settings (`Enabled`, `IsConfigured`, server URL, callback base URL, URL/token lifetimes) consumed by the editing and readiness handlers. |
| `Drive/IDriveOnlyOfficeTokenService.cs` | HS256 sign/verify contract for the editor config and the save-callback token, plus its `IsConfigured` secret-presence flag. |
| `Drive/IDriveCallbackDownloader.cs` | Downloads the saved document from the temporary URL in the OnlyOffice callback. |
| `Drive/IDrivePurgeService.cs` | Drive (Module 11) permanent tree-deletion contract (`PurgeTreeAsync`), implemented by `Infrastructure/Storage/DrivePurgeService` and shared by manual purge + the retention job. |
| `Time/IDateTimeProvider.cs` | UTC now plus institution-local conversion and numbering-year helpers; implemented by Infrastructure `DateTimeProvider` over `IClock`. |
| `Context/IRequestContext.cs` | Correlation id and client IP for the current request, kept host-agnostic; implemented by Infrastructure `HttpRequestContext`. |
| `Persistence/ITransactionManager.cs` | `BeginTransactionAsync` returns an `ITransactionScope`; commit on success and roll back on a failed `Result` or exception. |
| `Audit/IAuditActionRecorder.cs` | `IAuditActionRecorder` + `AuditActionRecord`: the write contract behind action-level audit rows, implemented with an isolated scope so request state cannot leak into the audit commit. |

## Implementation status

| Group | State |
| --- | --- |
| `Messaging/` | ✅ Implemented (ICommand, ICommandHandler, IQuery, IQueryHandler) |
| `Authentication/` | ✅ Implemented (IJwtProvider, IPasswordHasher, IUserContext) |
| `Authorization/` | ✅ Implemented (IDepartmentScopeEvaluator, IDocumentAccessEvaluator, IDriveAccessEvaluator) |
| `Data/` | ❌ Not implemented |
| `Storage/` | ✅ Implemented (`IFileStorageService`, `IFileSignatureValidator`, `StoredFile`); `IDriveStorageService` (Module 11) implemented by `S3DriveStorageService` (incl. `CopyAsync`) |
| `Drive/` | ✅ Implemented (`IDrivePurgeService`, Module 11) by `Infrastructure/Storage/DrivePurgeService` |
| `Caching/` | ❌ Not implemented |
| `Clock/` | ✅ Implemented (`IDateTimeProvider` + Infrastructure `DateTimeProvider`) |
| `Context/` | ✅ Implemented (`IRequestContext` + Infrastructure `HttpRequestContext`) |
| `Persistence/` | ✅ Implemented (`ITransactionManager` + Infrastructure `EfTransactionManager`; `IInstallationStateReader` + Infrastructure `InstallationStateReader`) |
| `Audit/` | ✅ Implemented (`IAuditActionRecorder` + Application `AuditActionRecorder`) |

> The Infrastructure `Authentication/`, `Storage/`, `Time/`, `Context/`, and `Persistence/` folders
> implement these contracts; `Data/` and `Caching/` remain target design. See their READMEs for details.

## Change Log

| Date | Author | Change |
| --- | --- | --- |
| 2026-11-29 | Buffy | Added `Persistence/IInstallationStateReader` so the settings-import guard reads the target's initial-state counts through the Application layer instead of EF Core; implemented by `Infrastructure/Persistence/InstallationStateReader`. |
| 2026-11-22 | Buffy | Added `IDriveStorageService.IsConfigured` (endpoint + bucket + keys present) for the secret-free readiness probe, and documented the existing Module 11 OnlyOffice contracts (`IDriveOnlyOfficeSettings` incl. `Enabled`/`TokenLifetimeMinutes`, `IDriveOnlyOfficeTokenService`, `IDriveCallbackDownloader`) under `Drive/`. |
| 2026-11-19 | Qoder | Drive Phase 2: added `Drive/IDrivePurgeService` (permanent tree deletion, implemented by `DrivePurgeService`) and `IDriveStorageService.CopyAsync` (server-side object copy for version restore). |
| 2026-11-19 | Qoder | Drive Phase 1 (`plans/module-11-drive-backend.md`): added `Authorization/IDriveAccessEvaluator` (effective role, role-gated access, deletion-approver + department-head checks); marked `IDriveStorageService` implemented by `S3DriveStorageService`. |
| 2026-11-19 | Qoder | Drive Phase 0 (`plans/module-11-drive-backend.md`): added `Storage/IDriveStorageService` with `DrivePresignedUpload`/`DriveStoredObject` — the S3/SeaweedFS contract for Module 11, kept separate from the Module 06 `IFileStorageService`. |
| 2026-11-15 | Qoder | Security: added `Authentication/ILoginAttemptTracker` — per-username login throttling (five failures → 15-minute lockout), implemented by `Infrastructure/Authentication/LoginAttemptTracker.cs`. |
| 2026-11-03 | Claude | Added `IDepartmentScopeEvaluator.GetAccessibleDepartmentIdsAsync` so list queries can apply organizational scope in the database (Module 07 archive search). |
| 2026-10-26 | Qoder | Added the `Audit/` group (`IAuditActionRecorder`, `AuditActionRecord`) so the web host can append action-level audit rows without depending on persistence, and marked it implemented by `AuditActionRecorder`. |
| 2026-10-25 | opencode | Added `Context/IRequestContext` and `Persistence/ITransactionManager`, and marked `IDateTimeProvider` implemented by Infrastructure `DateTimeProvider` for Module 09. |
| 2026-10-25 | opencode | Added the `Storage/` contracts (`IFileStorageService`, `IFileSignatureValidator`, `StoredFile`) so the Module 06 Attachments handlers depend on abstractions instead of the file system or ASP.NET upload types. |
| 2026-10-22 | Buffy | Extended `IUserContext` with `Username` and `Roles` so `GetUserProfileQuery` can project the caller's profile (`GET /api/auth/me`) without reading claims in the controller. |
| 2026-10-19 | Buffy | Added `Authentication/IUserContext` and the `Authorization/` group (`IDepartmentScopeEvaluator`, `IDocumentAccessEvaluator`) — the contracts behind the three-tier access model; implemented in `Infrastructure/Authentication/UserContext.cs` and `Infrastructure/Authorization/`. |
| 2026-10-19 | opencode | Recorded `Messaging/` (`ICommand`, `ICommandHandler`, `IQuery`, `IQueryHandler`) and `Authentication/` (`IJwtProvider`, `IPasswordHasher`) as ✅ implemented with a per-file Contents table; the README previously reported both groups as not implemented. |
