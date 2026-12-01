import { useMemo, useState, type ReactNode } from 'react'
import { Trash2 } from 'lucide-react'
import { toast } from 'sonner'
import { useDepartmentOptions } from '@/entities/department'
import {
  useEmployeeById,
  useEmployeeLeaveSummary,
  useEmployeeTransfers,
  type EmployeeLeaveResponse,
  type EmployeeResponse,
} from '@/entities/employee'
import { useSessionStore } from '@/entities/user'
import {
  RecordEmployeeLeaveDialog,
  useDeleteEmployeeLeaveMutation,
} from '@/features/employee-manage'
import { toArabicErrorMessage } from '@/shared/api'
import { Permissions } from '@/shared/config'
import { formatDate, formatDateTime, t } from '@/shared/lib'
import { Badge, Button, ConfirmDialog, Dialog, Label, Select, Skeleton } from '@/shared/ui'

interface DepartmentEmployeeDetailDialogProps {
  employeeId: string | null
  onOpenChange: (open: boolean) => void
}

/** Read-only employee details; never imports another widget or an identity surface. */
export function DepartmentEmployeeDetailDialog({
  employeeId,
  onOpenChange,
}: DepartmentEmployeeDetailDialogProps) {
  const canViewEmployees = useSessionStore((state) =>
    state.hasPermission(Permissions.EmployeeView),
  )
  const query = useEmployeeById(employeeId, { enabled: canViewEmployees })
  const employee = query.data
  const [tab, setTab] = useState<'details' | 'transfers' | 'leaves'>('details')

  if (!canViewEmployees) return null

  return (
    <Dialog
      open={employeeId !== null}
      onOpenChange={onOpenChange}
      title={employee?.fullNameAr ?? t('department.employee-detail.title')}
      description={t('department.employee-detail.description')}
      footer={<Button type="button" onClick={() => onOpenChange(false)}><Label k="common.action.close" /></Button>}
    >
      {query.isLoading ? (
        <div role="status" aria-label={t('department.employee-detail.loading-aria')} className="flex flex-col gap-3">
          {Array.from({ length: 4 }, (_, index) => <Skeleton key={index} className="h-9 w-full" />)}
        </div>
      ) : query.error ? (
        <div role="alert" className="flex flex-wrap items-center gap-3 rounded-lg border border-danger/40 bg-danger/10 p-3 text-sm text-danger">
          <span>{toArabicErrorMessage(query.error)}</span>
          <Button type="button" variant="outline" size="sm" onClick={() => void query.refetch()}>
            <Label k="common.action.retry" />
          </Button>
        </div>
      ) : employee ? (
        <>
        <div
          role="tablist"
          aria-label={t('employee.detail.tabs-aria')}
          className="mb-4 flex gap-1 rounded-lg border border-border p-1"
        >
          {(
            [
              { id: 'details', labelKey: 'employee.tab.details' },
              { id: 'transfers', labelKey: 'employee.tab.transfers' },
              { id: 'leaves', labelKey: 'employee.tab.leaves' },
            ] as const
          ).map((item) => (
            <button
              key={item.id}
              type="button"
              role="tab"
              aria-selected={tab === item.id}
              onClick={() => setTab(item.id)}
              className={
                tab === item.id
                  ? 'flex-1 rounded-md bg-surface-muted px-3 py-1.5 text-sm font-medium text-foreground'
                  : 'flex-1 rounded-md px-3 py-1.5 text-sm text-muted hover:text-foreground'
              }
            >
              {t(item.labelKey)}
            </button>
          ))}
        </div>

        {tab === 'details' && (
        <dl className="grid grid-cols-1 gap-4 sm:grid-cols-2">
          <DetailItem label={t('department.employee-detail.name-ar')}>{employee.fullNameAr}</DetailItem>
          <DetailItem label={t('department.employee-detail.name-en')}><span dir="ltr">{employee.fullNameEn ?? '—'}</span></DetailItem>
          <DetailItem label={t('department.employee-detail.number')}><span dir="ltr">{employee.employeeNumber ?? '—'}</span></DetailItem>
          <DetailItem label={t('department.employee-detail.job-title')}>{employee.jobTitleNameAr ?? '—'}</DetailItem>
          <DetailItem label={t('employee.column.contract-type')}>{employee.contractTypeNameAr ?? '—'}</DetailItem>
          <DetailItem label={t('employee.column.hire-date')}><span dir="ltr">{formatDate(employee.hireDate)}</span></DetailItem>
          <DetailItem label={t('employee.column.national-id')}><span dir="ltr">{employee.nationalId ?? '—'}</span></DetailItem>
          <DetailItem label={t('department.employee-detail.status')}>
            <Badge variant={employee.isActive ? 'success' : 'danger'}>{employee.isActive ? t('department.status.active') : t('department.status.suspended')}</Badge>
          </DetailItem>
          <DetailItem label={t('department.employee-detail.department-id')}><span dir="ltr" className="font-mono text-xs">{employee.departmentId}</span></DetailItem>
          <DetailItem label={t('department.employee-detail.email')}><span dir="ltr">{employee.email ?? '—'}</span></DetailItem>
          <DetailItem label={t('department.employee-detail.phone')}><span dir="ltr">{employee.phone ?? '—'}</span></DetailItem>
          <DetailItem label={t('department.employee-detail.created-at')}><span dir="ltr">{formatDate(employee.createdAt)}</span></DetailItem>
          <DetailItem label={t('department.employee-detail.updated-at')}><span dir="ltr">{formatDateTime(employee.updatedAt)}</span></DetailItem>
          <DetailItem label={t('department.employee-detail.employee-id')}><span dir="ltr" className="font-mono text-xs">{employee.employeeId}</span></DetailItem>
        </dl>
        )}
        {tab === 'transfers' && <TransferHistory employeeId={employee.employeeId} />}
        {tab === 'leaves' && <LeaveSection employee={employee} />}
        </>
      ) : <p className="text-sm text-muted">{t('department.employee-detail.empty')}</p>}
    </Dialog>
  )
}

/**
 * The annual paid-leave ledger plus the leaves of the selected year. The write path (recording and
 * deleting) is the `employee-manage` feature; this section only owns the year switch.
 */
function LeaveSection({ employee }: { employee: EmployeeResponse }) {
  const currentYear = new Date().getFullYear()
  const [year, setYear] = useState(currentYear)
  const [dialogOpen, setDialogOpen] = useState(false)
  const [pendingDelete, setPendingDelete] = useState<EmployeeLeaveResponse | null>(null)

  const query = useEmployeeLeaveSummary(employee.employeeId, year)
  const deleteMutation = useDeleteEmployeeLeaveMutation()
  // Viewing the ledger is the read permission; recording and deleting stay EMPLOYEE_MANAGE.
  const canManage = useSessionStore((state) => state.hasPermission(Permissions.EmployeeManage))

  const yearOptions = useMemo(
    () =>
      Array.from({ length: 6 }, (_, index) => {
        const value = currentYear - index
        return { value: String(value), label: String(value) }
      }),
    [currentYear],
  )

  const confirmDelete = async () => {
    if (!pendingDelete) return

    try {
      await deleteMutation.mutateAsync({
        employeeId: employee.employeeId,
        leaveId: pendingDelete.employeeLeaveId,
      })
      toast.success(t('employee.leave.toast-deleted'))
      setPendingDelete(null)
    } catch {
      // The mutation error is rendered inside the dialog.
    }
  }

  return (
    <section>
      <div className="mb-3 flex flex-wrap items-center justify-between gap-3">
        <h3 className="text-sm font-medium text-foreground">
          {t('employee.leave.section-title')}
        </h3>
        <div className="flex items-center gap-2">
          <Select
            value={String(year)}
            onValueChange={(value) => setYear(Number(value))}
            options={yearOptions}
            aria-label={t('employee.leave.year')}
            className="w-24"
          />
          {canManage && (
            <Button type="button" size="sm" onClick={() => setDialogOpen(true)}>
              <Label k="employee.leave.add" />
            </Button>
          )}
        </div>
      </div>

      {query.isLoading ? (
        <div role="status" aria-label={t('employee.leave.loading-aria')} className="flex flex-col gap-2">
          {Array.from({ length: 3 }, (_, index) => <Skeleton key={index} className="h-12 w-full" />)}
        </div>
      ) : query.error ? (
        <p role="alert" className="text-sm text-danger">{toArabicErrorMessage(query.error)}</p>
      ) : query.data ? (
        <>
          <dl className="grid grid-cols-2 gap-2 sm:grid-cols-4">
            <LeaveStat label={t('employee.leave.entitled')} value={query.data.entitledDays} />
            <LeaveStat label={t('employee.leave.used')} value={query.data.usedPaidDays} />
            <LeaveStat label={t('employee.leave.remaining')} value={query.data.remainingPaidDays} />
            <LeaveStat label={t('employee.leave.unpaid')} value={query.data.unpaidDays} />
          </dl>

          {query.data.leaves.length === 0 ? (
            <p className="mt-3 text-sm text-muted">{t('employee.leave.empty')}</p>
          ) : (
            <ul className="mt-3 flex flex-col divide-y divide-border">
              {query.data.leaves.map((leave) => (
                <li key={leave.employeeLeaveId} className="flex flex-wrap items-center gap-x-3 gap-y-1 py-2">
                  <span dir="ltr" className="whitespace-nowrap font-mono text-xs text-muted">
                    {formatDate(leave.startDate)} — {formatDate(leave.endDate)}
                  </span>
                  <span className="min-w-0 flex-1 text-sm text-foreground">
                    {leave.leaveTypeNameAr ?? t('employee.leave.unknown-type')}
                    {' · '}
                    {t('employee.leave.days', { days: leave.days })}
                  </span>
                  <Badge variant={leave.isPaid ? 'success' : 'neutral'}>
                    {leave.isPaid ? t('employee.leave.paid') : t('employee.leave.not-paid')}
                  </Badge>
                  {canManage && (
                    <Button
                      type="button"
                      variant="ghost"
                      size="sm"
                      aria-label={t('employee.leave.delete-aria', {
                        type: leave.leaveTypeNameAr ?? t('employee.leave.unknown-type'),
                        from: formatDate(leave.startDate),
                        to: formatDate(leave.endDate),
                      })}
                      onClick={() => setPendingDelete(leave)}
                    >
                      <Trash2 className="size-4" aria-hidden />
                    </Button>
                  )}
                  {leave.note && (
                    <span className="basis-full text-xs text-muted">{leave.note}</span>
                  )}
                </li>
              ))}
            </ul>
          )}
        </>
      ) : null}

      {canManage && (
        <>
          <RecordEmployeeLeaveDialog
            open={dialogOpen}
            onOpenChange={setDialogOpen}
            employee={employee}
          />

          <ConfirmDialog
            open={pendingDelete !== null}
            onOpenChange={(open) => !open && setPendingDelete(null)}
            title={t('employee.leave.confirm-title')}
            description={t('employee.leave.confirm-description')}
            confirmLabel={t('employee.leave.confirm')}
            onConfirm={() => void confirmDelete()}
            loading={deleteMutation.isPending}
            destructive
          />
        </>
      )}
      {deleteMutation.error && (
        <p role="alert" className="mt-2 text-sm text-danger">
          {toArabicErrorMessage(deleteMutation.error)}
        </p>
      )}
    </section>
  )
}

function LeaveStat({ label, value }: { label: string; value: number }) {
  return (
    <div className="rounded-lg border border-border px-3 py-2">
      <dt className="text-xs text-muted">{label}</dt>
      <dd className="mt-0.5 text-lg font-semibold text-foreground">{value}</dd>
    </div>
  )
}

/** Read-only department history of the employee; the write path lives in `features/employee-manage`. */
function TransferHistory({ employeeId }: { employeeId: string }) {
  const query = useEmployeeTransfers(employeeId)
  const departmentsQuery = useDepartmentOptions()

  const departmentName = useMemo(() => {
    const names = new Map(
      (departmentsQuery.data ?? []).map((department) => [
        department.departmentId,
        department.nameAr,
      ]),
    )
    return (departmentId: string | null) =>
      departmentId
        ? (names.get(departmentId) ?? t('employee.transfer.unknown-department'))
        : t('employee.transfer.initial')
  }, [departmentsQuery.data])

  return (
    <section>
      <h3 className="mb-2 text-sm font-medium text-foreground">
        {t('employee.transfer.history-title')}
      </h3>
      {query.isLoading ? (
        <div role="status" aria-label={t('employee.transfer.loading-aria')} className="flex flex-col gap-2">
          {Array.from({ length: 2 }, (_, index) => <Skeleton key={index} className="h-9 w-full" />)}
        </div>
      ) : query.error ? (
        <p role="alert" className="text-sm text-danger">{toArabicErrorMessage(query.error)}</p>
      ) : !query.data?.length ? (
        <p className="text-sm text-muted">{t('employee.transfer.history-empty')}</p>
      ) : (
        <ul className="flex flex-col divide-y divide-border">
          {query.data.map((transfer) => (
            <li key={transfer.employeeTransferId} className="flex flex-wrap items-baseline gap-x-3 gap-y-1 py-2">
              <span dir="ltr" className="whitespace-nowrap font-mono text-xs text-muted">
                {formatDate(transfer.effectiveDate)}
              </span>
              <span className="min-w-0 flex-1 text-sm text-foreground">
                {t('employee.transfer.history-line', {
                  from: departmentName(transfer.fromDepartmentId),
                  to: departmentName(transfer.toDepartmentId),
                })}
              </span>
              {transfer.reason && (
                <span className="basis-full text-xs text-muted">{transfer.reason}</span>
              )}
            </li>
          ))}
        </ul>
      )}
    </section>
  )
}

function DetailItem({ label, children }: { label: string; children: ReactNode }) {
  return (
    <div className="min-w-0">
      <dt className="text-xs text-muted">{label}</dt>
      <dd className="mt-0.5 break-words text-sm text-foreground">{children}</dd>
    </div>
  )
}
