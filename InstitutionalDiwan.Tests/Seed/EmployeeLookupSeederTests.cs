using InstitutionalDiwan.Domain.Entities.Identity;
using InstitutionalDiwan.Infrastructure.Persistence;
using InstitutionalDiwan.Infrastructure.Persistence.Seed;
using InstitutionalDiwan.Tests.Support;
using Microsoft.EntityFrameworkCore;

namespace InstitutionalDiwan.Tests.Seed;

/// <summary>
/// The two HR reference catalogs added in Phase 1 of <c>plans/employee-hr-basics.md</c>: stable ids,
/// Arabic/English labels, and the same idempotent, never-overwrite behaviour as every other lookup.
/// </summary>
public sealed class EmployeeLookupSeederTests
{
    private static SeederContext Context(DiwanDbContext db)
        => new(db, new FakePasswordHasher(), SeedingEnvironments.Development);

    [Fact]
    public async Task JobTitleSeeder_InsertsEveryCatalogRowWithStableIds()
    {
        using var db = TestContextFactory.Create();

        await new JobTitleSeeder().SeedAsync(Context(db));

        var types = await db.JobTitles.OrderBy(type => type.Id).ToListAsync();
        // The original ten (names in JobTitle) followed by the institution's judicial titles (11+).
        Assert.Equal(38, types.Count);
        Assert.Equal(
            Enumerable.Range(1, 10).Concat(Enumerable.Range(1001, 28)),
            types.Select(type => type.Id));

        Assert.All(types, type => Assert.True(type.IsActive));
        var head = types.Single(type => type.Id == JobTitle.DepartmentHeadId);
        Assert.Equal("Department head", head.Desc);
        Assert.Equal("رئيس قسم", head.DescAr);
    }

    [Fact]
    public async Task ContractTypeSeeder_InsertsEveryCatalogRowWithStableIds()
    {
        using var db = TestContextFactory.Create();

        await new ContractTypeSeeder().SeedAsync(Context(db));

        var types = await db.ContractTypes.OrderBy(type => type.Id).ToListAsync();
        Assert.Equal(5, types.Count);
        Assert.Equal(
            new[]
            {
                ContractType.PermanentId,
                ContractType.FixedTermId,
                ContractType.TemporaryId,
                ContractType.ConsultantId,
                ContractType.TraineeId,
            },
            types.Select(type => type.Id));

        var permanent = types.Single(type => type.Id == ContractType.PermanentId);
        Assert.Equal("Permanent", permanent.Desc);
        Assert.Equal("دائم", permanent.DescAr);
    }

    [Fact]
    public async Task LeaveTypeSeeder_InsertsPaidUnpaidAndSickWithStableIds()
    {
        using var db = TestContextFactory.Create();

        await new LeaveTypeSeeder().SeedAsync(Context(db));

        var types = await db.LeaveTypes.OrderBy(type => type.Id).ToListAsync();
        Assert.Equal(3, types.Count);
        Assert.Equal(
            new[] { LeaveType.PaidId, LeaveType.UnpaidId, LeaveType.SickId },
            types.Select(type => type.Id));

        Assert.True(types.Single(type => type.Id == LeaveType.PaidId).IsPaid);
        Assert.False(types.Single(type => type.Id == LeaveType.UnpaidId).IsPaid);
        Assert.Equal("مدفوعة", types.Single(type => type.Id == LeaveType.PaidId).DescAr);

        await new LeaveTypeSeeder().SeedAsync(Context(db));
        Assert.Equal(3, await db.LeaveTypes.CountAsync());
    }

    [Fact]
    public async Task BothSeeders_AreIdempotent()
    {
        using var db = TestContextFactory.Create();
        var jobTitles = new JobTitleSeeder();
        var contractTypes = new ContractTypeSeeder();

        await jobTitles.SeedAsync(Context(db));
        await contractTypes.SeedAsync(Context(db));
        await jobTitles.SeedAsync(Context(db));
        await contractTypes.SeedAsync(Context(db));

        Assert.Equal(38, await db.JobTitles.CountAsync());
        Assert.Equal(5, await db.ContractTypes.CountAsync());
    }

    [Fact]
    public async Task BothSeeders_LeaveEditedLabelsUntouched()
    {
        using var db = TestContextFactory.Create();
        var existing = JobTitle.Create(JobTitle.DepartmentHeadId, "Custom head", "رئيس مخصص");
        Assert.True(existing.IsSuccess);
        db.JobTitles.Add(existing.Value);
        await db.SaveChangesAsync();

        await new JobTitleSeeder().SeedAsync(Context(db));

        var head = await db.JobTitles.SingleAsync(type => type.Id == JobTitle.DepartmentHeadId);
        Assert.Equal("Custom head", head.Desc);
        Assert.Equal(38, await db.JobTitles.CountAsync());
    }
}
