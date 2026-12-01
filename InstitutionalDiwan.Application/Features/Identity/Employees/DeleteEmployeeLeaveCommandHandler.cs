using InstitutionalDiwan.Application.Abstractions.Messaging;
using InstitutionalDiwan.Domain.Common;
using InstitutionalDiwan.Domain.Errors;
using InstitutionalDiwan.Domain.Repositories;

namespace InstitutionalDiwan.Application.Features.Identity.Employees;

internal sealed class DeleteEmployeeLeaveCommandHandler : ICommandHandler<DeleteEmployeeLeaveCommand>
{
    private readonly IEmployeeLeaveRepository _leaveRepository;
    private readonly IUnitOfWork _unitOfWork;

    public DeleteEmployeeLeaveCommandHandler(
        IEmployeeLeaveRepository leaveRepository,
        IUnitOfWork unitOfWork)
    {
        _leaveRepository = leaveRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(
        DeleteEmployeeLeaveCommand request,
        CancellationToken cancellationToken)
    {
        var leave = await _leaveRepository.GetByIdAsync(request.EmployeeLeaveId, cancellationToken);

        // A leave that belongs to another employee is reported as missing, not as a permission problem.
        if (leave is null || leave.EmployeeId != request.EmployeeId)
            return Result.Failure(DomainErrors.Identity.LeaveNotFound);

        _leaveRepository.Remove(leave);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
