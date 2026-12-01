using InstitutionalDiwan.Domain.Common;
using InstitutionalDiwan.Domain.Errors;
using InstitutionalDiwan.Domain.Repositories;

namespace InstitutionalDiwan.Application.Features.Identity.Employees;

/// <summary>
/// Mirrors the two catalog keys the employee module reads. They are seeded by
/// <c>JobTitleSeeder</c> and <c>ContractTypeSeeder</c> and administered through <c>/api/lookups</c>.
/// </summary>
internal static class EmployeeLookups
{
    public const string JobTitleCatalog = "employee-job-titles";

    public const string ContractTypeCatalog = "employee-contract-types";

    /// <summary>
    /// Checks that a chosen catalog entry exists and is active, returning its Arabic label so the
    /// response can carry the name without a second round trip.
    /// </summary>
    public static async Task<Result<EmployeeLookupNames>> ValidateAsync(
        ILookupRepository lookups,
        int? jobTitleId,
        int? contractTypeId,
        CancellationToken cancellationToken)
    {
        string? jobTitleNameAr = null;
        string? contractTypeNameAr = null;

        if (jobTitleId is { } titleId)
        {
            var entry = await lookups.GetByIdAsync(JobTitleCatalog, titleId, cancellationToken);
            if (entry is null || !entry.IsActive)
                return Result.Failure<EmployeeLookupNames>(DomainErrors.Identity.EmployeeJobTitleInvalid);

            jobTitleNameAr = entry.DescAr;
        }

        if (contractTypeId is { } typeId)
        {
            var entry = await lookups.GetByIdAsync(ContractTypeCatalog, typeId, cancellationToken);
            if (entry is null || !entry.IsActive)
                return Result.Failure<EmployeeLookupNames>(DomainErrors.Identity.EmployeeContractTypeInvalid);

            contractTypeNameAr = entry.DescAr;
        }

        return Result.Success(new EmployeeLookupNames(jobTitleNameAr, contractTypeNameAr));
    }

    /// <summary>Labels the stored ids for a read; a missing entry simply yields no name.</summary>
    public static async Task<EmployeeLookupNames> ResolveAsync(
        ILookupRepository lookups,
        int? jobTitleId,
        int? contractTypeId,
        CancellationToken cancellationToken)
    {
        var jobTitleNameAr = jobTitleId is { } titleId
            ? (await lookups.GetByIdAsync(JobTitleCatalog, titleId, cancellationToken))?.DescAr
            : null;

        var contractTypeNameAr = contractTypeId is { } typeId
            ? (await lookups.GetByIdAsync(ContractTypeCatalog, typeId, cancellationToken))?.DescAr
            : null;

        return new EmployeeLookupNames(jobTitleNameAr, contractTypeNameAr);
    }
}

/// <summary>Arabic labels of the employee's job title and contract type, when one is chosen.</summary>
internal sealed record EmployeeLookupNames(string? JobTitleNameAr, string? ContractTypeNameAr);
