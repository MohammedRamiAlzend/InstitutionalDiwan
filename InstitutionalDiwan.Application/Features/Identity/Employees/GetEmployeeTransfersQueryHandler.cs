using InstitutionalDiwan.Application.Abstractions.Messaging;
using InstitutionalDiwan.Domain.Common;
using InstitutionalDiwan.Domain.Errors;
using InstitutionalDiwan.Domain.Repositories;

namespace InstitutionalDiwan.Application.Features.Identity.Employees;

internal sealed class GetEmployeeTransfersQueryHandler
    : IQueryHandler<GetEmployeeTransfersQuery, IReadOnlyList<EmployeeTransferResponse>>
{
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IEmployeeTransferRepository _transferRepository;

    public GetEmployeeTransfersQueryHandler(
        IEmployeeRepository employeeRepository,
        IEmployeeTransferRepository transferRepository)
    {
        _employeeRepository = employeeRepository;
        _transferRepository = transferRepository;
    }

    public async Task<Result<IReadOnlyList<EmployeeTransferResponse>>> Handle(
        GetEmployeeTransfersQuery request,
        CancellationToken cancellationToken)
    {
        if (await _employeeRepository.GetByIdAsync(request.EmployeeId, cancellationToken) is null)
            return Result.Failure<IReadOnlyList<EmployeeTransferResponse>>(
                DomainErrors.Identity.EmployeeNotFound);

        var transfers = await _transferRepository.ListByEmployeeAsync(
            request.EmployeeId, cancellationToken);

        return Result.Success<IReadOnlyList<EmployeeTransferResponse>>(
            transfers.Select(EmployeeTransferResponse.From).ToList());
    }
}
