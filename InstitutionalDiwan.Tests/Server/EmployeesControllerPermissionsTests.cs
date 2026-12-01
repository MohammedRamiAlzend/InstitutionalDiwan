using InstitutionalDiwan.Domain.Common;
using InstitutionalDiwan.Server.Controllers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Routing;
using System.Reflection;

namespace InstitutionalDiwan.Tests.Server;

/// <summary>
/// Phase 5 of <c>plans/employee-hr-basics.md</c>: reading employee records, their history and their
/// leaves needs <c>EMPLOYEE_VIEW</c>, while every write still needs <c>EMPLOYEE_MANAGE</c>.
/// </summary>
public sealed class EmployeesControllerPermissionsTests
{
    private static readonly Type Controller = typeof(EmployeesController);

    private static string[] PoliciesOf(MemberInfo member) =>
        member.GetCustomAttributes<AuthorizeAttribute>().Select(attribute => attribute.Policy!).ToArray();

    [Fact]
    public void Controller_RequiresAuthenticationAtClassLevel()
    {
        var attribute = Controller.GetCustomAttribute<AuthorizeAttribute>();
        Assert.NotNull(attribute);
        Assert.Null(attribute.Policy);
    }

    [Theory]
    [InlineData(nameof(EmployeesController.List))]
    [InlineData(nameof(EmployeesController.GetById))]
    [InlineData(nameof(EmployeesController.ListTransfers))]
    [InlineData(nameof(EmployeesController.ListLeaves))]
    [InlineData(nameof(EmployeesController.GetLeaveSummary))]
    [InlineData(nameof(EmployeesController.ListAllLeaves))]
    public void Reads_RequireEmployeeView(string action) =>
        Assert.Equal(new[] { Permissions.EmployeeView }, PoliciesOf(Controller.GetMethod(action)!));

    [Theory]
    [InlineData(nameof(EmployeesController.Create))]
    [InlineData(nameof(EmployeesController.Update))]
    [InlineData(nameof(EmployeesController.Transfer))]
    [InlineData(nameof(EmployeesController.RecordLeave))]
    [InlineData(nameof(EmployeesController.DeleteLeave))]
    [InlineData(nameof(EmployeesController.Delete))]
    [InlineData(nameof(EmployeesController.Activate))]
    public void Writes_RequireEmployeeManage(string action) =>
        Assert.Equal(new[] { Permissions.EmployeeManage }, PoliciesOf(Controller.GetMethod(action)!));

    [Fact]
    public void NoAction_AllowsAnonymousAccess() =>
        Assert.All(
            Controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .Where(method => method.GetCustomAttributes().OfType<HttpMethodAttribute>().Any()),
            action => Assert.Null(action.GetCustomAttribute<AllowAnonymousAttribute>()));
}
