import { useMemo } from 'react'
import { Controller } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { CalendarDays } from 'lucide-react'
import { toast } from 'sonner'
import type { EmployeeResponse } from '@/entities/employee'
import { LOOKUP_SLUGS, useLookupEntries } from '@/entities/lookup'
import { toArabicErrorMessage } from '@/shared/api'
import { t, useDraftForm } from '@/shared/lib'
import { Button, Dialog, FormField, Input, Label, Select, Textarea } from '@/shared/ui'
import { leaveFormSchema, type LeaveFormValues } from '../model/schemas'
import { useRecordEmployeeLeaveMutation } from '../api/employeeMutations'

interface RecordEmployeeLeaveDialogProps {
  open: boolean
  onOpenChange: (open: boolean) => void
  employee: EmployeeResponse
}

const todayIso = () => new Date().toISOString().slice(0, 10)

/** `POST /api/employees/{id}/leaves` — records one leave counted by the annual ledger. */
export function RecordEmployeeLeaveDialog({
  open,
  onOpenChange,
  employee,
}: RecordEmployeeLeaveDialogProps) {
  const leaveTypesQuery = useLookupEntries(LOOKUP_SLUGS.LeaveTypes, { enabled: open })
  const recordMutation = useRecordEmployeeLeaveMutation()

  const leaveTypeOptions = useMemo(
    () =>
      (leaveTypesQuery.data ?? []).map((entry) => ({
        value: String(entry.id),
        label: entry.descAr,
      })),
    [leaveTypesQuery.data],
  )

  const {
    register,
    control,
    handleSubmit,
    formState: { errors },
    draft,
  } = useDraftForm<LeaveFormValues>(
    { formId: `employee-leave:${employee.employeeId}` },
    {
      resolver: zodResolver(leaveFormSchema),
      defaultValues: {
        leaveTypeId: '',
        startDate: todayIso(),
        endDate: todayIso(),
        note: '',
      },
    },
  )

  const onSubmit = handleSubmit(async (values) => {
    try {
      await recordMutation.mutateAsync({
        employeeId: employee.employeeId,
        request: {
          leaveTypeId: Number(values.leaveTypeId),
          startDate: values.startDate,
          endDate: values.endDate,
          note: values.note || null,
        },
      })
      toast.success(t('employee.leave.toast-recorded'))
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
      title={t('employee.leave.title')}
      description={t('employee.leave.description', { name: employee.fullNameAr })}
      footer={
        <>
          <Button
            type="button"
            variant="outline"
            onClick={() => onOpenChange(false)}
            disabled={recordMutation.isPending}
          >
            <Label k="common.action.cancel" />
          </Button>
          <Button
            type="submit"
            form="employee-leave-form"
            loading={recordMutation.isPending}
            disabled={leaveTypeOptions.length === 0}
          >
            <Label k="employee.leave.submit" />
          </Button>
        </>
      }
    >
      <form
        id="employee-leave-form"
        onSubmit={onSubmit}
        noValidate
        className="grid gap-4 sm:grid-cols-2"
      >
        <FormField
          labelKey="employee.leave.type"
          required
          error={errors.leaveTypeId?.message}
          className="sm:col-span-2"
        >
          <Controller
            control={control}
            name="leaveTypeId"
            render={({ field }) => (
              <Select
                value={field.value || undefined}
                onValueChange={field.onChange}
                options={leaveTypeOptions}
                disabled={recordMutation.isPending || leaveTypesQuery.isLoading}
                invalid={Boolean(errors.leaveTypeId)}
                placeholder={t('employee.leave.type-placeholder')}
                aria-label={t('employee.leave.type')}
              />
            )}
          />
        </FormField>

        <FormField labelKey="employee.leave.start-date" required error={errors.startDate?.message}>
          <Input
            id="employee-leave-start"
            type="date"
            dir="ltr"
            startIcon={<CalendarDays className="size-4" aria-hidden />}
            invalid={Boolean(errors.startDate)}
            {...register('startDate')}
          />
        </FormField>

        <FormField labelKey="employee.leave.end-date" required error={errors.endDate?.message}>
          <Input
            id="employee-leave-end"
            type="date"
            dir="ltr"
            startIcon={<CalendarDays className="size-4" aria-hidden />}
            invalid={Boolean(errors.endDate)}
            {...register('endDate')}
          />
        </FormField>

        <FormField
          labelKey="employee.leave.note"
          error={errors.note?.message}
          className="sm:col-span-2"
        >
          <Textarea
            id="employee-leave-note"
            rows={3}
            maxLength={500}
            placeholder={t('employee.leave.note-placeholder')}
            invalid={Boolean(errors.note)}
            {...register('note')}
          />
        </FormField>

        {recordMutation.error && (
          <p
            role="alert"
            className="sm:col-span-2 rounded-lg bg-danger/10 px-3 py-2 text-sm text-danger"
          >
            {toArabicErrorMessage(recordMutation.error)}
          </p>
        )}
      </form>
    </Dialog>
  )
}
