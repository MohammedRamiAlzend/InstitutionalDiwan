using InstitutionalDiwan.Application.Abstractions.Authentication;
using InstitutionalDiwan.Application.Abstractions.Messaging;
using InstitutionalDiwan.Domain.Common;
using InstitutionalDiwan.Domain.Entities.Identity;
using InstitutionalDiwan.Domain.Errors;
using InstitutionalDiwan.Domain.Repositories;

namespace InstitutionalDiwan.Application.Features.Identity.Employees;

internal sealed class CreateEmployeeCommandHandler
    : ICommandHandler<CreateEmployeeCommand, EmployeeResponse>
{
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IEmployeeTransferRepository _transferRepository;
    private readonly IDepartmentRepository _departmentRepository;
    private readonly ILookupRepository _lookupRepository;
    private readonly IUserContext _userContext;
    private readonly IUnitOfWork _unitOfWork;

    public CreateEmployeeCommandHandler(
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
        CreateEmployeeCommand request,
        CancellationToken cancellationToken)
    {
        if (await _departmentRepository.GetByIdAsync(request.DepartmentId, cancellationToken) is null)
            return Result.Failure<EmployeeResponse>(DomainErrors.Department.NotFound);

        var nationalIdResult = Employee.NormalizeNationalId(request.NationalId);
        if (nationalIdResult.IsFailure)
            return Result.Failure<EmployeeResponse>(nationalIdResult.Error);

        if (nationalIdResult.Value is { } nationalId &&
            await _employeeRepository.ExistsByNationalIdAsync(nationalId, cancellationToken: cancellationToken))
            return Result.Failure<EmployeeResponse>(DomainErrors.Identity.EmployeeNationalIdTaken);

        var lookups = await EmployeeLookups.ValidateAsync(
            _lookupRepository,
            request.JobTitleId,
            request.ContractTypeId,
            cancellationToken);

        if (lookups.IsFailure)
            return Result.Failure<EmployeeResponse>(lookups.Error);

        var createResult = Employee.Create(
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
            utcNow: _unitOfWork.UtcNow);

        if (createResult.IsFailure)
            return Result.Failure<EmployeeResponse>(createResult.Error);

        var employee = createResult.Value;

        // The appointment is the first, invariant line of the department history.
        var appointment = EmployeeTransfer.Create(
            employee.EmployeeId,
            fromDepartmentId: null,
            employee.DepartmentId,
            employee.HireDate,
            recordedByUserId: RecordedByUserId,
            utcNow: _unitOfWork.UtcNow);

        if (appointment.IsFailure)
            return Result.Failure<EmployeeResponse>(appointment.Error);

        _employeeRepository.Add(employee);
        _transferRepository.Add(appointment.Value);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return EmployeeResponse.From(
            employee,
            lookups.Value.JobTitleNameAr,
            lookups.Value.ContractTypeNameAr);
    }

    private Guid? RecordedByUserId => _userContext.IsAuthenticated ? _userContext.UserId : null;
}
