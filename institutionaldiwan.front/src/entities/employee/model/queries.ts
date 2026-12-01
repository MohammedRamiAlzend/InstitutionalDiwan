import { useQuery, type UseQueryOptions } from '@tanstack/react-query'
import type { PagedResult } from '@/shared/types'
import { employeeApi } from '../api/employeeApi'
import type {
  EmployeeLeaveListItemResponse,
  EmployeeLeaveListParams,
  EmployeeLeaveResponse,
  EmployeeLeaveSummaryResponse,
  EmployeeListParams,
  EmployeeResponse,
  EmployeeTransferResponse,
} from './types'

export const employeeKeys = {
  all: ['employees'] as const,
  lists: () => [...employeeKeys.all, 'list'] as const,
  list: (params: EmployeeListParams) => [...employeeKeys.lists(), params] as const,
  detail: (employeeId: string) =>
    [...employeeKeys.all, 'detail', employeeId] as const,
  transfers: (employeeId: string) =>
    [...employeeKeys.all, 'transfers', employeeId] as const,
  leaves: (employeeId: string, year: number) =>
    [...employeeKeys.all, 'leaves', employeeId, year] as const,
  leaveSummary: (employeeId: string, year: number) =>
    [...employeeKeys.all, 'leave-summary', employeeId, year] as const,
  leaveLists: () => [...employeeKeys.all, 'leave-list'] as const,
  leaveList: (params: EmployeeLeaveListParams) =>
    [...employeeKeys.leaveLists(), params] as const,
}

type EnabledOptions<T> = Partial<Pick<UseQueryOptions<T>, 'enabled'>>

/** Paged employees with name/number search (requires `EMPLOYEE_MANAGE`). */
export function useEmployees(
  params: EmployeeListParams,
  options?: EnabledOptions<PagedResult<EmployeeResponse>>,
) {
  return useQuery({
    queryKey: employeeKeys.list(params),
    queryFn: () => employeeApi.list(params),
    placeholderData: (previous) => previous,
    staleTime: 60 * 1000,
    ...options,
  })
}

/** The append-only department history of one employee, newest first. */
export function useEmployeeTransfers(
  employeeId: string | null | undefined,
  options?: EnabledOptions<EmployeeTransferResponse[]>,
) {
  return useQuery({
    queryKey: employeeKeys.transfers(employeeId ?? ''),
    queryFn: () => employeeApi.transfers(employeeId as string),
    staleTime: 30 * 1000,
    ...options,
    enabled: Boolean(employeeId) && (options?.enabled ?? true),
  })
}

/** The leaves recorded for one employee in one calendar year. */
export function useEmployeeLeaves(
  employeeId: string | null | undefined,
  year: number,
  options?: EnabledOptions<EmployeeLeaveResponse[]>,
) {
  return useQuery({
    queryKey: employeeKeys.leaves(employeeId ?? '', year),
    queryFn: () => employeeApi.leaves(employeeId as string, year),
    staleTime: 30 * 1000,
    ...options,
    enabled: Boolean(employeeId) && (options?.enabled ?? true),
  })
}

/** Paged leaves across every employee, with the year/department/type filters (EMPLOYEE_VIEW). */
export function useEmployeeLeaveList(
  params: EmployeeLeaveListParams,
  options?: EnabledOptions<PagedResult<EmployeeLeaveListItemResponse>>,
) {
  return useQuery({
    queryKey: employeeKeys.leaveList(params),
    queryFn: () => employeeApi.leaveList(params),
    placeholderData: (previous) => previous,
    staleTime: 60 * 1000,
    ...options,
  })
}

/** The paid-leave ledger (entitlement, used, remaining, unpaid) of one employee and year. */
export function useEmployeeLeaveSummary(
  employeeId: string | null | undefined,
  year: number,
  options?: EnabledOptions<EmployeeLeaveSummaryResponse>,
) {
  return useQuery({
    queryKey: employeeKeys.leaveSummary(employeeId ?? '', year),
    queryFn: () => employeeApi.leaveSummary(employeeId as string, year),
    staleTime: 30 * 1000,
    ...options,
    enabled: Boolean(employeeId) && (options?.enabled ?? true),
  })
}

export function useEmployeeById(
  employeeId: string | null | undefined,
  options?: EnabledOptions<EmployeeResponse>,
) {
  return useQuery({
    queryKey: employeeKeys.detail(employeeId ?? ''),
    queryFn: () => employeeApi.byId(employeeId as string),
    staleTime: 5 * 60 * 1000,
    ...options,
    enabled: Boolean(employeeId) && (options?.enabled ?? true),
  })
}
