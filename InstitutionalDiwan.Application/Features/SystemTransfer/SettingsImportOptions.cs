namespace InstitutionalDiwan.Application.Features.SystemTransfer;

/// <summary>
/// What an import does with a row that already exists in the target installation. <c>Update</c> is the
/// default the plan documents; <c>Skip</c> keeps the seeded target rows untouched and only creates
/// what is missing. There is deliberately no "fail" policy: a target always carries its seeds.
/// </summary>
public enum ImportConflictPolicy
{
    /// <summary>Update every existing row the package carries, except system roles and superadmin.</summary>
    Update = 0,

    /// <summary>Leave every existing row alone; create only what is missing.</summary>
    Skip = 1,
}

/// <summary>
/// Everything the planner needs that is not the package or the target: the conflict policy, whether the
/// operator supplied the one temporary password new accounts share, whether the caller is the seeded
/// superadmin (the only account that may import UI labels), and the sections requested.
/// </summary>
public sealed record SettingsImportOptions
{
    public ImportConflictPolicy ConflictPolicy { get; init; } = ImportConflictPolicy.Update;

    /// <summary>True when the request carried the temporary password; required only if accounts are created.</summary>
    public bool TemporaryPasswordProvided { get; init; }

    /// <summary>True only for the seeded <c>superadmin</c> account holding <c>SUPER_ADMIN</c>.</summary>
    public bool CallerIsSeededSuperAdmin { get; init; }

    /// <summary>
    /// Canonical section names to import; null or empty imports every section the package carries. A
    /// section the package does not carry is silently absent whatever this value says.
    /// </summary>
    public IReadOnlyCollection<string>? Sections { get; init; }

    /// <summary>True when <paramref name="section"/> is among the requested sections (or none were requested).</summary>
    public bool Includes(string section)
    {
        if (Sections is null || Sections.Count == 0)
            return true;

        return Sections.Any(requested =>
            SettingsPackageFormat.NormalizeSection(requested) is { } canonical &&
            string.Equals(canonical, section, StringComparison.Ordinal));
    }
}
