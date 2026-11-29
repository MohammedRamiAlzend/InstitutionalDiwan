using InstitutionalDiwan.Application.Features.SystemTransfer;
using InstitutionalDiwan.Domain.Common;
using InstitutionalDiwan.Domain.Entities.Correspondence;
using InstitutionalDiwan.Domain.Entities.Identity;
using InstitutionalDiwan.Domain.Entities.Numbering;
using InstitutionalDiwan.Domain.Entities.Organization;
using InstitutionalDiwan.Domain.Entities.Ui;
using InstitutionalDiwan.Domain.Errors;

namespace InstitutionalDiwan.Tests.Application;

/// <summary>
/// The planner is pure, so every rule of the import is pinned here: the update/skip policy per entity,
/// natural-key matching, parents-first department order, and every guard (identity anchor, protected
/// departments, system roles, superadmin, unknown references, the temporary password, UI-label
/// permission and the last system administrator).
/// </summary>
public sealed class SettingsImportPlannerTests
{
    [Fact]
    public void Plan_SamplePackageAgainstAPristineInstallation_PlansEverySection()
    {
        var sample = LoadSamplePackage();
        var installation = Pristine();

        var plan = SettingsImportPlanner.Plan(
            sample,
            installation.Target(),
            new SettingsImportOptions
            {
                TemporaryPasswordProvided = true,
                CallerIsSeededSuperAdmin = true,
            });

        Assert.True(plan.CanApply);
        Assert.Empty(plan.Issues);
        Assert.Empty(plan.Warnings);

        // Departments run parents-first, whatever order the file used.
        Assert.Equal(
            new[] { SettingsPackageFormat.CentralDiwanCode, "DIR-FIN" },
            plan.Departments.Select(department => department.Row.Code));
        Assert.Equal(ImportRowAction.Update, plan.Departments[0].Action); // the seeded anchor
        Assert.Equal(ImportRowAction.Create, plan.Departments[1].Action);
        Assert.Equal(installation.Central.DepartmentId, plan.Departments[0].TargetId);

        var employee = Assert.Single(plan.Employees);
        Assert.Equal("EMP-0001", employee.Key);
        Assert.Equal(ImportRowAction.Create, employee.Action);

        var role = Assert.Single(plan.Roles);
        Assert.Equal("DIWAN_OPERATOR", role.Row.Code);
        Assert.Equal(ImportRowAction.Create, role.Action);

        var user = Assert.Single(plan.Users);
        Assert.Equal("ahmad", user.Row.Username);
        Assert.Equal(ImportRowAction.Create, user.Action);
        var assignment = Assert.Single(user.Assignments);
        Assert.Equal("DIR-FIN", assignment.Row.DepartmentCode);
        Assert.Equal(ImportRowAction.Create, assignment.Action);

        Assert.NotNull(plan.Settings);
        Assert.Equal(ImportRowAction.Update, plan.Settings!.Action);

        Assert.Equal(3, plan.Lookups.Count); // one document type plus two statuses
        Assert.All(plan.Lookups, lookup => Assert.Equal(ImportRowAction.Update, lookup.Action));

        var label = Assert.Single(plan.UiLabels);
        Assert.Equal("nav.documents", label.Row.Key);
        Assert.Equal(ImportRowAction.Create, label.Action);
    }

    [Fact]
    public void Plan_SkipPolicy_LeavesExistingRowsAlone()
    {
        var installation = Pristine();
        installation.Roles.Add(RoleEntity("DIWAN_OPERATOR"));
        installation.UiLabels.Add(UiLabelOverride.Create("nav.documents", "الوثائق").Value);

        var plan = SettingsImportPlanner.Plan(
            OverlappingPackage(),
            installation.Target(),
            new SettingsImportOptions
            {
                ConflictPolicy = ImportConflictPolicy.Skip,
                CallerIsSeededSuperAdmin = true,
            });

        Assert.True(plan.CanApply);
        Assert.Equal(ImportRowAction.Skip, Assert.Single(plan.Departments).Action);
        Assert.Equal(ImportRowAction.Skip, Assert.Single(plan.Roles).Action);
        Assert.Equal(ImportRowAction.Skip, Assert.Single(plan.UiLabels).Action);
        Assert.Equal(ImportRowAction.Skip, plan.Settings!.Action);
        Assert.All(plan.Lookups, lookup => Assert.Equal(ImportRowAction.Skip, lookup.Action));
    }

    [Fact]
    public void Plan_UpdatePolicy_UpdatesExistingRows()
    {
        var installation = Pristine();
        installation.Roles.Add(RoleEntity("DIWAN_OPERATOR"));
        installation.UiLabels.Add(UiLabelOverride.Create("nav.documents", "الوثائق").Value);

        var plan = SettingsImportPlanner.Plan(
            OverlappingPackage(),
            installation.Target(),
            new SettingsImportOptions { CallerIsSeededSuperAdmin = true });

        Assert.True(plan.CanApply);
        Assert.Equal(ImportRowAction.Update, Assert.Single(plan.Departments).Action);
        Assert.Equal(ImportRowAction.Update, Assert.Single(plan.Roles).Action);
        Assert.Equal(ImportRowAction.Update, Assert.Single(plan.UiLabels).Action);
        Assert.Equal(ImportRowAction.Update, plan.Settings!.Action);
        Assert.All(plan.Lookups, lookup => Assert.Equal(ImportRowAction.Update, lookup.Action));
    }

    [Fact]
    public void Plan_OrdersDepartmentsParentsFirst()
    {
        var installation = Pristine();

        var plan = SettingsImportPlanner.Plan(
            PackageWith(new SettingsPackageSections
            {
                Departments = new[]
                {
                    DepartmentRow("DIR-CHILD", parent: "DIR-PARENT"),
                    DepartmentRow("DIR-PARENT", parent: SettingsPackageFormat.CentralDiwanCode),
                    DepartmentRow(SettingsPackageFormat.CentralDiwanCode),
                },
            }),
            installation.Target(),
            new SettingsImportOptions());

        Assert.True(plan.CanApply);
        Assert.Equal(
            new[] { SettingsPackageFormat.CentralDiwanCode, "DIR-PARENT", "DIR-CHILD" },
            plan.Departments.Select(department => department.Row.Code));
        Assert.Equal("DIR-PARENT", plan.Departments[2].ParentCode);
        Assert.Null(plan.Departments[0].ParentCode); // the anchor stays the root
    }

    [Fact]
    public void Plan_AReferenceOutsideTheFile_IsReportedPerSection()
    {
        var installation = Pristine();

        var plan = SettingsImportPlanner.Plan(
            PackageWith(new SettingsPackageSections
            {
                Departments = new[] { DepartmentRow("DIR-A", parent: "DIR-MISSING", manager: "EMP-404") },
                Employees = new[] { EmployeeRow("EMP-1", departmentCode: "DIR-NOPE") },
                Roles = new[] { RoleRow("R-1", permissions: new[] { "NOT_A_PERMISSION" }) },
                Users = new[]
                {
                    UserRow("ahmad", primaryDepartmentCode: "DIR-NOPE"),
                    UserRow(
                        "sami",
                        roles: new[] { "R-404" },
                        assignments: new[] { AssignmentRow("DIR-NOPE") }),
                },
            }),
            installation.Target(),
            new SettingsImportOptions { TemporaryPasswordProvided = true });

        Assert.False(plan.CanApply);
        Assert.Contains(plan.Issues, issue =>
            issue.Section == SettingsPackageFormat.DepartmentsSection &&
            issue.Key == "DIR-A" &&
            issue.Error == DomainErrors.SystemTransfer.DepartmentParentMissing);
        Assert.Contains(plan.Issues, issue =>
            issue.Section == SettingsPackageFormat.EmployeesSection &&
            issue.Error == DomainErrors.SystemTransfer.DepartmentUnknown);
        Assert.Contains(plan.Issues, issue =>
            issue.Section == SettingsPackageFormat.RolesSection &&
            issue.Error == DomainErrors.SystemTransfer.PermissionUnknown);
        Assert.Contains(plan.Issues, issue =>
            issue.Key == "ahmad" && issue.Error == DomainErrors.SystemTransfer.DepartmentUnknown);
        Assert.Contains(plan.Issues, issue =>
            issue.Key == "sami" && issue.Error == DomainErrors.SystemTransfer.RoleUnknown);
    }

    [Fact]
    public void Plan_UnknownManager_IsReported()
    {
        var installation = Pristine();

        var plan = SettingsImportPlanner.Plan(
            PackageWith(new SettingsPackageSections
            {
                Departments = new[] { DepartmentRow("DIR-A", manager: "EMP-404") },
            }),
            installation.Target(),
            new SettingsImportOptions());

        Assert.Contains(plan.Issues, issue =>
            issue.Section == SettingsPackageFormat.DepartmentsSection &&
            issue.Key == "DIR-A" &&
            issue.Error == DomainErrors.SystemTransfer.EmployeeUnknown);
        Assert.Empty(plan.Departments);
    }

    [Fact]
    public void Plan_UnknownEmployeeForAUser_IsReported()
    {
        var plan = SettingsImportPlanner.Plan(
            PackageWith(new SettingsPackageSections
            {
                Users = new[] { UserRow("ahmad", employeeKey: "EMP-404") },
            }),
            Pristine().Target(),
            new SettingsImportOptions { TemporaryPasswordProvided = true });

        Assert.Contains(plan.Issues, issue =>
            issue.Key == "ahmad" && issue.Error == DomainErrors.SystemTransfer.EmployeeUnknown);
        Assert.Empty(plan.Users);
    }

    [Fact]
    public void Plan_AUserScopeOutsideTheFile_IsReported()
    {
        var plan = SettingsImportPlanner.Plan(
            PackageWith(new SettingsPackageSections
            {
                Users = new[]
                {
                    UserRow("ahmad", assignments: new[] { AssignmentRow("DIR-NOPE") }),
                },
            }),
            Pristine().Target(),
            new SettingsImportOptions { TemporaryPasswordProvided = true });

        Assert.Contains(plan.Issues, issue =>
            issue.Section == SettingsPackageFormat.UsersSection &&
            issue.Key == "ahmad:DIR-NOPE" &&
            issue.Error == DomainErrors.SystemTransfer.DepartmentUnknown);
        Assert.Empty(plan.Users);
    }

    [Fact]
    public void Plan_DepartmentCycle_IsReportedOnEveryRowOfTheLoop()
    {
        var plan = SettingsImportPlanner.Plan(
            PackageWith(new SettingsPackageSections
            {
                Departments = new[]
                {
                    DepartmentRow("DIR-A", parent: "DIR-B"),
                    DepartmentRow("DIR-B", parent: "DIR-A"),
                },
            }),
            Pristine().Target(),
            new SettingsImportOptions());

        Assert.False(plan.CanApply);
        Assert.Empty(plan.Departments);
        Assert.Equal(
            new[] { "DIR-A", "DIR-B" },
            plan.Issues
                .Where(issue => issue.Error == DomainErrors.SystemTransfer.DepartmentCycle)
                .Select(issue => issue.Key)
                .OrderBy(key => key, StringComparer.Ordinal));
    }

    [Fact]
    public void Plan_DuplicateDepartmentCodes_AreReported()
    {
        var plan = SettingsImportPlanner.Plan(
            PackageWith(new SettingsPackageSections
            {
                Departments = new[]
                {
                    DepartmentRow(SettingsPackageFormat.CentralDiwanCode),
                    DepartmentRow(SettingsPackageFormat.CentralDiwanCode),
                },
            }),
            Pristine().Target(),
            new SettingsImportOptions());

        Assert.Contains(plan.Issues, issue =>
            issue.Section == SettingsPackageFormat.DepartmentsSection &&
            issue.Error == DomainErrors.SystemTransfer.DuplicateKey);
        Assert.Single(plan.Departments);
    }

    [Fact]
    public void Plan_DeactivatingTheCentralDiwan_IsProtected()
    {
        var plan = SettingsImportPlanner.Plan(
            PackageWith(new SettingsPackageSections
            {
                Departments = new[]
                {
                    DepartmentRow(SettingsPackageFormat.CentralDiwanCode, isActive: false),
                },
            }),
            Pristine().Target(),
            new SettingsImportOptions());

        Assert.Contains(plan.Issues, issue =>
            issue.Key == SettingsPackageFormat.CentralDiwanCode &&
            issue.Error == DomainErrors.SystemTransfer.ProtectedDepartment);
        Assert.Empty(plan.Departments);
    }

    [Fact]
    public void Plan_DeactivatingTheArchiveDiwan_IsProtected()
    {
        var installation = Pristine();
        var archive = Department.Create(
            "DIR-ARC",
            "ديوان الحفظ",
            DepartmentType.DirectorateId,
            installation.Central.DepartmentId).Value;
        installation.Departments.Add(archive);
        installation.Setting!.SetArchiveDiwan(archive.DepartmentId);

        var plan = SettingsImportPlanner.Plan(
            PackageWith(new SettingsPackageSections
            {
                Departments = new[] { DepartmentRow("DIR-ARC", isActive: false) },
            }),
            installation.Target(),
            new SettingsImportOptions());

        Assert.Contains(plan.Issues, issue =>
            issue.Key == "DIR-ARC" &&
            issue.Error == DomainErrors.SystemTransfer.ProtectedDepartment);
        Assert.Empty(plan.Departments);
    }

    [Fact]
    public void Plan_DeactivatingADepartmentWithActiveChildren_IsReported()
    {
        var plan = SettingsImportPlanner.Plan(
            PackageWith(new SettingsPackageSections
            {
                Departments = new[]
                {
                    DepartmentRow("DIR-PARENT", isActive: false),
                    DepartmentRow("DIR-CHILD", parent: "DIR-PARENT"),
                },
            }),
            Pristine().Target(),
            new SettingsImportOptions());

        Assert.Contains(plan.Issues, issue =>
            issue.Key == "DIR-PARENT" &&
            issue.Error == DomainErrors.Department.HasActiveChildren);
        Assert.DoesNotContain(plan.Departments, department => department.Row.Code == "DIR-PARENT");
    }

    [Fact]
    public void Plan_ACentralDiwanOtherThanTheAnchor_IsRefused()
    {
        var plan = SettingsImportPlanner.Plan(
            PackageWith(new SettingsPackageSections
            {
                Settings = SettingsRow(centralDiwanCode: "HQ"),
            }),
            Pristine().Target(),
            new SettingsImportOptions());

        Assert.Contains(plan.Issues, issue =>
            issue.Section == SettingsPackageFormat.SettingsSection &&
            issue.Error == DomainErrors.SystemTransfer.CentralDiwanMismatch);
        Assert.Null(plan.Settings);
    }

    [Fact]
    public void Plan_ANewAccountWithoutATemporaryPassword_IsRefused()
    {
        var plan = SettingsImportPlanner.Plan(
            PackageWith(new SettingsPackageSections
            {
                Users = new[] { UserRow("ahmad") },
            }),
            Pristine().Target(),
            new SettingsImportOptions());

        Assert.Contains(plan.Issues, issue =>
            issue.Section == SettingsPackageFormat.UsersSection &&
            issue.Key == "ahmad" &&
            issue.Error == DomainErrors.SystemTransfer.TemporaryPasswordRequired);
    }

    [Fact]
    public void Plan_UiLabelsFromANonSuperadmin_AreRefused()
    {
        var plan = SettingsImportPlanner.Plan(
            PackageWith(new SettingsPackageSections
            {
                UiLabels = new[] { new SettingsPackageUiLabel { Key = "nav.documents", Value = "الوثائق" } },
            }),
            Pristine().Target(),
            new SettingsImportOptions());

        Assert.Contains(plan.Issues, issue =>
            issue.Section == SettingsPackageFormat.UiLabelsSection &&
            issue.Error == DomainErrors.SystemTransfer.UiLabelsNotPermitted);
        Assert.Empty(plan.UiLabels);
    }

    [Fact]
    public void Plan_UnknownLookupCatalogAndEntry_AreReported()
    {
        var plan = SettingsImportPlanner.Plan(
            PackageWith(new SettingsPackageSections
            {
                Lookups = new[]
                {
                    new SettingsPackageLookupCatalog
                    {
                        Catalog = "document-types",
                        Entries = new[] { LookupEntry(99) },
                    },
                    new SettingsPackageLookupCatalog
                    {
                        Catalog = "no-such-catalog",
                        Entries = new[] { LookupEntry(1) },
                    },
                },
            }),
            Pristine().Target(),
            new SettingsImportOptions());

        Assert.Contains(plan.Issues, issue =>
            issue.Key == "document-types:99" &&
            issue.Error == DomainErrors.SystemTransfer.LookupEntryMissing);
        Assert.Contains(plan.Issues, issue =>
            issue.Key == "no-such-catalog" &&
            issue.Error == DomainErrors.SystemTransfer.LookupCatalogUnknown);
        Assert.Empty(plan.Lookups);
    }

    [Fact]
    public void Plan_SystemRoles_AreLeftUntouchedWithAWarning()
    {
        var plan = SettingsImportPlanner.Plan(
            PackageWith(new SettingsPackageSections
            {
                Roles = new[] { RoleRow("ADMIN", permissions: new[] { Permissions.UserManage }) },
            }),
            Pristine().Target(),
            new SettingsImportOptions());

        Assert.True(plan.CanApply);
        var role = Assert.Single(plan.Roles);
        Assert.Equal(ImportRowAction.Ignore, role.Action);
        Assert.Contains(plan.Warnings, warning =>
            warning.Code == SettingsImportWarningCodes.SystemRoleUntouched);
    }

    [Fact]
    public void Plan_TheSeededSuperAdmin_IsLeftUntouchedWithAWarning()
    {
        var installation = Pristine();

        var plan = SettingsImportPlanner.Plan(
            PackageWith(new SettingsPackageSections
            {
                Users = new[]
                {
                    UserRow(
                        SeedAccount.SuperAdminUsername,
                        primaryDepartmentCode: "DIR-404",
                        isActive: false),
                },
            }),
            installation.Target(),
            new SettingsImportOptions());

        Assert.True(plan.CanApply);
        var user = Assert.Single(plan.Users);
        Assert.Equal(ImportRowAction.Ignore, user.Action);
        Assert.Equal(installation.SuperAdmin.UserId, user.TargetId);
        Assert.Contains(plan.Warnings, warning =>
            warning.Code == SettingsImportWarningCodes.SuperAdminUntouched);
    }

    [Fact]
    public void Plan_LeavingNoSystemAdministrator_IsRefused()
    {
        var installation = Pristine();
        installation.Users.Clear();

        var plan = SettingsImportPlanner.Plan(
            PackageWith(new SettingsPackageSections()),
            installation.Target(),
            new SettingsImportOptions());

        Assert.Contains(plan.Issues, issue =>
            issue.Section == SettingsPackageFormat.UsersSection &&
            issue.Error == DomainErrors.SystemTransfer.LastSystemAdministrator);
    }

    [Fact]
    public void Plan_WithoutASettingsRow_IsRefused()
    {
        var installation = Pristine();
        installation.Setting = null;

        var plan = SettingsImportPlanner.Plan(
            PackageWith(new SettingsPackageSections()),
            installation.Target(),
            new SettingsImportOptions());

        Assert.Contains(plan.Issues, issue =>
            issue.Section == SettingsPackageFormat.SettingsSection &&
            issue.Error == DomainErrors.SystemTransfer.InstitutionSettingMissing);
    }

    [Fact]
    public void Plan_OnlyTheRequestedSections_ArePlanned()
    {
        var plan = SettingsImportPlanner.Plan(
            LoadSamplePackage(),
            Pristine().Target(),
            new SettingsImportOptions
            {
                Sections = new[] { SettingsPackageFormat.DepartmentsSection },
                TemporaryPasswordProvided = true,
                CallerIsSeededSuperAdmin = true,
            });

        Assert.True(plan.CanApply);
        Assert.Equal(2, plan.Departments.Count);
        Assert.Empty(plan.Employees);
        Assert.Empty(plan.Roles);
        Assert.Empty(plan.Users);
        Assert.Empty(plan.Lookups);
        Assert.Empty(plan.UiLabels);
        Assert.Null(plan.Settings);
    }

    [Fact]
    public void Plan_RejectsAnEmployeeWhoseDepartmentIsNotInTheFileOrTheTarget()
    {
        var plan = SettingsImportPlanner.Plan(
            PackageWith(new SettingsPackageSections
            {
                Employees = new[] { EmployeeRow("EMP-1", departmentCode: "DIR-NOPE") },
            }),
            Pristine().Target(),
            new SettingsImportOptions());

        Assert.Contains(plan.Issues, issue =>
            issue.Section == SettingsPackageFormat.EmployeesSection &&
            issue.Key == "EMP-1" &&
            issue.Error == DomainErrors.SystemTransfer.DepartmentUnknown);
        Assert.Empty(plan.Employees);
    }

    // ---- helpers -----------------------------------------------------------

    private sealed class Installation
    {
        public Department Central { get; init; } = null!;
        public Role SuperAdminRole { get; init; } = null!;
        public User SuperAdmin { get; init; } = null!;
        public InstitutionSetting? Setting { get; set; }
        public List<Department> Departments { get; } = new();
        public List<Employee> Employees { get; } = new();
        public List<Role> Roles { get; } = new();
        public List<User> Users { get; } = new();
        public List<UiLabelOverride> UiLabels { get; } = new();
        public Dictionary<string, IReadOnlyList<LookupEntity>> Lookups { get; } =
            new(StringComparer.OrdinalIgnoreCase);

        public SettingsImportTarget Target() => new()
        {
            Setting = Setting,
            Departments = Departments,
            Employees = Employees,
            Roles = Roles,
            Users = Users,
            Lookups = Lookups,
            PermissionCodes = Permissions.All,
            UiLabels = UiLabels,
        };
    }

    /// <summary>A target in the state <c>Seeding:Mode=None</c> leaves it: the anchor, the seeds and superadmin.</summary>
    private static Installation Pristine()
    {
        var central = Department.Create(
            SettingsPackageFormat.CentralDiwanCode,
            "الديوان المركزي",
            DepartmentType.CentralDiwanId,
            canSendExternal: true,
            canReceiveExternal: true).Value;

        var superAdminRole = Role.Create(
            SeedAccount.SuperAdminRoleCode,
            "المدير الأعلى",
            isSystemRole: true).Value;
        foreach (var permission in Permissions.All)
            superAdminRole.GrantPermission(permission);

        var superAdmin = User.Create(
            SeedAccount.SuperAdminUsername,
            "hash",
            central.DepartmentId,
            scopeTypeId: UserScopeType.SystemId).Value;
        superAdmin.AssignRole(superAdminRole.RoleId);

        var installation = new Installation
        {
            Central = central,
            SuperAdminRole = superAdminRole,
            SuperAdmin = superAdmin,
            Setting = InstitutionSetting.Create(
                "الديوان المؤسسي",
                NumberingMode.AutomaticId,
                NumberingResetPolicy.YearlyId,
                centralDiwanDepartmentId: central.DepartmentId).Value,
        };

        installation.Departments.Add(central);
        installation.Roles.Add(superAdminRole);
        installation.Users.Add(superAdmin);

        installation.Lookups["document-types"] = new List<LookupEntity>
        {
            DocumentType.Create(DocumentType.BaseRecordId, "Base record", "سجل أساس").Value,
        };
        installation.Lookups["document-status-types"] = new List<LookupEntity>
        {
            DocumentStatusType.Create(DocumentStatusType.DraftId, "Draft", "مسودة").Value,
            DocumentStatusType.Create(DocumentStatusType.RegisteredId, "Registered", "مسجل").Value,
        };

        return installation;
    }

    private static SettingsPackage LoadSamplePackage()
    {
        var read = SettingsPackageSerializer.Deserialize(File.ReadAllText(SamplePath()));
        Assert.True(read.IsSuccess, read.IsFailure ? read.Error.Code : null);
        return read.Value;
    }

    private static string SamplePath()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null &&
               !File.Exists(Path.Combine(directory.FullName, "InstitutionalDiwan.slnx")))
        {
            directory = directory.Parent;
        }

        if (directory is null)
            throw new InvalidOperationException("The repository root (InstitutionalDiwan.slnx) was not found above the test output folder.");

        return Path.Combine(directory.FullName, "examples", "settings-package.sample.json");
    }

    private static SettingsPackage PackageWith(SettingsPackageSections sections) => new()
    {
        ExportedAt = new DateTime(2026, 11, 29, 9, 0, 0, DateTimeKind.Utc),
        Sections = sections,
    };

    /// <summary>A package whose every row already exists in <see cref="Pristine"/>.</summary>
    private static SettingsPackage OverlappingPackage() => PackageWith(new SettingsPackageSections
    {
        Settings = SettingsRow(),
        Lookups = new[]
        {
            new SettingsPackageLookupCatalog
            {
                Catalog = "document-types",
                Entries = new[] { LookupEntry(DocumentType.BaseRecordId) },
            },
        },
        Departments = new[] { DepartmentRow(SettingsPackageFormat.CentralDiwanCode) },
        Roles = new[] { RoleRow("DIWAN_OPERATOR") },
        UiLabels = new[] { new SettingsPackageUiLabel { Key = "nav.documents", Value = "الوثائق" } },
    });

    private static SettingsPackageSettings SettingsRow(string centralDiwanCode = "CENTRAL_DIWAN") => new()
    {
        InstitutionNameAr = "الديوان المؤسسي",
        InstitutionNameEn = "Institutional Diwan",
        DefaultTimezone = "Asia/Damascus",
        NumberingModeId = NumberingMode.AutomaticId,
        NumberingResetPolicyId = NumberingResetPolicy.YearlyId,
        CentralDiwanDepartmentCode = centralDiwanCode,
        OtherDiwansMayCreateDocuments = true,
        RequireCentralDiwanRouting = true,
        Drive = new SettingsPackageDriveSettings
        {
            DefaultQuotaBytes = InstitutionSetting.DefaultDriveQuotaBytes,
            MaxFileSizeBytes = InstitutionSetting.DefaultDriveMaxFileSizeBytes,
            AllowedExtensionsCsv = InstitutionSetting.DefaultDriveAllowedExtensionsCsv,
        },
    };

    private static SettingsPackageDepartment DepartmentRow(
        string code,
        string? parent = null,
        bool isActive = true,
        string? manager = null) => new()
    {
        Code = code,
        NameAr = $"قسم {code}",
        DepartmentTypeId = DepartmentType.DirectorateId,
        ParentCode = parent,
        ManagerEmployeeNumber = manager,
        IsActive = isActive,
    };

    private static SettingsPackageEmployee EmployeeRow(
        string number,
        string departmentCode = "CENTRAL_DIWAN") => new()
    {
        EmployeeNumber = number,
        FullNameAr = $"موظف {number}",
        DepartmentCode = departmentCode,
        IsActive = true,
    };

    private static SettingsPackageRole RoleRow(
        string code,
        IReadOnlyList<string>? permissions = null) => new()
    {
        Code = code,
        NameAr = $"دور {code}",
        Permissions = permissions ?? new[] { Permissions.DocumentView },
    };

    private static SettingsPackageUser UserRow(
        string username,
        string primaryDepartmentCode = "CENTRAL_DIWAN",
        string? employeeKey = null,
        IReadOnlyList<string>? roles = null,
        IReadOnlyList<SettingsPackageDepartmentAssignment>? assignments = null,
        bool isActive = true) => new()
    {
        Username = username,
        PrimaryDepartmentCode = primaryDepartmentCode,
        EmployeeKey = employeeKey,
        ScopeTypeId = UserScopeType.DepartmentId,
        IsActive = isActive,
        Roles = roles ?? Array.Empty<string>(),
        DepartmentAssignments = assignments ?? Array.Empty<SettingsPackageDepartmentAssignment>(),
    };

    private static SettingsPackageDepartmentAssignment AssignmentRow(
        string departmentCode,
        string? startDate = null) => new()
    {
        DepartmentCode = departmentCode,
        AssignmentTypeId = AssignmentType.AdditionalId,
        IncludeSubtree = true,
        StartDate = startDate is null
            ? new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            : DateTime.Parse(startDate, System.Globalization.CultureInfo.InvariantCulture),
    };

    private static SettingsPackageLookupEntry LookupEntry(int id) => new()
    {
        Id = id,
        Desc = $"Entry {id}",
        DescAr = $"مدخل {id}",
        IsActive = true,
    };

    private static Role RoleEntity(string code)
    {
        var role = Role.Create(code, $"دور {code}").Value;
        role.GrantPermission(Permissions.DocumentView);
        return role;
    }
}
