# `src/features/employee-manage` — Employee Record Administration Feature Slice

> **Status:** Implemented (Module 02 Phase 5, 2026-10-28) — employee create/edit, activate/deactivate, department transfers, and leaves.

## 1. Purpose

Owns the Module 02 employee writes (`EMPLOYEE_MANAGE`) for `POST /api/employees`,
`PUT /api/employees/{id}`, `DELETE /api/employees/{id}`, and `POST /api/employees/{id}/activate`.
The form dialog is mounted by `widgets/employees-table`; the slice renders no page.

## 2. Strict FSD Rules

- Allowed Imports: `@/entities/{employee,department}`, `@/entities/user` (session permissions), and `@/shared/*`.
- Forbidden Imports: NEVER import from `@/app`, `@/pages`, `@/widgets`, or sibling `@/features/*` slices.
- Public API: request types, `EmployeeFormValues`, the three mutations, and `EmployeeFormDialog`
  via `src/features/employee-manage/index.ts`.

## 3. Contents & Segments

| File | Purpose |
| --- | --- |
| `model/types.ts` | `TransferEmployeeRequest` (department, effective date, reason), `CreateEmployeeRequest` and `UpdateEmployeeRequest`: required `fullNameAr`/`departmentId`/`hireDate`; optional `employeeNumber`, `fullNameEn`, `email`, `phone`, `jobTitleId`, `contractTypeId`, `nationalId` (sent as `null` when empty). |
| `model/schemas.ts` | `employeeFormSchema` mirroring the server rules (name 200, number 50, English name 200, required hire date not in the future, job title/contract type catalog ids, national id 5–30 digits, email 150 + format, phone 50) with Arabic messages. |
| `api/employeeMutations.ts` | `useCreateEmployeeMutation`, `useUpdateEmployeeMutation`, and `useSetEmployeeActiveMutation`; each calls `invalidateEmployees` (list + detail via `employeeKeys`). |
| `ui/EmployeeFormDialog.tsx` | Create/edit dialog with the department picker (`DEPARTMENT_MANAGE`), the job-title and contract-type catalog selects (`employee-job-titles`/`employee-contract-types`), a hire-date input and a national-id input (`dir="ltr"`). On edit, an off-catalog current value is injected as a fallback option; create is blocked without a department catalog, with an Arabic explanation. |
| `ui/RecordEmployeeLeaveDialog.tsx` | `POST /api/employees/{id}/leaves`: leave-type select (`leave-types`), start/end dates and an optional note; the mutation invalidates the employee's leaves and year summary.
| `ui/TransferEmployeeDialog.tsx` | `POST /api/employees/{id}/transfer`: destination department (current one excluded), effective date and optional reason; the mutation invalidates the employee detail/list and the transfer history.
| `index.ts` | Public API barrel file. |

## 4. Required Packages

- `@tanstack/react-query`, `react-hook-form`, `zod`, `@hookform/resolvers`, `sonner`, `lucide-react`

## 5. Implementation Status

- ✅ Create, update, activate, and deactivate wired to the live API.
- ✅ Arabic validation for every field, including `Identity.EmployeeEmailInvalid` / `Identity.EmployeeDepartmentEmpty` in the shared catalog.
- ✅ Create, update, transfer, record/delete leave mutations wired to the typed client; `npm run build` and `npm run lint` pass.
- ⬜ The leave dialog and its section were not exercised in a browser or against a live API.
- ✅ Earlier verified in-browser against the live API (create, edit prefill, invalid email, status confirmation, light/dark).

## 6. Change Log

- 2026-11-30: Phase 4 of `plans/employee-hr-basics.md`: added `useRecordEmployeeLeaveMutation`/`useDeleteEmployeeLeaveMutation`, `leaveFormSchema` (required type, end ≥ start, one calendar year, note ≤ 500) and `RecordEmployeeLeaveDialog`.
- 2026-11-30: Phase 3 of `plans/employee-hr-basics.md`: added `useTransferEmployeeMutation`, `transferFormSchema` and `TransferEmployeeDialog` (Arabic rules mirroring the server: another department, today-or-earlier date, reason ≤ 500).
- 2026-11-30: Phase 6 of `plans/employee-hr-basics.md`: the schema/types/form no longer send or default the legacy free-text `jobTitleAr`; the job title is only the catalog `jobTitleId`.
- 2026-11-30: Phase 2 of `plans/employee-hr-basics.md`: the form sends `hireDate`, `jobTitleId`, `contractTypeId` and `nationalId` (the legacy free-text `jobTitleAr` is resent unchanged on edit), and the Zod schema enforces the new Arabic rules.
- 2026-11-18: UI labels Phase 4 (ب3): `EmployeeFormDialog` and the Zod schema resolve all static Arabic through the `employee.*` catalog — dialog title/description, field labels (`labelKey`), placeholders/aria, the denied-permission notes, toasts and buttons via `t()`/`<Label>`. The English/example placeholders (`Example: Ahmed…`, `name@example.com`, `+963…`) stay literal; employee/department names stay data-driven.
- 2026-11-05: Unsent form input is now kept (per user, per form) after an accidental close or cancel and restored with a toast; it is cleared only after a successful submit (`useDraftForm`).
- 2026-10-28: Implemented Phase 5 — employee request types, Zod schema, three mutations, and the create/edit dialog; created this README.
