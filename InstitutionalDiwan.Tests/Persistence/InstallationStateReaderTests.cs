using InstitutionalDiwan.Application.Features.SystemTransfer;
using InstitutionalDiwan.Domain.Common;
using InstitutionalDiwan.Domain.Entities.Identity;
using InstitutionalDiwan.Domain.Entities.Numbering;
using InstitutionalDiwan.Domain.Entities.Organization;
using InstitutionalDiwan.Infrastructure.Persistence;
using InstitutionalDiwan.Tests.Support;

namespace InstitutionalDiwan.Tests.Persistence;

/// <summary>
/// The reader counts every blocking table through EF Core, discounts the seeded superadmin account and
/// the seeded <c>CENTRAL_DIWAN</c> department, and leaves the seeded rows at zero.
/// </summary>
public sealed class InstallationStateReaderTests
{
    [Fact]
    public async Task ReadAsync_OnAFreshInstallation_ReportsZeroForEveryTable()
    {
        await using var context = TestContextFactory.Create();
        var reader = new InstallationStateReader(context);

        var snapshot = await reader.ReadAsync();

        Assert.Equal(InitialStateCatalog.BusinessTables.Count, snapshot.Counts.Count);
        Assert.All(snapshot.Counts, count => Assert.Equal(0, count.Count));
        Assert.True(InitialStateInspector.Inspect(snapshot).IsInitial);
    }

    [Fact]
    public async Task ReadAsync_CountsBusinessRows_AndDiscountsTheSeededIdentity()
    {
        await using var context = TestContextFactory.Create();
        SeedLookups(context);

        var central = Department.Create(
            "CENTRAL_DIWAN",
            "الديوان المركزي",
            DepartmentType.CentralDiwanId).Value;
        var directorate = Department.Create(
            "DIR-X",
            "مديرية تجريبية",
            DepartmentType.DirectorateId,
            central.DepartmentId).Value;
        var employee = Employee.Create(
            "موظف تجريبي",
            central.DepartmentId,
            employeeNumber: "EMP-1").Value;
        var superAdmin = User.Create(
            SeedAccount.SuperAdminUsername,
            "hash",
            central.DepartmentId,
            scopeTypeId: UserScopeType.SystemId).Value;
        var account = User.Create("ahmad", "hash", central.DepartmentId).Value;

        context.Departments.AddRange(central, directorate);
        context.Employees.Add(employee);
        context.Users.AddRange(superAdmin, account);
        context.InstitutionSettings.Add(InstitutionSetting.Create(
            "الديوان المؤسسي",
            NumberingMode.AutomaticId,
            NumberingResetPolicy.YearlyId,
            centralDiwanDepartmentId: central.DepartmentId).Value);
        context.UiLabelOverrides.Add(
            InstitutionalDiwan.Domain.Entities.Ui.UiLabelOverride.Create("nav.documents", "الوثائق").Value);
        await context.SaveChangesAsync();

        var snapshot = await new InstallationStateReader(context).ReadAsync();

        Assert.Equal(1, Count(snapshot, InitialStateCatalog.Departments));
        Assert.Equal(1, Count(snapshot, InitialStateCatalog.Employees));
        Assert.Equal(1, Count(snapshot, InitialStateCatalog.Users));
        Assert.Equal(1, Count(snapshot, InitialStateCatalog.UiLabelOverrides));
        Assert.Equal(0, Count(snapshot, InitialStateCatalog.Documents));
        Assert.DoesNotContain(snapshot.Counts, count => count.Table == InitialStateCatalog.AuditLogs);

        var assessment = InitialStateInspector.Inspect(snapshot);
        Assert.False(assessment.IsInitial);
        Assert.Contains(assessment.Blockers, blocker => blocker.Table == InitialStateCatalog.Employees);
        Assert.Contains(assessment.Blockers, blocker => blocker.Table == InitialStateCatalog.UiLabelOverrides);
        Assert.DoesNotContain(assessment.Blockers, blocker => blocker.Table == InitialStateCatalog.AuditLogs);
    }

    /// <summary>The reference rows whose foreign keys the inserted business rows point at.</summary>
    private static void SeedLookups(DiwanDbContext context)
    {
        context.DepartmentTypes.Add(DepartmentType.Create(
            DepartmentType.DirectorateId, "Directorate", "مديرية", 1).Value);
        context.DepartmentTypes.Add(DepartmentType.Create(
            DepartmentType.CentralDiwanId, "Central Diwan", "ديوان مركزي", 5).Value);
        context.UserScopeTypes.Add(UserScopeType.Create(
            UserScopeType.DepartmentId, "Department", "قسم").Value);
        context.UserScopeTypes.Add(UserScopeType.Create(
            UserScopeType.SystemId, "System", "النظام").Value);
        context.NumberingModes.Add(NumberingMode.Create(
            NumberingMode.AutomaticId, "Automatic", "تلقائي").Value);
        context.NumberingResetPolicies.Add(NumberingResetPolicy.Create(
            NumberingResetPolicy.YearlyId, "Yearly", "سنوي").Value);
        context.SaveChanges();
    }

    private static int Count(InstallationStateSnapshot snapshot, string table) =>
        snapshot.Counts.Single(count => count.Table == table).Count;
}
