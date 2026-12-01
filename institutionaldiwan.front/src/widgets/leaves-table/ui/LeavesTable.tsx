import { useMemo } from 'react'
import { CalendarDays, RefreshCw } from 'lucide-react'
import { useDepartmentOptions } from '@/entities/department'
import { useEmployeeLeaveList, type EmployeeLeaveListItemResponse } from '@/entities/employee'
import { LOOKUP_SLUGS, useLookupEntries } from '@/entities/lookup'
import { formatDate, t, useLabel, useTableState } from '@/shared/lib'
import {
  Badge,
  Button,
  DataTable,
  Label,
  Select,
  type DataTableColumn,
  type MenuEntry,
} from '@/shared/ui'

/** How many past years the year filter offers; the current year opens by default. */
const PAST_YEARS = 5

/** The institution-wide leaves grid (server paging, year/department/type filters, search). */
export function LeavesTable() {
  const currentYear = new Date().getFullYear()

  const table = useTableState({
    defaultSortKey: 'startDate',
    defaultSortDirection: 'desc',
    filterKeys: ['year', 'departmentId', 'leaveTypeId', 'paid'],
  })

  const yearFilter = table.filters.year ?? String(currentYear)
  const paidFilter = table.filters.paid ?? 'all'

  const leavesQuery = useEmployeeLeaveList({
    page: table.page,
    pageSize: table.pageSize,
    search: table.search || undefined,
    year: yearFilter === 'all' ? undefined : Number(yearFilter),
    departmentId: table.filters.departmentId || undefined,
    leaveTypeId: table.filters.leaveTypeId ? Number(table.filters.leaveTypeId) : undefined,
    isPaid: paidFilter === 'all' ? undefined : paidFilter === 'paid',
    sortBy: table.sortKey ?? 'startDate',
    sortDescending: table.sortDirection === 'desc',
  })

  const departmentsQuery = useDepartmentOptions()
  const leaveTypesQuery = useLookupEntries(LOOKUP_SLUGS.LeaveTypes)

  const years = useMemo(
    () => Array.from({ length: PAST_YEARS + 1 }, (_, offset) => currentYear - offset),
    [currentYear],
  )

  const columns = useMemo<DataTableColumn<EmployeeLeaveListItemResponse>[]>(
    () => [
      {
        id: 'employee',
        headerKey: 'leaves.column.employee',
        hideable: false,
        cell: (leave) => (
          <div className="flex flex-col gap-0.5">
            <span className="text-sm font-medium text-foreground">{leave.employeeNameAr}</span>
            {leave.employeeNumber && (
              <span dir="ltr" className="font-mono text-xs text-muted">
                {leave.employeeNumber}
              </span>
            )}
          </div>
        ),
      },
      {
        id: 'department',
        headerKey: 'leaves.column.department',
        cell: (leave) =>
          leave.departmentNameAr ? (
            <span className="text-xs text-foreground">{leave.departmentNameAr}</span>
          ) : (
            <span className="text-muted">—</span>
          ),
      },
      {
        id: 'leaveType',
        headerKey: 'leaves.column.type',
        cell: (leave) =>
          leave.leaveTypeNameAr ? (
            <span className="text-xs text-foreground">{leave.leaveTypeNameAr}</span>
          ) : (
            <span className="text-muted">—</span>
          ),
      },
      {
        id: 'paid',
        headerKey: 'leaves.column.paid',
        cell: (leave) => (
          <Badge variant={leave.isPaid ? 'success' : 'warning'}>
            {leave.isPaid ? t('leaves.paid') : t('leaves.unpaid')}
          </Badge>
        ),
      },
      {
        id: 'startDate',
        headerKey: 'leaves.column.start',
        sortable: true,
        sortKey: 'startDate',
        cell: (leave) => (
          <span dir="ltr" className="whitespace-nowrap text-xs text-foreground">
            {formatDate(leave.startDate)}
          </span>
        ),
      },
      {
        id: 'endDate',
        headerKey: 'leaves.column.end',
        cell: (leave) => (
          <span dir="ltr" className="whitespace-nowrap text-xs text-foreground">
            {formatDate(leave.endDate)}
          </span>
        ),
      },
      {
        id: 'days',
        headerKey: 'leaves.column.days',
        sortable: true,
        sortKey: 'days',
        cell: (leave) => (
          <span dir="ltr" className="whitespace-nowrap text-xs font-medium text-foreground">
            {leave.days}
          </span>
        ),
      },
      {
        id: 'note',
        headerKey: 'leaves.column.note',
        defaultHidden: true,
        cell: (leave) =>
          leave.note ? (
            <span title={leave.note} className="block max-w-64 truncate text-xs text-foreground">
              {leave.note}
            </span>
          ) : (
            <span className="text-muted">—</span>
          ),
      },
      {
        id: 'createdAt',
        headerKey: 'leaves.column.created-at',
        sortable: true,
        defaultHidden: true,
        cell: (leave) => (
          <span dir="ltr" className="whitespace-nowrap text-xs text-muted">
            {formatDate(leave.createdAt)}
          </span>
        ),
      },
    ],
    [],
  )

  const headerMenu: MenuEntry[] = [
    {
      id: 'refresh',
      label: t('table.refresh'),
      icon: <RefreshCw className="size-4" aria-hidden />,
      onSelect: () => void leavesQuery.refetch(),
    },
  ]

  const allYearsLabel = useLabel('leaves.filter.all-years')
  const allDepartmentsLabel = useLabel('leaves.filter.all-departments')
  const allTypesLabel = useLabel('leaves.filter.all-types')

  return (
    <DataTable
      tableId="leaves-table"
      caption={t('leaves.caption')}
      columns={columns}
      rows={leavesQuery.data?.items}
      rowKey={(leave) => leave.employeeLeaveId}
      isLoading={leavesQuery.isLoading}
      error={leavesQuery.error}
      onRetry={() => void leavesQuery.refetch()}
      onRefresh={() => void leavesQuery.refetch()}
      isFetching={leavesQuery.isFetching}
      page={table.page}
      pageSize={table.pageSize}
      totalCount={leavesQuery.data?.totalCount ?? 0}
      onPageChange={table.setPage}
      onPageSizeChange={table.setPageSize}
      search={table.search}
      onSearchChange={table.setSearch}
      sortKey={table.sortKey}
      sortDirection={table.sortDirection}
      onSortChange={table.setSort}
      filters={
        <div className="flex flex-wrap items-center gap-2">
          <Select
            aria-label={t('leaves.filter.year-aria')}
            value={yearFilter}
            onValueChange={(value) => table.setFilter('year', value === String(currentYear) ? null : value)}
            options={[
              ...years.map((year) => ({ value: String(year), label: String(year) })),
              { value: 'all', label: allYearsLabel },
            ]}
          />
          <Select
            aria-label={t('leaves.filter.department-aria')}
            value={table.filters.departmentId || 'all'}
            onValueChange={(id) => table.setFilter('departmentId', id === 'all' ? null : id)}
            options={[
              { value: 'all', label: allDepartmentsLabel },
              ...(departmentsQuery.data ?? []).map((department) => ({
                value: department.departmentId,
                label: department.nameAr,
              })),
            ]}
            disabled={departmentsQuery.isLoading}
          />
          <Select
            aria-label={t('leaves.filter.type-aria')}
            value={table.filters.leaveTypeId || 'all'}
            onValueChange={(id) => table.setFilter('leaveTypeId', id === 'all' ? null : id)}
            options={[
              { value: 'all', label: allTypesLabel },
              ...(leaveTypesQuery.data ?? []).map((type) => ({
                value: String(type.id),
                label: type.descAr,
              })),
            ]}
            disabled={leaveTypesQuery.isLoading}
          />
          <Select
            aria-label={t('leaves.filter.paid-aria')}
            value={paidFilter}
            onValueChange={(value) => table.setFilter('paid', value === 'all' ? null : value)}
            options={[
              { value: 'all', label: t('leaves.filter.all-paid') },
              { value: 'paid', label: t('leaves.filter.paid-only') },
              { value: 'unpaid', label: t('leaves.filter.unpaid-only') },
            ]}
          />
          {departmentsQuery.error && (
            <Button
              type="button"
              variant="outline"
              onClick={() => void departmentsQuery.refetch()}
            >
              <Label k="employee.filter.reload-departments" />
            </Button>
          )}
        </div>
      }
      searchPlaceholder={t('leaves.search-placeholder')}
      headerMenu={headerMenu}
      emptyMenu={headerMenu}
      rowLabel={(leave) => leave.employeeNameAr}
      emptyTitle={
        table.search ? t('leaves.empty.search-title') : t('leaves.empty.title')
      }
      emptyDescription={
        table.search
          ? t('leaves.empty.search-description')
          : t('leaves.empty.description')
      }
      emptyAction={
        table.search ? (
          <Button type="button" variant="outline" onClick={() => table.setSearch('')}>
            <CalendarDays className="size-4" aria-hidden />
            <Label k="leaves.empty.clear-search" />
          </Button>
        ) : undefined
      }
    />
  )
}
