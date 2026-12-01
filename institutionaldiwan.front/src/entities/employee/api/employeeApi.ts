import { httpClient } from '@/shared/api'
import type { PagedResult } from '@/shared/types'
import type {
  EmployeeLeaveListItemResponse,
  EmployeeLeaveListParams,
  EmployeeLeaveResponse,
  EmployeeLeaveSummaryResponse,
  EmployeeListParams,
  EmployeeResponse,
  EmployeeTransferResponse,
} from '../model/types'

/** Typed read calls for employee records. */
export const employeeApi = {
  list: async (params: EmployeeListParams): Promise<PagedResult<EmployeeResponse>> => {
    const { data } = await httpClient.get<PagedResult<EmployeeResponse>>(
      '/employees',
      {
        params: {
          page: params.page,
          pageSize: params.pageSize,
          search: params.search?.trim() || undefined,
          sortBy: params.sortBy,
          sortDescending: params.sortDescending,
          departmentId: params.departmentId || undefined,
          includeSubDepartments: params.departmentId
            ? (params.includeSubDepartments ?? false)
            : undefined,
        },
      },
    )
    return data
  },

  byId: async (employeeId: string): Promise<EmployeeResponse> => {
    const { data } = await httpClient.get<EmployeeResponse>(
      `/employees/${employeeId}`,
    )
    return data
  },

  transfers: async (employeeId: string): Promise<EmployeeTransferResponse[]> => {
    const { data } = await httpClient.get<EmployeeTransferResponse[]>(
      `/employees/${employeeId}/transfers`,
    )
    return data
  },

  leaves: async (
    employeeId: string,
    year?: number,
  ): Promise<EmployeeLeaveResponse[]> => {
    const { data } = await httpClient.get<EmployeeLeaveResponse[]>(
      `/employees/${employeeId}/leaves`,
      { params: { year } },
    )
    return data
  },

  leaveList: async (
    params: EmployeeLeaveListParams,
  ): Promise<PagedResult<EmployeeLeaveListItemResponse>> => {
    const { data } = await httpClient.get<PagedResult<EmployeeLeaveListItemResponse>>(
      '/employees/leaves',
      {
        params: {
          page: params.page,
          pageSize: params.pageSize,
          year: params.year,
          departmentId: params.departmentId || undefined,
          includeSubDepartments: params.departmentId
            ? (params.includeSubDepartments ?? true)
            : undefined,
          leaveTypeId: params.leaveTypeId,
          isPaid: params.isPaid,
          search: params.search?.trim() || undefined,
          sortBy: params.sortBy,
          sortDescending: params.sortDescending,
        },
      },
    )
    return data
  },

  leaveSummary: async (
    employeeId: string,
    year?: number,
  ): Promise<EmployeeLeaveSummaryResponse> => {
    const { data } = await httpClient.get<EmployeeLeaveSummaryResponse>(
      `/employees/${employeeId}/leaves/summary`,
      { params: { year } },
    )
    return data
  },
}
