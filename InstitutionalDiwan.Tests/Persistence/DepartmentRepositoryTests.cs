using InstitutionalDiwan.Domain.Entities.Identity;
using InstitutionalDiwan.Domain.Entities.Organization;
using InstitutionalDiwan.Infrastructure.Persistence;
using InstitutionalDiwan.Infrastructure.Persistence.Repositories;
using InstitutionalDiwan.Tests.Support;
using Microsoft.EntityFrameworkCore;

namespace InstitutionalDiwan.Tests.Persistence;

/// <summary>
/// The permanent-delete guards read the real model: a department with no dependent row is removable,
/// while an employee or a child of any state makes it a link the database also enforces with
/// <c>RESTRICT</c> foreign keys.
/// </summary>
public sealed class DepartmentRepositoryTests
{
    private static async Task<(DiwanDbContext Context, DepartmentRepository Repository)> CreateAsync()
    {
        var context = TestContextFactory.Create();
        context.DepartmentTypes.Add(DepartmentType.Create(
            DepartmentType.SectionId, "Section", "شعبة", 0).Value);
        await context.SaveChangesAsync();
        return (context, new DepartmentRepository(context));
    }

    private static async Task<Department> AddDepartmentAsync(
        DiwanDbContext context,
        string code,
        Guid? parentDepartmentId = null)
    {
        var department = Department.Create(
            code, $"قسم {code}", DepartmentType.SectionId, parentDepartmentId).Value;
        context.Departments.Add(department);
        await context.SaveChangesAsync();
        return department;
    }

    [Fact]
    public async Task IsInUseAsync_WhenNothingIsLinked_IsFalseAndRemovalSucceeds()
    {
        var (context, repository) = await CreateAsync();
        await using var _ = context;
        var department = await AddDepartmentAsync(context, "DIR-A");

        Assert.False(await repository.HasChildrenAsync(department.DepartmentId));
        Assert.False(await repository.IsInUseAsync(department.DepartmentId));

        repository.Remove(department);
        await context.SaveChangesAsync();

        Assert.Empty(await context.Departments.ToListAsync());
    }

    [Fact]
    public async Task IsInUseAsync_WhenAnEmployeeBelongsToIt_IsTrue()
    {
        var (context, repository) = await CreateAsync();
        await using var _ = context;
        var department = await AddDepartmentAsync(context, "DIR-A");
        context.Employees.Add(Employee.Create(
            "موظف القسم", department.DepartmentId, employeeNumber: "EMP-1").Value);
        await context.SaveChangesAsync();

        Assert.True(await repository.IsInUseAsync(department.DepartmentId));
        Assert.False(await repository.HasChildrenAsync(department.DepartmentId));
    }

    [Fact]
    public async Task HasChildrenAsync_CountsAnInactiveChild()
    {
        var (context, repository) = await CreateAsync();
        await using var _ = context;
        var parent = await AddDepartmentAsync(context, "DIR-PARENT");
        var child = await AddDepartmentAsync(context, "DIR-CHILD", parent.DepartmentId);
        child.Deactivate(hasActiveChildren: false);
        await context.SaveChangesAsync();

        Assert.True(await repository.HasChildrenAsync(parent.DepartmentId));
        Assert.True(await repository.IsInUseAsync(parent.DepartmentId));
        Assert.False(await repository.HasChildrenAsync(child.DepartmentId));
    }
}
