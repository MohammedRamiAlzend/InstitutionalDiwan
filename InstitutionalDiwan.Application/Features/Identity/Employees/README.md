# Application / Features / Identity / Employees — employee records

> **Status:** Implemented — create, update, deactivate, activate, get by id, a paged list, the department-transfer history, and the leave ledger.

## Purpose

Every use case behind `/api/employees`: the personnel records a user account can be linked to. An
employee belongs to a department, may carry an employee number and contact details, and is
soft-deleted through `IsActive` so historical references survive.

## Contents

| File | Purpose |
| --- | --- |
| `EmployeeResponse.cs` | Read model returned by every endpoint in the slice (`From(Employee, jobTitleNameAr?, contractTypeNameAr?)`), carrying the HR fields and the resolved catalog labels. |
| `EmployeeLookups.cs` | Shared catalog keys (`employee-job-titles`, `employee-contract-types`), `ValidateAsync` (entry must exist and be active) and `ResolveAsync` (labels for a read). |
| `CreateEmployeeCommand.cs` / `CreateEmployeeCommandHandler.cs` / `CreateEmployeeCommandValidator.cs` | Validates the department exists, the hire date is present, the catalog entries exist and are active, and the national id is unique, then persists a new active employee. |
| `UpdateEmployeeCommand.cs` / `UpdateEmployeeCommandHandler.cs` / `UpdateEmployeeCommandValidator.cs` | Loads the employee (404), revalidates the department and employee number, and applies `Employee.Update`. |
| `DeactivateEmployeeCommand.cs` / `DeactivateEmployeeCommandHandler.cs` | Soft delete through `Employee.Deactivate` (idempotent). |
| `ActivateEmployeeCommand.cs` / `ActivateEmployeeCommandHandler.cs` | Reactivates a deactivated employee through `Employee.Activate` (idempotent). |
| `GetEmployeeByIdQuery.cs` / `GetEmployeeByIdQueryHandler.cs` | Fetches one employee by id (404 when missing). |
| `EmployeeTransferResponse.cs` | Read model of one history line (from/to department, effective date, reason, who recorded it). |
| `TransferEmployeeCommand.cs` / `TransferEmployeeCommandHandler.cs` / `TransferEmployeeCommandValidator.cs` | Moves an employee to another department and appends one history line; rejects the same department, an unknown department, a future date and a date before the hire date. |
| `GetEmployeeTransfersQuery.cs` / `GetEmployeeTransfersQueryHandler.cs` | The append-only history of one employee, newest effective date first (404 for an unknown employee). |
| `EmployeeLeaveResponse.cs` | Read model of one leave (type label, paid flag, inclusive dates and days) and `EmployeeLeaveSummaryResponse` (year, entitled/used/remaining paid days, unpaid days, the year's leaves). |
| `EmployeeLeaveCalendar.cs` | The `leave-types` catalog key, the institution-timezone year of an instant, and the same-year check the handlers apply. |
| `RecordEmployeeLeaveCommand.cs` / `RecordEmployeeLeaveCommandHandler.cs` / `RecordEmployeeLeaveCommandValidator.cs` | Records one leave: the employee and an active leave type must exist, the range must be valid and inside one calendar year, it may not overlap another leave, and paid days may not push the year past the employee override or the institution default. |
| `DeleteEmployeeLeaveCommand.cs` / `DeleteEmployeeLeaveCommandHandler.cs` | Deletes one leave that belongs to the named employee (otherwise 404). |
| `ListEmployeeLeavesQuery.cs` / `ListEmployeeLeavesQueryHandler.cs` | The employee's leaves, newest first, optionally restricted to one calendar year in the institution timezone. |
| `GetEmployeeLeaveSummaryQuery.cs` / `GetEmployeeLeaveSummaryQueryHandler.cs` | The year's ledger: entitlement (override ?? institution default ?? 15), paid days used, what remains, unpaid days, and the leaves of that year. |
| `ListEmployeesQuery.cs` / `ListEmployeesQueryHandler.cs` | Returns one page of employees (`PagedResult<EmployeeResponse>`) ordered by Arabic name. `Search` matches the Arabic name, the English name, and the employee number; `DepartmentId` restricts the page to one department and `IncludeSubDepartments` widens it to every descendant (resolved through `IDepartmentRepository.GetDescendantIdsAsync`); `Page`/`PageSize` are clamped by `PageRequest`. |

## Conventions / Notes

- Every action requires `EMPLOYEE_MANAGE`; the endpoints live on `EmployeesController`.
- Filtering, sorting, and paging run in `IEmployeeRepository.ListPagedAsync`, never in memory.
- Create writes the appointment line (`FromDepartmentId = null`), and `UpdateEmployeeCommandHandler` appends a line whenever the department changes, so the edit screen can never move an employee silently. Unchanged departments write nothing.
- Deactivation does **not** cascade to `User.EmployeeId`; existing accounts keep the link so history
  stays readable.

## Implementation status

| Item | State |
| --- | --- |
| Create / Update commands (+ validators) | ✅ |
| Deactivate / Activate commands | ✅ |
| `GetEmployeeByIdQuery` | ✅ |
| `ListEmployeesQuery` (paged + name/number search + department filter) | ✅ |
| `TransferEmployeeCommand` / `GetEmployeeTransfersQuery` | ✅ |
| `RecordEmployeeLeaveCommand` / `DeleteEmployeeLeaveCommand` | ✅ |
| `ListEmployeeLeavesQuery` / `GetEmployeeLeaveSummaryQuery` | ✅ |

## Change Log

| Date | Author | Change |
| --- | --- | --- |
| 2026-12-01 | Buffy | Added the institution-wide leaves read: `ListInstitutionLeavesQuery` / `ListInstitutionLeavesQueryHandler` (year window, department with descendants, leave type, paid flag, text search, paging) and `EmployeeLeaveListItemResponse`, which resolves the employee, department and leave-type labels in three batch reads instead of per row. |
| 2026-11-30 | Buffy | Phase 6 of `plans/employee-hr-basics.md`: dropped the legacy `JobTitleAr` from both commands, their validators, `EmployeeResponse` and the update handler; only `JobTitleId` (resolved to `jobTitleNameAr`) remains. |
| 2026-11-30 | Buffy | Phase 4 of `plans/employee-hr-basics.md`: added the leave ledger — `RecordEmployeeLeaveCommand` (range, same-year and overlap rules, paid-entitlement ceiling), `DeleteEmployeeLeaveCommand`, `ListEmployeeLeavesQuery`, `GetEmployeeLeaveSummaryQuery` (year resolved in `DefaultTimezone`), the response models, and `paidLeaveOverride` on the update command. |
| 2026-11-30 | Buffy | Phase 3 of `plans/employee-hr-basics.md`: create writes the appointment line, update appends a line on a department change, and `TransferEmployeeCommand` + `GetEmployeeTransfersQuery` back the new transfer endpoint pair. |
| 2026-11-30 | Buffy | Phase 2 of `plans/employee-hr-basics.md`: commands carry `HireDate`, `ContractTypeId`, `NationalId` and `JobTitleId`; a new `EmployeeLookups` validates the catalogs and resolves `jobTitleNameAr`/`contractTypeNameAr` (the list reads each catalog once), the handlers reject a duplicate normalized national id with `Identity.EmployeeNationalIdTaken`, and `EmployeeResponse` exposes the fields. |
| 2026-10-28 | agent | `ListEmployeesQuery` gained `DepartmentId` + `IncludeSubDepartments`; the handler resolves the department and its descendants through `IDepartmentRepository` and passes the id set to the repository, so the department dialog can list a unit's roster. |

| 2026-10-22 | Buffy | Handlers now pass `IUnitOfWork.UtcNow` into `Employee.Create`/`Update`/`Activate`/`Deactivate` for deterministic timestamps. |
| 2026-10-22 | opencode | Documented the slice and made `ListEmployeesQuery` return `PagedResult<EmployeeResponse>` with `page`, `pageSize`, and a name/employee-number `search`; `EmployeeRepository.ListPagedAsync` applies the filter and `Skip`/`Take` in SQL. |
| 2026-10-18 | opencode | Added the slice (`CreateEmployeeCommand`, `UpdateEmployeeCommand`, `DeactivateEmployeeCommand`, `ActivateEmployeeCommand`, `ListEmployeesQuery`, `GetEmployeeByIdQuery`) together with the `EMPLOYEE_MANAGE` permission. |
