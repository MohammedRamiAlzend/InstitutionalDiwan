using System.ComponentModel;
using System.Text;
using InstitutionalDiwan.Application.Features.SystemTransfer;
using InstitutionalDiwan.Domain.Common;
using InstitutionalDiwan.Server.Extensions;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InstitutionalDiwan.Server.Controllers;

/// <summary>
/// Moves the institution's configuration between installations as one portable JSON package:
/// settings, reference tables, the department tree, employees, roles, accounts and UI labels.
/// Exports require <c>SYSTEM_TRANSFER_MANAGE</c>; the UI label section stays limited to the seeded
/// superadmin account.
/// </summary>
[ApiController]
[Route("api/system-transfer")]
[Authorize(Policy = Permissions.SystemTransferManage)]
public sealed class SystemTransferController : ControllerBase
{
    private const string PackageContentType = "application/json";

    private readonly ISender _sender;

    public SystemTransferController(ISender sender) => _sender = sender;

    /// <summary>Exports the institution's configuration as a portable JSON package.</summary>
    /// <remarks>
    /// The file carries no logo, password, password hash, session token or local path. Reference
    /// tables travel with their stable ids, while departments, employees, roles and accounts travel
    /// with their natural keys (code, employee number, role code, username). The <c>uiLabels</c>
    /// section is available only to the seeded superadmin account, and is left out by default for
    /// everyone else.
    /// </remarks>
    /// <param name="sections">
    /// Comma-separated section names to include. Omit it for every section the caller may read.
    /// Accepted names: settings, lookups, departments, employees, roles, users, uiLabels.
    /// Example: <c>settings,departments,users</c>.
    /// </param>
    /// <param name="cancellationToken">Request cancellation token (optional).</param>
    /// <response code="200">The package as a JSON attachment.</response>
    /// <response code="400">A section name is unknown.</response>
    /// <response code="401">The token is missing, expired, or invalid.</response>
    /// <response code="403">The token lacks SYSTEM_TRANSFER_MANAGE, or a non-superadmin asked for uiLabels.</response>
    /// <response code="409">Institution settings have not been seeded yet.</response>
    [HttpGet("export")]
    [EndpointSummary("Exports the institution's configuration as a portable JSON package.")]
    [EndpointDescription("Builds a version-1 settings package from the current installation and returns it as a JSON attachment named institution-settings-YYYYMMDD-HHmm.json. The optional sections query selects which sections to include; the default is every section the caller may read, and uiLabels is limited to the seeded superadmin account. The file never contains a logo, password hash, session token or local path. Requires the SYSTEM_TRANSFER_MANAGE permission. Responses: 200 (The package as a JSON attachment.), 400 (A section name is unknown.), 401 (The token is missing, expired, or invalid.), 403 (The token lacks SYSTEM_TRANSFER_MANAGE, or a non-superadmin asked for uiLabels.), 409 (Institution settings have not been seeded yet.)")]
    [ProducesResponseType<FileContentResult>(StatusCodes.Status200OK, PackageContentType)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Export(
        [Description("Comma-separated section names to include: settings, lookups, departments, employees, roles, users, uiLabels (string, optional; the default is every section the caller may read). Example: settings,departments,users.")]
        [FromQuery] string? sections = null,
        CancellationToken cancellationToken = default)
    {
        var requested = string.IsNullOrWhiteSpace(sections)
            ? null
            : sections.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        var result = await _sender.Send(new ExportSettingsPackageQuery(requested), cancellationToken);
        if (result.IsFailure)
            return result.Error.ToActionResult();

        return File(
            Encoding.UTF8.GetBytes(result.Value.Content),
            PackageContentType,
            result.Value.FileName);
    }
}
