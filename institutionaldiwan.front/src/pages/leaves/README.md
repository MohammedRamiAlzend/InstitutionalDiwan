# `src/pages/leaves` — Institution-Wide Leaves Page Slice (`/leaves`)

> **Status:** Implemented (2026-12-01) — the `/leaves` screen gates on `EMPLOYEE_VIEW` and mounts the leaves grid; the section is read-only.

## 1. Purpose

Renders the leaves section of the shell: one page listing every employee's recorded leaves, with the
year, department, leave-type and paid filters. The page is a thin composition unit — it owns the
route-level permission gate and the Arabic page header, and delegates the table to
`widgets/leaves-table`.

## 2. Strict FSD Rules

- Allowed Imports: `src/widgets/*`, `src/features/*`, `src/entities/*`, and `src/shared/*`.
- Forbidden Imports: NEVER import from `src/app` or sibling `src/pages/*` slices.
- Public API: Export `LeavesPage` only via `src/pages/leaves/index.ts`.

## 3. Contents & Segments

- `ui/LeavesPage.tsx` — `RequirePermission(EMPLOYEE_VIEW)` wrapper, page header
  («الإجازات» from `page.leaves.title` / `.description`), and `<LeavesTable />`.
- `index.ts` — Public API barrel file.

## 4. Required Packages

- `lucide-react` (via the page header and the widget)

## 5. Implementation Status

- ✅ `/leaves` route mounted inside the app shell (`AppRouter`, `ROUTES.LEAVES`) and gated on
  `EMPLOYEE_VIEW`.
- ✅ Sidebar destination «الإجازات» in the «الموارد البشرية» group, right after «الموظفون».
- ⚠️ Browser check pending: the grid renders from `GET /api/employees/leaves`, so the screen needs a
  signed-in account that holds `EMPLOYEE_VIEW`.

## 6. Change Log

- 2026-12-01: Created the slice — `/leaves` page, its route, the sidebar item and the README.
