using System.Text.Json;
using InstitutionalDiwan.Application.Features.SystemTransfer;
using InstitutionalDiwan.Domain.Common;
using InstitutionalDiwan.Domain.Entities.Correspondence;
using InstitutionalDiwan.Domain.Entities.Identity;
using InstitutionalDiwan.Domain.Entities.Numbering;
using InstitutionalDiwan.Domain.Entities.Organization;
using InstitutionalDiwan.Domain.Entities.Ui;
using InstitutionalDiwan.Domain.Errors;
using InstitutionalDiwan.Tests.Support;

namespace InstitutionalDiwan.Tests.Application;

/// <summary>
/// The export handler must read every configured section out of the repositories and address rows by
/// natural keys only: codes, employee numbers, role codes and usernames. It must never write a
/// password hash, and it must keep the UI label section for the seeded superadmin.
/// </summary>
public sealed class ExportSettingsPackageQueryTests
{
    private sealed record World(
        ExportSettingsPackageQueryHandler Handler,
        FakeUserContext Caller,
        Department Central,
        Department Directorate,
        Employee Employee,
        Role Role,
        User User);

    private static World CreateWorld(bool superAdmin = true, bool includeSetting = true)
    {
        var departments = new FakeDepartmentRepository();
        var employees = new FakeEmployeeRepository();
        var roles = new FakeRoleRepository();
        var users = new FakeUserRepository();
        var lookups = new FakeLookupRepository();
        var labels = new FakeUiLabelOverrideRepository();
        var settings = new FakeInstitutionSettingRepository();

        var central = Department.Create(
            "CENTRAL_DIWAN",
            "الديوان المركزي",
            DepartmentType.CentralDiwanId,
            nameEn: "Central Diwan",
            canSendExternal: true,
            canReceiveExternal: true).Value;
        var directorate = Department.Create(
            "DIR-FIN",
            "مديرية الشؤون المالية",
            DepartmentType.DirectorateId,
            central.DepartmentId,
            nameEn: "Directorate of Financial Affairs").Value;
        departments.Add(central);
        departments.Add(directorate);

        var employee = Employee.Create(
            "نهاد عبد الله الرفاعي",
            central.DepartmentId,
            employeeNumber: "EMP-0001",
            fullNameEn: "Nihad Abdullah Al-Rifai",
            jobTitleId: JobTitle.DirectorGeneralId).Value;
        employees.Add(employee);
        central.AssignManager(employee.EmployeeId);

        var role = Role.Create("DIWAN_OPERATOR", "مشغّل الديوان", "Diwan operator").Value;
        role.GrantPermission(Permissions.DocumentView);
        role.GrantPermission(Permissions.NumberingView);
        roles.Add(role);

        var user = User.Create(
            "Ahmad",
            "hash-not-for-export",
            central.DepartmentId,
            employee.EmployeeId,
            UserScopeType.InstitutionId).Value;
        user.AssignRole(role.RoleId);
        user.AssignDepartmentScope(
            directorate.DepartmentId,
            AssignmentType.AdditionalId,
            includeSubtree: true,
            startDate: new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));
        users.Add(user);

        lookups.Add(
            "document-types",
            DocumentType.Create(DocumentType.BaseRecordId, "Base record", "سجل أساس").Value);
        labels.Add(UiLabelOverride.Create("nav.documents", "الوثائق").Value);

        if (includeSetting)
        {
            settings.Add(InstitutionSetting.Create(
                "الديوان المؤسسي",
                NumberingMode.AutomaticId,
                NumberingResetPolicy.YearlyId,
                institutionNameEn: "Institutional Diwan",
                centralDiwanDepartmentId: central.DepartmentId,
                responsibleEmployeeId: employee.EmployeeId).Value);
        }

        var caller = new FakeUserContext
        {
            IsAuthenticated = true,
            UserId = user.UserId,
            Username = superAdmin ? SeedAccount.SuperAdminUsername : user.Username,
            Roles = new HashSet<string>(StringComparer.Ordinal)
            {
                superAdmin ? SeedAccount.SuperAdminRoleCode : "DIWAN_OPERATOR",
            },
        };

        var handler = new ExportSettingsPackageQueryHandler(
            settings, departments, employees, roles, users, lookups, labels, caller);

        return new World(handler, caller, central, directorate, employee, role, user);
    }

    private static JsonDocument Parse(SettingsPackageExport export) =>
        JsonDocument.Parse(export.Content);

    [Fact]
    public async Task Export_BuildsEverySectionFromTheRepositories()
    {
        var world = CreateWorld();

        var result = await world.Handler.Handle(new ExportSettingsPackageQuery(), CancellationToken.None);

        Assert.True(result.IsSuccess, result.IsFailure ? result.Error.Code : null);
        Assert.StartsWith("institution-settings-", result.Value.FileName, StringComparison.Ordinal);
        Assert.EndsWith(".json", result.Value.FileName, StringComparison.Ordinal);

        using var document = Parse(result.Value);
        var root = document.RootElement;
        Assert.Equal(SettingsPackageFormat.Name, root.GetProperty("format").GetString());
        Assert.Equal(SettingsPackageFormat.CurrentVersion, root.GetProperty("version").GetInt32());
        Assert.Equal("الديوان المؤسسي", root.GetProperty("source").GetProperty("institutionNameAr").GetString());

        var sections = root.GetProperty("sections");

        var settings = sections.GetProperty("settings");
        Assert.Equal("CENTRAL_DIWAN", settings.GetProperty("centralDiwanDepartmentCode").GetString());
        Assert.Equal("EMP-0001", settings.GetProperty("responsibleEmployeeNumber").GetString());
        Assert.Equal(
            NumberingMode.AutomaticId,
            settings.GetProperty("numberingModeId").GetInt32());

        var departments = sections.GetProperty("departments").EnumerateArray().ToList();
        Assert.Equal(new[] { "CENTRAL_DIWAN", "DIR-FIN" }, departments.Select(d => d.GetProperty("code").GetString()));
        var directorate = departments.Single(d => d.GetProperty("code").GetString() == "DIR-FIN");
        Assert.Equal("CENTRAL_DIWAN", directorate.GetProperty("parentCode").GetString());
        Assert.Equal(DepartmentType.DirectorateId, directorate.GetProperty("departmentTypeId").GetInt32());
        var central = departments.Single(d => d.GetProperty("code").GetString() == "CENTRAL_DIWAN");
        Assert.Equal("EMP-0001", central.GetProperty("managerEmployeeNumber").GetString());

        var employee = Assert.Single(sections.GetProperty("employees").EnumerateArray());
        Assert.Equal("EMP-0001", employee.GetProperty("employeeNumber").GetString());
        Assert.Equal("CENTRAL_DIWAN", employee.GetProperty("departmentCode").GetString());

        var role = Assert.Single(sections.GetProperty("roles").EnumerateArray());
        Assert.Equal("DIWAN_OPERATOR", role.GetProperty("code").GetString());
        Assert.Equal(
            new[] { Permissions.DocumentView, Permissions.NumberingView },
            role.GetProperty("permissions").EnumerateArray().Select(p => p.GetString()));

        var user = Assert.Single(sections.GetProperty("users").EnumerateArray());
        Assert.Equal("ahmad", user.GetProperty("username").GetString());
        Assert.Equal("CENTRAL_DIWAN", user.GetProperty("primaryDepartmentCode").GetString());
        Assert.Equal("EMP-0001", user.GetProperty("employeeKey").GetString());
        Assert.Equal("DIWAN_OPERATOR", Assert.Single(user.GetProperty("roles").EnumerateArray()).GetString());
        var assignment = Assert.Single(user.GetProperty("departmentAssignments").EnumerateArray());
        Assert.Equal("DIR-FIN", assignment.GetProperty("departmentCode").GetString());
        Assert.Equal(AssignmentType.AdditionalId, assignment.GetProperty("assignmentTypeId").GetInt32());
        Assert.True(assignment.GetProperty("includeSubtree").GetBoolean());

        var catalog = Assert.Single(sections.GetProperty("lookups").EnumerateArray());
        Assert.Equal("document-types", catalog.GetProperty("catalog").GetString());
        var entry = Assert.Single(catalog.GetProperty("entries").EnumerateArray());
        Assert.Equal(DocumentType.BaseRecordId, entry.GetProperty("id").GetInt32());

        var label = Assert.Single(sections.GetProperty("uiLabels").EnumerateArray());
        Assert.Equal("nav.documents", label.GetProperty("key").GetString());

        Assert.DoesNotContain("hash-not-for-export", result.Value.Content, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("password", result.Value.Content, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("logo", result.Value.Content, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Export_RoundTripsThroughTheSerializer()
    {
        var world = CreateWorld();

        var exported = await world.Handler.Handle(new ExportSettingsPackageQuery(), CancellationToken.None);
        Assert.True(exported.IsSuccess);

        var read = SettingsPackageSerializer.Deserialize(exported.Value.Content);

        Assert.True(read.IsSuccess, read.IsFailure ? read.Error.Code : null);
        Assert.Equal(exported.Value.RowCount, SettingsPackageSerializer.CountRows(read.Value));
        Assert.Equal("ahmad", read.Value.Sections.Users![0].Username);
    }

    [Fact]
    public async Task Export_WithoutTheSeededSuperadmin_LeavesUiLabelsOutByDefault()
    {
        var world = CreateWorld(superAdmin: false);

        var result = await world.Handler.Handle(new ExportSettingsPackageQuery(), CancellationToken.None);

        Assert.True(result.IsSuccess, result.IsFailure ? result.Error.Code : null);
        using var document = Parse(result.Value);
        var sections = document.RootElement.GetProperty("sections");
        Assert.True(sections.TryGetProperty("settings", out _));
        Assert.False(sections.TryGetProperty("uiLabels", out _));
    }

    [Fact]
    public async Task Export_ExplicitUiLabelsForANonSuperadmin_IsForbidden()
    {
        var world = CreateWorld(superAdmin: false);

        var result = await world.Handler.Handle(
            new ExportSettingsPackageQuery(new[] { SettingsPackageFormat.UiLabelsSection }),
            CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(DomainErrors.SystemTransfer.UiLabelsNotPermitted.Code, result.Error.Code);
        Assert.Equal(ErrorType.Forbidden, result.Error.Type);
    }

    [Fact]
    public async Task Export_UnknownSection_IsRejected()
    {
        var world = CreateWorld();

        var result = await world.Handler.Handle(
            new ExportSettingsPackageQuery(new[] { "documents" }), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(DomainErrors.SystemTransfer.SectionUnknown.Code, result.Error.Code);
    }

    [Fact]
    public async Task Export_RequestedSubset_LeavesTheOtherSectionsOut()
    {
        var world = CreateWorld();

        var result = await world.Handler.Handle(
            new ExportSettingsPackageQuery(new[] { "departments,roles" }), CancellationToken.None);

        Assert.True(result.IsSuccess, result.IsFailure ? result.Error.Code : null);
        using var document = Parse(result.Value);
        var sections = document.RootElement.GetProperty("sections");
        Assert.True(sections.TryGetProperty("departments", out _));
        Assert.True(sections.TryGetProperty("roles", out _));
        Assert.False(sections.TryGetProperty("users", out _));
        Assert.False(sections.TryGetProperty("settings", out _));
        Assert.False(sections.TryGetProperty("lookups", out _));
    }

    [Fact]
    public async Task Export_WithoutASettingsRow_IsAConflict()
    {
        var world = CreateWorld(includeSetting: false);

        var result = await world.Handler.Handle(new ExportSettingsPackageQuery(), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(DomainErrors.SystemTransfer.InstitutionSettingMissing.Code, result.Error.Code);
        Assert.Equal(ErrorType.Conflict, result.Error.Type);
    }
}
