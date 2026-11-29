using System.Text.Json;
using InstitutionalDiwan.Application.Features.SystemTransfer;
using InstitutionalDiwan.Domain.Errors;

namespace InstitutionalDiwan.Tests.Application;

/// <summary>
/// Guards the package envelope: the sample file must read back, a written package must read again
/// unchanged, and every documented limit (format, version, section name, size, nesting, rows) must
/// reject with its own error instead of a parser exception.
/// </summary>
public sealed class SettingsPackageSerializerTests
{
    private const string MinimalPackage =
        """{"format":"institutionaldiwan.settings","version":1,"exportedAt":"2026-11-29T09:12:00Z","sections":{}}""";

    [Fact]
    public void SamplePackage_ReadsBack()
    {
        var result = SettingsPackageSerializer.Deserialize(File.ReadAllText(SamplePath()));

        Assert.True(result.IsSuccess, result.IsFailure ? result.Error.Code : null);
        Assert.Equal(SettingsPackageFormat.Name, result.Value.Format);
        Assert.Equal(SettingsPackageFormat.CurrentVersion, result.Value.Version);
        Assert.Equal("الديوان المؤسسي", result.Value.Sections.Settings!.InstitutionNameAr);
        Assert.Equal("CENTRAL_DIWAN", result.Value.Sections.Settings.CentralDiwanDepartmentCode);
        Assert.Equal(2, result.Value.Sections.Departments!.Count);
        Assert.Single(result.Value.Sections.Users!);
    }

    [Fact]
    public void WrittenPackage_ReadsBackUnchanged()
    {
        var first = SettingsPackageSerializer.Deserialize(File.ReadAllText(SamplePath()));
        Assert.True(first.IsSuccess);

        var second = SettingsPackageSerializer.Deserialize(
            SettingsPackageSerializer.Serialize(first.Value));

        Assert.True(second.IsSuccess, second.IsFailure ? second.Error.Code : null);
        Assert.Equal(
            SettingsPackageSerializer.CountRows(first.Value),
            SettingsPackageSerializer.CountRows(second.Value));
        Assert.Equal(
            first.Value.Sections.Departments!.Select(department => department.Code),
            second.Value.Sections.Departments!.Select(department => department.Code));
        Assert.Equal(
            first.Value.Sections.Users![0].DepartmentAssignments[0].StartDate,
            second.Value.Sections.Users![0].DepartmentAssignments[0].StartDate);
        Assert.Equal(
            first.Value.Sections.Lookups!.Sum(catalog => catalog.Entries.Count),
            second.Value.Sections.Lookups!.Sum(catalog => catalog.Entries.Count));
    }

    [Fact]
    public void SerializedPackage_KeepsArabicReadable()
    {
        var result = SettingsPackageSerializer.Deserialize(File.ReadAllText(SamplePath()));
        Assert.True(result.IsSuccess);

        var json = SettingsPackageSerializer.Serialize(result.Value);

        Assert.Contains("الديوان المركزي", json);
        Assert.DoesNotContain("\\u", json);
    }

    [Fact]
    public void EmptyText_IsRejected()
    {
        var result = SettingsPackageSerializer.Deserialize("  ");

        Assert.True(result.IsFailure);
        Assert.Equal(DomainErrors.SystemTransfer.PackageEmpty.Code, result.Error.Code);
    }

    [Fact]
    public void InvalidJson_IsRejectedAsForeignFormat()
    {
        var result = SettingsPackageSerializer.Deserialize("{not json");

        Assert.True(result.IsFailure);
        Assert.Equal(DomainErrors.SystemTransfer.FormatUnknown.Code, result.Error.Code);
    }

    [Theory]
    [InlineData("""{"format":"other.settings","version":1,"sections":{}}""")]
    [InlineData("""{"version":1,"sections":{}}""")]
    [InlineData("""{"format":"institutionaldiwan.settings","version":0,"sections":{}}""")]
    [InlineData("""{"format":"institutionaldiwan.settings","version":"1","sections":{}}""")]
    [InlineData("[]")]
    public void ForeignEnvelope_IsRejected(string json)
    {
        var result = SettingsPackageSerializer.Deserialize(json);

        Assert.True(result.IsFailure);
        Assert.Equal(DomainErrors.SystemTransfer.FormatUnknown.Code, result.Error.Code);
    }

    [Fact]
    public void NewerVersion_IsRejected()
    {
        var json = MinimalPackage.Replace("\"version\":1", "\"version\":2", StringComparison.Ordinal);

        var result = SettingsPackageSerializer.Deserialize(json);

        Assert.True(result.IsFailure);
        Assert.Equal(DomainErrors.SystemTransfer.VersionUnsupported.Code, result.Error.Code);
    }

    [Fact]
    public void UnknownSection_IsRejected()
    {
        var json = MinimalPackage.Replace(
            "\"sections\":{}", "\"sections\":{\"documents\":[]}", StringComparison.Ordinal);

        var result = SettingsPackageSerializer.Deserialize(json);

        Assert.True(result.IsFailure);
        Assert.Equal(DomainErrors.SystemTransfer.SectionUnknown.Code, result.Error.Code);
    }

    [Fact]
    public void SectionNames_AreCaseInsensitive()
    {
        var json = MinimalPackage.Replace(
            "\"sections\":{}", "\"sections\":{\"UILABELS\":[]}", StringComparison.Ordinal);

        var result = SettingsPackageSerializer.Deserialize(json);

        Assert.True(result.IsSuccess, result.IsFailure ? result.Error.Code : null);
    }

    [Fact]
    public void ExcessiveNesting_IsRejected()
    {
        var nesting = new string('[', SettingsPackageFormat.MaxDepth + 1) +
                      new string(']', SettingsPackageFormat.MaxDepth + 1);
        var json = $"{{\"format\":\"institutionaldiwan.settings\",\"version\":1,\"sections\":{nesting}}}";

        var result = SettingsPackageSerializer.Deserialize(json);

        Assert.True(result.IsFailure);
        Assert.Equal(DomainErrors.SystemTransfer.FormatUnknown.Code, result.Error.Code);
    }

    [Fact]
    public void OversizedText_IsRejected()
    {
        var json = $"{{\"format\":\"institutionaldiwan.settings\",\"version\":1,\"sections\":{{}},\"pad\":\"{new string('a', SettingsPackageFormat.MaxBytes)}\"}}";

        var result = SettingsPackageSerializer.Deserialize(json);

        Assert.True(result.IsFailure);
        Assert.Equal(DomainErrors.SystemTransfer.PackageTooLarge.Code, result.Error.Code);
    }

    [Fact]
    public void CountRows_CountsSettingsReferencesAndUserScopes()
    {
        var package = new SettingsPackage
        {
            Sections = new SettingsPackageSections
            {
                Settings = new SettingsPackageSettings { InstitutionNameAr = "الديوان" },
                Lookups =
                [
                    new SettingsPackageLookupCatalog
                    {
                        Catalog = "document-types",
                        Entries =
                        [
                            new SettingsPackageLookupEntry { Id = 1, Desc = "Base record", DescAr = "سجل أساس" },
                            new SettingsPackageLookupEntry { Id = 2, Desc = "Other", DescAr = "آخر" },
                        ],
                    },
                ],
                Departments = [new SettingsPackageDepartment { Code = "CENTRAL_DIWAN", NameAr = "الديوان" }],
                Roles = [new SettingsPackageRole { Code = "X", NameAr = "دور" }],
                Users =
                [
                    new SettingsPackageUser
                    {
                        Username = "someone",
                        DepartmentAssignments =
                        [
                            new SettingsPackageDepartmentAssignment { DepartmentCode = "CENTRAL_DIWAN" },
                        ],
                    },
                ],
                UiLabels = [new SettingsPackageUiLabel { Key = "nav.documents", Value = "الوثائق" }],
            },
        };

        Assert.Equal(1 + 2 + 1 + 1 + (1 + 1) + 1, SettingsPackageSerializer.CountRows(package));
    }

    [Fact]
    public void ValidMinimalPackage_IsAccepted()
    {
        var result = SettingsPackageSerializer.Deserialize(MinimalPackage);

        Assert.True(result.IsSuccess, result.IsFailure ? result.Error.Code : null);
        Assert.Null(result.Value.Sections.Departments);
        Assert.Equal(0, SettingsPackageSerializer.CountRows(result.Value));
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
}
