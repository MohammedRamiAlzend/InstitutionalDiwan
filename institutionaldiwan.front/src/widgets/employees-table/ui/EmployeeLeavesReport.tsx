import { useEffect, useRef } from 'react'
import { toast } from 'sonner'
import { useEmployeeLeaveSummary, type EmployeeResponse } from '@/entities/employee'
import { httpClient, toArabicErrorMessage } from '@/shared/api'
import { formatDate, formatDateTime, saveBlobAsFile, t } from '@/shared/lib'
import { PrintSheet } from '@/shared/ui'

export type EmployeeLeavesReportFormat = 'pdf' | 'excel'

interface EmployeeLeavesReportProps {
  employee: EmployeeResponse
  format: EmployeeLeavesReportFormat
  departmentName: string | null
  /** Runs after the print dialog closes or the Excel file is downloaded/failed. */
  onDone: () => void
}

function safeFileName(title: string): string {
  const date = new Date().toISOString().slice(0, 10)
  return `${title.replace(/[\\/:*?"<>|]/g, '-').trim()} ${date}`
}

/**
 * The leave report of one employee for the current year: printed through the browser ("Save as PDF")
 * or sent as an `.xlsx` table to the exports endpoint. Opened from the employees grid row menu.
 */
export function EmployeeLeavesReport({
  employee,
  format,
  departmentName,
  onDone,
}: EmployeeLeavesReportProps) {
  const year = new Date().getFullYear()
  const query = useEmployeeLeaveSummary(employee.employeeId, year)
  const title = `${t('employee.leave.report.title')} — ${employee.fullNameAr}`
  const savedRef = useRef(false)

  useEffect(() => {
    if (format !== 'excel' || savedRef.current || !query.data) return
    savedRef.current = true

    const summary = query.data
    const headers = [
      t('employee.leave.report.employee'),
      t('employee.leave.report.number'),
      t('employee.leave.report.department'),
      t('employee.leave.year'),
      t('employee.leave.type'),
      t('employee.leave.report.from'),
      t('employee.leave.report.to'),
      t('employee.leave.report.days-count'),
      t('employee.leave.report.paid-column'),
      t('employee.leave.note'),
    ]
    const employeeRow = [
      employee.fullNameAr,
      employee.employeeNumber ?? '—',
      departmentName ?? '—',
      String(summary.year),
    ]
    const rows = summary.leaves.length
      ? summary.leaves.map((leave) => [
          ...employeeRow,
          leave.leaveTypeNameAr ?? t('employee.leave.unknown-type'),
          formatDate(leave.startDate),
          formatDate(leave.endDate),
          String(leave.days),
          leave.isPaid ? t('employee.leave.paid') : t('employee.leave.not-paid'),
          leave.note ?? '',
        ])
      : [...employeeRow, t('employee.leave.report.empty'), '', '', '', '', '']

    void (async () => {
      try {
        const { data } = await httpClient.post<Blob>(
          '/exports/table',
          { title, headers, rows },
          { responseType: 'blob' },
        )
        saveBlobAsFile(data, `${safeFileName(title)}.xlsx`)
        toast.success(t('employee.leave.report.excel-saved'))
      } catch (error) {
        toast.error(toArabicErrorMessage(error))
      } finally {
        onDone()
      }
    })()
  }, [departmentName, employee, format, onDone, query.data, title])

  // An Excel export that never got its data must still close and say why.
  useEffect(() => {
    if (format !== 'excel' || savedRef.current || !query.error) return
    savedRef.current = true
    toast.error(toArabicErrorMessage(query.error))
    onDone()
  }, [format, onDone, query.error])

  if (format !== 'pdf') return null

  const summary = query.data

  return (
    <PrintSheet
      fileName={safeFileName(title)}
      orientation="landscape"
      ready={!query.isLoading}
      onDone={onDone}
    >
      <header className="mb-3 flex items-baseline justify-between gap-4 border-b-2 border-accent pb-2">
        <h1 className="text-lg font-bold text-foreground">{title}</h1>
        <p className="text-xs text-muted">
          {t('employee.leave.report.printed-at')} <span dir="ltr">{formatDateTime(new Date().toISOString())}</span>
        </p>
      </header>

      <dl className="mb-3 grid grid-cols-2 gap-x-6 gap-y-1 text-xs text-foreground sm:grid-cols-4">
        <div>
          <dt className="text-muted">{t('employee.leave.report.employee')}</dt>
          <dd className="font-semibold">{employee.fullNameAr}</dd>
        </div>
        <div>
          <dt className="text-muted">{t('employee.leave.report.number')}</dt>
          <dd dir="ltr" className="font-mono">{employee.employeeNumber ?? '—'}</dd>
        </div>
        <div>
          <dt className="text-muted">{t('employee.leave.report.department')}</dt>
          <dd>{departmentName ?? '—'}</dd>
        </div>
        <div>
          <dt className="text-muted">{t('employee.leave.year')}</dt>
          <dd dir="ltr">{summary?.year ?? year}</dd>
        </div>
      </dl>

      {query.error ? (
        <p role="alert" className="text-sm text-danger">{toArabicErrorMessage(query.error)}</p>
      ) : !summary ? (
        <p className="text-sm text-muted">{t('employee.leave.report.loading')}</p>
      ) : (
        <>
          <dl className="mb-3 grid grid-cols-2 gap-2 text-xs sm:grid-cols-4">
            <SummaryStat label={t('employee.leave.entitled')} value={summary.entitledDays} />
            <SummaryStat label={t('employee.leave.used')} value={summary.usedPaidDays} />
            <SummaryStat label={t('employee.leave.remaining')} value={summary.remainingPaidDays} />
            <SummaryStat label={t('employee.leave.unpaid')} value={summary.unpaidDays} />
          </dl>

          <table className="w-full border-collapse text-[11px] text-foreground">
            <thead>
              <tr className="bg-surface-muted">
                {[
                  t('employee.leave.type'),
                  t('employee.leave.report.from'),
                  t('employee.leave.report.to'),
                  t('employee.leave.report.days-count'),
                  t('employee.leave.report.paid-column'),
                  t('employee.leave.note'),
                ].map((header) => (
                  <th key={header} className="border border-border px-2 py-1.5 text-start font-semibold">
                    {header}
                  </th>
                ))}
              </tr>
            </thead>
            <tbody>
              {summary.leaves.length === 0 ? (
                <tr>
                  <td colSpan={6} className="border border-border px-2 py-2 text-center text-muted">
                    {t('employee.leave.report.empty')}
                  </td>
                </tr>
              ) : (
                summary.leaves.map((leave) => (
                  <tr key={leave.employeeLeaveId}>
                    <td className="border border-border px-2 py-1 align-top">
                      {leave.leaveTypeNameAr ?? t('employee.leave.unknown-type')}
                    </td>
                    <td className="border border-border px-2 py-1 align-top"><span dir="ltr">{formatDate(leave.startDate)}</span></td>
                    <td className="border border-border px-2 py-1 align-top"><span dir="ltr">{formatDate(leave.endDate)}</span></td>
                    <td className="border border-border px-2 py-1 align-top"><span dir="ltr">{leave.days}</span></td>
                    <td className="border border-border px-2 py-1 align-top">
                      {leave.isPaid ? t('employee.leave.paid') : t('employee.leave.not-paid')}
                    </td>
                    <td className="border border-border px-2 py-1 align-top">{leave.note ?? '—'}</td>
                  </tr>
                ))
              )}
            </tbody>
          </table>
        </>
      )}
    </PrintSheet>
  )
}

function SummaryStat({ label, value }: { label: string; value: number }) {
  return (
    <div className="rounded border border-border px-2 py-1">
      <dt className="text-muted">{label}</dt>
      <dd dir="ltr" className="font-semibold">{value}</dd>
    </div>
  )
}
