using InstitutionalDiwan.Application.Features.Organization.Departments;
using InstitutionalDiwan.Domain.Common;
using InstitutionalDiwan.Domain.Entities.Numbering;
using InstitutionalDiwan.Domain.Entities.Organization;
using InstitutionalDiwan.Domain.Errors;
using InstitutionalDiwan.Tests.Support;

namespace InstitutionalDiwan.Tests.Application;

/// <summary>
/// The permanent delete is the only way a department row leaves the database, so every guard is
/// pinned here: the missing row, the two designated diwans, children of any state, and any row that
/// still references the department. A department that fails any guard stays untouched.
/// </summary>
public sealed class PermanentlyDeleteDepartmentCommandHandlerTests
{
    private const int TypeId = DepartmentType.SectionId;

    private static Department CreateDepartment(string code, Guid? parentId = null)
    {
        var department = Department.Create(code, "قسم", TypeId, parentId);
        Assert.True(department.IsSuccess);
        return department.Value;
    }

    private static InstitutionSetting CreateSetting(Guid centralDiwanDepartmentId) =>
        InstitutionSetting.Create(
            "الديوان المؤسسي",
            NumberingMode.AutomaticId,
            NumberingResetPolicy.YearlyId,
            centralDiwanDepartmentId: centralDiwanDepartmentId).Value;

    private static Task<Result> Handle(
        FakeDepartmentRepository departments,
        FakeInstitutionSettingRepository settings,
        FakeUnitOfWork unitOfWork,
        Guid departmentId) =>
        new PermanentlyDeleteDepartmentCommandHandler(departments, settings, unitOfWork)
            .Handle(new PermanentlyDeleteDepartmentCommand(departmentId), CancellationToken.None);

    [Fact]
    public async Task Handle_WhenNothingIsLinked_RemovesAndSaves()
    {
        var departments = new FakeDepartmentRepository();
        var department = CreateDepartment("HR");
        departments.Add(department);
        var unitOfWork = new FakeUnitOfWork();

        var result = await Handle(
            departments, new FakeInstitutionSettingRepository(), unitOfWork, department.DepartmentId);

        Assert.True(result.IsSuccess);
        Assert.Empty(departments.Departments);
        Assert.Equal(1, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task Handle_WhenDepartmentIsMissing_ReturnsNotFound()
    {
        var unitOfWork = new FakeUnitOfWork();

        var result = await Handle(
            new FakeDepartmentRepository(), new FakeInstitutionSettingRepository(), unitOfWork, Guid.NewGuid());

        Assert.Equal(DomainErrors.Department.NotFound.Code, result.Error.Code);
        Assert.Equal(ErrorType.NotFound, result.Error.Type);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task Handle_WhenDepartmentIsTheCentralDiwan_ReturnsConflict()
    {
        var departments = new FakeDepartmentRepository();
        var department = CreateDepartment("CENTRAL_DIWAN");
        departments.Add(department);
        var settings = new FakeInstitutionSettingRepository();
        settings.Add(CreateSetting(department.DepartmentId));

        var result = await Handle(departments, settings, new FakeUnitOfWork(), department.DepartmentId);

        Assert.Equal(DomainErrors.Department.CentralDiwanProtected.Code, result.Error.Code);
        Assert.Equal(ErrorType.Conflict, result.Error.Type);
        Assert.Single(departments.Departments);
    }

    [Fact]
    public async Task Handle_WhenDepartmentIsTheArchiveDiwan_ReturnsConflict()
    {
        var departments = new FakeDepartmentRepository();
        var central = CreateDepartment("CENTRAL_DIWAN");
        var archive = CreateDepartment("DIR-ARC", central.DepartmentId);
        departments.Add(central);
        departments.Add(archive);
        var settings = new FakeInstitutionSettingRepository();
        var setting = CreateSetting(central.DepartmentId);
        setting.SetArchiveDiwan(archive.DepartmentId);
        settings.Add(setting);

        var result = await Handle(departments, settings, new FakeUnitOfWork(), archive.DepartmentId);

        Assert.Equal(DomainErrors.Department.ArchiveDiwanProtected.Code, result.Error.Code);
        Assert.Equal(2, departments.Departments.Count);
    }

    [Fact]
    public async Task Handle_WhenAChildExists_ReturnsConflict()
    {
        var departments = new FakeDepartmentRepository();
        var parent = CreateDepartment("ROOT");
        var child = CreateDepartment("CHILD", parent.DepartmentId);
        child.Deactivate(hasActiveChildren: false); // an inactive child still holds the parent's key
        departments.Add(parent);
        departments.Add(child);

        var result = await Handle(
            departments, new FakeInstitutionSettingRepository(), new FakeUnitOfWork(), parent.DepartmentId);

        Assert.Equal(DomainErrors.Department.HasChildren.Code, result.Error.Code);
        Assert.Equal(ErrorType.Conflict, result.Error.Type);
        Assert.Equal(2, departments.Departments.Count);
    }

    [Fact]
    public async Task Handle_WhenRowsStillReferenceTheDepartment_ReturnsConflict()
    {
        var departments = new FakeDepartmentRepository();
        var department = CreateDepartment("HR");
        departments.Add(department);
        departments.ReferencedDepartmentIds.Add(department.DepartmentId);

        var result = await Handle(
            departments, new FakeInstitutionSettingRepository(), new FakeUnitOfWork(), department.DepartmentId);

        Assert.Equal(DomainErrors.Department.InUse.Code, result.Error.Code);
        Assert.Equal(ErrorType.Conflict, result.Error.Type);
        Assert.Single(departments.Departments);
    }
}
