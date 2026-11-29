using InstitutionalDiwan.Application.Abstractions.Messaging;
using InstitutionalDiwan.Domain.Common;
using InstitutionalDiwan.Domain.Errors;
using InstitutionalDiwan.Domain.Repositories;

namespace InstitutionalDiwan.Application.Features.Organization.Departments;

internal sealed class PermanentlyDeleteDepartmentCommandHandler
    : ICommandHandler<PermanentlyDeleteDepartmentCommand>
{
    private readonly IDepartmentRepository _departmentRepository;
    private readonly IInstitutionSettingRepository _settingRepository;
    private readonly IUnitOfWork _unitOfWork;

    public PermanentlyDeleteDepartmentCommandHandler(
        IDepartmentRepository departmentRepository,
        IInstitutionSettingRepository settingRepository,
        IUnitOfWork unitOfWork)
    {
        _departmentRepository = departmentRepository;
        _settingRepository = settingRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(
        PermanentlyDeleteDepartmentCommand request,
        CancellationToken cancellationToken)
    {
        var department = await _departmentRepository.GetByIdAsync(request.DepartmentId, cancellationToken);
        if (department is null)
            return Result.Failure(DomainErrors.Department.NotFound);

        var setting = await _settingRepository.GetSingletonAsync(cancellationToken);
        if (setting?.CentralDiwanDepartmentId == department.DepartmentId)
            return Result.Failure(DomainErrors.Department.CentralDiwanProtected);

        if (setting?.ArchiveDiwanDepartmentId == department.DepartmentId)
            return Result.Failure(DomainErrors.Department.ArchiveDiwanProtected);

        if (await _departmentRepository.HasChildrenAsync(department.DepartmentId, cancellationToken))
            return Result.Failure(DomainErrors.Department.HasChildren);

        if (await _departmentRepository.IsInUseAsync(department.DepartmentId, cancellationToken))
            return Result.Failure(DomainErrors.Department.InUse);

        _departmentRepository.Remove(department);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
