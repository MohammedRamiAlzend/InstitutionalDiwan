/** `POST /api/employees` payload; empty optional text is sent as `null`. */
export interface CreateEmployeeRequest {
  fullNameAr: string
  departmentId: string
  employeeNumber: string | null
  fullNameEn: string | null
  email: string | null
  phone: string | null
  /** ISO date (`YYYY-MM-DD`); required on create and never in the future. */
  hireDate: string
  jobTitleId: number | null
  contractTypeId: number | null
  nationalId: string | null
}

/** `POST /api/employees/{id}/transfer` payload. */
export interface TransferEmployeeRequest {
  departmentId: string
  /** ISO date (`YYYY-MM-DD`); today or earlier, never before the hire date. */
  effectiveDate: string
  reason: string | null
}

/** `POST /api/employees/{id}/leaves` payload. */
export interface RecordEmployeeLeaveRequest {
  leaveTypeId: number
  /** ISO date (`YYYY-MM-DD`). */
  startDate: string
  /** ISO date (`YYYY-MM-DD`), on or after the start and inside the same year. */
  endDate: string
  note: string | null
}

/** `PUT /api/employees/{id}` payload; the employee id is immutable. */
export interface UpdateEmployeeRequest {
  fullNameAr: string
  departmentId: string
  employeeNumber: string | null
  fullNameEn: string | null
  email: string | null
  phone: string | null
  /** ISO date (`YYYY-MM-DD`); omitting it keeps the stored hire date. */
  hireDate: string
  jobTitleId: number | null
  contractTypeId: number | null
  nationalId: string | null
}
