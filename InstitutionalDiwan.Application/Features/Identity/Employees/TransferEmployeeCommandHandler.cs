using InstitutionalDiwan.Application.Abstractions.Authentication;
using InstitutionalDiwan.Application.Abstractions.Messaging;
using InstitutionalDiwan.Domain.Common;
using InstitutionalDiwan.Domain.Entities.Identity;
using InstitutionalDiwan.Domain.Errors;
using InstitutionalDiwan.Domain.Repositories;

namespace InstitutionalDiwan.Application.Features.Identity.Employees;

internal sealed class TransferEmployeeCommandHandler
    : ICommandHandler<TransferEmployeeCommand, EmployeeResponse>
{
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IEmployeeTransferRepository _transferRepository;
    private readonly IDepartmentRepository _departmentRepository;
    private readonly IUserContext _userContext;
    private readonly IUnitOfWork _unitOfWork;

    public TransferEmployeeCommandHandler(
        IEmployeeRepository employeeRepository,
        IEmployeeTransferRepository transferRepository,
        IDepartmentRepository departmentRepository,
        IUserContext userContext,
        IUnitOfWork unitOfWork)
    {
        _employeeRepository = employeeRepository;
        _transferRepository = transferRepository;
        _departmentRepository = departmentRepository;
        _userContext = userContext;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<EmployeeResponse>> Handle(
        TransferEmployeeCommand request,
        CancellationToken cancellationToken)
    {
        var employee = await _employeeRepository.GetByIdAsync(request.EmployeeId, cancellationToken);
        if (employee is null)
            return Result.Failure<EmployeeResponse>(DomainErrors.Identity.EmployeeNotFound);

        if (employee.DepartmentId == request.DepartmentId)
            return Result.Failure<EmployeeResponse>(DomainErrors.Identity.EmployeeTransferSameDepartment);

        if (await _departmentRepository.GetByIdAsync(request.DepartmentId, cancellationToken) is null)
            return Result.Failure<EmployeeResponse>(DomainErrors.Department.NotFound);

        var now = _unitOfWork.UtcNow;
        var effectiveDate = request.EffectiveDate.Date;
        if (effectiveDate > now.Date || effectiveDate < employee.HireDate.Date)
            return Result.Failure<EmployeeResponse>(DomainErrors.Identity.EmployeeTransferDateInvalid);

        var transferResult = EmployeeTransfer.Create(
            employee.EmployeeId,
            employee.DepartmentId,
            request.DepartmentId,
            effectiveDate,
            request.Reason,
            RecordedByUserId,
            now);

        if (transferResult.IsFailure)
            return Result.Failure<EmployeeResponse>(transferResult.Error);

        employee.TransferDepartment(request.DepartmentId, utcNow: now);
        _transferRepository.Add(transferResult.Value);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return EmployeeResponse.From(employee);
    }

    private Guid? RecordedByUserId => _userContext.IsAuthenticated ? _userContext.UserId : null;
}
