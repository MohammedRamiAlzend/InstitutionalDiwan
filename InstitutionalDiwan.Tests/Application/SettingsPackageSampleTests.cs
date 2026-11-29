using System.Text.Json;
using InstitutionalDiwan.Domain.Entities.Correspondence;
using InstitutionalDiwan.Domain.Entities.Identity;
using InstitutionalDiwan.Domain.Entities.Numbering;
using InstitutionalDiwan.Domain.Entities.Organization;
using InstitutionalDiwan.Infrastructure.Persistence.Repositories;

namespace InstitutionalDiwan.Tests.Application;

/// <summary>
/// Guards the version-1 sample package shipped in <c>examples/settings-package.sample.json</c>: it
/// must stay parseable, carry the documented sections and references that resolve inside the file,
/// and never gain a logo or a secret. Phase 2 reuses the sample as the serializer's golden file.
/// </summary>
public sealed class SettingsPackageSampleTests
{
    private static readonly string[] SectionNames =
    {
        "settings", "lookups", "departments", "employees", "roles", "users", "uiLabels",
    };

    [Fact]
    public void SamplePackage_DeclaresFormatAndVersion()
    {
        using var document = ParseSample();
        var root = document.RootElement;

        Assert.Equal("institutionaldiwan.settings", root.GetProperty("format").GetString());
        Assert.Equal(1, root.GetProperty("version").GetInt32());
        Assert.False(string.IsNullOrWhiteSpace(root.GetProperty("exportedAt").GetString()));
    }

    [Fact]
    public void SamplePackage_CarriesEveryDocumentedSection()
    {
        using var document = ParseSample();
        var sections = document.RootElement.GetProperty("sections");

        foreach (var name in SectionNames)
            Assert.True(sections.TryGetProperty(name, out _), $"The sample package is missing the '{name}' section.");
    }

    [Fact]
    public void SamplePackage_NamesNoLogoAndNoSecret()
    {
        var text = File.ReadAllText(SamplePath());

        foreach (var forbidden in new[] { "logo", "logoPath", "passwordHash", "temporaryPassword", "lastLoginAt" })
            Assert.DoesNotContain(forbidden, text, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void SamplePackage_ReferencesResolveInsideTheFile()
    {
        using var document = ParseSample();
        var sections = document.RootElement.GetProperty("sections");

        var departmentCodes = sections.GetProperty("departments").EnumerateArray()
            .Select(department => department.GetProperty("code").GetString()!)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var employeeKeys = sections.GetProperty("employees").EnumerateArray()
            .Select(employee => employee.GetProperty("employeeNumber").GetString()!)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var roleCodes = sections.GetProperty("roles").EnumerateArray()
            .Select(role => role.GetProperty("code").GetString()!)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        // The Central Diwan is the installation's identity anchor and must be the seeded root.
        var settings = sections.GetProperty("settings");
        var centralDiwanCode = settings.GetProperty("centralDiwanDepartmentCode").GetString();
        Assert.Equal("CENTRAL_DIWAN", centralDiwanCode);
        var centralDiwan = sections.GetProperty("departments").EnumerateArray()
            .Single(department => department.GetProperty("code").GetString() == centralDiwanCode);
        Assert.Equal(JsonValueKind.Null, centralDiwan.GetProperty("parentCode").ValueKind);
        Assert.Equal(5, centralDiwan.GetProperty("departmentTypeId").GetInt32());

        // Archive diwan, when present, must be another package department.
        if (settings.GetProperty("archiveDiwanDepartmentCode").ValueKind != JsonValueKind.Null)
            Assert.Contains(
                settings.GetProperty("archiveDiwanDepartmentCode").GetString(),
                departmentCodes,
                StringComparer.OrdinalIgnoreCase);

        // Responsible employee, when present, must be part of the package.
        if (settings.GetProperty("responsibleEmployeeNumber").ValueKind != JsonValueKind.Null)
            Assert.Contains(
                settings.GetProperty("responsibleEmployeeNumber").GetString(),
                employeeKeys,
                StringComparer.OrdinalIgnoreCase);

        foreach (var department in sections.GetProperty("departments").EnumerateArray())
        {
            if (department.GetProperty("parentCode").ValueKind != JsonValueKind.Null)
                Assert.Contains(
                    department.GetProperty("parentCode").GetString(),
                    departmentCodes,
                    StringComparer.OrdinalIgnoreCase);
        }

        foreach (var user in sections.GetProperty("users").EnumerateArray())
        {
            Assert.Contains(
                user.GetProperty("primaryDepartmentCode").GetString(),
                departmentCodes,
                StringComparer.OrdinalIgnoreCase);

            if (user.GetProperty("employeeKey").ValueKind != JsonValueKind.Null)
                Assert.Contains(
                    user.GetProperty("employeeKey").GetString(),
                    employeeKeys,
                    StringComparer.OrdinalIgnoreCase);

            foreach (var role in user.GetProperty("roles").EnumerateArray())
            {
                var code = role.GetString()!;
                // Seeded system roles come from the installation, not from the package.
                Assert.True(
                    roleCodes.Contains(code) || code is "ADMIN" or "USER" or "SUPER_ADMIN",
                    $"User '{user.GetProperty("username").GetString()}' names the unknown role '{code}'.");
            }

            foreach (var assignment in user.GetProperty("departmentAssignments").EnumerateArray())
                Assert.Contains(
                    assignment.GetProperty("departmentCode").GetString(),
                    departmentCodes,
                    StringComparer.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public void SamplePackage_LookupIdsMatchTheSeededCatalogs()
    {
        using var document = ParseSample();
        var sections = document.RootElement.GetProperty("sections");

        foreach (var catalog in sections.GetProperty("lookups").EnumerateArray())
        {
            var name = catalog.GetProperty("catalog").GetString()!;
            Assert.True(
                LookupCatalog.TryGet(name, out _),
                $"The sample package names the unknown lookup catalog '{name}'.");
        }

        // The sample's reference entries must carry the ids and labels the seeders install, otherwise
        // an import would relabel a seeded row instead of matching it.
        var documentTypes = LookupEntries(sections, "document-types");
        var baseRecord = Assert.Single(documentTypes);
        Assert.Equal(DocumentType.BaseRecordId, baseRecord.GetProperty("id").GetInt32());
        Assert.Equal("Base record", baseRecord.GetProperty("desc").GetString());
        Assert.Equal("سجل أساس", baseRecord.GetProperty("descAr").GetString());
        Assert.True(baseRecord.GetProperty("isDefault").GetBoolean());

        var statuses = LookupEntries(sections, "document-status-types");
        Assert.Equal(
            new[] { DocumentStatusType.DraftId, DocumentStatusType.RegisteredId },
            statuses.Select(entry => entry.GetProperty("id").GetInt32()).ToArray());
        Assert.Equal("Draft", statuses[0].GetProperty("desc").GetString());
        Assert.Equal("مسودة", statuses[0].GetProperty("descAr").GetString());
        Assert.Equal("Registered", statuses[1].GetProperty("desc").GetString());
        Assert.Equal("مسجل", statuses[1].GetProperty("descAr").GetString());
    }

    [Fact]
    public void SamplePackage_SettingIdsMatchTheSeededLookups()
    {
        using var document = ParseSample();
        var sections = document.RootElement.GetProperty("sections");
        var settings = sections.GetProperty("settings");

        Assert.Equal(NumberingMode.AutomaticId, settings.GetProperty("numberingModeId").GetInt32());
        Assert.Equal(NumberingResetPolicy.YearlyId, settings.GetProperty("numberingResetPolicyId").GetInt32());

        var directorate = sections.GetProperty("departments").EnumerateArray()
            .Single(department => department.GetProperty("code").GetString() == "DIR-FIN");
        Assert.Equal(DepartmentType.DirectorateId, directorate.GetProperty("departmentTypeId").GetInt32());

        var user = sections.GetProperty("users").EnumerateArray().Single();
        Assert.Equal(UserScopeType.InstitutionId, user.GetProperty("scopeTypeId").GetInt32());
        Assert.Equal(
            AssignmentType.AdditionalId,
            user.GetProperty("departmentAssignments").EnumerateArray().Single()
                .GetProperty("assignmentTypeId").GetInt32());
    }

    private static List<JsonElement> LookupEntries(JsonElement sections, string catalog) =>
        sections.GetProperty("lookups").EnumerateArray()
            .Single(entry => entry.GetProperty("catalog").GetString() == catalog)
            .GetProperty("entries").EnumerateArray()
            .ToList();

    private static JsonDocument ParseSample() => JsonDocument.Parse(File.ReadAllText(SamplePath()));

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
}
