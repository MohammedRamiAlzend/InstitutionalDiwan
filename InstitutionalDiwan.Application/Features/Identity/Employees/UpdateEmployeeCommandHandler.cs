using InstitutionalDiwan.Application.Abstractions.Authentication;
using InstitutionalDiwan.Application.Abstractions.Messaging;
using InstitutionalDiwan.Domain.Common;
using InstitutionalDiwan.Domain.Entities.Identity;
using InstitutionalDiwan.Domain.Errors;
using InstitutionalDiwan.Domain.Repositories;

namespace InstitutionalDiwan.Application.Features.Identity.Employees;

internal sealed class UpdateEmployeeCommandHandler
    : ICommandHandler<UpdateEmployeeCommand, EmployeeResponse>
{
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IEmployeeTransferRepository _transferRepository;
    private readonly IDepartmentRepository _departmentRepository;
    private readonly ILookupRepository _lookupRepository;
    private readonly IUserContext _userContext;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateEmployeeCommandHandler(
        IEmployeeRepository employeeRepository,
        IEmployeeTransferRepository transferRepository,
        IDepartmentRepository departmentRepository,
        ILookupRepository lookupRepository,
        IUserContext userContext,
        IUnitOfWork unitOfWork)
    {
        _employeeRepository = employeeRepository;
        _transferRepository = transferRepository;
        _departmentRepository = departmentRepository;
        _lookupRepository = lookupRepository;
        _userContext = userContext;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<EmployeeResponse>> Handle(
        UpdateEmployeeCommand request,
        CancellationToken cancellationToken)
    {
        var employee = await _employeeRepository.GetByIdAsync(request.EmployeeId, cancellationToken);
        if (employee is null)
            return Result.Failure<EmployeeResponse>(DomainErrors.Identity.EmployeeNotFound);

        if (await _departmentRepository.GetByIdAsync(request.DepartmentId, cancellationToken) is null)
            return Result.Failure<EmployeeResponse>(DomainErrors.Department.NotFound);

        var nationalIdResult = Employee.NormalizeNationalId(request.NationalId);
        if (nationalIdResult.IsFailure)
            return Result.Failure<EmployeeResponse>(nationalIdResult.Error);

        if (nationalIdResult.Value is { } nationalId &&
            await _employeeRepository.ExistsByNationalIdAsync(
                nationalId, employee.EmployeeId, cancellationToken))
            return Result.Failure<EmployeeResponse>(DomainErrors.Identity.EmployeeNationalIdTaken);

        var lookups = await EmployeeLookups.ValidateAsync(
            _lookupRepository,
            request.JobTitleId,
            request.ContractTypeId,
            cancellationToken);

        if (lookups.IsFailure)
            return Result.Failure<EmployeeResponse>(lookups.Error);

        var previousDepartmentId = employee.DepartmentId;

        var updateResult = employee.Update(
            request.FullNameAr,
            request.DepartmentId,
            request.EmployeeNumber,
            request.FullNameEn,
            request.Email,
            request.Phone,
            request.HireDate,
            request.ContractTypeId,
            nationalIdResult.Value,
            request.JobTitleId,
            request.PaidLeaveOverride,
            utcNow: _unitOfWork.UtcNow);

        if (updateResult.IsFailure)
            return Result.Failure<EmployeeResponse>(updateResult.Error);

        // A silent department change from the edit screen still leaves a permanent history line.
        if (previousDepartmentId != employee.DepartmentId)
        {
            var transfer = EmployeeTransfer.Create(
                employee.EmployeeId,
                previousDepartmentId,
                employee.DepartmentId,
                _unitOfWork.UtcNow.Date,
                recordedByUserId: RecordedByUserId,
                utcNow: _unitOfWork.UtcNow);

            if (transfer.IsFailure)
                return Result.Failure<EmployeeResponse>(transfer.Error);

            _transferRepository.Add(transfer.Value);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return EmployeeResponse.From(
            employee,
            lookups.Value.JobTitleNameAr,
            lookups.Value.ContractTypeNameAr);
    }

    private Guid? RecordedByUserId => _userContext.IsAuthenticated ? _userContext.UserId : null;
}
