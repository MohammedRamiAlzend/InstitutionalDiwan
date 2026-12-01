using InstitutionalDiwan.Application.Abstractions.Authentication;
using InstitutionalDiwan.Application.Abstractions.Messaging;
using InstitutionalDiwan.Domain.Common;
using InstitutionalDiwan.Domain.Entities.Identity;
using InstitutionalDiwan.Domain.Entities.Organization;
using InstitutionalDiwan.Domain.Entities.Ui;
using InstitutionalDiwan.Domain.Errors;
using InstitutionalDiwan.Domain.Repositories;

namespace InstitutionalDiwan.Application.Features.SystemTransfer;

/// <summary>
/// Exports the institution's configuration as a portable package. <paramref name="Sections"/> is a
/// list of section names (any casing, commas allowed); null or empty means every section the caller
/// may read — <c>uiLabels</c> is left out for anyone but the seeded superadmin.
/// </summary>
public sealed record ExportSettingsPackageQuery(IReadOnlyList<string>? Sections = null)
    : IQuery<SettingsPackageExport>;

/// <summary>The serialized package, the download name, and the number of rows it carries.</summary>
public sealed record SettingsPackageExport(string Content, string FileName, int RowCount);

internal sealed class ExportSettingsPackageQueryHandler
    : IQueryHandler<ExportSettingsPackageQuery, SettingsPackageExport>
{
    private readonly IInstitutionSettingRepository _settings;
    private readonly IDepartmentRepository _departments;
    private readonly IEmployeeRepository _employees;
    private readonly IRoleRepository _roles;
    private readonly IUserRepository _users;
    private readonly ILookupRepository _lookups;
    private readonly IUiLabelOverrideRepository _uiLabels;
    private readonly IUserContext _userContext;

    public ExportSettingsPackageQueryHandler(
        IInstitutionSettingRepository settings,
        IDepartmentRepository departments,
        IEmployeeRepository employees,
        IRoleRepository roles,
        IUserRepository users,
        ILookupRepository lookups,
        IUiLabelOverrideRepository uiLabels,
        IUserContext userContext)
    {
        _settings = settings;
        _departments = departments;
        _employees = employees;
        _roles = roles;
        _users = users;
        _lookups = lookups;
        _uiLabels = uiLabels;
        _userContext = userContext;
    }

    public async Task<Result<SettingsPackageExport>> Handle(
        ExportSettingsPackageQuery request,
        CancellationToken cancellationToken)
    {
        var requested = ResolveSections(request.Sections);
        if (requested.IsFailure)
            return Result.Failure<SettingsPackageExport>(requested.Error);

        var sections = requested.Value;

        var setting = await _settings.GetSingletonAsync(cancellationToken);
        if (setting is null)
            return Result.Failure<SettingsPackageExport>(DomainErrors.SystemTransfer.InstitutionSettingMissing);

        var now = DateTime.UtcNow;
        var departments = await _departments.ListAllAsync(cancellationToken);
        var employees = await _employees.ListAllAsync(cancellationToken);
        var roles = sections.Contains(SettingsPackageFormat.RolesSection) ||
                    sections.Contains(SettingsPackageFormat.UsersSection)
            ? await _roles.ListAllAsync(cancellationToken)
            : Array.Empty<Role>();

        var departmentsById = departments.ToDictionary(department => department.DepartmentId);
        var employeesById = employees.ToDictionary(employee => employee.EmployeeId);

        var package = new SettingsPackage
        {
            ExportedAt = now,
            Source = new SettingsPackageSource
            {
                InstitutionNameAr = setting.InstitutionNameAr,
                InstitutionNameEn = setting.InstitutionNameEn,
            },
            Sections = new SettingsPackageSections
            {
                Settings = sections.Contains(SettingsPackageFormat.SettingsSection)
                    ? MapSettings(setting, departmentsById, employeesById)
                    : null,
                Lookups = sections.Contains(SettingsPackageFormat.LookupsSection)
                    ? await MapLookupsAsync(cancellationToken)
                    : null,
                Departments = sections.Contains(SettingsPackageFormat.DepartmentsSection)
                    ? MapDepartments(departments, departmentsById, employeesById)
                    : null,
                Employees = sections.Contains(SettingsPackageFormat.EmployeesSection)
                    ? MapEmployees(employees, departmentsById)
                    : null,
                Roles = sections.Contains(SettingsPackageFormat.RolesSection)
                    ? MapRoles(roles)
                    : null,
                Users = sections.Contains(SettingsPackageFormat.UsersSection)
                    ? MapUsers(
                        await _users.ListAllAsync(cancellationToken),
                        roles,
                        departmentsById,
                        employeesById)
                    : null,
                UiLabels = sections.Contains(SettingsPackageFormat.UiLabelsSection)
                    ? MapUiLabels(await _uiLabels.ListAllAsync(cancellationToken))
                    : null,
            },
        };

        var rowCount = SettingsPackageSerializer.CountRows(package);
        if (rowCount > SettingsPackageFormat.MaxRows)
            return Result.Failure<SettingsPackageExport>(DomainErrors.SystemTransfer.PackageTooLarge);

        var fileName =
            $"{SettingsPackageFormat.FileNamePrefix}-{now:yyyyMMdd-HHmm}.json";

        return Result.Success(new SettingsPackageExport(
            SettingsPackageSerializer.Serialize(package), fileName, rowCount));
    }

    /// <summary>
    /// Turns the requested names into the canonical section set, rejecting an unknown name and any
    /// explicit request for <c>uiLabels</c> from an account that is not the seeded superadmin.
    /// </summary>
    private Result<IReadOnlySet<string>> ResolveSections(IReadOnlyList<string>? requested)
    {
        var names = requested?
            .SelectMany(entry => entry.Split(
                ',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            .ToList() ?? new List<string>();

        var sections = new HashSet<string>(StringComparer.Ordinal);
        foreach (var name in names)
        {
            var canonical = SettingsPackageFormat.NormalizeSection(name);
            if (canonical is null)
                return Result.Failure<IReadOnlySet<string>>(DomainErrors.SystemTransfer.SectionUnknown);

            sections.Add(canonical);
        }

        if (sections.Count == 0)
        {
            sections.UnionWith(SettingsPackageFormat.SectionNames);
            if (!CallerIsSeededSuperAdmin)
                sections.Remove(SettingsPackageFormat.UiLabelsSection);
        }
        else if (sections.Contains(SettingsPackageFormat.UiLabelsSection) && !CallerIsSeededSuperAdmin)
        {
            return Result.Failure<IReadOnlySet<string>>(DomainErrors.SystemTransfer.UiLabelsNotPermitted);
        }

        return Result.Success<IReadOnlySet<string>>(sections);
    }

    private bool CallerIsSeededSuperAdmin =>
        string.Equals(_userContext.Username, SeedAccount.SuperAdminUsername, StringComparison.OrdinalIgnoreCase) &&
        _userContext.Roles.Contains(SeedAccount.SuperAdminRoleCode);

    private static SettingsPackageSettings MapSettings(
        InstitutionSetting setting,
        IReadOnlyDictionary<Guid, Department> departmentsById,
        IReadOnlyDictionary<Guid, Employee> employeesById) =>
        new()
        {
            InstitutionNameAr = setting.InstitutionNameAr,
            InstitutionNameEn = setting.InstitutionNameEn,
            DefaultTimezone = setting.DefaultTimezone,
            NumberingModeId = setting.NumberingModeId,
            NumberingResetPolicyId = setting.NumberingResetPolicyId,
            CentralDiwanDepartmentCode = DepartmentCode(setting.CentralDiwanDepartmentId, departmentsById),
            ArchiveDiwanDepartmentCode = DepartmentCode(setting.ArchiveDiwanDepartmentId, departmentsById),
            ResponsibleEmployeeNumber = setting.ResponsibleEmployeeId is { } employeeId &&
                                        employeesById.TryGetValue(employeeId, out var employee)
                ? employee.EmployeeNumber
                : null,
            OtherDiwansMayCreateDocuments = setting.OtherDiwansMayCreateDocuments,
            RequireCentralDiwanRouting = setting.RequireCentralDiwanRouting,
            DefaultAnnualPaidLeaveDays = setting.DefaultAnnualPaidLeaveDays,
            Drive = new SettingsPackageDriveSettings
            {
                DefaultQuotaBytes = setting.DriveDefaultQuotaBytes,
                MaxFileSizeBytes = setting.DriveMaxFileSizeBytes,
                AllowedExtensionsCsv = setting.DriveAllowedExtensionsCsv,
            },
        };

    private async Task<IReadOnlyList<SettingsPackageLookupCatalog>> MapLookupsAsync(
        CancellationToken cancellationToken)
    {
        // Every supported catalog is exported, empty ones included, so the file states which
        // reference tables the source installation knew about.
        var catalogs = new List<SettingsPackageLookupCatalog>();
        foreach (var catalog in _lookups.GetSupportedCatalogs().OrderBy(key => key, StringComparer.Ordinal))
        {
            var entries = await _lookups.ListAsync(catalog, includeInactive: true, cancellationToken);
            catalogs.Add(new SettingsPackageLookupCatalog
            {
                Catalog = catalog,
                Entries = entries
                    .OrderBy(entry => entry.Id)
                    .Select(entry => new SettingsPackageLookupEntry
                    {
                        Id = entry.Id,
                        Desc = entry.Desc,
                        DescAr = entry.DescAr,
                        IsActive = entry.IsActive,
                        IsDefault = entry.IsDefault,
                    })
                    .ToList(),
            });
        }

        return catalogs;
    }

    private static IReadOnlyList<SettingsPackageDepartment> MapDepartments(
        IReadOnlyList<Department> departments,
        IReadOnlyDictionary<Guid, Department> departmentsById,
        IReadOnlyDictionary<Guid, Employee> employeesById) =>
        departments
            .OrderBy(department => department.Code, StringComparer.Ordinal)
            .Select(department => new SettingsPackageDepartment
            {
                Code = department.Code,
                NameAr = department.NameAr,
                NameEn = department.NameEn,
                DepartmentTypeId = department.DepartmentTypeId,
                ParentCode = DepartmentCode(department.ParentDepartmentId, departmentsById),
                ManagerEmployeeNumber = department.ManagerEmployeeId is { } managerId &&
                                        employeesById.TryGetValue(managerId, out var manager)
                    ? manager.EmployeeNumber
                    : null,
                CanSendExternal = department.CanSendExternal,
                CanReceiveExternal = department.CanReceiveExternal,
                IsActive = department.IsActive,
                Notes = department.Notes,
            })
            .ToList();

    private static IReadOnlyList<SettingsPackageEmployee> MapEmployees(
        IReadOnlyList<Employee> employees,
        IReadOnlyDictionary<Guid, Department> departmentsById) =>
        employees
            .OrderBy(employee => employee.EmployeeNumber, StringComparer.Ordinal)
            .ThenBy(employee => employee.FullNameAr, StringComparer.Ordinal)
            .Select(employee => new SettingsPackageEmployee
            {
                EmployeeNumber = employee.EmployeeNumber,
                FullNameAr = employee.FullNameAr,
                FullNameEn = employee.FullNameEn,
                DepartmentCode = departmentsById.TryGetValue(employee.DepartmentId, out var department)
                    ? department.Code
                    : string.Empty,
                HireDate = employee.HireDate,
                ContractTypeId = employee.ContractTypeId,
                NationalId = employee.NationalId,
                JobTitleId = employee.JobTitleId,
                Email = employee.Email,
                Phone = employee.Phone,
                IsActive = employee.IsActive,
            })
            .ToList();

    private static IReadOnlyList<SettingsPackageRole> MapRoles(IReadOnlyList<Role> roles) =>
        roles
            .OrderBy(role => role.Code, StringComparer.Ordinal)
            .Select(role => new SettingsPackageRole
            {
                Code = role.Code,
                NameAr = role.NameAr,
                NameEn = role.NameEn,
                Description = role.Description,
                Permissions = role.RolePermissions
                    .Select(permission => permission.PermissionCode)
                    .OrderBy(code => code, StringComparer.Ordinal)
                    .ToList(),
            })
            .ToList();

    private static IReadOnlyList<SettingsPackageUser> MapUsers(
        IReadOnlyList<User> users,
        IReadOnlyList<Role> roles,
        IReadOnlyDictionary<Guid, Department> departmentsById,
        IReadOnlyDictionary<Guid, Employee> employeesById)
    {
        var roleCodes = roles.ToDictionary(role => role.RoleId, role => role.Code);

        return users
            .OrderBy(user => user.Username, StringComparer.Ordinal)
            .Select(user => new SettingsPackageUser
            {
                Username = user.Username,
                PrimaryDepartmentCode = departmentsById.TryGetValue(user.PrimaryDepartmentId, out var department)
                    ? department.Code
                    : string.Empty,
                EmployeeKey = user.EmployeeId is { } employeeId &&
                              employeesById.TryGetValue(employeeId, out var employee)
                    ? NaturalEmployeeKey(employee, departmentsById)
                    : null,
                ScopeTypeId = user.ScopeTypeId,
                IsActive = user.IsActive,
                Roles = user.UserRoles
                    .Select(userRole => roleCodes.TryGetValue(userRole.RoleId, out var code) ? code : null)
                    .Where(code => code is not null)
                    .Select(code => code!)
                    .OrderBy(code => code, StringComparer.Ordinal)
                    .ToList(),
                DepartmentAssignments = user.DepartmentAssignments
                    .OrderBy(assignment => assignment.StartDate)
                    .ThenBy(assignment => assignment.DepartmentId)
                    .Select(assignment => new SettingsPackageDepartmentAssignment
                    {
                        DepartmentCode = departmentsById.TryGetValue(assignment.DepartmentId, out var scope)
                            ? scope.Code
                            : string.Empty,
                        AssignmentTypeId = assignment.AssignmentTypeId,
                        IncludeSubtree = assignment.IncludeSubtree,
                        StartDate = assignment.StartDate,
                        EndDate = assignment.EndDate,
                        IsActive = assignment.IsActive,
                    })
                    .ToList(),
            })
            .ToList();
    }

    private static IReadOnlyList<SettingsPackageUiLabel> MapUiLabels(
        IReadOnlyList<UiLabelOverride> labels) =>
        labels
            .OrderBy(label => label.Key, StringComparer.Ordinal)
            .Select(label => new SettingsPackageUiLabel { Key = label.Key, Value = label.Value })
            .ToList();

    /// <summary>
    /// The key the employee section uses: the employee number when there is one, otherwise the
    /// department code joined to the Arabic name — the same fallback the importer matches by.
    /// </summary>
    private static string? NaturalEmployeeKey(
        Employee employee,
        IReadOnlyDictionary<Guid, Department> departmentsById) =>
        employee.EmployeeNumber ??
        (departmentsById.TryGetValue(employee.DepartmentId, out var department)
            ? $"{department.Code}|{employee.FullNameAr}"
            : null);

    private static string? DepartmentCode(
        Guid? departmentId,
        IReadOnlyDictionary<Guid, Department> departmentsById) =>
        departmentId is { } id && departmentsById.TryGetValue(id, out var department)
            ? department.Code
            : null;
}
