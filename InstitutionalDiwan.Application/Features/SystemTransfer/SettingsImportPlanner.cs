using InstitutionalDiwan.Domain.Common;
using InstitutionalDiwan.Domain.Entities.Identity;
using InstitutionalDiwan.Domain.Entities.Organization;
using InstitutionalDiwan.Domain.Entities.Ui;
using InstitutionalDiwan.Domain.Errors;

namespace InstitutionalDiwan.Application.Features.SystemTransfer;

/// <summary>What the import will do with one row of the package.</summary>
public enum ImportRowAction
{
    /// <summary>The row does not exist in the target and will be created.</summary>
    Create = 0,

    /// <summary>The row exists in the target and will be updated from the package.</summary>
    Update = 1,

    /// <summary>The row exists and the <c>Skip</c> policy keeps the target's row as it is.</summary>
    Skip = 2,

    /// <summary>The row is protected in this installation and will not be touched at all.</summary>
    Ignore = 3,
}

/// <summary>
/// Warning codes an import reports without stopping it. They are codes, not domain errors, because a
/// warning never fails a request; the front end maps them to Arabic text when Phase 5 lands.
/// </summary>
public static class SettingsImportWarningCodes
{
    /// <summary>The seeded <c>superadmin</c> account appeared in the package and was left untouched.</summary>
    public const string SuperAdminUntouched = "SystemTransfer.SuperAdminUntouched";

    /// <summary>A system role appeared in the package and was left untouched.</summary>
    public const string SystemRoleUntouched = "SystemTransfer.SystemRoleUntouched";
}

/// <summary>One row the package names that cannot be imported, with the domain code that explains why.</summary>
public sealed record ImportIssue(string Section, string Key, Error Error);

/// <summary>One thing the import deliberately did not do, which the operator should still see.</summary>
public sealed record ImportWarning(string Code, string Detail);

/// <summary>One reference entry and what the import will do with it.</summary>
public sealed record PlannedLookupEntry(string Catalog, SettingsPackageLookupEntry Row, ImportRowAction Action);

/// <summary>
/// One department, in parents-first order. <paramref name="ParentCode"/> is the resolved package parent
/// and is always null for the <c>CENTRAL_DIWAN</c> anchor, which stays the root.
/// </summary>
public sealed record PlannedDepartment(
    SettingsPackageDepartment Row,
    ImportRowAction Action,
    Guid? TargetId,
    string? ParentCode);

/// <summary>One employee; <paramref name="Key"/> is the natural key the importer matched by.</summary>
public sealed record PlannedEmployee(
    SettingsPackageEmployee Row,
    ImportRowAction Action,
    Guid? TargetId,
    string Key);

/// <summary>One role and what the import will do with its definition and permission grants.</summary>
public sealed record PlannedRole(SettingsPackageRole Row, ImportRowAction Action, Guid? TargetId);

/// <summary>One temporal department scope of a planned account.</summary>
public sealed record PlannedUserAssignment(
    Guid? TargetId,
    SettingsPackageDepartmentAssignment Row,
    ImportRowAction Action);

/// <summary>One account with its resolved scopes; a password is never part of a planned row.</summary>
public sealed record PlannedUser(
    SettingsPackageUser Row,
    ImportRowAction Action,
    Guid? TargetId,
    IReadOnlyList<PlannedUserAssignment> Assignments);

/// <summary>The singleton settings row and whether the import overwrites it.</summary>
public sealed record PlannedSettings(SettingsPackageSettings Row, ImportRowAction Action);

/// <summary>One UI-label replacement and what the import will do with it.</summary>
public sealed record PlannedUiLabel(SettingsPackageUiLabel Row, ImportRowAction Action, Guid? TargetId);

/// <summary>
/// The complete, side-effect-free plan of one import: what will be created, updated, skipped or left
/// alone, the rows that cannot be imported, and the warnings. An import may run only when
/// <see cref="CanApply"/> is true.
/// </summary>
public sealed record SettingsImportPlan
{
    public IReadOnlyList<PlannedLookupEntry> Lookups { get; init; } = Array.Empty<PlannedLookupEntry>();
    public IReadOnlyList<PlannedDepartment> Departments { get; init; } = Array.Empty<PlannedDepartment>();
    public IReadOnlyList<PlannedEmployee> Employees { get; init; } = Array.Empty<PlannedEmployee>();
    public IReadOnlyList<PlannedRole> Roles { get; init; } = Array.Empty<PlannedRole>();
    public IReadOnlyList<PlannedUser> Users { get; init; } = Array.Empty<PlannedUser>();
    public PlannedSettings? Settings { get; init; }
    public IReadOnlyList<PlannedUiLabel> UiLabels { get; init; } = Array.Empty<PlannedUiLabel>();
    public IReadOnlyList<ImportIssue> Issues { get; init; } = Array.Empty<ImportIssue>();
    public IReadOnlyList<ImportWarning> Warnings { get; init; } = Array.Empty<ImportWarning>();

    public bool CanApply => Issues.Count == 0;
}

/// <summary>
/// The target installation as the planner matches against: its singleton setting, departments,
/// employees, roles (with their grants), accounts (with roles and scopes), every supported lookup
/// catalog with its entries, the permission catalog and the replaced UI labels. Nothing here is
/// modified; the planner only reads it.
/// </summary>
public sealed record SettingsImportTarget
{
    public InstitutionSetting? Setting { get; init; }
    public IReadOnlyList<Department> Departments { get; init; } = Array.Empty<Department>();
    public IReadOnlyList<Employee> Employees { get; init; } = Array.Empty<Employee>();
    public IReadOnlyList<Role> Roles { get; init; } = Array.Empty<Role>();
    public IReadOnlyList<User> Users { get; init; } = Array.Empty<User>();

    /// <summary>Catalog key to its entries, including inactive ones; the keys are the supported catalogs.</summary>
    public IReadOnlyDictionary<string, IReadOnlyList<LookupEntity>> Lookups { get; init; } =
        new Dictionary<string, IReadOnlyList<LookupEntity>>(StringComparer.OrdinalIgnoreCase);

    public IReadOnlyCollection<string> PermissionCodes { get; init; } = Array.Empty<string>();
    public IReadOnlyList<UiLabelOverride> UiLabels { get; init; } = Array.Empty<UiLabelOverride>();
}

/// <summary>
/// Matches a package against a target installation and decides, row by row and without writing
/// anything, what the import would do. It owns the whole rule book of the import: natural-key
/// matching, the <c>update</c>/<c>skip</c> policy, parents-first department order, and the guards
/// (identity anchor, protected departments, system roles, superadmin, unknown references, the one
/// temporary password, UI-label permission and the last system administrator).
/// </summary>
public static class SettingsImportPlanner
{
    public static SettingsImportPlan Plan(
        SettingsPackage package,
        SettingsImportTarget target,
        SettingsImportOptions options) =>
        new PlannerSession(package, target, options).Build();

    private sealed class PlannerSession
    {
        private const string AdminRoleCode = "ADMIN";

        private readonly SettingsPackageSections _sections;
        private readonly SettingsImportOptions _options;
        private readonly InstitutionSetting? _setting;
        private readonly string? _targetArchiveDiwanCode;

        private readonly List<ImportIssue> _issues = new();
        private readonly List<ImportWarning> _warnings = new();

        private readonly Dictionary<string, SettingsPackageDepartment> _packageDepartments =
            new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, Department> _targetDepartments =
            new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<Guid, string> _targetDepartmentCodes = new();
        private readonly Dictionary<string, SettingsPackageEmployee> _packageEmployees =
            new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, Employee> _targetEmployees =
            new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, SettingsPackageRole> _packageRoles =
            new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, Role> _targetRoles =
            new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, SettingsPackageUser> _packageUsers =
            new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, User> _targetUsers =
            new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, HashSet<int>> _targetLookupIds =
            new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, UiLabelOverride> _targetUiLabels =
            new(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _permissionCodes = new(StringComparer.OrdinalIgnoreCase);

        private readonly Dictionary<string, Error?> _departmentErrors =
            new(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _departmentVisiting = new(StringComparer.OrdinalIgnoreCase);
        private readonly List<string> _orderedDepartmentCodes = new();

        private readonly List<PlannedLookupEntry> _lookups = new();
        private readonly List<PlannedDepartment> _departments = new();
        private readonly List<PlannedEmployee> _employees = new();
        private readonly List<PlannedRole> _roles = new();
        private readonly List<PlannedUser> _users = new();
        private readonly List<PlannedUiLabel> _uiLabels = new();
        private PlannedSettings? _settings;

        public PlannerSession(
            SettingsPackage package,
            SettingsImportTarget target,
            SettingsImportOptions options)
        {
            _sections = package.Sections ?? new SettingsPackageSections();
            _options = options;
            _setting = target.Setting;

            foreach (var department in target.Departments)
            {
                _targetDepartments[department.Code] = department;
                _targetDepartmentCodes[department.DepartmentId] = department.Code;
            }

            foreach (var employee in target.Employees)
            {
                var departmentCode = _targetDepartmentCodes.TryGetValue(employee.DepartmentId, out var code)
                    ? code
                    : string.Empty;
                var key = NaturalEmployeeKey(employee.EmployeeNumber, departmentCode, employee.FullNameAr);
                if (key is not null)
                    _targetEmployees[key] = employee;
            }

            foreach (var role in target.Roles)
                _targetRoles[role.Code] = role;

            foreach (var user in target.Users)
                _targetUsers[user.Username] = user;

            foreach (var catalog in target.Lookups)
                _targetLookupIds[catalog.Key] = catalog.Value.Select(entry => entry.Id).ToHashSet();

            foreach (var label in target.UiLabels)
                _targetUiLabels[label.Key] = label;

            foreach (var permission in target.PermissionCodes)
                _permissionCodes.Add(permission);

            _targetArchiveDiwanCode = _setting?.ArchiveDiwanDepartmentId is { } archiveId &&
                                      _targetDepartmentCodes.TryGetValue(archiveId, out var archiveCode)
                ? archiveCode
                : null;
        }

        public SettingsImportPlan Build()
        {
            if (_setting is null)
            {
                AddIssue(
                    SettingsPackageFormat.SettingsSection,
                    string.Empty,
                    DomainErrors.SystemTransfer.InstitutionSettingMissing);
            }

            IndexPackageRows();
            PlanLookups();
            PlanDepartments();
            PlanEmployees();
            PlanRoles();
            PlanUsers();
            PlanSettings();
            PlanUiLabels();
            CheckLastSystemAdministrator();

            return new SettingsImportPlan
            {
                Lookups = _lookups,
                Departments = _departments,
                Employees = _employees,
                Roles = _roles,
                Users = _users,
                Settings = _settings,
                UiLabels = _uiLabels,
                Issues = _issues,
                Warnings = _warnings,
            };
        }

        /// <summary>
        /// Indexes the sections the caller asked for, so a duplicate key is reported once and later
        /// sections match against exactly what this import creates.
        /// </summary>
        private void IndexPackageRows()
        {
            if (_options.Includes(SettingsPackageFormat.DepartmentsSection) &&
                _sections.Departments is { } departments)
            {
                foreach (var row in departments)
                {
                    var code = NormalizeCode(row.Code);
                    if (code.Length == 0)
                    {
                        AddIssue(SettingsPackageFormat.DepartmentsSection, string.Empty, DomainErrors.Department.CodeEmpty);
                        continue;
                    }

                    if (!_packageDepartments.TryAdd(code, row))
                        AddIssue(SettingsPackageFormat.DepartmentsSection, code, DomainErrors.SystemTransfer.DuplicateKey);
                }
            }

            if (_options.Includes(SettingsPackageFormat.EmployeesSection) &&
                _sections.Employees is { } employees)
            {
                foreach (var row in employees)
                {
                    var key = NaturalEmployeeKey(row.EmployeeNumber, row.DepartmentCode, row.FullNameAr);
                    if (key is null)
                    {
                        AddIssue(
                            SettingsPackageFormat.EmployeesSection,
                            string.Empty,
                            DomainErrors.Identity.EmployeeNameEmpty);
                        continue;
                    }

                    if (!_packageEmployees.TryAdd(key, row))
                        AddIssue(SettingsPackageFormat.EmployeesSection, key, DomainErrors.SystemTransfer.DuplicateKey);
                }
            }

            if (_options.Includes(SettingsPackageFormat.RolesSection) && _sections.Roles is { } roles)
            {
                foreach (var row in roles)
                {
                    var code = NormalizeCode(row.Code);
                    if (code.Length == 0)
                    {
                        AddIssue(SettingsPackageFormat.RolesSection, string.Empty, DomainErrors.Identity.RoleCodeEmpty);
                        continue;
                    }

                    if (!_packageRoles.TryAdd(code, row))
                        AddIssue(SettingsPackageFormat.RolesSection, code, DomainErrors.SystemTransfer.DuplicateKey);
                }
            }

            if (_options.Includes(SettingsPackageFormat.UsersSection) && _sections.Users is { } users)
            {
                foreach (var row in users)
                {
                    var username = NormalizeUsername(row.Username);
                    if (username.Length == 0)
                    {
                        AddIssue(SettingsPackageFormat.UsersSection, string.Empty, DomainErrors.Identity.UsernameEmpty);
                        continue;
                    }

                    if (!_packageUsers.TryAdd(username, row))
                        AddIssue(SettingsPackageFormat.UsersSection, username, DomainErrors.SystemTransfer.DuplicateKey);
                }
            }
        }

        private void PlanLookups()
        {
            if (!_options.Includes(SettingsPackageFormat.LookupsSection) || _sections.Lookups is not { } catalogs)
                return;

            var seenCatalogs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var catalog in catalogs)
            {
                var name = catalog.Catalog?.Trim() ?? string.Empty;
                if (name.Length == 0 || !seenCatalogs.Add(name))
                {
                    AddIssue(SettingsPackageFormat.LookupsSection, name, DomainErrors.SystemTransfer.DuplicateKey);
                    continue;
                }

                if (!_targetLookupIds.TryGetValue(name, out var ids))
                {
                    AddIssue(
                        SettingsPackageFormat.LookupsSection,
                        name,
                        DomainErrors.SystemTransfer.LookupCatalogUnknown);
                    continue;
                }

                var seenIds = new HashSet<int>();
                foreach (var entry in catalog.Entries)
                {
                    var key = $"{name}:{entry.Id}";
                    if (!seenIds.Add(entry.Id))
                    {
                        AddIssue(SettingsPackageFormat.LookupsSection, key, DomainErrors.SystemTransfer.DuplicateKey);
                        continue;
                    }

                    if (!ids.Contains(entry.Id))
                    {
                        AddIssue(
                            SettingsPackageFormat.LookupsSection,
                            key,
                            DomainErrors.SystemTransfer.LookupEntryMissing);
                        continue;
                    }

                    _lookups.Add(new PlannedLookupEntry(name, entry, ExistingAction()));
                }
            }
        }

        private void PlanDepartments()
        {
            if (!_options.Includes(SettingsPackageFormat.DepartmentsSection) || _packageDepartments.Count == 0)
                return;

            foreach (var code in _packageDepartments.Keys)
                ValidateDepartmentChain(code);

            foreach (var code in _orderedDepartmentCodes)
                PlanDepartment(_packageDepartments[code]);

            foreach (var (code, error) in _departmentErrors)
            {
                if (error is not null)
                    AddIssue(SettingsPackageFormat.DepartmentsSection, code, error);
            }
        }

        /// <summary>
        /// Validates a department's ancestor chain and appends it to the parents-first order once the
        /// chain is sound. A missing parent and a cycle are reported per department, not only on the
        /// row where the walk started.
        /// </summary>
        private Error? ValidateDepartmentChain(string code)
        {
            if (_departmentErrors.TryGetValue(code, out var known))
                return known;

            if (!_departmentVisiting.Add(code))
                return DomainErrors.SystemTransfer.DepartmentCycle;

            var row = _packageDepartments[code];
            Error? error = null;

            var parentCode = NormalizeCode(row.ParentCode);
            if (parentCode.Length > 0)
            {
                if (string.Equals(parentCode, code, StringComparison.OrdinalIgnoreCase))
                {
                    error = DomainErrors.SystemTransfer.DepartmentCycle;
                }
                else if (!_packageDepartments.ContainsKey(parentCode))
                {
                    error = DomainErrors.SystemTransfer.DepartmentParentMissing;
                }
                else
                {
                    error = ValidateDepartmentChain(parentCode);
                }
            }

            _departmentVisiting.Remove(code);
            _departmentErrors[code] = error;

            if (error is null)
                _orderedDepartmentCodes.Add(code);

            return error;
        }

        private void PlanDepartment(SettingsPackageDepartment row)
        {
            var code = NormalizeCode(row.Code);
            var isAnchor = string.Equals(
                code, SettingsPackageFormat.CentralDiwanCode, StringComparison.OrdinalIgnoreCase);

            if (!row.IsActive && (isAnchor || IsTargetArchiveDiwan(code)))
            {
                AddIssue(
                    SettingsPackageFormat.DepartmentsSection,
                    code,
                    DomainErrors.SystemTransfer.ProtectedDepartment);
                return;
            }

            if (!row.IsActive && HasActivePackageChildren(code))
            {
                AddIssue(
                    SettingsPackageFormat.DepartmentsSection,
                    code,
                    DomainErrors.Department.HasActiveChildren);
                return;
            }

            if (!string.IsNullOrWhiteSpace(row.ManagerEmployeeNumber) &&
                !IsKnownEmployee(row.ManagerEmployeeNumber!))
            {
                AddIssue(
                    SettingsPackageFormat.DepartmentsSection,
                    code,
                    DomainErrors.SystemTransfer.EmployeeUnknown);
                return;
            }

            var targetId = _targetDepartments.TryGetValue(code, out var existing)
                ? existing.DepartmentId
                : (Guid?)null;

            _departments.Add(new PlannedDepartment(
                row,
                targetId.HasValue ? ExistingAction() : ImportRowAction.Create,
                targetId,
                isAnchor ? null : NullIfEmpty(NormalizeCode(row.ParentCode))));
        }

        private void PlanEmployees()
        {
            foreach (var pair in _packageEmployees)
            {
                var key = pair.Key;
                var row = pair.Value;

                if (string.IsNullOrWhiteSpace(row.FullNameAr))
                {
                    AddIssue(
                        SettingsPackageFormat.EmployeesSection,
                        key,
                        DomainErrors.Identity.EmployeeNameEmpty);
                    continue;
                }

                if (!IsKnownDepartment(row.DepartmentCode))
                {
                    AddIssue(
                        SettingsPackageFormat.EmployeesSection,
                        key,
                        DomainErrors.SystemTransfer.DepartmentUnknown);
                    continue;
                }

                var targetId = _targetEmployees.TryGetValue(key, out var existing)
                    ? existing.EmployeeId
                    : (Guid?)null;

                _employees.Add(new PlannedEmployee(
                    row,
                    targetId.HasValue ? ExistingAction() : ImportRowAction.Create,
                    targetId,
                    key));
            }
        }

        private void PlanRoles()
        {
            foreach (var pair in _packageRoles)
            {
                var code = pair.Key;
                var row = pair.Value;
                _targetRoles.TryGetValue(code, out var existing);

                if (existing?.IsSystemRole == true || IsSystemRoleCode(code))
                {
                    _warnings.Add(new ImportWarning(
                        SettingsImportWarningCodes.SystemRoleUntouched,
                        $"The system role '{code}' is defined in this installation and was left unchanged."));
                    _roles.Add(new PlannedRole(row, ImportRowAction.Ignore, existing?.RoleId));
                    continue;
                }

                var unknownPermission = row.Permissions
                    .Select(NormalizeCode)
                    .FirstOrDefault(permission => !_permissionCodes.Contains(permission));

                if (unknownPermission is not null)
                {
                    AddIssue(
                        SettingsPackageFormat.RolesSection,
                        code,
                        DomainErrors.SystemTransfer.PermissionUnknown);
                    continue;
                }

                _roles.Add(new PlannedRole(
                    row,
                    existing is null ? ImportRowAction.Create : ExistingAction(),
                    existing?.RoleId));
            }
        }

        private void PlanUsers()
        {
            foreach (var pair in _packageUsers)
            {
                var username = pair.Key;
                var row = pair.Value;
                _targetUsers.TryGetValue(username, out var existing);

                if (string.Equals(username, SeedAccount.SuperAdminUsername, StringComparison.OrdinalIgnoreCase))
                {
                    _warnings.Add(new ImportWarning(
                        SettingsImportWarningCodes.SuperAdminUntouched,
                        "The seeded superadmin account is never changed by an import."));
                    _users.Add(new PlannedUser(
                        row,
                        ImportRowAction.Ignore,
                        existing?.UserId,
                        Array.Empty<PlannedUserAssignment>()));
                    continue;
                }

                if (!IsKnownDepartment(row.PrimaryDepartmentCode))
                {
                    AddIssue(SettingsPackageFormat.UsersSection, username, DomainErrors.SystemTransfer.DepartmentUnknown);
                    continue;
                }

                if (!string.IsNullOrWhiteSpace(row.EmployeeKey) && !IsKnownEmployee(row.EmployeeKey!))
                {
                    AddIssue(SettingsPackageFormat.UsersSection, username, DomainErrors.SystemTransfer.EmployeeUnknown);
                    continue;
                }

                var unknownRole = row.Roles
                    .Select(NormalizeCode)
                    .FirstOrDefault(code => !_packageRoles.ContainsKey(code) && !_targetRoles.ContainsKey(code));

                if (unknownRole is not null)
                {
                    AddIssue(SettingsPackageFormat.UsersSection, username, DomainErrors.SystemTransfer.RoleUnknown);
                    continue;
                }

                var assignments = PlanAssignments(username, row, existing);
                if (assignments is null)
                    continue;

                var action = existing is null ? ImportRowAction.Create : ExistingAction();
                if (action == ImportRowAction.Create && !_options.TemporaryPasswordProvided)
                {
                    AddIssue(
                        SettingsPackageFormat.UsersSection,
                        username,
                        DomainErrors.SystemTransfer.TemporaryPasswordRequired);
                }

                _users.Add(new PlannedUser(row, action, existing?.UserId, assignments));
            }
        }

        /// <summary>Plans the temporal scopes of one account; null when a scope is invalid.</summary>
        private List<PlannedUserAssignment>? PlanAssignments(
            string username,
            SettingsPackageUser row,
            User? existing)
        {
            var planned = new List<PlannedUserAssignment>(row.DepartmentAssignments.Count);
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var failed = false;

            foreach (var assignment in row.DepartmentAssignments)
            {
                var departmentCode = NormalizeCode(assignment.DepartmentCode);
                var key = $"{username}:{departmentCode}";

                if (!IsKnownDepartment(departmentCode))
                {
                    AddIssue(SettingsPackageFormat.UsersSection, key, DomainErrors.SystemTransfer.DepartmentUnknown);
                    failed = true;
                    continue;
                }

                if (assignment.EndDate is { } endDate && endDate.Date < assignment.StartDate.Date)
                {
                    AddIssue(SettingsPackageFormat.UsersSection, key, DomainErrors.Identity.InvalidDateRange);
                    failed = true;
                    continue;
                }

                if (!seen.Add($"{departmentCode}|{assignment.StartDate:yyyy-MM-dd}"))
                {
                    AddIssue(SettingsPackageFormat.UsersSection, key, DomainErrors.SystemTransfer.DuplicateKey);
                    failed = true;
                    continue;
                }

                var targetAssignmentId = existing?.DepartmentAssignments
                    .FirstOrDefault(candidate =>
                        candidate.StartDate.Date == assignment.StartDate.Date &&
                        DepartmentCode(candidate.DepartmentId) == departmentCode)
                    ?.AssignmentId;

                planned.Add(new PlannedUserAssignment(
                    targetAssignmentId,
                    assignment,
                    targetAssignmentId.HasValue ? ExistingAction() : ImportRowAction.Create));
            }

            return failed ? null : planned;
        }

        private void PlanSettings()
        {
            if (!_options.Includes(SettingsPackageFormat.SettingsSection) ||
                _sections.Settings is not { } row)
            {
                return;
            }

            var centralCode = NormalizeCode(row.CentralDiwanDepartmentCode);
            if (!string.Equals(
                    centralCode,
                    SettingsPackageFormat.CentralDiwanCode,
                    StringComparison.OrdinalIgnoreCase))
            {
                AddIssue(
                    SettingsPackageFormat.SettingsSection,
                    centralCode,
                    DomainErrors.SystemTransfer.CentralDiwanMismatch);
                return;
            }

            if (!IsKnownDepartment(centralCode))
            {
                AddIssue(
                    SettingsPackageFormat.SettingsSection,
                    centralCode,
                    DomainErrors.SystemTransfer.DepartmentUnknown);
                return;
            }

            if (!IsActiveInPlan(centralCode))
            {
                AddIssue(
                    SettingsPackageFormat.SettingsSection,
                    centralCode,
                    DomainErrors.SystemTransfer.ProtectedDepartment);
            }

            if (!string.IsNullOrWhiteSpace(row.ArchiveDiwanDepartmentCode))
            {
                var archiveCode = NormalizeCode(row.ArchiveDiwanDepartmentCode);
                if (!IsKnownDepartment(archiveCode))
                {
                    AddIssue(
                        SettingsPackageFormat.SettingsSection,
                        archiveCode,
                        DomainErrors.SystemTransfer.DepartmentUnknown);
                }
                else if (string.Equals(archiveCode, centralCode, StringComparison.OrdinalIgnoreCase))
                {
                    AddIssue(
                        SettingsPackageFormat.SettingsSection,
                        archiveCode,
                        DomainErrors.InstitutionSetting.ArchiveDiwanSameAsCentral);
                }
                else if (!IsActiveInPlan(archiveCode))
                {
                    AddIssue(
                        SettingsPackageFormat.SettingsSection,
                        archiveCode,
                        DomainErrors.SystemTransfer.ProtectedDepartment);
                }
            }

            if (!string.IsNullOrWhiteSpace(row.ResponsibleEmployeeNumber) &&
                !IsKnownEmployee(row.ResponsibleEmployeeNumber!))
            {
                AddIssue(
                    SettingsPackageFormat.SettingsSection,
                    row.ResponsibleEmployeeNumber!,
                    DomainErrors.SystemTransfer.EmployeeUnknown);
            }

            if (string.IsNullOrWhiteSpace(row.InstitutionNameAr))
            {
                AddIssue(
                    SettingsPackageFormat.SettingsSection,
                    string.Empty,
                    DomainErrors.InstitutionSetting.NameEmpty);
            }

            if (row.NumberingModeId <= 0)
            {
                AddIssue(
                    SettingsPackageFormat.SettingsSection,
                    string.Empty,
                    DomainErrors.InstitutionSetting.NumberingModeEmpty);
            }

            if (row.NumberingResetPolicyId <= 0)
            {
                AddIssue(
                    SettingsPackageFormat.SettingsSection,
                    string.Empty,
                    DomainErrors.InstitutionSetting.ResetPolicyEmpty);
            }

            if (row.Drive is { } drive)
            {
                if (drive.DefaultQuotaBytes <= 0)
                    AddIssue(SettingsPackageFormat.SettingsSection, string.Empty, DomainErrors.Drive.QuotaInvalid);

                if (drive.MaxFileSizeBytes <= 0 || drive.MaxFileSizeBytes > drive.DefaultQuotaBytes)
                    AddIssue(SettingsPackageFormat.SettingsSection, string.Empty, DomainErrors.Drive.MaxFileSizeInvalid);

                if (string.IsNullOrWhiteSpace(drive.AllowedExtensionsCsv))
                    AddIssue(SettingsPackageFormat.SettingsSection, string.Empty, DomainErrors.Drive.ExtensionsEmpty);
            }

            _settings = new PlannedSettings(row, ExistingAction());
        }

        private void PlanUiLabels()
        {
            if (!_options.Includes(SettingsPackageFormat.UiLabelsSection) || _sections.UiLabels is not { } labels)
                return;

            if (!_options.CallerIsSeededSuperAdmin)
            {
                AddIssue(
                    SettingsPackageFormat.UiLabelsSection,
                    string.Empty,
                    DomainErrors.SystemTransfer.UiLabelsNotPermitted);
                return;
            }

            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var label in labels)
            {
                var key = UiLabelOverride.NormalizeKey(label.Key) ?? label.Key;
                if (!seen.Add(key))
                {
                    AddIssue(SettingsPackageFormat.UiLabelsSection, key, DomainErrors.SystemTransfer.DuplicateKey);
                    continue;
                }

                var validation = UiLabelOverride.Create(label.Key, label.Value);
                if (validation.IsFailure)
                {
                    AddIssue(SettingsPackageFormat.UiLabelsSection, key, validation.Error);
                    continue;
                }

                var existing = _targetUiLabels.TryGetValue(key, out var found) ? found : null;
                _uiLabels.Add(new PlannedUiLabel(
                    label,
                    existing is null ? ImportRowAction.Create : ExistingAction(),
                    existing?.LabelId));
            }
        }

        /// <summary>
        /// The installation must keep one active account with the system scope whose roles still grant
        /// <c>USER_MANAGE</c> after the import. It never fires for a realistic package — the seeded
        /// superadmin is always there and always untouched — but it makes that assumption explicit.
        /// </summary>
        private void CheckLastSystemAdministrator()
        {
            var permissionsByRole = new Dictionary<string, IReadOnlyCollection<string>>(StringComparer.OrdinalIgnoreCase);
            foreach (var role in _targetRoles.Values)
                permissionsByRole[role.Code] = role.RolePermissions.Select(grant => grant.PermissionCode).ToList();

            foreach (var planned in _roles)
            {
                if (planned.Action is not (ImportRowAction.Create or ImportRowAction.Update))
                    continue;

                permissionsByRole[NormalizeCode(planned.Row.Code)] = planned.Row.Permissions;
            }

            var roleCodeById = _targetRoles.Values.ToDictionary(role => role.RoleId, role => role.Code);
            var administrators = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);

            foreach (var user in _targetUsers.Values)
            {
                administrators[user.Username] = IsSystemAdministrator(
                    user.UserRoles
                        .Select(userRole => roleCodeById.TryGetValue(userRole.RoleId, out var code) ? code : null)
                        .Where(code => code is not null)
                        .Select(code => code!),
                    user.IsActive,
                    user.ScopeTypeId);
            }

            foreach (var planned in _users)
            {
                if (planned.Action is ImportRowAction.Skip or ImportRowAction.Ignore)
                    continue;

                administrators[NormalizeUsername(planned.Row.Username)] = IsSystemAdministrator(
                    planned.Row.Roles.Select(NormalizeCode),
                    planned.Row.IsActive,
                    planned.Row.ScopeTypeId);
            }

            if (!administrators.Values.Any(isAdministrator => isAdministrator))
            {
                AddIssue(
                    SettingsPackageFormat.UsersSection,
                    string.Empty,
                    DomainErrors.SystemTransfer.LastSystemAdministrator);
            }

            bool IsSystemAdministrator(IEnumerable<string> roleCodes, bool isActive, int scopeTypeId) =>
                isActive &&
                scopeTypeId == UserScopeType.SystemId &&
                roleCodes.Any(code =>
                    permissionsByRole.TryGetValue(code, out var granted) &&
                    granted.Contains(Permissions.UserManage, StringComparer.OrdinalIgnoreCase));
        }

        private ImportRowAction ExistingAction() =>
            _options.ConflictPolicy == ImportConflictPolicy.Skip
                ? ImportRowAction.Skip
                : ImportRowAction.Update;

        private bool IsKnownDepartment(string? code)
        {
            var normalized = NormalizeCode(code);
            return normalized.Length > 0 &&
                   (_packageDepartments.ContainsKey(normalized) || _targetDepartments.ContainsKey(normalized));
        }

        private bool IsKnownEmployee(string key) =>
            _packageEmployees.ContainsKey(key.Trim()) || _targetEmployees.ContainsKey(key.Trim());

        private bool IsTargetArchiveDiwan(string code) =>
            _targetArchiveDiwanCode is not null &&
            string.Equals(_targetArchiveDiwanCode, code, StringComparison.OrdinalIgnoreCase);

        private bool HasActivePackageChildren(string code) =>
            _packageDepartments.Values.Any(department =>
                department.IsActive &&
                string.Equals(
                    NormalizeCode(department.ParentCode), code, StringComparison.OrdinalIgnoreCase));

        /// <summary>Whether a department is active after this import (package row first, target second).</summary>
        private bool IsActiveInPlan(string code) =>
            _packageDepartments.TryGetValue(code, out var packageRow)
                ? packageRow.IsActive
                : _targetDepartments.TryGetValue(code, out var targetRow) && targetRow.IsActive;

        private string? DepartmentCode(Guid departmentId) =>
            _targetDepartmentCodes.TryGetValue(departmentId, out var code) ? code : null;

        private static bool IsSystemRoleCode(string code) =>
            string.Equals(code, AdminRoleCode, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(code, SeedAccount.SuperAdminRoleCode, StringComparison.OrdinalIgnoreCase);

        private static string NormalizeCode(string? value) =>
            value?.Trim().ToUpperInvariant() ?? string.Empty;

        private static string NormalizeUsername(string? value) =>
            value?.Trim().ToLowerInvariant() ?? string.Empty;

        private static string? NullIfEmpty(string value) => value.Length == 0 ? null : value;

        /// <summary>The employee key: the number when there is one, otherwise department code plus Arabic name.</summary>
        private static string? NaturalEmployeeKey(
            string? employeeNumber,
            string? departmentCode,
            string? fullNameAr)
        {
            if (!string.IsNullOrWhiteSpace(employeeNumber))
                return employeeNumber.Trim();

            if (string.IsNullOrWhiteSpace(fullNameAr))
                return null;

            return $"{departmentCode?.Trim()}|{fullNameAr.Trim()}";
        }

        private void AddIssue(string section, string key, Error error) =>
            _issues.Add(new ImportIssue(section, key, error));
    }
}
