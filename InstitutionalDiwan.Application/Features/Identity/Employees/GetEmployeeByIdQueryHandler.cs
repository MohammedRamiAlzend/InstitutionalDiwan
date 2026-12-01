using InstitutionalDiwan.Application.Abstractions.Messaging;
using InstitutionalDiwan.Domain.Common;
using InstitutionalDiwan.Domain.Errors;
using InstitutionalDiwan.Domain.Repositories;

namespace InstitutionalDiwan.Application.Features.Identity.Employees;

internal sealed class GetEmployeeByIdQueryHandler
    : IQueryHandler<GetEmployeeByIdQuery, EmployeeResponse>
{
    private readonly IEmployeeRepository _employeeRepository;
    private readonly ILookupRepository _lookupRepository;

    public GetEmployeeByIdQueryHandler(
        IEmployeeRepository employeeRepository,
        ILookupRepository lookupRepository)
    {
        _employeeRepository = employeeRepository;
        _lookupRepository = lookupRepository;
    }

    public async Task<Result<EmployeeResponse>> Handle(
        GetEmployeeByIdQuery request,
        CancellationToken cancellationToken)
    {
        var employee = await _employeeRepository.GetByIdAsync(request.EmployeeId, cancellationToken);
        if (employee is null)
            return Result.Failure<EmployeeResponse>(DomainErrors.Identity.EmployeeNotFound);

        var names = await EmployeeLookups.ResolveAsync(
            _lookupRepository,
            employee.JobTitleId,
            employee.ContractTypeId,
            cancellationToken);

        return EmployeeResponse.From(employee, names.JobTitleNameAr, names.ContractTypeNameAr);
    }
}
