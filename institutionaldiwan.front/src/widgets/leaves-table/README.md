# `src/widgets/leaves-table` — Institution-Wide Leaves Grid

> **Status:** Implemented (2026-12-01) — a read-only server-paged grid over `GET /api/employees/leaves`.

## 1. Purpose

Lists the leaves of every employee in one grid: the employee and their number, the department, the
leave type, whether the days are paid, the start/end dates, the day count, the note and the
registration date. `useTableState` keeps paging, search, sort and the four filters in the URL, so
every view of the grid is bookmarkable.

## 2. Strict FSD Rules

- Allowed Imports: `src/entities/*`, `src/features/*`, and `src/shared/*`.
- Forbidden Imports: NEVER import from `src/pages`, `src/app`, or sibling `src/widgets/*` slices.
- Public API: Export `LeavesTable` via `src/widgets/leaves-table/index.ts`.

## 3. Contents & Segments

- `ui/LeavesTable.tsx` — `DataTable` wiring: nine columns (employee, department, type, pay, start,
  end, days, note and registration date — the last two hidden by default), a year filter (this year
  by default, five past years, or every year), department, leave-type and pay filters, the shared
  search box, and a refresh row menu.
- `index.ts` — Public API barrel file.

## 4. Server Contract

| Purpose | Call |
| --- | --- |
| Grid page | `useEmployeeLeaveList` → `employeeApi.leaveList` → `GET /api/employees/leaves` |
| Department filter | `useDepartmentOptions` (`GET /api/departments`) |
| Leave-type filter | `useLookupEntries(LOOKUP_SLUGS.LeaveTypes)` (`GET /api/lookups/leave-types`) |

Sorting is server-side and limited to the columns the API sorts on: `startDate` (default, newest
first), `days` and `createdAt`. The year filter maps to the API's `year` parameter; the pay filter
maps to `isPaid`.

## 5. Implementation Status

- ✅ Grid, filters, search, paging, sorting and the empty/error/loading states wired to the API.
- ✅ Arabic labels come from the catalogue (`leaves.*`), so a rename applies live.
- ⚠️ Browser check pending (needs a signed-in account holding `EMPLOYEE_VIEW`).

## 6. Change Log

- 2026-12-01: Created the widget — the leaves grid, its filters and the README.
