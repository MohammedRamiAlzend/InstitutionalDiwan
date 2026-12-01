using System.Text;

namespace InstitutionalDiwan.Domain.Entities.Identity;

public sealed class Employee : AggregateRoot<Guid>
{
    public Guid EmployeeId
    {
        get => Id;
        private set => Id = value;
    }

    public string? EmployeeNumber { get; private set; }
    public string FullNameAr { get; private set; } = null!;
    public string? FullNameEn { get; private set; }
    // FK → Department.DepartmentId (InstitutionalDiwan.Domain.Entities.Organization.Department)
    public Guid DepartmentId { get; private set; }
    // FK → JobTitle.Id (employee-job-titles catalog)
    public int? JobTitleId { get; private set; }
    // FK → ContractType.Id (employee-contract-types catalog)
    public int? ContractTypeId { get; private set; }
    public string? NationalId { get; private set; }
    public DateTime HireDate { get; private set; }
    /// <summary>Per-employee paid annual-leave entitlement; null falls back to the institution default.</summary>
    public int? PaidLeaveOverride { get; private set; }
    public string? Email { get; private set; }
    public string? Phone { get; private set; }
    public bool IsActive { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    private Employee()
    {
    }

    public static Result<Employee> Create(
        string? fullNameAr,
        Guid departmentId,
        string? employeeNumber = null,
        string? fullNameEn = null,
        string? email = null,
        string? phone = null,
        DateTime? hireDate = null,
        int? contractTypeId = null,
        string? nationalId = null,
        int? jobTitleId = null,
        DateTime? utcNow = null)
    {
        if (string.IsNullOrWhiteSpace(fullNameAr))
            return Result.Failure<Employee>(DomainErrors.Identity.EmployeeNameEmpty);

        var now = utcNow ?? DateTime.UtcNow;

        var hireDateResult = ResolveHireDate(hireDate, now);
        if (hireDateResult.IsFailure)
            return Result.Failure<Employee>(hireDateResult.Error);

        var nationalIdResult = NormalizeNationalId(nationalId);
        if (nationalIdResult.IsFailure)
            return Result.Failure<Employee>(nationalIdResult.Error);

        var catalogResult = ValidateCatalogIds(jobTitleId, contractTypeId);
        if (catalogResult.IsFailure)
            return Result.Failure<Employee>(catalogResult.Error);

        var employee = new Employee
        {
            EmployeeId = Guid.NewGuid(),
            FullNameAr = fullNameAr.Trim(),
            FullNameEn = string.IsNullOrWhiteSpace(fullNameEn) ? null : fullNameEn.Trim(),
            DepartmentId = departmentId,
            EmployeeNumber = string.IsNullOrWhiteSpace(employeeNumber) ? null : employeeNumber.Trim(),
            JobTitleId = jobTitleId,
            ContractTypeId = contractTypeId,
            NationalId = nationalIdResult.Value,
            HireDate = hireDateResult.Value,
            Email = string.IsNullOrWhiteSpace(email) ? null : email.Trim(),
            Phone = string.IsNullOrWhiteSpace(phone) ? null : phone.Trim(),
            IsActive = true,
            CreatedAt = now
        };

        return Result.Success(employee);
    }

    public Result TransferDepartment(Guid newDepartmentId, DateTime? utcNow = null)
    {
        var now = utcNow ?? DateTime.UtcNow;
        DepartmentId = newDepartmentId;
        UpdatedAt = now;
        return Result.Success();
    }

    public Result Update(
        string? fullNameAr,
        Guid departmentId,
        string? employeeNumber = null,
        string? fullNameEn = null,
        string? email = null,
        string? phone = null,
        DateTime? hireDate = null,
        int? contractTypeId = null,
        string? nationalId = null,
        int? jobTitleId = null,
        int? paidLeaveOverride = null,
        DateTime? utcNow = null)
    {
        var now = utcNow ?? DateTime.UtcNow;

        if (string.IsNullOrWhiteSpace(fullNameAr))
            return Result.Failure(DomainErrors.Identity.EmployeeNameEmpty);

        if (paidLeaveOverride is < PaidLeavePolicy.MinimumPaidDays)
            return Result.Failure(DomainErrors.Identity.PaidLeaveBelowMinimum);

        // A null hire date means "keep the recorded one"; the column is never cleared.
        var hireDateResult = ResolveHireDate(hireDate ?? HireDate, now);
        if (hireDateResult.IsFailure)
            return Result.Failure(hireDateResult.Error);

        var nationalIdResult = NormalizeNationalId(nationalId);
        if (nationalIdResult.IsFailure)
            return Result.Failure(nationalIdResult.Error);

        var catalogResult = ValidateCatalogIds(jobTitleId, contractTypeId);
        if (catalogResult.IsFailure)
            return Result.Failure(catalogResult.Error);

        FullNameAr = fullNameAr.Trim();
        FullNameEn = string.IsNullOrWhiteSpace(fullNameEn) ? null : fullNameEn.Trim();
        DepartmentId = departmentId;
        EmployeeNumber = string.IsNullOrWhiteSpace(employeeNumber) ? null : employeeNumber.Trim();
        JobTitleId = jobTitleId;
        ContractTypeId = contractTypeId;
        NationalId = nationalIdResult.Value;
        HireDate = hireDateResult.Value;
        PaidLeaveOverride = paidLeaveOverride;
        Email = string.IsNullOrWhiteSpace(email) ? null : email.Trim();
        Phone = string.IsNullOrWhiteSpace(phone) ? null : phone.Trim();
        UpdatedAt = now;
        return Result.Success();
    }

    public Result Deactivate(DateTime? utcNow = null)
    {
        var now = utcNow ?? DateTime.UtcNow;

        if (!IsActive) return Result.Success();
        IsActive = false;
        UpdatedAt = now;
        return Result.Success();
    }

    public Result Activate(DateTime? utcNow = null)
    {
        var now = utcNow ?? DateTime.UtcNow;

        if (IsActive) return Result.Success();
        IsActive = true;
        UpdatedAt = now;
        return Result.Success();
    }

    /// <summary>
    /// Trims a national id down to Latin digits: Arabic-Indic and Persian digits are converted and
    /// spaces/dashes dropped. Anything else, or a length outside 5..30, is rejected.
    /// </summary>
    public static Result<string?> NormalizeNationalId(string? nationalId)
    {
        if (string.IsNullOrWhiteSpace(nationalId))
            return Result.Success<string?>(null);

        var digits = new StringBuilder(nationalId.Length);

        foreach (var character in nationalId.Trim())
        {
            var current = character;

            if (current is >= '٠' and <= '٩')
                current = (char)('0' + (current - '٠'));
            else if (current is >= '۰' and <= '۹')
                current = (char)('0' + (current - '۰'));

            if (char.IsWhiteSpace(current) || current == '-')
                continue;

            if (current is < '0' or > '9')
                return Result.Failure<string?>(DomainErrors.Identity.EmployeeNationalIdInvalid);

            digits.Append(current);
        }

        var normalized = digits.ToString();
        if (normalized.Length is < 5 or > 30)
            return Result.Failure<string?>(DomainErrors.Identity.EmployeeNationalIdInvalid);

        return Result.Success<string?>(normalized);
    }

    private static Result<DateTime> ResolveHireDate(DateTime? hireDate, DateTime now)
    {
        var date = (hireDate ?? now).Date;
        if (date > now.Date)
            return Result.Failure<DateTime>(DomainErrors.Identity.EmployeeHireDateInvalid);

        return Result.Success(date);
    }

    private static Result ValidateCatalogIds(int? jobTitleId, int? contractTypeId)
    {
        if (jobTitleId is <= 0)
            return Result.Failure(DomainErrors.Identity.EmployeeJobTitleInvalid);

        if (contractTypeId is <= 0)
            return Result.Failure(DomainErrors.Identity.EmployeeContractTypeInvalid);

        return Result.Success();
    }
}
