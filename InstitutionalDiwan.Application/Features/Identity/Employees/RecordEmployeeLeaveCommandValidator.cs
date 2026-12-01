using FluentValidation;

namespace InstitutionalDiwan.Application.Features.Identity.Employees;

public sealed class RecordEmployeeLeaveCommandValidator : AbstractValidator<RecordEmployeeLeaveCommand>
{
    public RecordEmployeeLeaveCommandValidator()
    {
        RuleFor(command => command.EmployeeId)
            .NotEmpty().WithErrorCode("Identity.EmployeeNotFound");

        RuleFor(command => command.LeaveTypeId)
            .GreaterThan(0).WithErrorCode("Identity.LeaveTypeInvalid");

        RuleFor(command => command.StartDate)
            .NotEmpty().WithErrorCode("Identity.LeaveDateRangeInvalid");

        RuleFor(command => command.EndDate)
            .NotEmpty().WithErrorCode("Identity.LeaveDateRangeInvalid")
            .Must((command, endDate) => endDate.Date >= command.StartDate.Date)
            .WithErrorCode("Identity.LeaveDateRangeInvalid");

        RuleFor(command => command.Note)
            .MaximumLength(500).WithErrorCode("Identity.LeaveNoteTooLong");
    }
}
