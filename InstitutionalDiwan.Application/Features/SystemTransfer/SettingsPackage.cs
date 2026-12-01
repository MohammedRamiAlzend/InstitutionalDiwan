using InstitutionalDiwan.Domain.Common;

namespace InstitutionalDiwan.Application.Features.SystemTransfer;

/// <summary>
/// Wire constants of the portable institution-settings package: the format marker, the version this
/// installation writes and reads, the limits, and the section names.
/// </summary>
public static class SettingsPackageFormat
{
    /// <summary>Marker stored in <see cref="SettingsPackage.Format"/>; anything else is not a package.</summary>
    public const string Name = "institutionaldiwan.settings";

    /// <summary>The only layout version this installation writes and accepts.</summary>
    public const int CurrentVersion = 1;

    /// <summary>Largest accepted package, in UTF-8 bytes.</summary>
    public const int MaxBytes = 5 * 1024 * 1024;

    /// <summary>Largest accepted number of rows across every section.</summary>
    public const int MaxRows = 20_000;

    /// <summary>Longest accepted free text (a name, a note, a description).</summary>
    public const int MaxTextLength = 2_000;

    /// <summary>Deepest JSON nesting accepted while reading a package.</summary>
    public const int MaxDepth = 16;

    /// <summary>Stem of the downloaded file; the timestamp is appended.</summary>
    public const string FileNamePrefix = "institution-settings";

    /// <summary>
    /// The code of the root department every installation seeds. It is the identity anchor of a
    /// package: an import refuses a file whose Central Diwan is anything else.
    /// </summary>
    public const string CentralDiwanCode = "CENTRAL_DIWAN";

    public const string SettingsSection = "settings";
    public const string LookupsSection = "lookups";
    public const string DepartmentsSection = "departments";
    public const string EmployeesSection = "employees";
    public const string RolesSection = "roles";
    public const string UsersSection = "users";
    public const string UiLabelsSection = "uiLabels";

    /// <summary>Every section a package may carry, in import order.</summary>
    public static readonly IReadOnlyList<string> SectionNames = new[]
    {
        SettingsSection,
        LookupsSection,
        DepartmentsSection,
        EmployeesSection,
        RolesSection,
        UsersSection,
        UiLabelsSection,
    };

    /// <summary>True when <paramref name="name"/> is one of <see cref="SectionNames"/>; returns its canonical spelling.</summary>
    public static string? NormalizeSection(string? name) =>
        string.IsNullOrWhiteSpace(name)
            ? null
            : SectionNames.FirstOrDefault(
                section => string.Equals(section, name.Trim(), StringComparison.OrdinalIgnoreCase));
}

/// <summary>
/// One portable institution-settings file: who exported it, when, and the sections it carries.
/// A section is present only when it was exported; an absent section is never touched on import.
/// No logo, password hash, session token or local file path ever belongs here.
/// </summary>
public sealed record SettingsPackage
{
    public string Format { get; init; } = SettingsPackageFormat.Name;

    public int Version { get; init; } = SettingsPackageFormat.CurrentVersion;

    public DateTime ExportedAt { get; init; }

    public SettingsPackageSource Source { get; init; } = new();

    public SettingsPackageSections Sections { get; init; } = new();
}

/// <summary>Where the file came from, for a human reading it; the importer trusts nothing here.</summary>
public sealed record SettingsPackageSource
{
    public string? InstitutionNameAr { get; init; }

    public string? InstitutionNameEn { get; init; }
}

/// <summary>The optional sections of a package. A null section was not exported.</summary>
public sealed record SettingsPackageSections
{
    public SettingsPackageSettings? Settings { get; init; }

    public IReadOnlyList<SettingsPackageLookupCatalog>? Lookups { get; init; }

    public IReadOnlyList<SettingsPackageDepartment>? Departments { get; init; }

    public IReadOnlyList<SettingsPackageEmployee>? Employees { get; init; }

    public IReadOnlyList<SettingsPackageRole>? Roles { get; init; }

    public IReadOnlyList<SettingsPackageUser>? Users { get; init; }

    public IReadOnlyList<SettingsPackageUiLabel>? UiLabels { get; init; }
}

/// <summary>The singleton institution settings plus the Drive defaults that live on the same row.</summary>
public sealed record SettingsPackageSettings
{
    public string InstitutionNameAr { get; init; } = string.Empty;

    public string? InstitutionNameEn { get; init; }

    public string? DefaultTimezone { get; init; }

    public int NumberingModeId { get; init; }

    public int NumberingResetPolicyId { get; init; }

    /// <summary>Code of the Central Diwan; it must be the seeded <c>CENTRAL_DIWAN</c> on import.</summary>
    public string? CentralDiwanDepartmentCode { get; init; }

    public string? ArchiveDiwanDepartmentCode { get; init; }

    public string? ResponsibleEmployeeNumber { get; init; }

    public bool OtherDiwansMayCreateDocuments { get; init; } = true;

    public bool RequireCentralDiwanRouting { get; init; } = true;

    /// <summary>Institution-wide paid annual-leave entitlement; omitted imports keep the 15-day floor.</summary>
    public int DefaultAnnualPaidLeaveDays { get; init; } = PaidLeavePolicy.MinimumPaidDays;

    public SettingsPackageDriveSettings? Drive { get; init; }
}

/// <summary>Institution-wide Drive defaults (quota, largest upload, accepted extensions).</summary>
public sealed record SettingsPackageDriveSettings
{
    public long DefaultQuotaBytes { get; init; }

    public long MaxFileSizeBytes { get; init; }

    public string AllowedExtensionsCsv { get; init; } = string.Empty;
}

/// <summary>One reference catalog and its entries, addressed by the catalog's kebab-case key.</summary>
public sealed record SettingsPackageLookupCatalog
{
    public string Catalog { get; init; } = string.Empty;

    public IReadOnlyList<SettingsPackageLookupEntry> Entries { get; init; } = Array.Empty<SettingsPackageLookupEntry>();
}

/// <summary>One reference entry; the integer id is stable across installations.</summary>
public sealed record SettingsPackageLookupEntry
{
    public int Id { get; init; }

    public string Desc { get; init; } = string.Empty;

    public string DescAr { get; init; } = string.Empty;

    public bool IsActive { get; init; } = true;

    public bool IsDefault { get; init; }
}

/// <summary>One department of the tree, keyed by its unique code.</summary>
public sealed record SettingsPackageDepartment
{
    public string Code { get; init; } = string.Empty;

    public string NameAr { get; init; } = string.Empty;

    public string? NameEn { get; init; }

    public int DepartmentTypeId { get; init; }

    public string? ParentCode { get; init; }

    public string? ManagerEmployeeNumber { get; init; }

    public bool CanSendExternal { get; init; }

    public bool CanReceiveExternal { get; init; }

    public bool IsActive { get; init; } = true;

    public string? Notes { get; init; }
}

/// <summary>One employee, keyed by employee number when present.</summary>
public sealed record SettingsPackageEmployee
{
    public string? EmployeeNumber { get; init; }

    public string FullNameAr { get; init; } = string.Empty;

    public string? FullNameEn { get; init; }

    public string DepartmentCode { get; init; } = string.Empty;


    /// <summary>Hire date; filled from the employee's creation date for pre-HR rows.</summary>
    public DateTime? HireDate { get; init; }

    /// <summary>Contract type lookup id from <c>employee-contract-types</c>.</summary>
    public int? ContractTypeId { get; init; }

    /// <summary>National id (Latin digits); unique across employees.</summary>
    public string? NationalId { get; init; }

    /// <summary>Job title lookup id from <c>employee-job-titles</c>.</summary>
    public int? JobTitleId { get; init; }

    public string? Email { get; init; }

    public string? Phone { get; init; }

    public bool IsActive { get; init; } = true;
}

/// <summary>One role and the permission codes it grants; system roles are never changed on import.</summary>
public sealed record SettingsPackageRole
{
    public string Code { get; init; } = string.Empty;

    public string NameAr { get; init; } = string.Empty;

    public string? NameEn { get; init; }

    public string? Description { get; init; }

    public IReadOnlyList<string> Permissions { get; init; } = Array.Empty<string>();
}

/// <summary>One account without its password, with its roles and temporal department scopes.</summary>
public sealed record SettingsPackageUser
{
    public string Username { get; init; } = string.Empty;

    public string PrimaryDepartmentCode { get; init; } = string.Empty;

    public string? EmployeeKey { get; init; }

    public int ScopeTypeId { get; init; }

    public bool IsActive { get; init; } = true;

    public IReadOnlyList<string> Roles { get; init; } = Array.Empty<string>();

    public IReadOnlyList<SettingsPackageDepartmentAssignment> DepartmentAssignments { get; init; } =
        Array.Empty<SettingsPackageDepartmentAssignment>();
}

/// <summary>One user's time-bounded scope over a department.</summary>
public sealed record SettingsPackageDepartmentAssignment
{
    public string DepartmentCode { get; init; } = string.Empty;

    public int AssignmentTypeId { get; init; }

    public bool IncludeSubtree { get; init; }

    public DateTime StartDate { get; init; }

    public DateTime? EndDate { get; init; }

    public bool IsActive { get; init; } = true;
}

/// <summary>One superadmin replacement of a built-in UI label.</summary>
public sealed record SettingsPackageUiLabel
{
    public string Key { get; init; } = string.Empty;

    public string Value { get; init; } = string.Empty;
}
