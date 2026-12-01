using InstitutionalDiwan.Application.Common;
using InstitutionalDiwan.Application.Features.Identity.Employees;
using InstitutionalDiwan.Domain.Common;
using InstitutionalDiwan.Server.Contracts.Identity;
using InstitutionalDiwan.Server.Extensions;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel;

namespace InstitutionalDiwan.Server.Controllers;

[ApiController]
[Route("api/employees")]
[Produces("application/json")]
[Authorize]
public sealed class EmployeesController : ControllerBase
{
    private readonly ISender _sender;

    public EmployeesController(ISender sender) => _sender = sender;

    /// <summary>Lists a page of employee records ordered by Arabic name.</summary>
    /// <remarks>
    /// Supports server-side paging, a search across the Arabic name, English name, and employee
    /// number, and an optional department filter that can include the department's descendants.
    /// Requires the <c>EMPLOYEE_VIEW</c> permission.
    /// </remarks>
    /// <param name="page">Page number (integer, optional, 1-based). Example: <c>2</c>.</param>
    /// <param name="pageSize">Rows per page (integer, optional, 1-100). Example: <c>20</c>.</param>
    /// <param name="search">Name or employee-number search term (string, optional). Example: <c>Ali</c>.</param>
    /// <param name="departmentId">Restricts the page to one department (GUID, optional). Example: <c>e7a62f43-9b82-4d01-8c2e-7ab91e506d42</c>.</param>
    /// <param name="includeSubDepartments">When true, the department filter also covers every descendant (boolean, optional, default false). Example: <c>true</c>.</param>
    /// <param name="cancellationToken">Request cancellation token (optional).</param>
    /// <response code="200">One page of employees with the paging counters.</response>
    /// <response code="401">The token is missing, expired, or invalid.</response>
    /// <response code="403">The token does not carry the EMPLOYEE_MANAGE permission.</response>
    [HttpGet]
    [Authorize(Policy = Permissions.EmployeeView)]
    [EndpointSummary("Lists a page of employee records ordered by Arabic name.")]
    [EndpointDescription("Lists a page of employee records ordered by Arabic name. Supports server-side paging, a search across the Arabic name, English name, and employee number, and an optional department filter that can include the department's descendants. Requires the EMPLOYEE_VIEW permission. Responses: 200 (One page of employees with the paging counters.), 401 (The token is missing, expired, or invalid.), 403 (The token does not carry the EMPLOYEE_MANAGE permission.)")]
    [Produces("application/json", Type = typeof(PagedResult<EmployeeResponse>))]
    [ProducesResponseType<PagedResult<EmployeeResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> List(
        [Description("Page number (integer, optional, 1-based). Example: 2.")] [FromQuery] int page = 1,
        [Description("Rows per page (integer, optional, 1-100). Example: 20.")] [FromQuery] int pageSize = 20,
        [Description("Name or employee-number search term (string, optional). Example: Ali.")] [FromQuery] string? search = null,
        [Description("Restricts the page to one department (GUID, optional). Example: e7a62f43-9b82-4d01-8c2e-7ab91e506d42.")] [FromQuery] Guid? departmentId = null,
        [Description("When true, the department filter also covers every descendant (boolean, optional, default false). Example: true.")] [FromQuery] bool includeSubDepartments = false,
        [Description("Sort column: fullNameAr (default), employeeNumber, createdAt, isActive. Example: employeeNumber.")] [FromQuery] string? sortBy = null,
        [Description("Sort descending instead of ascending. Example: true.")] [FromQuery] bool sortDescending = false,
        CancellationToken cancellationToken = default)
    {
        var result = await _sender.Send(
            new ListEmployeesQuery(page, pageSize, search, departmentId, includeSubDepartments, sortBy, sortDescending),
            cancellationToken);

        return result.ToActionResult();
    }

    /// <summary>Fetches an employee by id.</summary>
    /// <remarks>
    /// Retrieves a specific employee record by its unique identifier.
    /// </remarks>
    /// <param name="employeeId">The unique identifier of the employee (GUID). Example: <c>3fa85f64-5717-4562-b3fc-2c963f66afa6</c></param>
    /// <param name="cancellationToken">Request cancellation token (optional).</param>
    /// <response code="200">The employee returned as <c>EmployeeResponse</c>.</response>
    /// <response code="404">No employee with that id exists.</response>
    [HttpGet("{employeeId:guid}")]
    [Authorize(Policy = Permissions.EmployeeView)]
    [EndpointSummary("Fetches an employee by id.")]
    [EndpointDescription("Fetches an employee by id. Retrieves a specific employee record by its unique identifier. Requires the EMPLOYEE_VIEW permission. Responses: 200 (The employee returned as EmployeeResponse.), 404 (No employee with that id exists.)")]
    [Produces("application/json", Type = typeof(EmployeeResponse))]
    [ProducesResponseType<EmployeeResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById([Description("Employee unique identifier (GUID). Example: 3fa85f64-5717-4562-b3fc-2c963f66afa6")] Guid employeeId, CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new GetEmployeeByIdQuery(employeeId), cancellationToken);
        return result.ToActionResult();
    }

    /// <summary>Creates a new employee record attached to a department.</summary>
    /// <remarks>
    /// Creates a new employee record and associates it with the specified department.
    /// Requires the <c>EMPLOYEE_MANAGE</c> permission.
    /// </remarks>
    /// <param name="request">
    /// Employee creation payload.
    /// <list type="bullet">
    /// <item><term>fullNameAr</term><description>Full name in Arabic (string, required). Example: <c>أحمد محمد علي</c></description></item>
    /// <item><term>departmentId</term><description>Department GUID (required). Example: <c>e7a62f43-9b82-4d01-8c2e-7ab91e506d42</c></description></item>
    /// <item><term>employeeNumber</term><description>Employee number (string, optional). Example: <c>EMP-2024-001</c></description></item>
    /// <item><term>fullNameEn</term><description>Full name in English (string, optional). Example: <c>Ahmed Mohammed Ali</c></description></item>
    /// <item><term>email</term><description>Email address (string, optional). Example: <c>ahmed.ali@example.com</c></description></item>
    /// <item><term>phone</term><description>Phone number (string, optional). Example: <c>+966501234567</c></description></item>
    /// <item><term>hireDate</term><description>Hire date (ISO 8601 date, required, not in the future). Example: <c>2024-03-01</c></description></item>
    /// <item><term>contractTypeId</term><description>Contract type lookup id from <c>employee-contract-types</c> (integer, optional). Example: <c>1</c></description></item>
    /// <item><term>nationalId</term><description>National id, 5-30 Latin digits and unique (string, optional). Example: <c>0123456789</c></description></item>
    /// <item><term>jobTitleId</term><description>Job title lookup id from <c>employee-job-titles</c> (integer, optional). Example: <c>7</c></description></item>
    /// </list>
    /// </param>
    /// <param name="cancellationToken">Request cancellation token (optional).</param>
    /// <response code="200">The created employee returned as <c>EmployeeResponse</c>.</response>
    /// <response code="400">The payload failed validation or referenced an unknown department.</response>
    /// <response code="401">The token is missing, expired, or invalid.</response>
    /// <response code="403">The token does not carry the EMPLOYEE_MANAGE permission.</response>
    [HttpPost]
    [Authorize(Policy = Permissions.EmployeeManage)]
    [EndpointSummary("Creates a new employee record attached to a department.")]
    [EndpointDescription("Creates a new employee record attached to a department. Creates a new employee record and associates it with the specified department. Requires the EMPLOYEE_MANAGE permission. Responses: 200 (The created employee returned as EmployeeResponse.), 400 (The payload failed validation or referenced an unknown department.), 401 (The token is missing, expired, or invalid.), 403 (The token does not carry the EMPLOYEE_MANAGE permission.)")]
    [Produces("application/json", Type = typeof(EmployeeResponse))]
    [ProducesResponseType<EmployeeResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Create(
        [FromBody, Description("Employee creation details.")] CreateEmployeeRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new CreateEmployeeCommand(
            request.FullNameAr,
            request.DepartmentId,
            request.EmployeeNumber,
            request.FullNameEn,
            request.Email,
            request.Phone,
            request.HireDate,
            request.ContractTypeId,
            request.NationalId,
            request.JobTitleId), cancellationToken);

        return result.ToActionResult();
    }

    /// <summary>Updates an employee's details and department.</summary>
    /// <param name="employeeId">Employee unique identifier (GUID, route). Example: <c>3fa85f64-5717-4562-b3fc-2c963f66afa6</c>.</param>
    /// <param name="request">
    /// The request payload with the following fields:
    /// <list type="bullet">
    /// <item><term>fullNameAr</term><description>Full name in Arabic (string, required). Example: <c>أحمد محمد علي</c>.</description></item>
    /// <item><term>departmentId</term><description>Department unique identifier (GUID, required). Example: <c>e7a62f43-9b82-4d01-8c2e-7ab91e506d42</c>.</description></item>
    /// <item><term>employeeNumber</term><description>Employee number (string, optional). Example: <c>EMP-2024-001</c>.</description></item>
    /// <item><term>fullNameEn</term><description>Full name in English (string, optional). Example: <c>Ahmed Mohammed Ali</c>.</description></item>
    /// <item><term>email</term><description>Email address (string, optional). Example: <c>ahmed.ali@example.com</c>.</description></item>
    /// <item><term>phone</term><description>Phone number (string, optional). Example: <c>+966501234567</c>.</description></item>
    /// <item><term>hireDate</term><description>Hire date (ISO 8601 date, optional; keeps the stored date when omitted, not in the future). Example: <c>2024-03-01</c>.</description></item>
    /// <item><term>contractTypeId</term><description>Contract type lookup id (integer, optional; null clears it). Example: <c>1</c>.</description></item>
    /// <item><term>nationalId</term><description>National id, 5-30 Latin digits and unique (string, optional; null clears it). Example: <c>0123456789</c>.</description></item>
    /// <item><term>jobTitleId</term><description>Job title lookup id (integer, optional; null clears it). Example: <c>7</c>.</description></item>
    /// <item><term>paidLeaveOverride</term><description>Per-employee paid annual-leave entitlement, at least 15 days (integer, optional; null falls back to the institution default). Example: <c>21</c>.</description></item>
    /// </list>
    /// </param>
    /// <param name="cancellationToken">Request cancellation token (optional).</param>
    /// <response code="200">The updated employee.</response>
    /// <response code="400">The payload failed validation or referenced an unknown department.</response>
    /// <response code="404">No employee with that id exists.</response>
    [HttpPut("{employeeId:guid}")]
    [Authorize(Policy = Permissions.EmployeeManage)]
    [EndpointSummary("Updates an employee's details and department.")]
    [EndpointDescription("Updates an employee's details and department. Requires the EMPLOYEE_MANAGE permission. Responses: 200 (The updated employee.), 400 (The payload failed validation or referenced an unknown department.), 404 (No employee with that id exists.)")]
    [ProducesResponseType<EmployeeResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(
        [Description("Employee unique identifier (GUID, route). Example: 3fa85f64-5717-4562-b3fc-2c963f66afa6.")] Guid employeeId,
        [FromBody] UpdateEmployeeRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new UpdateEmployeeCommand(
            employeeId,
            request.FullNameAr,
            request.DepartmentId,
            request.EmployeeNumber,
            request.FullNameEn,
            request.Email,
            request.Phone,
            request.HireDate,
            request.ContractTypeId,
            request.NationalId,
            request.JobTitleId,
            request.PaidLeaveOverride), cancellationToken);

        return result.ToActionResult();
    }

    /// <summary>Lists an employee's department-transfer history.</summary>
    /// <remarks>
    /// Returns the employee's append-only department history, newest effective date first. The first
    /// line has a null <c>fromDepartmentId</c> and records the appointment.
    /// Requires the <c>EMPLOYEE_MANAGE</c> permission.
    /// </remarks>
    /// <param name="employeeId">Employee unique identifier (GUID, route). Example: <c>3fa85f64-5717-4562-b3fc-2c963f66afa6</c>.</param>
    /// <param name="cancellationToken">Request cancellation token (optional).</param>
    /// <response code="200">The employee's transfer lines, newest first.</response>
    /// <response code="404">No employee with that id exists.</response>
    [HttpGet("{employeeId:guid}/transfers")]
    [Authorize(Policy = Permissions.EmployeeView)]
    [EndpointSummary("Lists an employee's department-transfer history.")]
    [EndpointDescription("Lists an employee's department-transfer history. Returns the append-only department history ordered by effective date descending; the first line records the appointment. Requires the EMPLOYEE_VIEW permission. Responses: 200 (The transfer lines), 404 (No employee with that id exists).")]
    [Produces("application/json", Type = typeof(IReadOnlyList<EmployeeTransferResponse>))]
    [ProducesResponseType<IReadOnlyList<EmployeeTransferResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ListTransfers(
        [Description("Employee unique identifier (GUID, route). Example: 3fa85f64-5717-4562-b3fc-2c963f66afa6.")] Guid employeeId,
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new GetEmployeeTransfersQuery(employeeId), cancellationToken);
        return result.ToActionResult();
    }

    /// <summary>Transfers an employee to another department and records the move.</summary>
    /// <remarks>
    /// Moves the employee to the given department and appends one history line in the same
    /// transaction. The effective date cannot be in the future or before the hire date, and the
    /// department must differ from the current one. Requires the <c>EMPLOYEE_MANAGE</c> permission.
    /// </remarks>
    /// <param name="employeeId">Employee unique identifier (GUID, route). Example: <c>3fa85f64-5717-4562-b3fc-2c963f66afa6</c>.</param>
    /// <param name="request">
    /// Transfer payload.
    /// <list type="bullet">
    /// <item><term>departmentId</term><description>Destination department GUID (required). Example: <c>e7a62f43-9b82-4d01-8c2e-7ab91e506d42</c></description></item>
    /// <item><term>effectiveDate</term><description>Date the move takes effect, not in the future or before the hire date (ISO 8601 date, required). Example: <c>2026-11-30</c></description></item>
    /// <item><term>reason</term><description>Optional reason, at most 500 characters (string, optional). Example: <c>إعادة تنظيم إداري</c></description></item>
    /// </list>
    /// </param>
    /// <param name="cancellationToken">Request cancellation token (optional).</param>
    /// <response code="200">The updated employee returned as <c>EmployeeResponse</c>.</response>
    /// <response code="400">The payload is invalid or the destination department does not exist.</response>
    /// <response code="404">No employee with that id exists.</response>
    /// <response code="409">The employee already belongs to that department.</response>
    [HttpPost("{employeeId:guid}/transfer")]
    [Authorize(Policy = Permissions.EmployeeManage)]
    [EndpointSummary("Transfers an employee to another department and records the move.")]
    [EndpointDescription("Transfers an employee to another department and appends one history line. Requires the EMPLOYEE_MANAGE permission. Responses: 200 (The updated employee), 400 (Invalid payload or unknown department), 404 (No employee with that id exists), 409 (The employee already belongs to that department).")]
    [Produces("application/json", Type = typeof(EmployeeResponse))]
    [ProducesResponseType<EmployeeResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Transfer(
        [Description("Employee unique identifier (GUID, route). Example: 3fa85f64-5717-4562-b3fc-2c963f66afa6.")] Guid employeeId,
        [FromBody, Description("Department, effective date and optional reason of the move.")] TransferEmployeeRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new TransferEmployeeCommand(
            employeeId,
            request.DepartmentId,
            request.EffectiveDate,
            request.Reason), cancellationToken);

        return result.ToActionResult();
    }

    /// <summary>Lists an employee's recorded leaves.</summary>
    /// <remarks>
    /// Returns the employee's leaves newest first, with the leave-type label and whether the days are
    /// paid. A year filter keeps only the leaves that start in that calendar year (institution
    /// timezone). Requires the <c>EMPLOYEE_MANAGE</c> permission.
    /// </remarks>
    /// <param name="employeeId">Employee unique identifier (GUID, route). Example: <c>3fa85f64-5717-4562-b3fc-2c963f66afa6</c>.</param>
    /// <param name="year">Calendar year filter (integer, optional). Example: <c>2026</c>.</param>
    /// <param name="cancellationToken">Request cancellation token (optional).</param>
    /// <response code="200">The employee's leaves, newest first.</response>
    /// <response code="404">No employee with that id exists.</response>
    [HttpGet("{employeeId:guid}/leaves")]
    [Authorize(Policy = Permissions.EmployeeView)]
    [EndpointSummary("Lists an employee's recorded leaves.")]
    [EndpointDescription("Lists an employee's recorded leaves, newest first, with the leave-type label and whether the days are paid. An optional year filter keeps the leaves of one calendar year in the institution timezone. Requires the EMPLOYEE_VIEW permission. Responses: 200 (The leaves), 404 (No employee with that id exists).")]
    [Produces("application/json", Type = typeof(IReadOnlyList<EmployeeLeaveResponse>))]
    [ProducesResponseType<IReadOnlyList<EmployeeLeaveResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ListLeaves(
        [Description("Employee unique identifier (GUID, route). Example: 3fa85f64-5717-4562-b3fc-2c963f66afa6.")] Guid employeeId,
        [Description("Calendar year filter (integer, optional). Example: 2026.")] [FromQuery] int? year = null,
        CancellationToken cancellationToken = default)
    {
        var result = await _sender.Send(new ListEmployeeLeavesQuery(employeeId, year), cancellationToken);
        return result.ToActionResult();
    }

    /// <summary>Returns the paid-leave ledger of an employee for one year.</summary>
    /// <remarks>
    /// Reports the entitlement (the employee override or the institution default, never below
    /// 15 days), the paid days used, what remains, the unpaid days, and the leaves of the year.
    /// Omitting the year uses the current year in the institution's timezone.
    /// Requires the <c>EMPLOYEE_MANAGE</c> permission.
    /// </remarks>
    /// <param name="employeeId">Employee unique identifier (GUID, route). Example: <c>3fa85f64-5717-4562-b3fc-2c963f66afa6</c>.</param>
    /// <param name="year">Calendar year (integer, optional; defaults to the current year). Example: <c>2026</c>.</param>
    /// <param name="cancellationToken">Request cancellation token (optional).</param>
    /// <response code="200">The year's entitlement, consumption and leaves.</response>
    /// <response code="404">No employee with that id exists.</response>
    [HttpGet("{employeeId:guid}/leaves/summary")]
    [Authorize(Policy = Permissions.EmployeeView)]
    [EndpointSummary("Returns the paid-leave ledger of an employee for one year.")]
    [EndpointDescription("Returns the paid-leave ledger of one calendar year: entitlement, paid days used, remaining paid days, unpaid days and the leaves of that year. Omitting the year uses the current year in the institution timezone. Requires the EMPLOYEE_VIEW permission. Responses: 200 (The year's ledger), 404 (No employee with that id exists).")]
    [Produces("application/json", Type = typeof(EmployeeLeaveSummaryResponse))]
    [ProducesResponseType<EmployeeLeaveSummaryResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetLeaveSummary(
        [Description("Employee unique identifier (GUID, route). Example: 3fa85f64-5717-4562-b3fc-2c963f66afa6.")] Guid employeeId,
        [Description("Calendar year (integer, optional; defaults to the current year). Example: 2026.")] [FromQuery] int? year = null,
        CancellationToken cancellationToken = default)
    {
        var result = await _sender.Send(new GetEmployeeLeaveSummaryQuery(employeeId, year), cancellationToken);
        return result.ToActionResult();
    }

    /// <summary>Lists a page of leaves across every employee.</summary>
    /// <remarks>
    /// The institution-wide leaves grid: every recorded leave, newest start date first, with the
    /// employee, their department and the leave-type label. A year filter keeps the leaves that start
    /// in that calendar year, the department filter can cover its descendants, and the paid filter
    /// reads the leave type's paid flag. The search covers the Arabic name, the employee number and
    /// the note. Requires the <c>EMPLOYEE_VIEW</c> permission.
    /// </remarks>
    /// <param name="page">Page number (integer, optional, 1-based). Example: <c>2</c>.</param>
    /// <param name="pageSize">Rows per page (integer, optional, 1-100). Example: <c>20</c>.</param>
    /// <param name="year">Calendar year of the leave start date (integer, optional; omitting it keeps every year). Example: <c>2026</c>.</param>
    /// <param name="departmentId">Restricts the page to the employees of one department (GUID, optional). Example: <c>e7a62f43-9b82-4d01-8c2e-7ab91e506d42</c>.</param>
    /// <param name="includeSubDepartments">When true, the department filter also covers every descendant (boolean, optional, default true). Example: <c>true</c>.</param>
    /// <param name="leaveTypeId">Leave-type lookup id from <c>leave-types</c> (integer, optional). Example: <c>1</c>.</param>
    /// <param name="isPaid">true for paid days, false for unpaid ones (boolean, optional). Example: <c>true</c>.</param>
    /// <param name="search">Employee name, employee number or note search term (string, optional). Example: <c>أحمد</c>.</param>
    /// <param name="sortBy">Sort column: startDate (default), days, createdAt (string, optional). Example: <c>days</c>.</param>
    /// <param name="sortDescending">Sort descending; startDate is descending unless this is false (boolean, optional, default true). Example: <c>false</c>.</param>
    /// <param name="cancellationToken">Request cancellation token (optional).</param>
    /// <response code="200">One page of leaves with the paging counters.</response>
    /// <response code="401">The token is missing, expired, or invalid.</response>
    /// <response code="403">The token does not carry the EMPLOYEE_VIEW permission.</response>
    [HttpGet("leaves")]
    [Authorize(Policy = Permissions.EmployeeView)]
    [EndpointSummary("Lists a page of leaves across every employee.")]
    [EndpointDescription("Lists a page of leaves across every employee, newest start date first, with the employee, department and leave-type labels. Filters by year, department (optionally with descendants), leave type and paid flag, and searches the employee name, employee number and note. Requires the EMPLOYEE_VIEW permission. Responses: 200 (One page of leaves with the paging counters.), 401 (The token is missing, expired, or invalid.), 403 (The token does not carry the EMPLOYEE_VIEW permission.)")]
    [Produces("application/json", Type = typeof(PagedResult<EmployeeLeaveListItemResponse>))]
    [ProducesResponseType<PagedResult<EmployeeLeaveListItemResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ListAllLeaves(
        [Description("Page number (integer, optional, 1-based). Example: 2.")] [FromQuery] int page = 1,
        [Description("Rows per page (integer, optional, 1-100). Example: 20.")] [FromQuery] int pageSize = 20,
        [Description("Calendar year of the leave start date (integer, optional; omitting it keeps every year). Example: 2026.")] [FromQuery] int? year = null,
        [Description("Restricts the page to the employees of one department (GUID, optional). Example: e7a62f43-9b82-4d01-8c2e-7ab91e506d42.")] [FromQuery] Guid? departmentId = null,
        [Description("When true, the department filter also covers every descendant (boolean, optional, default true). Example: true.")] [FromQuery] bool includeSubDepartments = true,
        [Description("Leave-type lookup id from leave-types (integer, optional). Example: 1.")] [FromQuery] int? leaveTypeId = null,
        [Description("true for paid days, false for unpaid ones (boolean, optional). Example: true.")] [FromQuery] bool? isPaid = null,
        [Description("Employee name, employee number or note search term (string, optional). Example: أحمد.")] [FromQuery] string? search = null,
        [Description("Sort column: startDate (default), days, createdAt (string, optional). Example: days.")] [FromQuery] string? sortBy = null,
        [Description("Sort descending; startDate is descending unless this is false (boolean, optional, default true). Example: false.")] [FromQuery] bool sortDescending = true,
        CancellationToken cancellationToken = default)
    {
        var result = await _sender.Send(new ListInstitutionLeavesQuery(
            page,
            pageSize,
            year,
            departmentId,
            includeSubDepartments,
            leaveTypeId,
            isPaid,
            search,
            sortBy,
            sortDescending), cancellationToken);

        return result.ToActionResult();
    }

    /// <summary>Records one leave of an employee.</summary>
    /// <remarks>
    /// Days are inclusive of both dates and the leave must stay inside one calendar year in the
    /// institution's timezone. A leave may not overlap another leave of the same employee, and paid
    /// days may not exceed the annual entitlement. Requires the <c>EMPLOYEE_MANAGE</c> permission.
    /// </remarks>
    /// <param name="employeeId">Employee unique identifier (GUID, route). Example: <c>3fa85f64-5717-4562-b3fc-2c963f66afa6</c>.</param>
    /// <param name="request">
    /// Leave payload.
    /// <list type="bullet">
    /// <item><term>leaveTypeId</term><description>Leave-type lookup id from <c>leave-types</c> (integer, required). Example: <c>1</c></description></item>
    /// <item><term>startDate</term><description>First day of the leave (ISO 8601 date, required). Example: <c>2026-12-01</c></description></item>
    /// <item><term>endDate</term><description>Last day of the leave, on or after the start (ISO 8601 date, required). Example: <c>2026-12-05</c></description></item>
    /// <item><term>note</term><description>Optional note, at most 500 characters (string, optional). Example: <c>سفر عائلي</c></description></item>
    /// </list>
    /// </param>
    /// <param name="cancellationToken">Request cancellation token (optional).</param>
    /// <response code="200">The recorded leave.</response>
    /// <response code="400">The payload or date range is invalid, or the leave type is unknown.</response>
    /// <response code="404">No employee with that id exists.</response>
    /// <response code="409">The leave overlaps another one, or the paid days exceed the entitlement.</response>
    [HttpPost("{employeeId:guid}/leaves")]
    [Authorize(Policy = Permissions.EmployeeManage)]
    [EndpointSummary("Records one leave of an employee.")]
    [EndpointDescription("Records one leave. Days are inclusive, the leave must stay inside one calendar year, may not overlap another leave of the same employee, and paid days may not exceed the annual entitlement. Requires the EMPLOYEE_MANAGE permission. Responses: 200 (The recorded leave), 400 (Invalid payload, range or leave type), 404 (No employee with that id exists), 409 (Overlapping leave or paid entitlement exceeded).")]
    [Produces("application/json", Type = typeof(EmployeeLeaveResponse))]
    [ProducesResponseType<EmployeeLeaveResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RecordLeave(
        [Description("Employee unique identifier (GUID, route). Example: 3fa85f64-5717-4562-b3fc-2c963f66afa6.")] Guid employeeId,
        [FromBody, Description("Leave type, inclusive dates and optional note.")] RecordEmployeeLeaveRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new RecordEmployeeLeaveCommand(
            employeeId,
            request.LeaveTypeId,
            request.StartDate,
            request.EndDate,
            request.Note), cancellationToken);

        return result.ToActionResult();
    }

    /// <summary>Deletes one recorded leave of an employee.</summary>
    /// <param name="employeeId">Employee unique identifier (GUID, route). Example: <c>3fa85f64-5717-4562-b3fc-2c963f66afa6</c>.</param>
    /// <param name="leaveId">Employee-leave unique identifier (GUID, route). Example: <c>9c1b2a34-5d6e-4f70-8123-456789abcdef</c>.</param>
    /// <param name="cancellationToken">Request cancellation token (optional).</param>
    /// <response code="200">The leave was deleted.</response>
    /// <response code="404">No such leave belongs to that employee.</response>
    [HttpDelete("{employeeId:guid}/leaves/{leaveId:guid}")]
    [Authorize(Policy = Permissions.EmployeeManage)]
    [EndpointSummary("Deletes one recorded leave of an employee.")]
    [EndpointDescription("Deletes one recorded leave; the annual ledger is recomputed from what remains. Requires the EMPLOYEE_MANAGE permission. Responses: 200 (The leave was deleted.), 404 (No such leave belongs to that employee).")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteLeave(
        [Description("Employee unique identifier (GUID, route). Example: 3fa85f64-5717-4562-b3fc-2c963f66afa6.")] Guid employeeId,
        [Description("Employee-leave unique identifier (GUID, route). Example: 9c1b2a34-5d6e-4f70-8123-456789abcdef.")] Guid leaveId,
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new DeleteEmployeeLeaveCommand(employeeId, leaveId), cancellationToken);
        return result.ToActionResult();
    }

    /// <summary>Soft-deletes an employee by deactivating the record.</summary>
    /// <param name="employeeId">Employee unique identifier (GUID, route). Example: <c>3fa85f64-5717-4562-b3fc-2c963f66afa6</c>.</param>
    /// <param name="cancellationToken">Request cancellation token (optional).</param>
    /// <response code="200">The deactivated employee.</response>
    /// <response code="404">No employee with that id exists.</response>
    [HttpDelete("{employeeId:guid}")]
    [Authorize(Policy = Permissions.EmployeeManage)]
    [EndpointSummary("Soft-deletes an employee by deactivating the record.")]
    [EndpointDescription("Soft-deletes an employee by deactivating the record. Requires the EMPLOYEE_MANAGE permission. Responses: 200 (The deactivated employee.), 404 (No employee with that id exists.)")]
    [ProducesResponseType<EmployeeResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete([Description("Employee unique identifier (GUID, route). Example: 3fa85f64-5717-4562-b3fc-2c963f66afa6.")] Guid employeeId, CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new DeactivateEmployeeCommand(employeeId), cancellationToken);
        return result.ToActionResult();
    }

    /// <summary>Reactivates a previously deactivated employee.</summary>
    /// <param name="employeeId">Employee unique identifier (GUID, route). Example: <c>3fa85f64-5717-4562-b3fc-2c963f66afa6</c>.</param>
    /// <param name="cancellationToken">Request cancellation token (optional).</param>
    /// <response code="200">The reactivated employee.</response>
    /// <response code="404">No employee with that id exists.</response>
    [HttpPost("{employeeId:guid}/activate")]
    [Authorize(Policy = Permissions.EmployeeManage)]
    [EndpointSummary("Reactivates a previously deactivated employee.")]
    [EndpointDescription("Reactivates a previously deactivated employee. Requires the EMPLOYEE_MANAGE permission. Responses: 200 (The reactivated employee.), 404 (No employee with that id exists.)")]
    [ProducesResponseType<EmployeeResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Activate([Description("Employee unique identifier (GUID, route). Example: 3fa85f64-5717-4562-b3fc-2c963f66afa6.")] Guid employeeId, CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new ActivateEmployeeCommand(employeeId), cancellationToken);
        return result.ToActionResult();
    }
}
