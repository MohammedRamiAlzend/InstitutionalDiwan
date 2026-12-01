namespace InstitutionalDiwan.Server.Contracts.Organization;

/// <summary>
/// Payload submitted to <c>PUT /api/institution-settings</c>. The Central Diwan must be an active
/// root department of type <c>CENTRAL_DIWAN</c>; changing it requires a transfer reason. The archive
/// diwan is optional: an active department other than the Central Diwan, or null to clear it.
/// <c>OtherDiwansMayCreateDocuments</c> false reserves document creation to the Central Diwan
/// (omitted means true). <c>RequireCentralDiwanRouting</c> false lets movements between two
/// ordinary departments bypass the Central Diwan (omitted means true).
/// </summary>
public sealed record UpdateInstitutionSettingsRequest(
    string InstitutionNameAr,
    int NumberingModeId,
    int NumberingResetPolicyId,
    Guid? CentralDiwanDepartmentId,
    string? InstitutionNameEn = null,
    string? LogoPath = null,
    string? DefaultTimezone = null,
    Guid? ResponsibleEmployeeId = null,
    string? CentralDiwanTransferReason = null,
    Guid? ArchiveDiwanDepartmentId = null,
    bool OtherDiwansMayCreateDocuments = true,
    bool RequireCentralDiwanRouting = true,
    int DefaultAnnualPaidLeaveDays = 15);
