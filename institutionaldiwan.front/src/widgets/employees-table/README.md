# `src/widgets/employees-table` — Employees Administration Grid Widget

> **Status:** Implemented (Module 02 Phase 5, 2026-10-28) — server-paged employees grid with status actions and the create/edit dialog, readable with `EMPLOYEE_VIEW` alone.

## 1. Purpose

Composes the employee reads (`entities/employee`) with the employee writes
(`features/employee-manage`) into the `/employees` administration surface: the shared data grid,
debounced server search, paging, a column chooser, and row/header/empty context menus.

## 2. Strict FSD Rules

- Allowed Imports: `@/features/employee-manage`, `@/entities/{employee,department}`, `@/entities/user`, and `@/shared/*`.
- Forbidden Imports: NEVER import from `@/app`, `@/pages`, or sibling `@/widgets/*` slices.
- Public API: export `EmployeesTable` via `src/widgets/employees-table/index.ts`.

## 3. Contents & Segments

- `ui/EmployeesTable.tsx`
  - `useEmployees` driven by `useTableState` (`page`, `pageSize`, `search`, `sortKey`,
    `sortDirection`, and a `departmentId` filter in the URL; default `fullNameAr` ascending); the API
    searches the Arabic name, English name, and employee number.
  - Columns: employee (Arabic name with the English name underneath), employee number (LTR mono),
    department (`DepartmentBadge` when the department catalog is available, otherwise a shortened GUID
    with the full value in `title`), job title, email/phone (hidden by default, LTR), status, and
    hidden created/updated timestamps. Employee name, employee number, status, and creation time are
    sortable through the server; the toolbar filters by department (including all departments).
  - Department labels come from `useDepartmentOptions` (`/api/identity-options/departments`, enabled
    by `EMPLOYEE_VIEW`), with an Arabic retry action when that read fails.
  - Row menu: «إضافة إجازة» (`EMPLOYEE_MANAGE`), then «إصدار تقرير إجازات PDF» and «إصدار تقرير
    إجازات Excel» (`EMPLOYEE_VIEW`), then edit, transfer, activate/deactivate, copy employee number
    (disabled when absent) and copy id. Header/empty menus and the toolbar offer create + refresh;
    rows, headers, and the grid surface also open the menu on right-click / `Shift+F10`.
- `ui/EmployeeLeavesReport.tsx` — the current-year leave report of one employee opened from the row
  menu: summary cards and the leaves table printed through the browser («Save as PDF»), or the same
  rows posted to `POST /api/exports/table` and saved as `.xlsx`.
  - Status changes go through `ConfirmDialog` with Arabic toasts.
- `index.ts` — Public API barrel file.

## 4. Required Packages

- `@tanstack/react-query`, `lucide-react`, `sonner`

## 5. Implementation Status

- ✅ Server search/paging, column chooser, status confirmation, and Arabic empty/error states.
- ✅ Create/edit dialog mounted from the toolbar and row/header menus.
- ✅ Verified in-browser against the live API (RTL, light/dark, create, search, edit prefill,
  status toggle).
- ✅ Server-side sorting (name, employee number, status, creation time) and a department filter are
  wired through the grid toolbar and `GET /api/employees?sortBy=…&sortDescending=…&departmentId=…`.

## 6. Change Log
- 2026-11-30: Phase 3 of `plans/employee-hr-basics.md`: the row menu gained «نقل الموظف», which opens `TransferEmployeeDialog` and closes on success.
- 2026-11-30: The row context menu starts with «إضافة إجازة» (manage-only) and «إصدار تقرير إجازات PDF»/«Excel», and `EmployeeLeavesReport` renders the employee's current-year leave report (summary + leaves) for printing or Excel download.
- 2026-11-30: Phase 6 of `plans/employee-hr-basics.md`: the job-title cell reads `jobTitleNameAr` only, since the legacy `jobTitleAr` text is gone from the API.
- 2026-11-30: Phase 5 of `plans/employee-hr-basics.md`: the grid renders for `EMPLOYEE_VIEW`; without `EMPLOYEE_MANAGE` the create button/header entry/empty action and the edit/transfer/activate menu items are hidden, leaving search, paging, copy actions and the department filter.
- 2026-11-30: Phase 2 of `plans/employee-hr-basics.md`: the job-title cell prefers the catalog name (falling back to the legacy text) and the grid gained contract type, hire date and a hidden-by-default national-id column.
- 2026-11-18: UI labels Phase 4 (ب3): all static Arabic resolves through the `employee.*` catalog — headers via `headerKey`, the «كل الأقسام» filter option via `useLabel`, status cells/menus/copy toasts/caption/search/empty states via `t()`, toolbar create + empty actions + reload-departments via `<Label>`, and the suspend/activate confirm via `t()`. Employee/department names stay data-driven.
- 2026-11-04: User, department and employee references now render as «name + short id» (`UserLabel` / `DepartmentLabel` / `EmployeeLabel`) instead of a bare id.

- 2026-10-28: Added server sorting and a department filter, and switched department labels to the
  minimal `useDepartmentOptions` catalog, whose reads now accept `EMPLOYEE_VIEW`.

- 2026-10-28: Implemented Phase 5 — the employees grid with department resolution/fallback,
  permission-aware row actions, status confirmation, and the create/edit dialog; created this README.
