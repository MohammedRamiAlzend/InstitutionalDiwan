/** `EmployeeResponse` from `/api/employees` (camelCase JSON). */
export interface EmployeeResponse {
  employeeId: string
  employeeNumber: string | null
  fullNameAr: string
  fullNameEn: string | null
  departmentId: string
  email: string | null
  phone: string | null
  hireDate: string
  contractTypeId: number | null
  contractTypeNameAr: string | null
  nationalId: string | null
  jobTitleId: number | null
  jobTitleNameAr: string | null
  /** Per-employee paid annual-leave entitlement; null uses the institution default. */
  paidLeaveOverride: number | null
  isActive: boolean
  createdAt: string
  updatedAt: string | null
}

/** One line of an employee's append-only department history (`GET /api/employees/{id}/transfers`). */
export interface EmployeeTransferResponse {
  employeeTransferId: string
  employeeId: string
  /** Null marks the appointment line. */
  fromDepartmentId: string | null
  toDepartmentId: string
  effectiveDate: string
  reason: string | null
  recordedByUserId: string | null
  createdAt: string
}

/** One recorded leave (`GET /api/employees/{id}/leaves`). */
export interface EmployeeLeaveResponse {
  employeeLeaveId: string
  employeeId: string
  leaveTypeId: number
  leaveTypeNameAr: string | null
  isPaid: boolean
  startDate: string
  endDate: string
  /** Inclusive of both dates. */
  days: number
  note: string | null
  createdAt: string
}

/** The paid-leave ledger of one calendar year (`GET /api/employees/{id}/leaves/summary`). */
export interface EmployeeLeaveSummaryResponse {
  year: number
  entitledDays: number
  usedPaidDays: number
  remainingPaidDays: number
  unpaidDays: number
  leaves: EmployeeLeaveResponse[]
}

/** Server-side paging + name/number search for the employee list. */
export interface EmployeeListParams {
  page: number
  pageSize: number
  search?: string
  /** Restricts the page to one department. */
  departmentId?: string
  /** Widens `departmentId` to every descendant department. */
  includeSubDepartments?: boolean
  sortBy?: string
  sortDescending?: boolean
}
