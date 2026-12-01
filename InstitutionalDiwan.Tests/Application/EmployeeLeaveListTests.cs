using InstitutionalDiwan.Application.Features.Identity.Employees;
using InstitutionalDiwan.Domain.Common;
using InstitutionalDiwan.Domain.Entities.Identity;
using InstitutionalDiwan.Domain.Entities.Organization;
using InstitutionalDiwan.Tests.Support;

namespace InstitutionalDiwan.Tests.Application;

/// <summary>
/// The institution-wide leaves grid: the year, department, type and paid filters, the text search,
/// and the labels each row carries so the table needs no per-row request.
/// </summary>
public sealed class EmployeeLeaveListTests
{
    private static readonly DateTime FrozenNow = new(2026, 6, 1, 9, 0, 0, DateTimeKind.Utc);

    private static Department NewDepartment(string code, string nameAr, Guid? parentDepartmentId = null)
    {
        var department = Department.Create(code, nameAr, 3, parentDepartmentId: parentDepartmentId);
        Assert.True(department.IsSuccess);
        return department.Value;
    }

    private static Employee NewEmployee(string fullNameAr, Guid departmentId, string? employeeNumber = null)
    {
        var employee = Employee.Create(
            fullNameAr,
            departmentId,
            employeeNumber: employeeNumber,
            hireDate: new DateTime(2025, 1, 1),
            utcNow: FrozenNow);
        Assert.True(employee.IsSuccess);
        return employee.Value;
    }

    private static EmployeeLeave NewLeave(
        Employee employee,
        int leaveTypeId,
        DateTime startDate,
        DateTime endDate,
        string? note = null)
    {
        var leave = EmployeeLeave.Create(
            employee.EmployeeId,
            leaveTypeId,
            startDate,
            endDate,
            note,
            FrozenNow);
        Assert.True(leave.IsSuccess);
        return leave.Value;
    }

    private static FakeLookupRepository LeaveTypeLookup()
    {
        var lookup = new FakeLookupRepository();
        lookup.Add(
            EmployeeLeaveCalendar.LeaveTypeCatalog,
            LeaveType.Create(LeaveType.PaidId, "Paid", "مدفوعة", isPaid: true).Value);
        lookup.Add(
            EmployeeLeaveCalendar.LeaveTypeCatalog,
            LeaveType.Create(LeaveType.UnpaidId, "Unpaid", "غير مدفوعة").Value);
        return lookup;
    }

    private sealed record World(
        ListInstitutionLeavesQueryHandler Handler,
        FakeDepartmentRepository Departments,
        FakeEmployeeRepository Employees,
        FakeEmployeeLeaveRepository Leaves);

    private static World NewWorld()
    {
        var departments = new FakeDepartmentRepository();
        var employees = new FakeEmployeeRepository();
        var leaves = new FakeEmployeeLeaveRepository { Employees = employees };
        leaves.PaidLeaveTypes[LeaveType.PaidId] = true;
        leaves.PaidLeaveTypes[LeaveType.UnpaidId] = false;

        return new World(
            new ListInstitutionLeavesQueryHandler(leaves, employees, departments, LeaveTypeLookup()),
            departments,
            employees,
            leaves);
    }

    [Fact]
    public async Task YearFilter_KeepsOnlyThatYearAndLabelsTheRow()
    {
        var world = NewWorld();
        var department = NewDepartment("DIW-01", "ديوان الفرد");
        world.Departments.Add(department);
        var employee = NewEmployee("أحمد علي", department.DepartmentId, "EMP-1");
        world.Employees.Add(employee);
        world.Leaves.Add(NewLeave(employee, LeaveType.PaidId, new DateTime(2025, 12, 30), new DateTime(2025, 12, 31)));
        world.Leaves.Add(NewLeave(employee, LeaveType.UnpaidId, new DateTime(2026, 3, 2), new DateTime(2026, 3, 4)));

        var result = await world.Handler.Handle(new ListInstitutionLeavesQuery(Year: 2026), CancellationToken.None);

        Assert.True(result.IsSuccess);
        var page = result.Value;
        Assert.Equal(1, page.TotalCount);
        var row = Assert.Single(page.Items);
        Assert.Equal(employee.EmployeeId, row.EmployeeId);
        Assert.Equal("أحمد علي", row.EmployeeNameAr);
        Assert.Equal("EMP-1", row.EmployeeNumber);
        Assert.Equal(department.DepartmentId, row.DepartmentId);
        Assert.Equal("ديوان الفرد", row.DepartmentNameAr);
        Assert.Equal("غير مدفوعة", row.LeaveTypeNameAr);
        Assert.False(row.IsPaid);
        Assert.Equal(3, row.Days);
    }

    [Fact]
    public async Task PaidFilter_KeepsOnlyThePaidLeaveTypes()
    {
        var world = NewWorld();
        var department = NewDepartment("DIW-01", "ديوان الفرد");
        world.Departments.Add(department);
        var employee = NewEmployee("أحمد علي", department.DepartmentId);
        world.Employees.Add(employee);
        var paid = NewLeave(employee, LeaveType.PaidId, new DateTime(2026, 2, 1), new DateTime(2026, 2, 5));
        world.Leaves.Add(paid);
        world.Leaves.Add(NewLeave(employee, LeaveType.UnpaidId, new DateTime(2026, 4, 1), new DateTime(2026, 4, 2)));

        var result = await world.Handler.Handle(
            new ListInstitutionLeavesQuery(Year: 2026, IsPaid: true),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        var row = Assert.Single(result.Value.Items);
        Assert.Equal(paid.EmployeeLeaveId, row.EmployeeLeaveId);
        Assert.True(row.IsPaid);
        Assert.Equal("مدفوعة", row.LeaveTypeNameAr);
    }

    [Fact]
    public async Task DepartmentFilter_CoversTheDescendantsOnlyWhenAsked()
    {
        var world = NewWorld();
        var parent = NewDepartment("DIW-01", "الديوان");
        var child = NewDepartment("DIW-02", "شعبة الديوان", parent.DepartmentId);
        world.Departments.Add(parent);
        world.Departments.Add(child);
        var employee = NewEmployee("ليلى حسن", child.DepartmentId);
        world.Employees.Add(employee);
        world.Leaves.Add(NewLeave(employee, LeaveType.PaidId, new DateTime(2026, 5, 3), new DateTime(2026, 5, 4)));

        var withDescendants = await world.Handler.Handle(
            new ListInstitutionLeavesQuery(DepartmentId: parent.DepartmentId, IncludeSubDepartments: true),
            CancellationToken.None);
        var exactOnly = await world.Handler.Handle(
            new ListInstitutionLeavesQuery(DepartmentId: parent.DepartmentId, IncludeSubDepartments: false),
            CancellationToken.None);

        Assert.True(withDescendants.IsSuccess);
        Assert.Equal(1, withDescendants.Value.TotalCount);
        Assert.True(exactOnly.IsSuccess);
        Assert.Equal(0, exactOnly.Value.TotalCount);
        Assert.Equal(new[] { parent.DepartmentId }, world.Leaves.LastDepartmentIds);
    }

    [Fact]
    public async Task Search_MatchesTheEmployeeNameAndTheNote()
    {
        var world = NewWorld();
        var department = NewDepartment("DIW-01", "ديوان الفرد");
        world.Departments.Add(department);
        var first = NewEmployee("أحمد علي", department.DepartmentId);
        var second = NewEmployee("ليلى حسن", department.DepartmentId);
        world.Employees.Add(first);
        world.Employees.Add(second);
        world.Leaves.Add(NewLeave(first, LeaveType.PaidId, new DateTime(2026, 1, 2), new DateTime(2026, 1, 3)));
        world.Leaves.Add(NewLeave(second, LeaveType.PaidId, new DateTime(2026, 2, 2), new DateTime(2026, 2, 3), "سفر عائلي"));

        var byName = await world.Handler.Handle(new ListInstitutionLeavesQuery(Search: "ليلى"), CancellationToken.None);
        var byNote = await world.Handler.Handle(new ListInstitutionLeavesQuery(Search: "سفر"), CancellationToken.None);

        Assert.True(byName.IsSuccess);
        Assert.Equal(second.EmployeeId, Assert.Single(byName.Value.Items).EmployeeId);
        Assert.True(byNote.IsSuccess);
        Assert.Equal(second.EmployeeId, Assert.Single(byNote.Value.Items).EmployeeId);
    }

    [Fact]
    public async Task Paging_ReturnsTheNewestStartDateFirstAndTheTotalCount()
    {
        var world = NewWorld();
        var department = NewDepartment("DIW-01", "ديوان الفرد");
        world.Departments.Add(department);
        var employee = NewEmployee("أحمد علي", department.DepartmentId);
        world.Employees.Add(employee);
        world.Leaves.Add(NewLeave(employee, LeaveType.PaidId, new DateTime(2026, 1, 5), new DateTime(2026, 1, 6)));
        world.Leaves.Add(NewLeave(employee, LeaveType.PaidId, new DateTime(2026, 7, 5), new DateTime(2026, 7, 7)));
        world.Leaves.Add(NewLeave(employee, LeaveType.PaidId, new DateTime(2026, 9, 5), new DateTime(2026, 9, 5)));

        var result = await world.Handler.Handle(
            new ListInstitutionLeavesQuery(Page: 1, PageSize: 2, Year: 2026),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(3, result.Value.TotalCount);
        Assert.Equal(2, result.Value.Items.Count);
        Assert.Equal(new DateTime(2026, 9, 5), result.Value.Items.First().StartDate);
    }

    [Fact]
    public async Task YearOutsideTheSupportedWindow_IsIgnoredInsteadOfMatchingNothing()
    {
        var world = NewWorld();
        var department = NewDepartment("DIW-01", "ديوان الفرد");
        world.Departments.Add(department);
        var employee = NewEmployee("أحمد علي", department.DepartmentId);
        world.Employees.Add(employee);
        world.Leaves.Add(NewLeave(employee, LeaveType.PaidId, new DateTime(2026, 1, 5), new DateTime(2026, 1, 6)));

        var result = await world.Handler.Handle(new ListInstitutionLeavesQuery(Year: 1200), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(1, result.Value.TotalCount);
    }
}
