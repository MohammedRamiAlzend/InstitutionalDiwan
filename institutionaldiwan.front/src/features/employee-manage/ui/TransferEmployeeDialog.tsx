import { useMemo } from 'react'
import { Controller } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { CalendarDays } from 'lucide-react'
import { toast } from 'sonner'
import { useDepartmentOptions } from '@/entities/department'
import type { EmployeeResponse } from '@/entities/employee'
import { toArabicErrorMessage } from '@/shared/api'
import { t, useDraftForm } from '@/shared/lib'
import { Button, Dialog, FormField, Input, Label, Select, Textarea } from '@/shared/ui'
import { transferFormSchema, type TransferFormValues } from '../model/schemas'
import { useTransferEmployeeMutation } from '../api/employeeMutations'

interface TransferEmployeeDialogProps {
  open: boolean
  onOpenChange: (open: boolean) => void
  employee: EmployeeResponse
}

const todayIso = () => new Date().toISOString().slice(0, 10)

/** `POST /api/employees/{id}/transfer` — records one permanent line of the department history. */
export function TransferEmployeeDialog({
  open,
  onOpenChange,
  employee,
}: TransferEmployeeDialogProps) {
  const departmentsQuery = useDepartmentOptions({ enabled: open })
  const transferMutation = useTransferEmployeeMutation()

  const departmentOptions = useMemo(
    () =>
      (departmentsQuery.data ?? [])
        .filter((department) => department.departmentId !== employee.departmentId)
        .map((department) => ({
          value: department.departmentId,
          label: `${department.nameAr} (${department.code})`,
        })),
    [departmentsQuery.data, employee.departmentId],
  )

  const {
    register,
    control,
    handleSubmit,
    formState: { errors },
    draft,
  } = useDraftForm<TransferFormValues>(
    { formId: `employee-transfer:${employee.employeeId}` },
    {
      resolver: zodResolver(transferFormSchema),
      defaultValues: {
        departmentId: '',
        effectiveDate: todayIso(),
        reason: '',
      },
    },
  )

  const onSubmit = handleSubmit(async (values) => {
    try {
      await transferMutation.mutateAsync({
        employeeId: employee.employeeId,
        request: {
          departmentId: values.departmentId,
          effectiveDate: values.effectiveDate,
          reason: values.reason || null,
        },
      })
      toast.success(t('employee.transfer.toast'))
      draft.discard()
      onOpenChange(false)
    } catch {
      // The mutation error is rendered below in Arabic.
    }
  })

  return (
    <Dialog
      open={open}
      onOpenChange={onOpenChange}
      title={t('employee.transfer.title')}
      description={t('employee.transfer.description', { name: employee.fullNameAr })}
      footer={
        <>
          <Button
            type="button"
            variant="outline"
            onClick={() => onOpenChange(false)}
            disabled={transferMutation.isPending}
          >
            <Label k="common.action.cancel" />
          </Button>
          <Button
            type="submit"
            form="employee-transfer-form"
            loading={transferMutation.isPending}
            disabled={departmentOptions.length === 0}
          >
            <Label k="employee.transfer.submit" />
          </Button>
        </>
      }
    >
      <form
        id="employee-transfer-form"
        onSubmit={onSubmit}
        noValidate
        className="grid gap-4 sm:grid-cols-2"
      >
        <FormField
          labelKey="employee.transfer.department"
          required
          error={errors.departmentId?.message}
          className="sm:col-span-2"
        >
          <Controller
            control={control}
            name="departmentId"
            render={({ field }) => (
              <Select
                value={field.value || undefined}
                onValueChange={field.onChange}
                options={departmentOptions}
                disabled={transferMutation.isPending || departmentsQuery.isLoading}
                invalid={Boolean(errors.departmentId)}
                placeholder={
                  departmentsQuery.isLoading
                    ? t('employee.form.department-loading')
                    : t('employee.transfer.department-placeholder')
                }
                aria-label={t('employee.transfer.department')}
              />
            )}
          />
        </FormField>

        <FormField labelKey="employee.transfer.date" required error={errors.effectiveDate?.message}>
          <Input
            id="employee-transfer-date"
            type="date"
            dir="ltr"
            startIcon={<CalendarDays className="size-4" aria-hidden />}
            invalid={Boolean(errors.effectiveDate)}
            {...register('effectiveDate')}
          />
        </FormField>

        <FormField
          labelKey="employee.transfer.reason"
          error={errors.reason?.message}
          className="sm:col-span-2"
        >
          <Textarea
            id="employee-transfer-reason"
            rows={3}
            maxLength={500}
            placeholder={t('employee.transfer.reason-placeholder')}
            invalid={Boolean(errors.reason)}
            {...register('reason')}
          />
        </FormField>

        {departmentsQuery.isError && (
          <p
            role="alert"
            className="sm:col-span-2 rounded-lg bg-danger/10 px-3 py-2 text-xs text-danger"
          >
            {toArabicErrorMessage(departmentsQuery.error)}
          </p>
        )}

        {transferMutation.error && (
          <p
            role="alert"
            className="sm:col-span-2 rounded-lg bg-danger/10 px-3 py-2 text-sm text-danger"
          >
            {toArabicErrorMessage(transferMutation.error)}
          </p>
        )}
      </form>
    </Dialog>
  )
}
