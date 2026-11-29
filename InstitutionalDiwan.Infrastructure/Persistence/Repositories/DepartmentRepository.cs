using InstitutionalDiwan.Domain.Entities.Organization;
using InstitutionalDiwan.Domain.Repositories;
using Microsoft.EntityFrameworkCore;
using System.Reflection;

namespace InstitutionalDiwan.Infrastructure.Persistence.Repositories;

internal sealed class DepartmentRepository : IDepartmentRepository
{
    private readonly DiwanDbContext _context;

    public DepartmentRepository(DiwanDbContext context) => _context = context;

    public Task<Department?> GetByIdAsync(Guid departmentId, CancellationToken cancellationToken = default) =>
        _context.Departments.FirstOrDefaultAsync(
            department => department.DepartmentId == departmentId, cancellationToken);

    public Task<Department?> GetByCodeAsync(string code, CancellationToken cancellationToken = default)
    {
        var normalized = code.Trim().ToUpperInvariant();
        return _context.Departments.FirstOrDefaultAsync(
            department => department.Code == normalized, cancellationToken);
    }

    public Task<bool> HasActiveChildrenAsync(Guid departmentId, CancellationToken cancellationToken = default) =>
        _context.Departments.AnyAsync(
            department => department.ParentDepartmentId == departmentId && department.IsActive, cancellationToken);

    public Task<bool> HasChildrenAsync(Guid departmentId, CancellationToken cancellationToken = default) =>
        _context.Departments.AnyAsync(
            department => department.ParentDepartmentId == departmentId, cancellationToken);

    /// <summary>Department columns that record history, so they must never keep a row alive.</summary>
    private static readonly HashSet<string> HistoricalReferenceProperties =
        new(StringComparer.Ordinal) { "ActorDepartmentId" };

    public async Task<bool> IsInUseAsync(
        Guid departmentId,
        CancellationToken cancellationToken = default)
    {
        // Every column named *DepartmentId is a link to this row: employees, documents, register
        // lines, numbering registries, record forms and values, movements and steps, decisions,
        // notifications, user scopes and child departments. The names come from the model itself —
        // not from configured foreign keys, which several of these tables do not have — so a new
        // table that stores a department participates without changing this method. The audit trail
        // records history and is deliberately left out.
        foreach (var entityType in _context.Model.GetEntityTypes())
        {
            var primaryKey = entityType.FindPrimaryKey();
            foreach (var property in entityType.GetProperties())
            {
                if (!property.Name.EndsWith("DepartmentId", StringComparison.Ordinal) ||
                    HistoricalReferenceProperties.Contains(property.Name) ||
                    (primaryKey is not null &&
                     primaryKey.Properties.Any(key => key.Name == property.Name)))
                {
                    continue;
                }

                var isNullable = property.ClrType == typeof(Guid?);
                if (property.ClrType != typeof(Guid) && !isNullable)
                    continue;

                if (await HasReferenceAsync(
                        _context,
                        entityType.ClrType,
                        property.Name,
                        departmentId,
                        isNullable,
                        cancellationToken))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static async Task<bool> HasReferenceAsync(
        DiwanDbContext context,
        Type entityType,
        string propertyName,
        Guid departmentId,
        bool isNullable,
        CancellationToken cancellationToken)
    {
        var methodName = isNullable
            ? nameof(HasNullableReferenceCoreAsync)
            : nameof(HasReferenceCoreAsync);

        var method = typeof(DepartmentRepository)
            .GetMethod(methodName, BindingFlags.NonPublic | BindingFlags.Static)!
            .MakeGenericMethod(entityType);

        var task = (Task<bool>)method.Invoke(
            null,
            new object[] { context, propertyName, departmentId, cancellationToken })!;

        return await task;
    }

    private static Task<bool> HasReferenceCoreAsync<TEntity>(
        DiwanDbContext context,
        string propertyName,
        Guid departmentId,
        CancellationToken cancellationToken)
        where TEntity : class
        => context.Set<TEntity>().AnyAsync(
            entity => EF.Property<Guid>(entity, propertyName) == departmentId,
            cancellationToken);

    private static Task<bool> HasNullableReferenceCoreAsync<TEntity>(
        DiwanDbContext context,
        string propertyName,
        Guid departmentId,
        CancellationToken cancellationToken)
        where TEntity : class
        => context.Set<TEntity>().AnyAsync(
            entity => EF.Property<Guid?>(entity, propertyName) == departmentId,
            cancellationToken);

    public async Task<IReadOnlyList<Department>> ListAllAsync(CancellationToken cancellationToken = default) =>
        await _context.Departments
            .OrderBy(department => department.Code)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlySet<Guid>> GetDescendantIdsAsync(
        Guid departmentId,
        CancellationToken cancellationToken = default)
    {
        // The hierarchy is small enough to walk in memory; keep it a single round-trip.
        var links = await _context.Departments
            .Select(department => new { department.DepartmentId, department.ParentDepartmentId })
            .ToListAsync(cancellationToken);

        var descendants = new HashSet<Guid>();
        var queue = new Queue<Guid>();
        queue.Enqueue(departmentId);

        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            foreach (var link in links.Where(link => link.ParentDepartmentId == current))
            {
                if (descendants.Add(link.DepartmentId))
                    queue.Enqueue(link.DepartmentId);
            }
        }

        return descendants;
    }

    public void Add(Department department) => _context.Departments.Add(department);

    public void Remove(Department department) => _context.Departments.Remove(department);
}
