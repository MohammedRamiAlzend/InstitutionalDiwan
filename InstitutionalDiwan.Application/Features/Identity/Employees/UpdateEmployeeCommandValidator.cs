using FluentValidation;
using InstitutionalDiwan.Domain.Common;

namespace InstitutionalDiwan.Application.Features.Identity.Employees;

public sealed class UpdateEmployeeCommandValidator : AbstractValidator<UpdateEmployeeCommand>
{
    public UpdateEmployeeCommandValidator()
    {
        RuleFor(command => command.EmployeeId)
            .NotEmpty().WithErrorCode("Identity.EmployeeNotFound");

        RuleFor(command => command.FullNameAr)
            .Must(name => !string.IsNullOrWhiteSpace(name)).WithErrorCode("Identity.EmployeeNameEmpty")
            .MaximumLength(200);

        RuleFor(command => command.DepartmentId)
            .NotEmpty().WithErrorCode("Identity.EmployeeDepartmentEmpty");

        RuleFor(command => command.EmployeeNumber).MaximumLength(50);
        RuleFor(command => command.FullNameEn).MaximumLength(200);
        RuleFor(command => command.Email)
            .MaximumLength(150)
            .EmailAddress().WithErrorCode("Identity.EmployeeEmailInvalid")
            .When(command => !string.IsNullOrWhiteSpace(command.Email));
        RuleFor(command => command.Phone).MaximumLength(50);

        RuleFor(command => command.NationalId)
            .MaximumLength(30).WithErrorCode("Identity.EmployeeNationalIdInvalid");

        RuleFor(command => command.JobTitleId)
            .GreaterThan(0).WithErrorCode("Identity.EmployeeJobTitleInvalid")
            .When(command => command.JobTitleId.HasValue);

        RuleFor(command => command.ContractTypeId)
            .GreaterThan(0).WithErrorCode("Identity.EmployeeContractTypeInvalid")
            .When(command => command.ContractTypeId.HasValue);

        RuleFor(command => command.PaidLeaveOverride)
            .GreaterThanOrEqualTo(PaidLeavePolicy.MinimumPaidDays)
            .WithErrorCode("Identity.PaidLeaveBelowMinimum")
            .When(command => command.PaidLeaveOverride.HasValue);
    }
}
