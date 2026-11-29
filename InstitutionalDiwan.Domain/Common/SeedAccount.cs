namespace InstitutionalDiwan.Domain.Common;

/// <summary>
/// Identity of the account every installation seeds so an administrator always exists. The account
/// alone — not the <c>SUPER_ADMIN</c> role, which can be granted to other accounts — owns the
/// superadmin-only operations such as replacing UI labels.
/// </summary>
public static class SeedAccount
{
    public const string SuperAdminUsername = "superadmin";
    public const string SuperAdminRoleCode = "SUPER_ADMIN";
}
