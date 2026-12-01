using FluentValidation;

namespace InstitutionalDiwan.Application.Features.Identity.Employees;

public sealed class TransferEmployeeCommandValidator : AbstractValidator<TransferEmployeeCommand>
{
    public TransferEmployeeCommandValidator()
    {
        RuleFor(command => command.EmployeeId)
            .NotEmpty().WithErrorCode("Identity.EmployeeNotFound");

        RuleFor(command => command.DepartmentId)
            .NotEmpty().WithErrorCode("Department.NotFound");

        RuleFor(command => command.EffectiveDate)
            .NotEmpty().WithErrorCode("Identity.EmployeeTransferDateInvalid");

        RuleFor(command => command.Reason)
            .MaximumLength(500).WithErrorCode("Identity.EmployeeTransferReasonTooLong");
    }
}
