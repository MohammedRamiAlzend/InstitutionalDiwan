using System.Reflection;
using InstitutionalDiwan.Application.Features.SystemTransfer;
using InstitutionalDiwan.Domain.Common;
using InstitutionalDiwan.Domain.Errors;
using InstitutionalDiwan.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace InstitutionalDiwan.Tests.Application;

/// <summary>
/// The initial-state guard must stay honest: every table of the model is classified once, every
/// blocking table has a counter, and any single business row blocks an import while seeded and audit
/// rows never do.
/// </summary>
public sealed class InitialStateInspectorTests
{
    public static IEnumerable<object[]> BlockingTables =>
        InitialStateCatalog.BusinessTables.Keys.Select(table => new object[] { table });

    [Fact]
    public void Catalog_ClassifiesEveryDbSetExactlyOnce()
    {
        var dbSetNames = typeof(DiwanDbContext)
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(property =>
                property.PropertyType.IsGenericType &&
                property.PropertyType.GetGenericTypeDefinition() == typeof(DbSet<>))
            .Select(property => property.Name)
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToList();

        var classified = InitialStateCatalog.AllTables
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToList();

        Assert.DoesNotContain(classified.GroupBy(name => name, StringComparer.Ordinal), group => group.Count() > 1);
        Assert.Equal(dbSetNames, classified);

        // A blocking and a seeded table never overlap.
        Assert.Empty(InitialStateCatalog.BusinessTables.Keys.Intersect(InitialStateCatalog.SeedTables));
    }

    [Fact]
    public void Catalog_EveryBlockingTableIsCountedByTheReader()
    {
        var expected = InitialStateCatalog.BusinessTables.Keys
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToList();
        var counted = InstallationStateReader.CountedTables
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToList();

        Assert.Equal(expected, counted);
    }

    [Fact]
    public void Inspect_AnEmptySnapshot_IsInitial()
    {
        var assessment = InitialStateInspector.Inspect(InstallationStateSnapshot.Empty);

        Assert.True(assessment.IsInitial);
        Assert.True(assessment.CanApply);
        Assert.Empty(assessment.Blockers);
        Assert.True(assessment.EnsureInitial().IsSuccess);
    }

    [Theory]
    [MemberData(nameof(BlockingTables))]
    public void Inspect_EachBlockingTableBlocksAlone(string table)
    {
        var assessment = InitialStateInspector.Inspect(
            InstallationStateSnapshot.From((table, 1)));

        Assert.False(assessment.IsInitial);
        Assert.False(assessment.CanApply);
        var blocker = Assert.Single(assessment.Blockers);
        Assert.Equal(table, blocker.Table);
        Assert.Equal(1, blocker.Count);
        Assert.False(string.IsNullOrWhiteSpace(blocker.Description));

        var refusal = assessment.EnsureInitial();
        Assert.True(refusal.IsFailure);
        Assert.Equal(DomainErrors.SystemTransfer.TargetNotEmpty.Code, refusal.Error.Code);
        Assert.Equal(ErrorType.Conflict, refusal.Error.Type);
    }

    [Fact]
    public void Inspect_SeedAndAuditRows_NeverBlock()
    {
        var assessment = InitialStateInspector.Inspect(InstallationStateSnapshot.From(
            (InitialStateCatalog.AuditLogs, 4_000),
            (InitialStateCatalog.AuditCheckpoints, 3),
            (InitialStateCatalog.Roles, 3),
            (InitialStateCatalog.UserRoles, 4),
            (InitialStateCatalog.RolePermissions, 40),
            (InitialStateCatalog.PermissionsTable, 26),
            (InitialStateCatalog.DecisionTypes, 5),
            (InitialStateCatalog.InstitutionSettings, 1),
            (InitialStateCatalog.InstitutionLogos, 1),
            (InitialStateCatalog.NumberingModes, 2)));

        Assert.True(assessment.IsInitial);
        Assert.Empty(assessment.Blockers);
    }

    [Fact]
    public void Inspect_ReportsEveryBlockingCountWithItsRows()
    {
        var assessment = InitialStateInspector.Inspect(InstallationStateSnapshot.From(
            (InitialStateCatalog.Users, 2),
            (InitialStateCatalog.Documents, 3),
            (InitialStateCatalog.SystemErrors, 7),
            (InitialStateCatalog.AuditLogs, 100)));

        Assert.False(assessment.IsInitial);
        Assert.Equal(
            new[] { InitialStateCatalog.Documents, InitialStateCatalog.SystemErrors, InitialStateCatalog.Users },
            assessment.Blockers.Select(blocker => blocker.Table));
        Assert.Equal(
            new[] { 3, 7, 2 },
            assessment.Blockers.Select(blocker => blocker.Count));
        Assert.DoesNotContain(
            assessment.Blockers, blocker => blocker.Table == InitialStateCatalog.AuditLogs);
    }

    [Fact]
    public void Inspect_AnUnclassifiedObservation_IsIgnored()
    {
        var assessment = InitialStateInspector.Inspect(
            InstallationStateSnapshot.From(("SomethingNew", 1)));

        Assert.True(assessment.IsInitial);
    }
}
