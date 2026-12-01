using InstitutionalDiwan.Application.Abstractions.Messaging;
using InstitutionalDiwan.Application.Common;

namespace InstitutionalDiwan.Application.Features.Identity.Employees;

/// <summary>
/// A page of leaves across every employee, which is what the leaves section lists. <paramref
/// name="Year"/> keeps the leaves that start in that calendar year; <paramref name="DepartmentId"/>
/// narrows to one department (and its descendants when <paramref name="IncludeSubDepartments"/> is
/// set), and <paramref name="LeaveTypeId"/>/<paramref name="IsPaid"/> narrow by leave type.
/// </summary>
public sealed record ListInstitutionLeavesQuery(
    int Page = 1,
    int PageSize = 20,
    int? Year = null,
    Guid? DepartmentId = null,
    bool IncludeSubDepartments = true,
    int? LeaveTypeId = null,
    bool? IsPaid = null,
    string? Search = null,
    string? SortBy = null,
    bool SortDescending = true) : IQuery<PagedResult<EmployeeLeaveListItemResponse>>;
