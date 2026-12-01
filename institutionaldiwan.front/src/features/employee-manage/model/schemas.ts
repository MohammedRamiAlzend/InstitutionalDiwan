import { z } from 'zod'
import { t } from '@/shared/lib'

/** Matches the employee EF limits and the server's FluentValidation rules. */
export const employeeFormSchema = z.object({
  fullNameAr: z
    .string()
    .trim()
    .min(1, t('employee.validation.name-ar-required'))
    .max(200, t('employee.validation.name-ar-max')),
  departmentId: z.string().min(1, t('employee.validation.department-required')),
  employeeNumber: z
    .string()
    .trim()
    .max(50, t('employee.validation.number-max')),
  fullNameEn: z
    .string()
    .trim()
    .max(200, t('employee.validation.name-en-max')),
  hireDate: z
    .string()
    .trim()
    .min(1, t('employee.validation.hire-date-required'))
    .refine(
      (value) => value === '' || value.slice(0, 10) <= new Date().toISOString().slice(0, 10),
      t('employee.validation.hire-date-future'),
    ),
  jobTitleId: z.string(),
  contractTypeId: z.string(),
  nationalId: z
    .string()
    .trim()
    .max(30, t('employee.validation.national-id-max'))
    .refine(
      (value) => value === '' || /^\d{5,30}$/.test(value.replace(/[\s-]/g, '')),
      t('employee.validation.national-id-invalid'),
    ),
  email: z
    .string()
    .trim()
    .max(150, t('employee.validation.email-max'))
    .refine(
      (value) => value === '' || z.email().safeParse(value).success,
      t('employee.validation.email-format'),
    ),
  phone: z
    .string()
    .trim()
    .max(50, t('employee.validation.phone-max')),
})

export type EmployeeFormValues = z.infer<typeof employeeFormSchema>

/** Matches `POST /api/employees/{id}/transfer`: another department, a past-or-today date, a short reason. */
export const transferFormSchema = z.object({
  departmentId: z.string().min(1, t('employee.transfer.validation.department-required')),
  effectiveDate: z
    .string()
    .trim()
    .min(1, t('employee.transfer.validation.date-required'))
    .refine(
      (value) => value === '' || value.slice(0, 10) <= new Date().toISOString().slice(0, 10),
      t('employee.transfer.validation.date-future'),
    ),
  reason: z
    .string()
    .trim()
    .max(500, t('employee.transfer.validation.reason-max')),
})

export type TransferFormValues = z.infer<typeof transferFormSchema>

/** Matches `POST /api/employees/{id}/leaves`: one leave inside one calendar year, inclusive dates. */
export const leaveFormSchema = z
  .object({
    leaveTypeId: z.string().min(1, t('employee.leave.validation.type-required')),
    startDate: z.string().trim().min(1, t('employee.leave.validation.start-required')),
    endDate: z.string().trim().min(1, t('employee.leave.validation.end-required')),
    note: z.string().trim().max(500, t('employee.leave.validation.note-max')),
  })
  .refine((values) => !values.startDate || !values.endDate || values.endDate >= values.startDate, {
    path: ['endDate'],
    message: t('employee.leave.validation.end-before-start'),
  })
  .refine(
    (values) =>
      !values.startDate ||
      !values.endDate ||
      values.startDate.slice(0, 4) === values.endDate.slice(0, 4),
    {
      path: ['endDate'],
      message: t('employee.leave.validation.same-year'),
    },
  )

export type LeaveFormValues = z.infer<typeof leaveFormSchema>