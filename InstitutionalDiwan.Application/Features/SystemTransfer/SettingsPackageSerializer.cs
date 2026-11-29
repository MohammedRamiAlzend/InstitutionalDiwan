using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using InstitutionalDiwan.Domain.Common;
using InstitutionalDiwan.Domain.Errors;

namespace InstitutionalDiwan.Application.Features.SystemTransfer;

/// <summary>
/// Reads and writes the version-1 settings package. The serializer owns the envelope — format
/// marker, version, section names, size, nesting and row limits — and never validates the meaning of
/// a row; matching rows against an installation is the importer's job.
/// </summary>
public static class SettingsPackageSerializer
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        // Keep Arabic names readable in the downloaded file instead of \u escapes.
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    /// <summary>Writes the package as indented camel-case JSON that keeps Arabic text readable.</summary>
    public static string Serialize(SettingsPackage package) =>
        JsonSerializer.Serialize(package, Options);

    /// <summary>
    /// Reads a package, rejecting an empty or oversized file, invalid JSON, excessive nesting, a
    /// foreign format, a newer version, an unknown section and too many rows.
    /// </summary>
    public static Result<SettingsPackage> Deserialize(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return Result.Failure<SettingsPackage>(DomainErrors.SystemTransfer.PackageEmpty);

        if (Encoding.UTF8.GetByteCount(json) > SettingsPackageFormat.MaxBytes)
            return Result.Failure<SettingsPackage>(DomainErrors.SystemTransfer.PackageTooLarge);

        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(
                json,
                new JsonDocumentOptions { MaxDepth = SettingsPackageFormat.MaxDepth });
        }
        catch (JsonException)
        {
            return Result.Failure<SettingsPackage>(DomainErrors.SystemTransfer.FormatUnknown);
        }

        using (document)
        {
            var root = document.RootElement;

            if (root.ValueKind != JsonValueKind.Object ||
                !root.TryGetProperty("format", out var format) ||
                format.ValueKind != JsonValueKind.String ||
                !string.Equals(format.GetString(), SettingsPackageFormat.Name, StringComparison.Ordinal))
            {
                return Result.Failure<SettingsPackage>(DomainErrors.SystemTransfer.FormatUnknown);
            }

            if (!root.TryGetProperty("version", out var version) ||
                version.ValueKind != JsonValueKind.Number ||
                !version.TryGetInt32(out var versionNumber) ||
                versionNumber <= 0)
            {
                return Result.Failure<SettingsPackage>(DomainErrors.SystemTransfer.FormatUnknown);
            }

            if (versionNumber > SettingsPackageFormat.CurrentVersion)
                return Result.Failure<SettingsPackage>(DomainErrors.SystemTransfer.VersionUnsupported);

            if (root.TryGetProperty("sections", out var sections) &&
                sections.ValueKind == JsonValueKind.Object)
            {
                foreach (var section in sections.EnumerateObject())
                {
                    if (SettingsPackageFormat.NormalizeSection(section.Name) is null)
                        return Result.Failure<SettingsPackage>(DomainErrors.SystemTransfer.SectionUnknown);
                }
            }

            SettingsPackage? package;
            try
            {
                package = JsonSerializer.Deserialize<SettingsPackage>(root.GetRawText(), Options);
            }
            catch (JsonException)
            {
                return Result.Failure<SettingsPackage>(DomainErrors.SystemTransfer.FormatUnknown);
            }

            if (package is null)
                return Result.Failure<SettingsPackage>(DomainErrors.SystemTransfer.FormatUnknown);

            if (CountRows(package) > SettingsPackageFormat.MaxRows)
                return Result.Failure<SettingsPackage>(DomainErrors.SystemTransfer.PackageTooLarge);

            return Result.Success(package);
        }
    }

    /// <summary>
    /// Counts the package's rows the way the 20,000-row limit means them: one for the settings row,
    /// one per reference entry, and one per department, employee, role, user, user scope and label.
    /// </summary>
    public static int CountRows(SettingsPackage package)
    {
        var sections = package.Sections;
        return (sections.Settings is null ? 0 : 1)
               + (sections.Lookups?.Sum(catalog => catalog.Entries.Count) ?? 0)
               + (sections.Departments?.Count ?? 0)
               + (sections.Employees?.Count ?? 0)
               + (sections.Roles?.Count ?? 0)
               + (sections.Users?.Sum(user => 1 + user.DepartmentAssignments.Count) ?? 0)
               + (sections.UiLabels?.Count ?? 0);
    }
}
